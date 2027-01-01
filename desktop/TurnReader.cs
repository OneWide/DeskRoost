using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;

internal sealed class TurnEdge {
    public string Agent="codex";
    public string Family;
    internal string Session, Turn, Kind;
    internal DateTime At;
}

// One cursor per rollout. No open handles, transcript cache or on-disk index.
// Use from a single background thread. The first snapshot recovers only the
// most recent transition, subsequent reads deliver each new transition in order.
internal sealed class TurnReader {
    const int Block=32768, Window=262144;
    readonly string path;
    string session, sessionKey;
    long offset, lastLength=-1;
    uint anchor;
    bool child;
    internal TurnReader(string path) { this.path=path; }

    static object Value(Map m,string name) {
        object v; return m!=null && m.TryGetValue(name,out v)?v:null;
    }
    static string Text(Map m,string name) { return (Value(m,name) as string ?? "").Trim(); }
    static string Kind(string type) {
        switch(type) {
            case "task_started":case "turn_started":return "start";
            case "task_complete":case "turn_complete":case "turn_completed":return "end";
            case "task_aborted":case "turn_aborted":return "abort";
            default:return null;
        }
    }
    bool Metadata(Map record) {
        if(Text(record,"type")!="session_meta")return false;
        var p=Value(record,"payload") as Map;
        string id=Text(p,"id");
        if(id.Length==0 || id.Length>512)return false;
        var source=Value(p,"source") as Map;
        child=(source!=null && source.ContainsKey("subagent")) ||
            Text(p,"source")=="subagent" || Text(p,"thread_source")=="subagent";
        session=id;
        sessionKey=CodexHistory.Key(id,"");
        return true;
    }
    TurnEdge Edge(Map record) {
        if(Text(record,"type")!="event_msg")return null;
        var p=Value(record,"payload") as Map;
        string kind=Kind(Text(p,"type"));
        if(kind==null)return null;
        string turn=Text(p,"turn_id"), root=Text(p,"root_turn_id");
        var attribution=Value(p,"turn_attribution") as Map;
        if(turn.Length==0)turn=Text(attribution,"turn_id");
        if(root.Length==0)root=Text(attribution,"root_turn_id");
        if((turn.Length==0 && kind!="abort") || turn.Length>512 || (root.Length!=0 && turn!=root))return null;
        DateTimeOffset at;
        if(!DateTimeOffset.TryParse(Text(record,"timestamp"),CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,out at))return null;
        return new TurnEdge {Session=sessionKey,Turn=CodexHistory.Key(session,turn),Kind=kind,At=at.LocalDateTime};
    }

