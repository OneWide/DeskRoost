using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

// A PID alone is not an identity. Windows can recycle one immediately.
internal struct HostStamp {
    internal int Id;
    internal long Created;
}
internal interface IHostProbe {
    // null: unavailable, empty: a successful lookup with no matching owner.
    HostStamp[] Find(string path,DateTime startedAt);
    bool? Alive(HostStamp stamp);
    bool? Holds(string path,HostStamp[] original);
}

// Only ask Restart Manager who has this one local rollout open. End the
// query immediately. Never request shutdown, restart or access to a console.
internal sealed class WindowsHostProbe : IHostProbe {
    [StructLayout(LayoutKind.Sequential)]
    struct IoStatus {public IntPtr Status; public UIntPtr Information;}
    [DllImport("ntdll.dll")]
    static extern int NtQueryInformationFile(Microsoft.Win32.SafeHandles.SafeFileHandle file,
        out IoStatus result,[Out] byte[] buffer,int length,int fileInformationClass);
    const int FileProcessIdsUsingFileInformation=47;
    [StructLayout(LayoutKind.Sequential)]
    struct Instance { public int Id; public System.Runtime.InteropServices.ComTypes.FILETIME Start; }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Owner {
        public Instance Process;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)] public string App;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)] public string Service;
        public int Type,Status,Session,Restartable;
    }
    [DllImport("rstrtmgr.dll",CharSet=CharSet.Unicode)]
    static extern int RmStartSession(out uint handle,int flags,StringBuilder key);
    [DllImport("rstrtmgr.dll",CharSet=CharSet.Unicode)]
    static extern int RmRegisterResources(uint handle,uint count,string[] files,uint apps,IntPtr processes,uint services,IntPtr names);
    [DllImport("rstrtmgr.dll")]
    static extern int RmGetList(uint handle,out uint needed,ref uint count,[In,Out] Owner[] items,ref uint reasons);
    [DllImport("rstrtmgr.dll")]
    static extern int RmEndSession(uint handle);

    readonly HashSet<string> names;
    readonly int session;
    internal WindowsHostProbe(params string[] processNames) {
        names=new HashSet<string>(processNames.Length==0?
            new[]{"codex","codex-cli","codex-app-server"}:processNames,StringComparer.OrdinalIgnoreCase);
        using(var self=Process.GetCurrentProcess())session=self.SessionId;
    }
    public HostStamp[] Find(string path,DateTime startedAt) {
        try {
            if(!File.Exists(path)||path.StartsWith(@"\\",StringComparison.Ordinal))return null;
            uint handle;
            if(RmStartSession(out handle,0,new StringBuilder(33))!=0)return null;
            try{
                if(RmRegisterResources(handle,1,new[]{path},0,IntPtr.Zero,0,IntPtr.Zero)!=0)return null;
                uint needed,count=32,reasons=0;
                var list=new Owner[count];
                if(RmGetList(handle,out needed,ref count,list,ref reasons)!=0)return null;
                var found=new List<HostStamp>();
                bool uncertain=false;
                for(int i=0;i<count;i++){
                    var instance=list[i].Process;
                    long created=((long)instance.Start.dwHighDateTime<<32)|(uint)instance.Start.dwLowDateTime;
                    // A new app/server opening an old transcript cannot have
                    // started its earlier turn. Timestamps have ms precision.
                    if(created>startedAt.ToFileTimeUtc()+TimeSpan.TicksPerMillisecond)continue;
                    try{
                        using(var p=Process.GetProcessById(instance.Id)){
                            if(p.SessionId!=session||!names.Contains(p.ProcessName))continue;
                            if(p.StartTime.ToFileTimeUtc()!=created||p.HasExited)continue;
                            found.Add(new HostStamp{Id=instance.Id,Created=created});
                        }
                    }catch(ArgumentException){}catch(InvalidOperationException){uncertain=true;}
                    catch(Win32Exception){uncertain=true;}
                }
                return found.Count==0&&uncertain?null:found.ToArray();
            }finally{RmEndSession(handle);}
        }catch(Win32Exception){}catch(IOException){}catch(UnauthorizedAccessException){}
        catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
        return null;
    }
    public bool? Alive(HostStamp stamp) {
        try{
            using(var p=Process.GetProcessById(stamp.Id))
                return !p.HasExited && p.StartTime.ToFileTimeUtc()==stamp.Created;
        }catch(ArgumentException){return false;}
        catch(InvalidOperationException){return null;}
        catch(Win32Exception){return null;}
        catch(UnauthorizedAccessException){return null;}
    }
    // Read only the users of this particular file. Windows can omit the
    // querying handle, so a successful, well-formed empty list is meaningful.
    // The original PID and creation time must still match, even after reopen.
    public bool? Holds(string path,HostStamp[] original) {
        try{
            if(path.StartsWith(@"\\",StringComparison.Ordinal) ||
               (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return null;
            using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                IoStatus result;
                var data=new byte[4096];
                int status=NtQueryInformationFile(f.SafeFileHandle,out result,data,data.Length,FileProcessIdsUsingFileInformation);
                if(status==0){
                    int count=BitConverter.ToInt32(data,0);
                    int stride=IntPtr.Size;
                    if(count<0 || count>=data.Length/stride || result.Information.ToUInt64()<(ulong)((count+1)*stride))return null;
                    bool uncertain=false;
                    for(int j=1;j<=count;j++){
                        int id=BitConverter.ToInt32(data,j*stride);
                        foreach(var stamp in original)if(stamp.Id==id){
                            var live=Alive(stamp);
                            if(live==true)return true;
                            if(live==null)uncertain=true;
                        }
                    }
                    return uncertain?(bool?)null:false;
                }
            }
        }catch(FileNotFoundException){return false;}
        catch(DirectoryNotFoundException){return null;}
        catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
        catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
        // Some filesystems don't implement the file-local query.
        var found=Find(path,DateTime.Now);
        if(found==null)return null;
        foreach(var candidate in found)foreach(var stamp in original)
            if(candidate.Id==stamp.Id&&candidate.Created==stamp.Created)return true;
        return false;
    }
}

