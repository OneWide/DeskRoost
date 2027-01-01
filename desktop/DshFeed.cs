using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

internal static class DshHistory {
    internal static string Sessions {
        get{
            string home=Environment.GetEnvironmentVariable("DSH_HOME");
            if(String.IsNullOrWhiteSpace(home))home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".dsh");
            return Path.GetFullPath(Path.Combine(home,"sessions"));
        }
    }
    internal static bool Local(FileSystemInfo f){
        return !f.FullName.StartsWith(@"\\",StringComparison.Ordinal)&&f.Exists&&
               (f.Attributes&FileAttributes.ReparsePoint)==0;
    }
    internal static IEnumerable<FileInfo> Files(string root,DateTime from,HistoryResult result,CancellationToken token){
        var folder=new DirectoryInfo(root);
        if(!Local(folder)){result.Missing=true;yield break;}
        var pending=new Stack<KeyValuePair<int,DirectoryInfo>>();
        pending.Push(new KeyValuePair<int,DirectoryInfo>(0,folder));
        while(pending.Count>0){
            token.ThrowIfCancellationRequested();
            var entry=pending.Pop();
            var dir=entry.Value;
            FileInfo found=null;
            try{
                if(!Local(dir))continue;
                if(entry.Key==2){
                    found=dir.GetFiles("session.v4.jsonl*").Where(f=>
                        (f.Name=="session.v4.jsonl"||f.Name=="session.v4.jsonl.zstd")&&Local(f)&&f.LastWriteTime>=from)
                        .OrderByDescending(f=>f.LastWriteTimeUtc).FirstOrDefault();
                }else foreach(var child in dir.GetDirectories())pending.Push(new KeyValuePair<int,DirectoryInfo>(entry.Key+1,child));
            }catch(UnauthorizedAccessException){result.Skipped++;}
            catch(IOException){result.Skipped++;}
            if(found!=null)yield return found;
        }
    }
    internal static HistoryResult Read(string root,DateTime now,CancellationToken token){
        return Read(root,now,token,false);
    }
    internal static HistoryResult ReadArchive(string root,DateTime now,CancellationToken token){
        return Read(root,now,token,true);
    }
    static HistoryResult Read(string root,DateTime now,CancellationToken token,bool archive){
        token.ThrowIfCancellationRequested();
        var scan=new HistoryScan("dsh",now,archive);
        var result=scan.Result;
        foreach(var f in Files(root,archive?DateTime.MinValue:scan.From,result,token)){
            try{
                scan.ResetFile();
                var reader=new DshReader(f.FullName);
                reader.Read(token,false,scan);
                scan.CommitFile(token);
                result.Skipped+=reader.Skipped;
            }catch(UnauthorizedAccessException){result.Skipped++;}
            catch(InvalidDataException){result.Skipped++;}
            catch(IOException){result.Skipped++;}
        }
        return scan.Finish(token);
    }
}

// Windows dsh v4 holds a named semaphore for the life of a writing session,
// not an open log file. Observe existence only. Never wait, create or release.
internal static class DshLease {
    internal static string Name(string path){
        string key=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path),"session.lock")).ToLowerInvariant();
        using(var sha=SHA256.Create()){
            return @"Local\dsh-session-lock-"+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-","").ToLowerInvariant();
        }
    }
    internal static bool? Exists(string path){
        try{using(Semaphore.OpenExisting(Name(path),SemaphoreRights.Synchronize))return true;}
        catch(WaitHandleCannotBeOpenedException){return false;}
        catch(UnauthorizedAccessException){return null;}
        catch(IOException){return null;}
    }
}