    // Scan only a bounded prefix of unrelated lines. On candidate lines keep
    // JSON structure and identity fields, skipping other string values such as
    // last_agent_message or base_instructions, even across read boundaries.
    sealed class Line {
        static readonly HashSet<string> Fields=new HashSet<string>{
            "type","timestamp","id","source","thread_source","turn_id","root_turn_id"
        };
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        readonly byte[] json=new byte[65536];
        readonly JavaScriptSerializer parser=new JavaScriptSerializer {MaxJsonLength=65536,RecursionLimit=32};
        int length, quoteAt, keyStart, keyEnd;
        bool quoted, escape, discard, ignore;
        internal void Reset() {
            length=keyStart=keyEnd=0;
            quoted=escape=discard=ignore=false;
        }
        bool KeepString() {
            int pos=length-1;
            while(pos>=0 && json[pos]<=32)pos--;
            if(pos<0 || json[pos]!=58)return true;
            return keyEnd>keyStart && keyEnd-keyStart<=16 &&
                Fields.Contains(Encoding.ASCII.GetString(json,keyStart,keyEnd-keyStart));
        }
        internal void Append(byte[] bytes,int from,int to,bool header) {
            if(ignore)return;
            for(int i=from;i<to;i++){
                byte b=bytes[i];
                if(length==json.Length){ignore=true;return;}
                if(quoted){
                    if(escape)escape=false;
                    else if(b==92)escape=true;
                    else if(b==34){
                        quoted=false;
                        keyStart=quoteAt;
                        keyEnd=length;
                        discard=false;
                    }
                    if(discard)continue;
                }else if(b==34){
                    discard=!KeepString();
                    quoted=true;
                    quoteAt=length+1;
                }
                json[length++]=b;
                if(!header && length==512 && !Candidate()){ignore=true;return;}
            }
        }
        bool Candidate() {
            string p=Encoding.ASCII.GetString(json,0,length);
            return p.Contains("\"event_msg\"") && (p.Contains("\"task_started\"") || p.Contains("\"task_complete\"")
                || p.Contains("\"task_aborted\"") || p.Contains("\"turn_started\"") || p.Contains("\"turn_complete\"")
                || p.Contains("\"turn_completed\"") || p.Contains("\"turn_aborted\""));
        }
        internal Map Parse(bool header) {
            if(ignore || quoted || length==0 || (!header && !Candidate()))return null;
            try{return parser.DeserializeObject(Utf8.GetString(json,0,length).TrimStart('\ufeff')) as Map;}
            catch(ArgumentException){}catch(InvalidOperationException){}catch(FormatException){}catch(OverflowException){}
            return null;
        }
    }
    static void Fill(FileStream stream,long pos,byte[] buffer,int count) {
        stream.Position=pos;
        for(int n=0;n<count;){
            int read=stream.Read(buffer,n,count-n);
            if(read==0)throw new EndOfStreamException();
            n+=read;
        }
    }
    // Check a short boundary fingerprint before trusting a previous offset.
    // A file can be truncated and regrown between two watcher notifications.
    static uint Anchor(FileStream file,long pos,byte[] buf) {
        int n=(int)Math.Min(pos,128);
        Fill(file,pos-n,buf,n);
        uint h=2166136261;
        for(int j=0;j<n;j++)h=unchecked((h^buf[j])*16777619);
        return h;
    }
    static long Cut(FileStream file,long floor,long end,byte[] buf,CancellationToken token) {
        long pos=end-Window;
        while(pos>floor) {
            token.ThrowIfCancellationRequested();
            int n=(int)Math.Min(pos-floor,buf.Length);
            pos-=n;
            Fill(file,pos,buf,n);
            int boundary=Array.LastIndexOf(buf,(byte)10,n-1,n);
            if(boundary>=0)return pos+boundary+1;
        }
        return floor;
    }
    // A partial final line remains uncommitted. A complete JSON event without a
    // final newline can be committed immediately, then the later LF is harmless.
    long Scan(FileStream file,long begin,long end,byte[] buf,Line line,
              Action<TurnEdge> emit,CancellationToken token) {
        long committed=begin;
        bool header=emit==null;
        line.Reset();
        for(long pos=begin;pos<end;){
            token.ThrowIfCancellationRequested();
            int n=(int)Math.Min(end-pos,buf.Length);
            Fill(file,pos,buf,n);
            for(int i=0;i<n;){
                int lf=Array.IndexOf(buf,(byte)10,i,n-i);
                int stop=lf<0?n:lf;
                line.Append(buf,i,stop,header);
                if(lf<0 && pos+n<end)break;
                var record=line.Parse(header);
                i=lf<0?n:lf+1;
                if(header)return Metadata(record)?pos+i:0;
                var edge=Edge(record);
                if(edge!=null)emit(edge);
                if(lf>=0 || edge!=null)committed=pos+i;
                line.Reset();
            }
            pos+=n;
        }
        return committed;
    }
    internal bool Read(Action<TurnEdge> emit,CancellationToken token) {
        token.ThrowIfCancellationRequested();
        try{
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return false;
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                long size=file.Length;
                if(size==0){offset=0;return false;}
                bool initial=offset==0 || size<lastLength || Anchor(file,offset,new byte[128])!=anchor;
                if(!initial && (size==lastLength || child))return true;
                var buf=new byte[Block];
                var line=new Line();
                if(initial){
                    offset=0;
                    long floor=Scan(file,0,size,buf,line,null,token);
                    if(floor==0)return false;
                    long next=floor;
                    TurnEdge latest=null;
                    // Keep walking back until a lifecycle event turns up. A
                    // single long-running tool can write many MB after start.
                    if(!child)for(long end=size;end>floor && latest==null;){
                        long cut=Cut(file,floor,end,buf,token);
                        long through=Scan(file,cut,end,buf,line,e=>latest=e,token);
                        if(end==size)next=through;
                        end=cut;
                    }
                    if(latest!=null)emit(latest);
                    offset=next;
                }else offset=Scan(file,offset,size,buf,line,emit,token);
                anchor=Anchor(file,offset,buf);
                lastLength=size;
                return true;
            }
        }catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
    }
}