// Thread-confined to TaskFeed. Only unfinished primary turns need probing.
internal sealed class TaskHosts {
    sealed class Watch {
        internal string Path;
        internal TurnEdge Start;
        internal HostStamp[] Owners;
        internal long MissingSince=-1,NextCheck,NextFileCheck,ReleasedSince=-1;
        internal bool Sent,Detached;
        internal int ReleasedSamples;
    }
    readonly Dictionary<string,Watch> active=new Dictionary<string,Watch>();
    readonly IHostProbe probe;
    readonly Action<TurnEdge> emit;
    readonly DateTime since;
    internal TaskHosts(IHostProbe source,DateTime start,Action<TurnEdge> send){
        probe=source;since=start;emit=send;
    }
    internal void Observe(string path,TurnEdge edge,DateTime now,long ms){
        Watch w;
        active.TryGetValue(edge.Session,out w);
        if(edge.Kind!="start"){
            if(w!=null && (w.Start.Turn==edge.Turn || (edge.Kind=="abort" && edge.Turn==edge.Session))
                && edge.At>=w.Start.At)active.Remove(edge.Session);
            emit(edge);
            return;
        }
        if(now-edge.At>=Activity.OrphanLimit || edge.At>now.AddMinutes(1))return;
        if(w!=null && (w.Start.Turn==edge.Turn || w.Start.At>edge.At))return;
        w=new Watch{Path=path,Start=edge};
        active[edge.Session]=w;
        Check(w,ms,now);
    }
    internal void Poll(DateTime now,long ms){
        if(active.Count==0)return;
        foreach(var w in new List<Watch>(active.Values)){
            if(now-w.Start.At>=Activity.OrphanLimit){active.Remove(w.Start.Session);continue;}
            if(ms>=w.NextCheck)Check(w,ms,now);
        }
    }
    void CheckFile(Watch w,long ms,DateTime now){
        if(ms<w.NextFileCheck)return;
        w.NextFileCheck=ms+2000;
        var held=probe.Holds(w.Path,w.Owners);
        if(held!=false){
            w.ReleasedSince=-1;
            w.ReleasedSamples=0;
            if(held==true && w.Detached){
                w.Detached=false;
                emit(new TurnEdge{Agent=w.Start.Agent,Kind="attached",Session=w.Start.Session,Turn=w.Start.Turn,At=now});
            }
            return;
        }
        if(w.Detached)return;
        w.ReleasedSamples++;
        if(w.ReleasedSince<0){w.ReleasedSince=ms;return;}
        // Three negative samples spanning at least four seconds. A task that
        // lost its log is uncertain, not finished. Keep monitoring that turn.
        if(w.ReleasedSamples<3||ms-w.ReleasedSince<4000)return;
        w.Detached=true;
        emit(new TurnEdge{Agent=w.Start.Agent,Kind="detached",Session=w.Start.Session,Turn=w.Start.Turn,At=now});
    }
    void Check(Watch w,long ms,DateTime now){
        bool? present=false;
        if(w.Owners==null){
            var owners=probe.Find(w.Path,w.Start.At);
            if(owners==null)present=null;
            else if(owners.Length!=0){w.Owners=owners;w.NextFileCheck=ms+2000;present=true;}
        }else{
            foreach(var owner in w.Owners){
                var alive=probe.Alive(owner);
                if(alive==true){present=true;break;}
                if(!alive.HasValue)present=null;
            }
        }
        // A failed lookup says nothing about an exit. Recheck it later.
        // A recovered old start with no possible owner must not flash busy.
        if(!w.Sent && (present!=false || w.Start.At>=since)){
            emit(w.Start);
            w.Sent=true;
        }
        w.NextCheck=ms+(present.HasValue?1000:10000);
        if(present==true)CheckFile(w,ms,now);
        else {w.ReleasedSince=-1;w.ReleasedSamples=0;}
        if(present!=false){w.MissingSince=-1;return;}
        if(w.MissingSince<0){w.MissingSince=ms;return;}
        if(ms-w.MissingSince<3000)return;
        active.Remove(w.Start.Session);
        if(w.Sent)emit(new TurnEdge{Agent=w.Start.Agent,Kind="lost",Session=w.Start.Session,Turn=w.Start.Turn,At=now});
    }
}
