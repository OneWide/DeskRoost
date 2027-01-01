using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;
using Map=System.Collections.Generic.Dictionary<string,object>;

internal sealed class CommunityAgent {
    internal string Id,Name,Skin;
}

// This boundary accepts data only. No script paths, plugin assemblies, shell
// commands, user text, arbitrary filenames or external resources are loaded.
internal sealed class CommunityFeed:IDisposable {
    const int MaxAgents=24, MaxLine=4096, MaxHistory=8*1024*1024, MaxRows=50000;
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    static readonly DateTime Epoch=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
    static readonly Regex Id=new Regex(@"\A[a-z][a-z0-9_-]{0,31}\z");
    static readonly Regex Reserved=new Regex(@"\A(?:codex|dsh|antigravity|con|prn|aux|nul|com[1-9]|lpt[1-9])\z");
    static readonly Regex Name=new Regex(@"\A[\p{L}\p{Nd}][\p{L}\p{M}\p{Nd} ._+()-]{0,31}\z");
    // Match a closed, flat schema before deserializing. Exact field counts
    // plus the required keys reject duplicates, extensions and nested objects.
    const string Property=@"""(?:id|name|skin)""\s*:\s*""(?:[^""\\\x00-\x1F]|\\u[0-9a-fA-F]{4}){1,64}""";
    static readonly Regex Manifest=new Regex(@"\A\s*\{\s*"+Property+@"(?:\s*,\s*"+Property+@"){2}\s*\}\s*\z");
    const string Category=@"""[a-z][a-z0-9_-]{0,31}""";
    const string Categories=@"\[\s*"+Category+@"(?:\s*,\s*"+Category+@"){0,15}\s*\]";
    const string Field=@"(?:""time""\s*:\s*[1-9][0-9]{12}|""(?:session|turn)""\s*:\s*""[A-Za-z0-9_.:@-]{1,128}"""+
        @"|""kind""\s*:\s*""(?:start|busy|tool|model|wait|end|abort|error|write)""|""items""\s*:\s*"+Categories+@")";
    static readonly Regex Event=new Regex(@"\A\s*\{\s*"+Field+@"(?:\s*,\s*"+Field+@"){3,4}\s*\}\s*\z");
    static readonly HashSet<string> Known=KnownItems();
    static HashSet<string> KnownItems(){
        var ids=new HashSet<string>(StringComparer.Ordinal);
        using(var resource=typeof(CommunityFeed).Assembly.GetManifestResourceStream("Items.txt")){
            if(resource==null)return ids;
            using(var reader=new StreamReader(resource)){
                string line;
                while((line=reader.ReadLine())!=null)ids.Add(line.Split(' ')[0]);
            }
        }
        return ids;
    }
    static bool ValidId(string id){return id!=null&&Id.IsMatch(id)&&!Reserved.IsMatch(id);}
    static string LocalRoot(string root){
        if(String.IsNullOrWhiteSpace(root)||root.Length<3||root[1]!=':'||root[2]!='\\')return null;
        var d=new DirectoryInfo(root);
        if(new DriveInfo(d.Root.FullName).DriveType!=DriveType.Fixed)return null;
        for(var parent=d;parent!=null;parent=parent.Parent)
            if(!parent.Exists||(parent.Attributes&FileAttributes.ReparsePoint)!=0)return null;
        return d.FullName;
    }

