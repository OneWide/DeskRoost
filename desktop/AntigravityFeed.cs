using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Threading;

// The per-conversation presence lock can outlive its writer on disk. Observe
// its open handles, never lock it. Older clients may only expose a process.
internal sealed class AntigravityProbe:IHostProbe {
    static readonly string[] Names={"Antigravity","Antigravity IDE","agy","language_server","language_server_windows_x64","language_server_windows_arm64"};
    readonly WindowsHostProbe probe=new WindowsHostProbe(Names);
    readonly HashSet<string> known=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly int session;
    internal AntigravityProbe(){using(var p=Process.GetCurrentProcess())session=p.SessionId;}
    public bool? Alive(HostStamp stamp){return probe.Alive(stamp);}
    public bool? Holds(string path,HostStamp[] owners){
        if(!known.Contains(path))return null;
        return probe.Holds(path,owners);
    }
    public HostStamp[] Find(string path,DateTime startedAt){
        known.Remove(path);
        var file=new FileInfo(path);
        if(file.Exists&&(file.Attributes&FileAttributes.ReparsePoint)==0&&AntigravityHistory.Local(file.Directory)){
            var direct=probe.Find(path,startedAt);
            if(direct!=null&&direct.Length>0){known.Add(path);return direct;}
        }
        var fallback=new List<HostStamp>();
        bool uncertain=false;
        foreach(var name in Names){
            foreach(var p in Process.GetProcessesByName(name))using(p){
                try{
                    if(p.SessionId!=session||p.HasExited)continue;
                    var started=p.StartTime;
                    if(started>startedAt.AddSeconds(1))continue;
                    fallback.Add(new HostStamp{Id=p.Id,Created=started.ToFileTimeUtc()});
                }catch(InvalidOperationException){}catch(Win32Exception){uncertain=true;}
            }
        }
        return fallback.Count==0&&uncertain?null:fallback.ToArray();
    }
}

// Desktop emits this metadata record when the user submits a message.
// It carries the root conversation ID but no durable input step. Use it to
// animate immediately, never as a source of credits or a completion signal.
internal sealed class AntigravitySubmitLog {
    const string Uuid=@"[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}";
    static readonly Regex Sender=new Regex(
        @"^(?:ERROR: logging before google\.Init: )?I(?<date>[0-9]{4}) (?<time>[0-9]{2}:[0-9]{2}:[0-9]{2}\.[0-9]{6}) +[0-9]+ "+
        @"agentbrowser\.go:[0-9]+\] Recorded user message sender window ""("+Uuid+@")"" for root_conversation_id=""(?<id>"+Uuid+@")""",
        RegexOptions.Multiline|RegexOptions.CultureInvariant);
    readonly string path;
    long length=-1;
    DateTime created,write;
    const int Tail=65536;
    internal AntigravitySubmitLog(string file){path=file;}
    internal void Read(DateTime since,DateTime now,Action<string,DateTime> accept){
        var f=new FileInfo(path);
        if(!f.Exists||(f.Attributes&FileAttributes.ReparsePoint)!=0||
            !AntigravityHistory.Local(f.Directory))return;
        if(f.Length==length&&f.CreationTimeUtc==created&&f.LastWriteTimeUtc==write)return;
        using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            long end=stream.Length;
            int size=(int)Math.Min(end,Tail);
            stream.Position=end-size;
            var data=new byte[size];
            for(int at=0;at<size;){
                int n=stream.Read(data,at,size-at);
                if(n<=0)return;
                at+=n;
            }
            length=end;write=f.LastWriteTimeUtc;created=f.CreationTimeUtc;
            // Ignore a partial first record and an unfinished final one.
            int first=end==size?0:Array.IndexOf(data,(byte)10)+1;
            int last=Array.LastIndexOf(data,(byte)10);
            if(last<=first)return;
            string tail=Encoding.UTF8.GetString(data,first,last-first).TrimStart('\ufeff');
            foreach(Match m in Sender.Matches(tail)){
                DateTime clock;
                if(!DateTime.TryParseExact(m.Groups["time"].Value,"HH:mm:ss.ffffff",CultureInfo.InvariantCulture,
                    DateTimeStyles.NoCurrentDateDefault,out clock))continue;
                var date=now.Date;
                string day=m.Groups["date"].Value;
                if(day!=date.ToString("MMdd",CultureInfo.InvariantCulture))date=date.AddDays(-1);
                if(day!=date.ToString("MMdd",CultureInfo.InvariantCulture))continue;
                var at=date.Add(clock.TimeOfDay);
                if(at>=since&&at<=now.AddSeconds(1)&&now-at<TimeSpan.FromSeconds(10))
                    accept(m.Groups["id"].Value.ToLowerInvariant(),at);
            }
        }
    }
}