internal sealed class DshFeed:IDisposable {
    sealed class Cursor {
        internal DshReader Reader;
        internal long Length=-1,NextCheck,MissingSince=-1;
        internal DateTime Changed;
        internal TurnEdge Active;
        internal bool Detached,Sent;
        internal int Misses;
    }
    readonly Dictionary<string,Cursor> files=new Dictionary<string,Cursor>(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentQueue<AgentNotice> queue=new ConcurrentQueue<AgentNotice>();
    readonly CancellationTokenSource stop=new CancellationTokenSource();
    readonly Func<string,bool?> lease;
    readonly string root;
    readonly Thread worker;
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly AutoResetEvent wake=new AutoResetEvent(false);
    volatile bool discover=true;
    public volatile bool Fault;
    public readonly DateTime Since=DateTime.Now;
    internal DshFeed(string sessions,Func<string,bool?> probe=null){
        root=sessions;lease=probe??DshLease.Exists;
        worker=new Thread(Run){IsBackground=true,Name="dsh v4 activity"};
        worker.Start();
    }
    internal bool Take(out AgentNotice notice){return queue.TryDequeue(out notice);}
    void Send(TurnEdge edge){queue.Enqueue(new AgentNotice{Edge=edge});}
    void Check(string path,Cursor c,long ms){
        var a=c.Active;
        if(a==null||ms<c.NextCheck)return;
        if(DateTime.Now-a.At>=Activity.OrphanLimit){c.Active=null;return;}
        c.NextCheck=ms+2000;
        bool? attached=lease(path);
        if(attached!=false){
            c.MissingSince=-1;c.Misses=0;
            if(!c.Sent){
                Send(a);c.Sent=true;
                if(c.Reader.LastWait!=null)Send(c.Reader.LastWait);
            }else if(attached==true&&c.Detached){
                c.Detached=false;
                Send(new TurnEdge{Agent="dsh",Turn=a.Turn,Session=a.Session,Kind="attached",At=DateTime.Now});
            }
            return;
        }
        if(!c.Sent||c.Detached)return;
        if(c.Misses++==0)c.MissingSince=ms;
        if(c.Misses<3||ms-c.MissingSince<4000)return;
        c.Detached=true;
        Send(new TurnEdge{Agent="dsh",Turn=a.Turn,Session=a.Session,Kind="detached",At=DateTime.Now});
    }
    void Read(string path,Cursor c,CancellationToken token){
        var f=new FileInfo(path);
        if(!DshHistory.Local(f)||!DshHistory.Local(f.Directory)||!DshHistory.Local(f.Directory.Parent))return;
        if(c.Length==f.Length&&f.LastWriteTimeUtc==c.Changed)return;
        bool reset=c.Length>=0 && f.Length<=c.Length;
        bool first=c.Length<0||reset;
        long size=f.Length;
        DateTime stamp=f.LastWriteTimeUtc;
        var events=c.Reader.Read(token,reset);
        foreach(var ev in events){
            token.ThrowIfCancellationRequested();
            if(ev.At<Since)continue;
            queue.Enqueue(ev);
        }
        // When starting up, a closed conversation must never flash on screen.
        // An old open turn is restored only if its original session lease exists
        // or Windows cannot tell. Never animate or credit a backlog on startup.
        var open=c.Reader.Open;
        if(open!=c.Active){
            var old=c.Active;
            if(old!=null&&reset&&c.Sent&&!events.Any(e=>e.Edge!=null&&e.Edge.Turn==old.Turn&&
               (e.Edge.Kind=="end"||e.Edge.Kind=="abort"||e.Edge.Kind=="error")))
                Send(new TurnEdge{Agent="dsh",Kind="detached",At=DateTime.Now,Session=old.Session,Turn=old.Turn});
            c.Active=open;c.Detached=false;c.MissingSince=-1;c.NextCheck=0;c.Misses=0;
            c.Sent=open!=null&&open.At>=Since;
        }
        if(first&&open!=null&&open.At<Since&&open.At>DateTime.Now-Activity.OrphanLimit)
            Check(path,c,clock.ElapsedMilliseconds);
        c.Length=size;c.Changed=stamp;
    }
    FileSystemWatcher Watch(){
        var watch=new FileSystemWatcher(root,"session.v4.jsonl*"){
            IncludeSubdirectories=true,NotifyFilter=NotifyFilters.FileName|NotifyFilters.LastWrite|NotifyFilters.Size
        };
        FileSystemEventHandler changed=(s,e)=>{
            if(e.ChangeType!=WatcherChangeTypes.Changed)discover=true;
            try{if(!stop.IsCancellationRequested)wake.Set();}catch(ObjectDisposedException){}
        };
        watch.Created+=changed;watch.Deleted+=changed;watch.Changed+=changed;
        watch.Renamed+=(s,e)=>{discover=true;};
        watch.Error+=(s,e)=>{discover=true;};
        watch.EnableRaisingEvents=true;
        return watch;
    }
    void Run(){
        var token=stop.Token;
        FileSystemWatcher watcher=null;
        var signals=new WaitHandle[]{token.WaitHandle,wake};
        long nextScan=0;
        try{
            while(!token.IsCancellationRequested){
                try{
                    Fault=false;
                    if(!DshHistory.Local(new DirectoryInfo(root))){
                        Fault=true;discover=true;
                        if(watcher!=null){watcher.Dispose();watcher=null;}
                    }else if(discover||clock.ElapsedMilliseconds>=nextScan){
                        discover=false;
                        if(watcher==null)try{watcher=Watch();}catch(IOException){}catch(System.ComponentModel.Win32Exception){}catch(UnauthorizedAccessException){}
                        var result=new HistoryResult();
                        foreach(var f in DshHistory.Files(root,DateTime.Now-Activity.OrphanLimit,result,token))
                            if(!files.ContainsKey(f.FullName))files.Add(f.FullName,new Cursor{Reader=new DshReader(f.FullName)});
                        nextScan=clock.ElapsedMilliseconds+(watcher==null?3000:20000);
                    }
                    foreach(var pair in files.ToArray()){
                        token.ThrowIfCancellationRequested();
                        var c=pair.Value;
                        try{
                            if(!Fault||Directory.Exists(root))Read(pair.Key,c,token);
                        }catch(IOException){Fault=true;}catch(InvalidDataException){Fault=true;}catch(UnauthorizedAccessException){Fault=true;}
                        Check(pair.Key,c,clock.ElapsedMilliseconds);
                        if(c.Active==null&&c.Changed<DateTime.UtcNow-Activity.OrphanLimit)files.Remove(pair.Key);
                    }
                }catch(OperationCanceledException){break;}
                catch(Exception){Fault=true;discover=true;}
                if(WaitHandle.WaitAny(signals,1000)==0)break;
            }
        }finally{if(watcher!=null)watcher.Dispose();}
    }
    public void Dispose(){
        stop.Cancel();
        if(worker.Join(1400)){wake.Dispose();stop.Dispose();}
    }
}
