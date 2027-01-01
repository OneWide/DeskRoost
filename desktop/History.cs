using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;

// The worker emits lifecycle changes separately from idempotent credits.
// Only opaque IDs, categories and times cross the boundary to the desktop.
internal sealed class AgentNotice {
    internal TurnEdge Edge;
    internal HistoryEntry Credit;
    internal DateTime At {get{return Edge!=null?Edge.At:Credit.At;}}
}

public sealed class HistoryEntry {
    public string Agent="codex";
    public DateTime At;
    public string Turn;
    public string[] Items;
    public bool Submitted;
}

public sealed class HistoryResult {
    public readonly List<HistoryEntry> Rows = new List<HistoryEntry>();
    public int Skipped, Files;
    public bool Missing;
}

// Recent writes need their original turn keys for live / replay deduplication.
// Older ones need only a local date and a set of types. Reduce each transcript
// separately so a long archive does not retain a list of every historical task.
internal sealed class HistoryScan {
    internal readonly HistoryResult Result=new HistoryResult();
    internal readonly DateTime From;
    readonly DateTime week,now;
    readonly string agent;
    readonly List<HistoryEntry> recent=new List<HistoryEntry>();
    readonly Dictionary<string,DateTime> latest=new Dictionary<string,DateTime>();
    readonly Dictionary<DateTime,HashSet<string>> days=new Dictionary<DateTime,HashSet<string>>();
    internal HistoryScan(string agent,DateTime now,bool archive){
        this.agent=agent;
        this.now=now;
        week=now.Date.AddDays(-6);
        From=archive?new DateTime(2000,1,1):week;
    }
    internal void ResetFile(){
        recent.Clear();
        latest.Clear();
    }
    void Remember(DateTime at,string turn,string item){
        string key=turn+item;
        DateTime old;
        if(!latest.TryGetValue(key,out old)||at>old)latest[key]=at;
    }
    internal void Add(HistoryEntry row){
        if(row.At<From||row.At>now)return;
        if(row.At>=week)recent.Add(row);
        if(From==week)return;
        // A single turn can edit several files of one type across midnight.
        // Keep the newest date, just as the recent merge does.
        if(row.Submitted)Remember(row.At,row.Turn,"");
        foreach(string item in row.Items)Remember(row.At,row.Turn,item);
    }
    internal void CommitFile(CancellationToken token){
        foreach(var pair in latest){
            token.ThrowIfCancellationRequested();
            if(pair.Value>=week)continue;
            var day=pair.Value.Date;
            HashSet<string> types;
            if(!days.TryGetValue(day,out types))days[day]=types=new HashSet<string>(StringComparer.Ordinal);
            types.Add(pair.Key.Substring(32));
        }
        Result.Rows.AddRange(recent);
        ResetFile();
        Result.Files++;
    }
    internal HistoryResult Finish(CancellationToken token){
        token.ThrowIfCancellationRequested();
        foreach(var pair in days){
            token.ThrowIfCancellationRequested();
            string prefix=agent=="dsh"?"2":agent=="antigravity"?"6":"1";
            string day=pair.Key.ToString("yyyyMMdd",CultureInfo.InvariantCulture);
            var row=new HistoryEntry{At=pair.Key,Agent=agent,Submitted=pair.Value.Remove(""),
                Turn=prefix+CodexHistory.Key("summary-"+agent,day).Substring(1),
                Items=pair.Value.OrderBy(s=>s,StringComparer.Ordinal).ToArray()};
            Result.Rows.Add(row);
        }
        Result.Rows.Sort((a,b)=>a.At.CompareTo(b.At));
        token.ThrowIfCancellationRequested();
        return Result;
    }
}