// One writer on the background thread. Only an explicit USER_INPUT can earn
// a turn. A matching index entry can show a task before the transcript flushes.
internal sealed class AntigravityMonitor {
    sealed class Cursor {
        internal string Id,Lock;
        internal AntigravityReader Reader;
        internal long Step=-1,Length=-1,IdleSince=-1,UnknownSince=-1;
        internal DateTime Write,Created,LastHint;
        internal bool NewHint,Provisional;
        internal string Completed,Signal;
        internal TurnEdge Active;
        internal bool Detached,HostDetached,Waiting;
        internal HashSet<string> Seen=new HashSet<string>();
    }
    readonly Dictionary<string,Cursor> cursors=new Dictionary<string,Cursor>(StringComparer.OrdinalIgnoreCase);
    readonly Action<AgentNotice> emit;
    readonly TaskHosts hosts;
    readonly DateTime since;
    readonly string root;
    readonly Func<string,Dictionary<string,AgStatus>> query;
    readonly AntigravitySubmitLog submissions;
    long nextScan;
    internal bool Missing,Unavailable;
    internal AntigravityMonitor(string directory,DateTime start,Action<AgentNotice> send,
        IHostProbe probe,Func<string,Dictionary<string,AgStatus>> read,string submissionPath=null){
        if(submissionPath!=null)submissions=new AntigravitySubmitLog(submissionPath);
        root=directory;since=start;query=read;emit=send;
        hosts=new TaskHosts(probe,start,OnHost);
    }
    void OnHost(TurnEdge edge){
        var c=cursors.Values.FirstOrDefault(x=>x.Active!=null&&x.Active.Turn==edge.Turn);
        if(c!=null){
            if(edge.Kind=="lost"){c.Completed=edge.Turn;c.Active=null;c.Provisional=false;}
            if(edge.Kind=="detached"||edge.Kind=="attached"){
                c.HostDetached=edge.Kind=="detached";
                if(c.Detached)return;
            }
        }
        emit(new AgentNotice{Edge=edge});
    }
    Cursor Track(string id){
        Cursor c;
        if(!cursors.TryGetValue(id,out c)){
            c=new Cursor{Id=id,Lock=Path.Combine(root,"presence",id+".lock")};
            cursors.Add(id,c);
        }
        return c;
    }
    static TurnEdge Change(TurnEdge edge,string kind,DateTime at){
        return new TurnEdge{Agent=AntigravityHistory.Id,Session=edge.Session,Turn=edge.Turn,Kind=kind,At=at};
    }
    static bool Waiting(AgStatus s){return s!=null&&(s.Status=="CASCADE_RUN_STATUS_WAITING_FOR_USER"||
        s.Status=="CASCADE_RUN_STATUS_WAITING_FOR_APPROVAL"||s.Status=="CASCADE_RUN_STATUS_WAITING");}
    static bool Busy(AgStatus s){
        return s!=null&&!s.Killed&&(s.NotFullyIdle||Waiting(s)||s.Status=="CASCADE_RUN_STATUS_RUNNING"||
            s.Status=="CASCADE_RUN_STATUS_STREAMING"||s.Status=="CASCADE_RUN_STATUS_BUSY");
    }
    void Start(Cursor c,TurnEdge edge,long step,DateTime now,long ms){
        if(edge==null||step<c.Step||edge.Turn==c.Completed||now-edge.At>=Activity.OrphanLimit||edge.At>now.AddMinutes(1))return;
        if(c.Active!=null&&(edge.Turn==c.Active.Turn||c.Active.At>edge.At))return;
        c.Active=edge;c.Step=step;c.Provisional=false;c.IdleSince=c.UnknownSince=-1;c.Detached=c.HostDetached=c.Waiting=false;
        c.Signal=null;
        hosts.Observe(c.Lock,edge,now,ms);
    }
    void Finish(Cursor c,string kind,DateTime now,long ms){
        if(c.Active==null)return;
        c.Completed=c.Active.Turn;
        hosts.Observe(c.Lock,Change(c.Active,kind,now),now,ms);
        c.Active=null;
    }
    void Signal(Cursor c,TurnEdge e){
        if(c.Active==null||e==null||e.Turn!=c.Active.Turn||e.Kind=="start")return;
        string stamp=e.Kind+"."+e.Family+"."+e.At.Ticks;
        if(c.Signal==stamp)return;
        c.Signal=stamp;
        emit(new AgentNotice{Edge=e});
    }
    void Update(Cursor c,AgStatus s,DateTime now,long ms,CancellationToken token){
        if(s!=null&&s.Child){c.NewHint=false;Finish(c,"abort",now,ms);return;}
        var file=AntigravityHistory.Transcript(root,c.Id);
        var changed=file!=null&&(c.Length!=file.Length||c.Write!=file.LastWriteTimeUtc||c.Created!=file.CreationTimeUtc);
        List<AgentNotice> batch=null;
        if(changed){
            if(c.Reader==null)c.Reader=new AntigravityReader(file.FullName,c.Id);
            batch=c.Reader.Read(token,c.Length>=0&&(file.Length<=c.Length||c.Created!=file.CreationTimeUtc));
            c.Length=file.Length;c.Write=file.LastWriteTimeUtc;c.Created=file.CreationTimeUtc;
        }
        var latest=c.Reader==null?null:c.Reader.Open;
        // Compare by the actual input step, never by conversation alone.
        if(latest!=null && latest.At>=since)Start(c,latest,c.Reader.LastUserStep,now,ms);
        bool confirmedHint=s!=null && s.LastUserStep>=0 && (c.NewHint||c.Provisional)&&s.LastUserAt>=c.LastHint.AddMilliseconds(-100);
        if((Busy(s)||confirmedHint)&&s.LastUserStep>=0&&s.LastUserAt!=DateTime.MinValue&&
            (latest==null||s.LastUserStep>=c.Reader.LastUserStep)){
            var resumed=new TurnEdge{Agent=AntigravityHistory.Id,Kind="start",At=s.LastUserAt.AddTicks(-(s.LastUserAt.Ticks%TimeSpan.TicksPerSecond)),
                Session=AntigravityReader.SessionKey(c.Id),Turn=AntigravityReader.TurnKey(c.Id,s.LastUserStep)};
            Start(c,resumed,s.LastUserStep,now,ms);
        }
        if(c.NewHint){
            c.NewHint=false;
            if(c.Active==null&&!confirmedHint){
                // The temporary negative step cannot collide with a real
                // input. The real start in this session supersedes it.
                var provisional=new TurnEdge{Agent=AntigravityHistory.Id,Kind="start",
                    At=c.LastHint.AddTicks(-(c.LastHint.Ticks%TimeSpan.TicksPerSecond)),
                    Session=AntigravityReader.SessionKey(c.Id),Turn=AntigravityReader.TurnKey(c.Id,-c.LastHint.Ticks)};
                Start(c,provisional,c.Step,now,ms);
                c.Provisional=c.Active==provisional;
            }
        }
        if(batch!=null){
            foreach(var n in batch){
                if(n.At<since||n.At>now.AddSeconds(1))continue;
                if(n.Credit!=null){
                    var credit=n.Credit;
                    string key=credit.Turn+(credit.Submitted?"@submit":"@"+String.Join(",",credit.Items));
                    if(c.Seen.Add(key))emit(n);
                }else if(n.Edge!=null&&n.Edge.Turn==(latest==null?null:latest.Turn)){
                    // On rewrites only the final state is relevant. Do not
                    // replay old tool signals or pending prompts.
                    if(n.Edge==c.Reader.LastSignal){
                        n.Edge.Family=c.Reader.LastFamily;
                        Signal(c,n.Edge);
                    }
                }
            }
        }
        if(c.Active==null)return;
        if(now-c.Active.At>=Activity.OrphanLimit){c.Active=null;return;}
        if(c.Provisional){
            // A pending submit is never settled by the preceding turn's
            // idle row. Drop an unconfirmed hint without celebrating.
            if(now-c.LastHint>=TimeSpan.FromSeconds(90))Finish(c,"lost",now,ms);
            return;
        }
        bool match=s!=null&&s.LastUserStep==c.Step;
        if(match && (s.Killed||s.Status=="CASCADE_RUN_STATUS_CANCELING")){Finish(c,"abort",now,ms);return;}
        if(match && Busy(s)){
            c.IdleSince=c.UnknownSince=-1;
            if(c.Detached){c.Detached=false;if(!c.HostDetached)emit(new AgentNotice{Edge=Change(c.Active,"attached",now)});}
            var last=c.Reader==null?null:c.Reader.LastSignal;
            if(last!=null&&last.Turn==c.Active.Turn&&c.Signal==null){
                var restored=Change(c.Active,last.Kind=="wait"?"wait":"busy",last.At);
                restored.Family=c.Reader.LastFamily;
                Signal(c,restored);
            }
            if(c.Waiting!=Waiting(s)){
                c.Waiting=Waiting(s);
                emit(new AgentNotice{Edge=Change(c.Active,c.Waiting?"wait":"busy",now)});
            }
        }else if(match&&s.Status=="CASCADE_RUN_STATUS_IDLE"&&!s.NotFullyIdle&&s.Modified>=c.Active.At){
            c.UnknownSince=-1;
            // The index may briefly still be idle as the input is committed.
            if(c.IdleSince<0)c.IdleSince=ms;
            if(ms-c.IdleSince>=1200){
                string hint=latest!=null&&latest.Turn==c.Active.Turn?c.Reader.TerminalHint:null;
                Finish(c,hint=="error"||hint=="abort"?hint:"end",now,ms);
            }
        }else{
            c.IdleSince=-1;
            // A fresh desktop send and its explicit input can both precede
            // the status commit. Keep the same grace as a send alone.
            if(!match && c.LastHint!=DateTime.MinValue && c.Active.At>=c.LastHint.AddSeconds(-1)
                && now-c.LastHint<TimeSpan.FromSeconds(90))return;
            if(c.UnknownSince<0)c.UnknownSince=ms;
            if(!c.Detached&&ms-c.UnknownSince>=6000){
                c.Detached=true;
                emit(new AgentNotice{Edge=Change(c.Active,"detached",now)});
            }
        }
    }
    internal void Poll(DateTime now,long ms,CancellationToken token){
        token.ThrowIfCancellationRequested();
        var brain=new DirectoryInfo(Path.Combine(root,"brain"));
        Missing=!AntigravityHistory.Local(brain);
        if(submissions!=null){
            try{
                submissions.Read(since,now,(id,at)=>{
                    var c=Track(id);
                    if(at>c.LastHint){c.LastHint=at;c.NewHint=true;}
                });
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        var db=Path.Combine(root,AntigravityHistory.IndexFile);
        var index=Missing?null:query(db);
        Unavailable=!Missing&&index==null;
        if(index!=null)foreach(var entry in index.Values){
            token.ThrowIfCancellationRequested();
            if(!entry.Child&&entry.LastUserAt>=now-Activity.OrphanLimit)Track(entry.Id);
        }
        // On missing/locked snapshots, do not discover potential subagents
        // from a partially committed tree. An existing known writer can exit.
        if(!Missing&&(index!=null||!File.Exists(db))&&ms>=nextScan){
            foreach(var folder in brain.GetDirectories()){
                token.ThrowIfCancellationRequested();
                AgStatus state;
                if(index!=null&&index.TryGetValue(folder.Name,out state)&&state.Child)continue;
                var file=AntigravityHistory.Transcript(root,folder.Name);
                if(file!=null&&file.LastWriteTime>=now-Activity.OrphanLimit)Track(folder.Name);
            }
            nextScan=ms+(index==null?3000:15000);
        }
        foreach(var c in cursors.Values.ToArray()){
            token.ThrowIfCancellationRequested();
            AgStatus state=null;
            if(index!=null)index.TryGetValue(c.Id,out state);
            try{
                Update(c,state,now,ms,token);
                if(c.Active==null && now-c.LastHint>TimeSpan.FromSeconds(12)&&c.Write<now.ToUniversalTime()-Activity.OrphanLimit &&
                    (state==null||state.LastUserAt<now-Activity.OrphanLimit))cursors.Remove(c.Id);
            }catch(IOException){Unavailable=true;}catch(UnauthorizedAccessException){Unavailable=true;}
        }
        hosts.Poll(now,ms);
    }
}

internal sealed class AntigravityFeed:IDisposable {
    readonly CancellationTokenSource stop=new CancellationTokenSource();
    readonly BlockingCollection<AgentNotice> queue=new BlockingCollection<AgentNotice>(512);
    readonly Thread worker;
    readonly AntigravityMonitor[] monitors;
    internal readonly DateTime Since;
    internal volatile bool Missing,Unavailable;
    internal AntigravityFeed(string[] roots){
        var now=DateTime.Now;
        Since=now.AddTicks(-(now.Ticks%TimeSpan.TicksPerSecond));
        string desktop=AntigravityHistory.Roots[0];
        string log=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Antigravity","logs","language_server.log");
        monitors=roots.Select(path=>new AntigravityMonitor(path,Since,
            e=>queue.Add(e,stop.Token),new AntigravityProbe(),AntigravityIndex.Read,
            String.Equals(path,desktop,StringComparison.OrdinalIgnoreCase)?log:null)).ToArray();
        worker=new Thread(Run){IsBackground=true,Name="Antigravity activity"};worker.Start();
    }
    internal bool Take(out AgentNotice e){return queue.TryTake(out e);}
    void Run(){
        var clock=Stopwatch.StartNew();
        while(!stop.IsCancellationRequested){
            bool absent=true,fault=false;
            foreach(var monitor in monitors){
                try{
                    monitor.Poll(DateTime.Now,clock.ElapsedMilliseconds,stop.Token);
                    absent&=monitor.Missing;fault|=monitor.Unavailable;
                }catch(OperationCanceledException){return;}
                catch(Exception){fault=true;}
            }
            Missing=absent;Unavailable=fault;
            if(stop.Token.WaitHandle.WaitOne(400))break;
        }
    }
    public void Dispose(){
        stop.Cancel();
        if(worker.Join(1400)){queue.Dispose();stop.Dispose();}
    }
}