    // Check the opened object, not just a prior stat. A directory junction
    // swapped between enumeration and open cannot redirect the actual read.
    [StructLayout(LayoutKind.Sequential)]
    struct Info {
        internal uint Attributes,CreatedLow,CreatedHigh,ReadLow,ReadHigh,WrittenLow,WrittenHigh;
        internal uint Volume,SizeHigh,SizeLow,Links,IndexHigh,IndexLow;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr template);
    [DllImport("kernel32.dll")]
    static extern bool GetFileInformationByHandle(SafeFileHandle handle,out Info info);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern uint GetFinalPathNameByHandle(SafeFileHandle handle,StringBuilder path,uint size,uint flags);
    static FileStream Open(string root,string id,string name,out Info info){
        info=new Info();
        if(!ValidId(id))return null;
        var dir=new DirectoryInfo(Path.Combine(root,id));
        if(!dir.Exists||(dir.Attributes&FileAttributes.ReparsePoint)!=0)return null;
        var file=new FileInfo(Path.Combine(dir.FullName,name));
        if(!file.Exists||(file.Attributes&FileAttributes.ReparsePoint)!=0)return null;
        var handle=CreateFile(file.FullName,0x80000000,7,IntPtr.Zero,3,0x00200000,IntPtr.Zero);
        try{
            if(handle.IsInvalid || !GetFileInformationByHandle(handle,out info) || info.Links!=1 ||
               (info.Attributes&(uint)(FileAttributes.ReparsePoint|FileAttributes.Directory|FileAttributes.Device))!=0)return null;
            var actual=new StringBuilder(1024);
            uint count=GetFinalPathNameByHandle(handle,actual,(uint)actual.Capacity,0);
            if(count==0 || count>=actual.Capacity ||
               !String.Equals(actual.ToString(),@"\\?\"+file.FullName,StringComparison.OrdinalIgnoreCase))return null;
            var stream=new FileStream(handle,FileAccess.Read,4096,false);
            handle=null;
            return stream;
        }finally{if(handle!=null)handle.Dispose();}
    }
    static Map Decode(byte[] bytes,int size,Regex schema){
        try{
            string text=Utf8.GetString(bytes,0,size).TrimStart('\ufeff');
            if(!schema.IsMatch(text))return null;
            return new JavaScriptSerializer{MaxJsonLength=MaxLine,RecursionLimit=4}.DeserializeObject(text) as Map;
        }catch(ArgumentException){return null;}
        catch(InvalidOperationException){return null;}
        catch(FormatException){return null;}
        catch(OverflowException){return null;}
    }
    static string Get(Map map,string key){object x;return map.TryGetValue(key,out x)?x as string:null;}
    static CommunityAgent ManifestOf(string root,string id){
        Info info;
        using(var input=Open(root,id,"agent.json",out info)){
            if(input==null||input.Length==0||input.Length>MaxLine)return null;
            var bytes=new byte[input.Length];
            int used=0;
            while(used<bytes.Length){
                int n=input.Read(bytes,used,bytes.Length-used);
                if(n<=0)return null;
                used+=n;
            }
            var m=Decode(bytes,used,Manifest);
            if(m==null||m.Count!=3||Get(m,"id")!=id)return null;
            string name=Get(m,"name"),skin=Get(m,"skin");
            if(name==null||name.Trim()!=name||!Name.IsMatch(name)||Roster.Skin(skin,null)==null)return null;
            return new CommunityAgent{Id=id,Name=name,Skin=skin};
        }
    }
    internal static CommunityAgent[] Discover(string root){
        var list=new List<CommunityAgent>();
        try{
            root=LocalRoot(root);
            if(root!=null)foreach(var id in Directory.EnumerateDirectories(root).Select(Path.GetFileName)
                    .Where(ValidId).OrderBy(x=>x,StringComparer.Ordinal)){
                try{
                    var agent=ManifestOf(root,id);
                    if(agent!=null)list.Add(agent);
                    if(list.Count>=MaxAgents)break;
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(NotSupportedException){}
        return list.ToArray();
    }
    static string[] Enabled(string root,CommunityAgent[] enabled){
        var ids=new HashSet<string>((enabled??new CommunityAgent[0]).Where(a=>a!=null&&ValidId(a.Id)).Select(a=>a.Id));
        return Discover(root).Where(a=>ids.Contains(a.Id)).Select(a=>a.Id).ToArray();
    }
    sealed class Cursor {
        internal readonly string Agent;
        internal Info File;
        internal long Offset;
        internal bool Drop;
        internal readonly byte[] Line=new byte[MaxLine];
        internal int Used;
        internal Cursor(string agent){Agent=agent;}
        internal void Seek(FileStream input,long offset){
            Used=0;Offset=offset;Drop=false;
            if(offset>0){input.Position=offset-1;Drop=input.ReadByte()!=10;}
            input.Position=offset;
        }
    }
    static bool Parse(Cursor c,DateTime from,DateTime now,Action<AgentNotice> send,bool live){
        var m=Decode(c.Line,c.Used,Event);
        if(m==null)return false;
        var kind=Get(m,"kind");
        var session=Get(m,"session");
        var turn=Get(m,"turn");
        if(kind==null||session==null||turn==null||!m.ContainsKey("time")||m.Count!=(kind=="write"?5:4))return false;
        // A duplicate key can collapse a five-field object into four entries.
        if(kind!="write" && c.Line.Take(c.Used).Count(b=>b==',')!=3)return false;
        var at=Epoch.AddMilliseconds((long)m["time"]).ToLocalTime();
        if(at<from || at>now)return true;
        if(!live&&kind!="start"&&kind!="write")return true;
        string[] items=new string[0];
        if(kind=="write"){
            var values=m["items"] as object[];
            if(values==null||values.Length==0||values.Any(x=>!Known.Contains(x as string)))return false;
            var ids=new HashSet<string>(values.Cast<string>());
            if(ids.Overlaps(new[]{"markdown","latex","typst","pdf"}))ids.Add("docs");
            items=ids.ToArray();
        }
        var sid="5"+CodexHistory.Key(c.Agent,session).Substring(1);
        var tid="4"+CodexHistory.Key(sid,turn).Substring(1);
        if(live)send(new AgentNotice{Edge=new TurnEdge{
            Agent=c.Agent,Session=sid,Turn=tid,Kind=kind=="write"?"tool":kind,At=at
        }});
        if(kind=="start"||kind=="write")send(new AgentNotice{Credit=new HistoryEntry{
            Agent=c.Agent,Turn=tid,Submitted=kind=="start",Items=items,At=at
        }});
        return true;
    }
    static void Scan(Cursor c,FileStream input,long end,byte[] buffer,DateTime from,DateTime now,
                     Action<AgentNotice> send,CancellationToken token,HistoryResult result){
        input.Position=c.Offset;
        while(c.Offset<end){
            token.ThrowIfCancellationRequested();
            int count=input.Read(buffer,0,(int)Math.Min(buffer.Length,end-c.Offset));
            if(count==0)break;
            for(int i=0;i<count;i++){
                byte b=buffer[i];
                if(b==10){
                    if(!c.Drop&&c.Used>0){
                        bool valid=Parse(c,from,now,send,result==null);
                        if(!valid&&result!=null)result.Skipped++;
                    }
                    Array.Clear(c.Line,0,c.Used);
                    c.Drop=false;c.Used=0;
                    if(result!=null&&result.Rows.Count>=MaxRows){result.Skipped++;return;}
                }else if(!c.Drop){
                    if(c.Used==MaxLine){c.Drop=true;if(result!=null)result.Skipped++;}
                    else c.Line[c.Used++]=b;
                }
            }
            c.Offset+=count;
        }
    }
    internal static HistoryResult Read(string root,CommunityAgent[] enabled,DateTime now,CancellationToken token){
        token.ThrowIfCancellationRequested();
        var result=new HistoryResult();
        var buffer=new byte[32768];
        foreach(string id in Enabled(root,enabled)){
            token.ThrowIfCancellationRequested();
            try{
                Info info;
                using(var input=Open(root,id,"events.jsonl",out info)){
                    if(input==null)continue;
                    var c=new Cursor(id);
                    long size=input.Length;
                    if(size>MaxHistory){c.Seek(input,size-MaxHistory);result.Skipped++;}
                    Scan(c,input,size,buffer,now.Date.AddDays(-6),now,n=>result.Rows.Add(n.Credit),token,result);
                    result.Files++;
                    if(result.Rows.Count>=MaxRows)break;
                }
            }catch(IOException){result.Skipped++;}catch(UnauthorizedAccessException){result.Skipped++;}
        }
        result.Rows.Sort((a,b)=>a.At.CompareTo(b.At));
        return result;
    }

    readonly BlockingCollection<AgentNotice> queue=new BlockingCollection<AgentNotice>(512);
    readonly CancellationTokenSource stop=new CancellationTokenSource();
    readonly string root;
    readonly Thread worker;
    readonly Cursor[] cursors;
    readonly byte[] scratch=new byte[32768];
    internal volatile bool Fault;
    internal readonly DateTime Since;
    internal CommunityFeed(string root,CommunityAgent[] enabled){
        this.root=root;
        cursors=Enabled(root,enabled).Select(id=>new Cursor(id)).ToArray();
        DateTime now=DateTime.UtcNow;
        Since=now.AddTicks(-(now.Ticks%TimeSpan.TicksPerMillisecond)).ToLocalTime();
        // Capture EOF synchronously. The very first append after construction
        // must be delivered, but old incomplete turns can never flash busy.
        foreach(var c in cursors)Poll(c,true);
        worker=new Thread(Run){IsBackground=true,Name="Community agent summaries"};
        worker.Start();
    }
    internal bool Take(out AgentNotice notice){return queue.TryTake(out notice);}
    void Poll(Cursor c,bool first){
        try{
            Info info;
            using(var input=Open(root,c.Agent,"events.jsonl",out info)){
                if(input==null)return;
                long size=input.Length;
                if(first)c.Seek(input,size);
                else if(size<c.Offset || info.IndexHigh!=c.File.IndexHigh || info.IndexLow!=c.File.IndexLow ||
                        info.Volume!=c.File.Volume)c.Seek(input,0);
                c.File=info;
                if(size-c.Offset>MaxHistory){c.Seek(input,size-MaxHistory);Fault=true;}
                Scan(c,input,Math.Min(size,c.Offset+65536),scratch,Since,DateTime.Now,n=>queue.Add(n,stop.Token),stop.Token,null);
            }
        }catch(IOException){Fault=true;}catch(UnauthorizedAccessException){Fault=true;}
    }
    void Run(){
        try{
            while(!stop.Token.WaitHandle.WaitOne(350)){
                Fault=false;
                foreach(var c in cursors){
                    stop.Token.ThrowIfCancellationRequested();
                    Poll(c,false);
                }
            }
        }catch(OperationCanceledException){}
    }
    public void Dispose(){
        stop.Cancel();
        if(worker.Join(1500)){queue.Dispose();stop.Dispose();}
    }
}
