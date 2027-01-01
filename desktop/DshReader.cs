using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

internal sealed class DshReader {
    const int MaxLine=8*1024*1024;
    static readonly DateTime Epoch=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=MaxLine,RecursionLimit=64};
    readonly string path;
    readonly bool compressed;
    readonly Dictionary<string,string[]> calls=new Dictionary<string,string[]>();
    readonly HashSet<string> waiting=new HashSet<string>();
    string session,turn;
    long number,offset,lastSeq=-1;
    bool header,skip,seed,submitted;
    internal int Skipped;
    internal TurnEdge Open,LastWait;
    internal DshReader(string file){path=file;compressed=file.EndsWith(".zstd",StringComparison.OrdinalIgnoreCase);}
    static object Get(Map m,string key){object v;return m!=null&&m.TryGetValue(key,out v)?v:null;}
    static string Str(Map m,string key){return Get(m,key) as string??"";}
    static long Num(Map m,string key){
        object n=Get(m,key);
        return n is int?(int)n:n is long?(long)n:-1;
    }
    static bool Yes(Map m,string key){return true.Equals(Get(m,key));}
    static string Token(string id,string value){
        return (value.Length==0?"3":"2")+CodexHistory.Key(id,value).Substring(1);
    }
    static void Patch(HashSet<string> ids,string patch){
        using(var lines=new StringReader(patch)){
            string line,last=null;
            while((line=lines.ReadLine())!=null){
                if(last!=null){
                    if(!line.StartsWith("*** Move to: ",StringComparison.Ordinal))
                        ids.UnionWith(FileTypes.Identify(last));
                    last=null;
                }
                if(!line.StartsWith("*** Add File: ",StringComparison.Ordinal)&&
                   !line.StartsWith("*** Update File: ",StringComparison.Ordinal)&&
                   !line.StartsWith("*** Move to: ",StringComparison.Ordinal))continue;
                last=line.Substring(line.IndexOf(':')+1).Trim();
            }
            if(last!=null)ids.UnionWith(FileTypes.Identify(last));
        }
    }
    // Never infer an edit from shell input, prose or a read tool.
    string[] Categories(string name,object raw,Map meta){
        if(name!="write"&&name!="edit"&&name!="apply_patch"&&name!="str_replace_editor")return new string[0];
        var args=raw as Map;
        if(raw is string)args=json.DeserializeObject((string)raw) as Map;
        string file=Str(args,"file_path");
        if(name=="str_replace_editor"){
            string op=Str(args,"command");
            if(op!="create"&&op!="str_replace"&&op!="insert")return new string[0];
            file=Str(args,"path");
        }else if(name=="apply_patch"){
            var ids=new HashSet<string>();
            Patch(ids,Str(args,"input"));
            return ids.ToArray();
        }
        if(file.Length==0)file=Str(meta,"path");
        return FileTypes.Identify(file).ToArray();
    }
    TurnEdge Edge(string kind,DateTime at){
        return new TurnEdge{Agent="dsh",Kind=kind,Session=session,Turn=turn,At=at};
    }
    void ResetTurn(){
        Open=LastWait=null;calls.Clear();waiting.Clear();turn=null;submitted=false;number=-1;
    }
    void Reset(){
        ResetTurn();header=skip=seed=false;session=null;lastSeq=-1;offset=0;Skipped=0;
    }
    void Parse(Map record,List<AgentNotice> batch,HistoryScan scan){
        string type=Str(record,"type");
        if(!header){
            header=true;
            string id=Str(record,"id");
            if(type!="session"||Num(record,"version")!=4||id.Length==0||id.Length>512){
                skip=true;Skipped++;return;
            }
            skip=Num(record,"delegationDepth")>0||Str(record,"origin")=="subagent"||
                 Str(Get(record,"origin") as Map,"kind")=="subagent";
            session=Token(id,"");seed=Yes(record,"isSeeded");
            return;
        }
        if(skip)return;
        long seq=Num(record,"seq");
        if(seq<0||seq<=lastSeq)return;
        lastSeq=seq;
        var data=Get(record,"data") as Map;
        if(type=="session/end-seed"&&Yes(data,"inherited")){
            // The last inherited boundary wins, including a fork of a fork.
            if(scan!=null)scan.ResetFile();
            batch.Clear();ResetTurn();seed=false;return;
        }
        if(seed||data==null)return;
        long ms=Num(record,"time");
        if(ms<0||ms>253402300799999L)return;
        DateTime at=Epoch.AddMilliseconds(ms).ToLocalTime();
        var n=Num(data,"turn");
        if(type=="turn/start"){
            if(n<0)return;
            ResetTurn();number=n;
            turn=Token(session,n.ToString(CultureInfo.InvariantCulture)+"/"+seq.ToString(CultureInfo.InvariantCulture));
            Open=Edge("start",at);
            batch.Add(new AgentNotice{Edge=Open});return;
        }
        if(Open==null||n>=0&&n!=number)return;
        string kind=null;
        string[] items=null;
        switch(type){
            case "turn/end":{
                if(n!=number)return;
                string reason=Str(Get(data,"reason") as Map,"kind");
                kind=reason=="completed"?"end":reason=="error"||reason=="max-tokens"?"error":"abort";
                break;
            }
            case "user/message":{
                string origin=Str(Get(data,"source") as Map,"kind");
                if(!submitted&&(origin=="user"||origin=="skill-invocation")){
                    submitted=true;
                    batch.Add(new AgentNotice{Credit=new HistoryEntry{Agent="dsh",Submitted=true,At=at,Turn=turn,Items=new string[0]}});
                }
                break;
            }
            case "assistant/message":kind="model";break;
            case "approval/asked":waiting.Add("a"+Str(data,"id"));kind="wait";break;
            case "approval/decided":waiting.Remove("a"+Str(data,"id"));kind="busy";break;
            case "tool/call":{
                string id=Str(data,"callId"),name=Str(data,"name");
                if(id.Length==0||id.Length>512)return;
                kind="tool";
                if(name=="ask_user_question")waiting.Add("q"+id);
                if(calls.Count<1024)calls[id]=Categories(name,Get(data,"arguments"),null);
                break;
            }
            case "tool/result":{
                if(Get(record,"surfaceOp")!=null && Str(record,"surfaceOp")!="append")return;
                var msg=Get(data,"message") as Map;
                string id=Str(msg,"toolCallId");
                if(id.Length==0)id=Str(Get(msg,"source") as Map,"callId");
                string[] candidate;
                if(msg==null || !calls.TryGetValue(id,out candidate))return;
                calls.Remove(id);waiting.Remove("q"+id);kind="tool";
                var meta=Get(data,"meta") as Map;
                if(!Yes(msg,"isError") && Get(data,"error")==null && !Yes(meta,"stopped")){
                    items=candidate;
                }
                break;
            }
            case "tool/ptc-dispatch":{
                var meta=Get(data,"meta") as Map;
                if(!Yes(data,"isError")&&Get(data,"error")==null&&!Yes(meta,"stopped"))
                    items=Categories(Str(data,"name"),Get(data,"arguments"),meta);
                kind="tool";break;
            }
        }
        if(items!=null&&items.Length>0)batch.Add(new AgentNotice{Credit=new HistoryEntry{Agent="dsh",At=at,Turn=turn,Items=items}});
        if(kind==null)return;
        if(type!="turn/end"&&waiting.Count>0)kind="wait";
        var pulse=Edge(kind,at);
        LastWait=kind=="wait"?pulse:null;
        batch.Add(new AgentNotice{Edge=pulse});
        if(type=="turn/end")ResetTurn();
    }
    // Each durable compressed append is one complete frame. On a torn frame
    // retry from the last clean snapshot; seq prevents a repeated event.
    internal List<AgentNotice> Read(CancellationToken token,bool reset=false,HistoryScan scan=null){
        if(reset)Reset();
        var batch=new List<AgentNotice>();
        token.ThrowIfCancellationRequested();
        using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,65536,FileOptions.SequentialScan))
        using(var line=new MemoryStream()){
            if(stream.Length<offset)Reset();
            if(stream.Length==offset)return batch;
            stream.Position=offset;
            bool over=false;
            Action<byte[],int> consume=(bytes,count)=>{
                for(int pos=0;pos<count;){
                    token.ThrowIfCancellationRequested();
                    int end=Array.IndexOf(bytes,(byte)10,pos,count-pos);
                    int size=(end<0?count:end)-pos;
                    if(line.Length+size>MaxLine)over=true;
                    if(!over)line.Write(bytes,pos,size);
                    if(end<0)break;
                    pos=end+1;
                    if(over){Skipped++;if(!header)skip=true;}
                    else if(line.Length>0&&!skip){
                        try{Parse(json.DeserializeObject(Utf8.GetString(line.GetBuffer(),0,(int)line.Length).TrimStart('\ufeff')) as Map,batch,scan);}
                        catch(ArgumentException){Skipped++;}
                        catch(InvalidOperationException){Skipped++;}
                        catch(FormatException){Skipped++;}
                        catch(OverflowException){Skipped++;}
                        if(scan!=null){
                            foreach(var ev in batch)if(ev.Credit!=null)scan.Add(ev.Credit);
                            batch.Clear();
                        }
                    }
                    over=false;line.SetLength(0);
                }
            };
            bool complete=true;
            if(compressed){
                if(!DshZstd.Available)throw new InvalidDataException("Zstandard");
                complete=DshZstd.Read(stream,consume,token);
            }else{
                var buffer=new byte[65536];int n;
                while((n=stream.Read(buffer,0,buffer.Length))>0)consume(buffer,n);
            }
            if(complete&&line.Length==0&&!over)offset=stream.Position;
            else if(!compressed&&!over)offset=stream.Position-line.Length;
            else Skipped++;
        }
        return batch;
    }
}
