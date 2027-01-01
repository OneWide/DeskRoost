using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

// File notifications are hints. Windows can coalesce them or defer last-write
// notification until a file is closed, so also check open rollouts by length.
// All file work happens on one background thread. Only lifecycle edges cross
// to the UI. No watchers are started when this preference is off.
internal sealed class TaskFeed : IDisposable {
    sealed class Cursor {
        internal TurnReader Reader;
        internal long Length=-1;
        internal DateTime Changed;
    }
    readonly Dictionary<string,Cursor> files=new Dictionary<string,Cursor>(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<string,byte> pending=new ConcurrentDictionary<string,byte>(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentQueue<TurnEdge> queue=new ConcurrentQueue<TurnEdge>();
    readonly CancellationTokenSource stop=new CancellationTokenSource();
    readonly Thread worker;
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly TaskHosts hosts;
    readonly string root;
    internal readonly DateTime Since=DateTime.Now;
    internal volatile bool Fault;
    volatile bool rescan=true;
    internal TaskFeed(string sessions,IHostProbe probe=null) {
        root=Path.GetFullPath(sessions).TrimEnd(Path.DirectorySeparatorChar);
        hosts=new TaskHosts(probe??new WindowsHostProbe(),Since,Enqueue);
        worker=new Thread(Run){IsBackground=true,Name="Codex local task status"};
        worker.Start();
    }
    internal bool Take(out TurnEdge edge){return queue.TryDequeue(out edge);}
    void Enqueue(TurnEdge edge){
        var token=stop.Token;
        while(queue.Count>=1024)if(token.WaitHandle.WaitOne(100))token.ThrowIfCancellationRequested();
        queue.Enqueue(edge);
    }
    void Changed(object sender,FileSystemEventArgs args) {
        if(pending.Count<512)pending.TryAdd(args.FullPath,0);
        else rescan=true;
    }
    FileSystemWatcher Watch() {
        var w=new FileSystemWatcher(root,"rollout-*.jsonl"){
            IncludeSubdirectories=true,NotifyFilter=NotifyFilters.FileName|NotifyFilters.Size|NotifyFilters.LastWrite
        };
        w.Created+=Changed;w.Changed+=Changed;w.Renamed+=Changed;
        w.Error+=delegate{rescan=true;};
        try{w.EnableRaisingEvents=true;return w;}catch{w.Dispose();throw;}
    }
    static bool Numeric(string s) {return s.Length<=4 && s.All(c=>c>='0'&&c<='9');}
    static bool Link(FileSystemInfo info){return (info.Attributes&FileAttributes.ReparsePoint)!=0;}
    bool Local(FileInfo info) {
        if(!info.Name.StartsWith("rollout-",StringComparison.OrdinalIgnoreCase) ||
           !info.Name.EndsWith(".jsonl",StringComparison.OrdinalIgnoreCase) || Link(info))return false;
        for(var dir=info.Directory;dir!=null;dir=dir.Parent) {
            if(Link(dir))return false;
            if(string.Equals(dir.FullName,root,StringComparison.OrdinalIgnoreCase))return true;
            if(!Numeric(dir.Name))return false;
        }
        return false;
    }
    void Discover(DirectoryInfo folder,DateTime threshold,CancellationToken token) {
        try{
            if(Link(folder))return;
            foreach(var f in folder.EnumerateFiles("rollout-*.jsonl")){
                token.ThrowIfCancellationRequested();
                if(f.LastWriteTime>=threshold&&!files.ContainsKey(f.FullName))
                    pending.TryAdd(f.FullName,0);
            }
            foreach(var d in folder.EnumerateDirectories()) {
                token.ThrowIfCancellationRequested();
                if(Numeric(d.Name))Discover(d,threshold,token);
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void Read(string path,bool notified,DateTime threshold,CancellationToken token){
        try{
            var f=new FileInfo(path);
            if(!f.Exists||f.LastWriteTime<threshold){files.Remove(path);return;}
            Cursor c;
            if(!files.TryGetValue(path,out c)){
                if(!Local(f))return;
                c=new Cursor{Reader=new TurnReader(path)};
                files.Add(path,c);
            }
            if(!notified && f.Length==c.Length && f.LastWriteTimeUtc==c.Changed)return;
            if(!Local(f)){files.Remove(path);return;}
            // Close our own reader before asking Windows about the file owner.
            var edges=new List<TurnEdge>();
            if(c.Reader.Read(edges.Add,token)){
                foreach(var edge in edges){
                    token.ThrowIfCancellationRequested();
                    hosts.Observe(path,edge,DateTime.Now,clock.ElapsedMilliseconds);
                }
                c.Length=f.Length;
                c.Changed=f.LastWriteTimeUtc;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void Run() {
        var token=stop.Token;
        FileSystemWatcher watcher=null;
        try{
            int tick=0;
            while(!token.IsCancellationRequested){
                try {
                    var threshold=DateTime.Now-Activity.OrphanLimit;
                    if(!Directory.Exists(root) || Link(new DirectoryInfo(root))){
                        Fault=true;
                        if(watcher!=null){watcher.Dispose();watcher=null;}
                        rescan=true;
                        hosts.Poll(DateTime.Now,clock.ElapsedMilliseconds);
                        if(token.WaitHandle.WaitOne(1000))break;
                        continue;
                    }
                    if(rescan||tick%80==0) {
                        rescan=false;
                        if(watcher==null){
                            try{watcher=Watch();}
                            catch(IOException){}catch(UnauthorizedAccessException){}catch(System.ComponentModel.Win32Exception){}
                        }
                        Discover(new DirectoryInfo(root),threshold,token);
                    }
                    foreach(string path in pending.Keys) {
                        token.ThrowIfCancellationRequested();
                        byte value;
                        if(pending.TryRemove(path,out value))Read(path,true,threshold,token);
                    }
                    if(tick%4==0)foreach(string path in files.Keys.ToArray()){
                        token.ThrowIfCancellationRequested();
                        Read(path,false,threshold,token);
                    }
                    // Drain real completions first. Also poll on a quiet file
                    // or after it disappears, including when a CLI is closed.
                    hosts.Poll(DateTime.Now,clock.ElapsedMilliseconds);
                    Fault=false;
                }catch(OperationCanceledException){break;}
                catch(Exception){Fault=true;rescan=true;}
                tick=(tick+1)%80;
                if(token.WaitHandle.WaitOne(250))break;
            }
        }finally{if(watcher!=null)watcher.Dispose();}
    }
    public void Dispose(){
        stop.Cancel();
        if(worker.Join(1000))stop.Dispose();
    }
}