// One explicit scan, no watcher or transcript cache. Rollouts can be hundreds
// of megabytes long. Inspect only a bounded prefix of unrelated records.
public static class CodexHistory {
    const int Prefix = 2048, MaxRecord = 8 * 1024 * 1024;
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
    public static string Sessions {
        get {
            string home = Environment.GetEnvironmentVariable("CODEX_HOME");
            if(String.IsNullOrWhiteSpace(home)) home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
            return Path.Combine(home,"sessions");
        }
    }
    static object Value(Map o, string key) {
        object v;return o!=null&&o.TryGetValue(key,out v)?v:null;
    }
    static string Field(Map o, string key) {return Value(o,key) as string ?? "";}
    // Same opaque per-turn key as the installed plugin, including its prefix.
    internal static string Key(string session,string turn) {
        string key=session.Length.ToString(CultureInfo.InvariantCulture)+":"+session+turn;
        using(var sha=SHA256.Create()){
            var hash=sha.ComputeHash(Utf8.GetBytes(key));
            return (turn.Length==0?"0":"1")+BitConverter.ToString(hash,0,16).Replace("-","").Substring(0,31).ToLowerInvariant();
        }
    }
    static void Parse(HistoryScan scan,JavaScriptSerializer json,byte[] data,int length,DateTime now,
                      bool first,ref string primary){
        var output=scan.Result;
        try{
            var record=json.DeserializeObject(Utf8.GetString(data,0,length).TrimStart('\ufeff')) as Map;
            var payload=Value(record,"payload") as Map;
            // A subagent rollout can contain another session_meta copied from
            // its parent. Only the rollout's own first record identifies it.
            if(first && Field(record,"type")=="session_meta"){
                var source=Value(payload,"source") as Map;
                var id=Field(payload,"id").Trim();
                if((source!=null && source.ContainsKey("subagent")) ||
                   Field(payload,"source")=="subagent" || Field(payload,"thread_source")=="subagent")primary="";
                else if(id.Length>0 && id.Length<=512)primary=id;
                return;
            }
            if(Field(record,"type")!="event_msg")return;
            bool patch=Field(payload,"type")=="patch_apply_end";
            if(!patch && Field(payload,"type")!="item_completed")return;
            var item=patch?payload:Value(payload,"item") as Map;
            bool submitted=!patch && Field(item,"type")=="UserMessage";
            string session=Field(payload,"thread_id").Trim(),turn=Field(payload,"turn_id").Trim();
            if(patch){
                // Older Codex rollouts put a successful patch directly on the
                // event. Only its own header can supply a missing thread ID.
                if(!true.Equals(Value(item,"success")) ||
                   (item.ContainsKey("status") && Field(item,"status")!="completed"))return;
                if(session.Length==0)session=primary??"";
            }else if(submitted){
                if(primary==null || (item.ContainsKey("status") && Field(item,"status")!="completed"))return;
            }else if(Field(item,"type")!="FileChange" || Field(item,"status")!="completed" ||
                     false.Equals(Value(item,"success")))return;
            if(session.Length==0||session.Length>512||turn.Length==0||turn.Length>512||
               (primary!=null && session!=primary))return;
            string parent=Field(payload,"root_turn_id").Trim();
            if(parent.Length!=0 && parent!=turn)return;
            DateTimeOffset when;
            if(!DateTimeOffset.TryParse(Field(record,"timestamp"),CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,out when))return;
            var at=when.LocalDateTime;
            if(at<scan.From||at>now)return;
            if(submitted){
                scan.Add(new HistoryEntry{At=at,Turn=Key(session,turn),Items=new string[0],Submitted=true});
                return;
            }
            // Completed edits keep the existing per-event attribution, even
            // for archived-format rollouts lacking an opening session_meta.
            var changes=Value(item,"changes") as Map;
            if(changes==null)return;
            var ids=new List<string>();
            foreach(var pair in changes){
                var change=pair.Value as Map;
                var kind=Field(change,"type");
                if(kind!="update"&&kind!="add")continue;
                string dest=Field(change,"move_path");
                string filename=String.IsNullOrWhiteSpace(dest)?pair.Key:dest;
                foreach(string id in FileTypes.Identify(filename))if(!ids.Contains(id))ids.Add(id);
            }
            if(ids.Count>0)scan.Add(new HistoryEntry{At=at,Turn=Key(session,turn),Items=ids.ToArray()});
        }catch(ArgumentException){output.Skipped++;}
        catch(InvalidOperationException){output.Skipped++;}
        catch(FormatException){output.Skipped++;}
        catch(OverflowException){output.Skipped++;}
    }
    static bool Candidate(byte[] data,int count,bool first,bool allowSubmissions){
        string prefix=Encoding.UTF8.GetString(data,0,Math.Min(count,Prefix));
        if(first && prefix.IndexOf("\"session_meta\"",StringComparison.Ordinal)>=0)return true;
        if(prefix.IndexOf("\"patch_apply_end\"",StringComparison.Ordinal)>=0 &&
           prefix.IndexOf("\"event_msg\"",StringComparison.Ordinal)>=0)return true;
        return (prefix.IndexOf("\"FileChange\"",StringComparison.Ordinal)>=0 ||
                (allowSubmissions && prefix.IndexOf("\"UserMessage\"",StringComparison.Ordinal)>=0))&&
               prefix.IndexOf("\"item_completed\"",StringComparison.Ordinal)>=0&&
               prefix.IndexOf("\"event_msg\"",StringComparison.Ordinal)>=0;
    }
    static void Scan(Stream input,DateTime now,CancellationToken token,HistoryScan scan,byte[] buffer,MemoryStream line,JavaScriptSerializer json){
        line.SetLength(0);
        bool ignore=false, matched=false, first=true;
        string primary=null;
        long remaining=input.Length;
        while(remaining>0){
            token.ThrowIfCancellationRequested();
            int n=input.Read(buffer,0,(int)Math.Min(remaining,buffer.Length));
            if(n<=0)break;
            remaining-=n;
            int pos=0;
            while(pos<n){
                int end=Array.IndexOf(buffer,(byte)10,pos,n-pos);
                int length=(end<0?n:end)-pos;
                if(!ignore&&!matched){
                    int take=Math.Min(length,Prefix-(int)line.Length);
                    line.Write(buffer,pos,take);pos+=take;length-=take;
                    if(line.Length==Prefix||end>=0){
                        matched=Candidate(line.GetBuffer(),(int)line.Length,first,primary!=null);
                        ignore=!matched;
                    }
                }
                if(!ignore&&line.Length+length>MaxRecord){ignore=true;scan.Result.Skipped++;}
                if(!ignore&&length>0)line.Write(buffer,pos,length);
                if(end<0)break;
                if(matched&&!ignore)Parse(scan,json,line.GetBuffer(),(int)line.Length,now,first,ref primary);
                if(primary=="")return;
                first=false;
                line.SetLength(0);matched=false;ignore=false;pos=end+1;
            }
        }
        if(!ignore&&line.Length>0&&Candidate(line.GetBuffer(),(int)line.Length,first,primary!=null))
            Parse(scan,json,line.GetBuffer(),(int)line.Length,now,first,ref primary);
    }
    public static HistoryResult Read(string sessionsDirectory,DateTime now,CancellationToken token){
        return Read(sessionsDirectory,now,token,false);
    }
    public static HistoryResult ReadArchive(string sessionsDirectory,DateTime now,CancellationToken token){
        return Read(sessionsDirectory,now,token,true);
    }
    static HistoryResult Read(string sessionsDirectory,DateTime now,CancellationToken token,bool archive){
        token.ThrowIfCancellationRequested();
        var scan=new HistoryScan("codex",now,archive);
        var result=scan.Result;
        if(String.IsNullOrWhiteSpace(sessionsDirectory)){result.Missing=true;return result;}
        var pending=new Stack<DirectoryInfo>();
        var sessions=new DirectoryInfo(sessionsDirectory);
        if(archive && sessions.Parent!=null && sessions.Name.Equals("sessions",StringComparison.OrdinalIgnoreCase)){
            var archived=new DirectoryInfo(Path.Combine(sessions.Parent.FullName,"archived_sessions"));
            if(archived.Exists)pending.Push(archived);
        }
        if(sessions.Exists)pending.Push(sessions);
        if(pending.Count==0){result.Missing=true;return result;}
        var buffer=new byte[65536];
        var json=new JavaScriptSerializer{MaxJsonLength=MaxRecord,RecursionLimit=48};
        using(var line=new MemoryStream(8192)){
            while(pending.Count>0){
                token.ThrowIfCancellationRequested();
                var root=pending.Pop();
                try{
                    if((root.Attributes&FileAttributes.ReparsePoint)!=0){result.Skipped++;continue;}
                    foreach(var child in root.GetDirectories()){
                        if(child.Name.Length<=4&&child.Name.All(ch=>ch>='0'&&ch<='9'))pending.Push(child);
                    }
                    foreach(var file in root.GetFiles("rollout-*.jsonl")){
                        token.ThrowIfCancellationRequested();
                        if((file.Attributes&FileAttributes.ReparsePoint)!=0||
                           !file.Name.EndsWith(".jsonl",StringComparison.OrdinalIgnoreCase)||
                           (!archive && file.LastWriteTime<scan.From))continue;
                        try{
                            scan.ResetFile();
                            using(var input=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,
                                  FileShare.ReadWrite|FileShare.Delete,65536,FileOptions.SequentialScan)){
                                Scan(input,now,token,scan,buffer,line,json);
                            }
                            scan.CommitFile(token);
                        }catch(IOException){result.Skipped++;}
                        catch(UnauthorizedAccessException){result.Skipped++;}
                    }
                }catch(UnauthorizedAccessException){result.Skipped++;}
                catch(IOException){result.Skipped++;}
            }
        }
        return scan.Finish(token);
    }
}
