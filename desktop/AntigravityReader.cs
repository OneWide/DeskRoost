using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

// One transcript cursor, used on the feed thread. Never retain prompts,
// responses, tool arguments or filenames between reads.
internal sealed class AntigravityReader {
    const int MaxLine=8*1024*1024;
    const string Agent="antigravity";
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=MaxLine,RecursionLimit=64};
    readonly string path,id,session;
    readonly Dictionary<long,string[]> writes=new Dictionary<long,string[]>();
    readonly HashSet<long> waiting=new HashSet<long>();
    long lastStep=-1,offset,anchorStart;
    uint anchor;
    internal int Skipped;
    internal long LastUserStep=-1;
    internal TurnEdge Open,LastSignal;
    internal string TerminalHint,LastFamily;

    internal AntigravityReader(string file,string conversationId){
        path=file;id=conversationId;session=SessionKey(id);
    }
    internal static string SessionKey(string conversationId){
        return "7"+CodexHistory.Key(conversationId.ToLowerInvariant(),"").Substring(1);
    }
    internal static string TurnKey(string conversationId,long step){
        return "6"+CodexHistory.Key(conversationId.ToLowerInvariant(),step.ToString(CultureInfo.InvariantCulture)).Substring(1);
    }
    static object Get(Map m,string key){object v;return m!=null&&m.TryGetValue(key,out v)?v:null;}
    static string Str(Map m,string key){return Get(m,key) as string??"";}
    static string Family(string model){
        if(String.IsNullOrWhiteSpace(model)||model.Length>256)return null;
        string m=model.Trim().ToLowerInvariant();
        if(m=="unknown"||m=="unspecified"||m=="model_unspecified")return null;
        if(m.Contains("gemini"))return "gemini";
        if(m.Contains("claude"))return "claude";
        if(m.Contains("gpt"))return "gpt";
        return "other";
    }
    string[] Categories(string name,Map args){
        switch(name){
            case "write_file":case "edit_file":case "write_to_file":
            case "replace_file_content":case "multi_replace_file_content":
                string file=Str(args,"Path");
                if(file.Length==0)file=Str(args,"TargetFile");
                if(file.Length==0)file=Str(args,"path");
                if(file.Length==0)file=Str(args,"file_path");
                // Some AG versions JSON-encode each argument again. Decode
                // the path alone once, preserving escaped Windows filenames.
                if(file.Length>=2&&file[0]=='"'&&file[file.Length-1]=='"'){
                    if(file.Length>4096*6+2)return null;
                    try{file=json.DeserializeObject(file) as string??"";}
                    catch(ArgumentException){return null;}
                    catch(InvalidOperationException){return null;}
                }
                return FileTypes.Identify(file).ToArray();
            default:return null;
        }
    }
    // Tool replies can carry a failure even if the transport finished.
    static bool Failed(Map m){
        object error=Get(m,"error");
        if(error!=null&&!false.Equals(error)&&!"".Equals(error))return true;
        object exit=Get(m,"exit_code");
        if(exit!=null&&!0.Equals(exit)&&!"0".Equals(exit))return true;
        return true.Equals(Get(m,"is_error"))||false.Equals(Get(m,"success"));
    }
    static bool Rejected(string response){
        // Examine the result of a known mutation only, never shell output.
        foreach(string s in new[]{"error:","error ","failed","failure","could not","unable to","denied",
            "cancelled","canceled","aborted","no edits","no changes","not applied","失败","错误","拒绝","取消"})
            if(response.IndexOf(s,StringComparison.OrdinalIgnoreCase)>=0)return true;
        return response.Trim().Equals("error",StringComparison.OrdinalIgnoreCase);
    }
    void Plan(long step,object[] calls){
        // AG writes one GENERIC row per call. Preserve the positions of
        // non-mutations too, including unrecognized tools and missing rows.
        writes.Clear();waiting.Clear();
        if(calls==null||calls.Length>1024||step>Int64.MaxValue-calls.Length)return;
        for(int j=0;j<calls.Length;j++){
            var call=calls[j] as Map;
            string name=Str(call,"name");
            var args=Get(call,"args") as Map;
            long result=step+1+j;
            if(name=="ask_user_question"||name=="request_user_input"||
               (name=="notify_user"&&(true.Equals(Get(args,"BlockedOnUser"))||Str(args,"BlockedOnUser")=="true")))waiting.Add(result);
            var items=Categories(name,args);
            if(items!=null&&items.Length!=0)writes[result]=items;
        }
    }
    void Parse(Map row,List<AgentNotice> batch){
        object number=Get(row,"step_index");
        long step=number is int?(int)number:number is long?(long)number:-1;
        if(step<0){Skipped++;return;}
        if(step<=lastStep)return;
        string type=Str(row,"type"),status=Str(row,"status");
        DateTimeOffset time;
        if(!DateTimeOffset.TryParse(Str(row,"created_at"),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out time)){
            Skipped++;return;
        }
        lastStep=step;
        DateTime at=time.LocalDateTime;
        if(type=="USER_INPUT"){
            if(Str(row,"source")!="USER_EXPLICIT")return;
            writes.Clear();waiting.Clear();
            LastUserStep=step;LastSignal=null;TerminalHint=LastFamily=null;
            Open=new TurnEdge{Agent=Agent,Session=session,Turn=TurnKey(id,step),At=at,Kind="start"};
            batch.Add(new AgentNotice{Edge=Open});
            batch.Add(new AgentNotice{Credit=new HistoryEntry{Agent=Agent,Turn=Open.Turn,At=at,Submitted=true,Items=new string[0]}});
            return;
        }
        if(Open==null)return;
        // ERROR_MESSAGE itself normally has status DONE. The index controls
        // finality: AG can retry and recover within this same user turn.
        bool aborted=status=="CANCELED"||status=="CANCELLED"||status=="ABORTED";
        if(aborted||type=="ERROR_MESSAGE"||status=="ERROR"||status=="FAILED"||(Get(row,"error")!=null&&Failed(row))){
            TerminalHint=aborted?"abort":"error";
            writes.Remove(step);waiting.Remove(step);
            if(type!="GENERIC"){writes.Clear();waiting.Clear();}
            return;
        }
        string kind,family=null;
        if(type=="PLANNER_RESPONSE"){
            family=Family(Str(row,"model"));
            if(family!=null)LastFamily=family;
            var calls=Get(row,"tool_calls") as object[];
            Plan(step,calls);
            kind=calls!=null&&calls.Length>0?"tool":"model";
        }else if(type=="GENERIC"){
            string[] items;
            if(writes.TryGetValue(step,out items)){
                writes.Remove(step);
                if(status=="DONE"&&!Failed(row)&&!Rejected(Str(row,"content")))
                    batch.Add(new AgentNotice{Credit=new HistoryEntry{Agent=Agent,Turn=Open.Turn,At=at,Items=items}});
            }
            bool answer=status=="DONE"&&waiting.Remove(step);
            kind=answer?"busy":"tool";
        }else return;
        if(waiting.Count!=0||status=="WAITING"||status=="AWAITING_USER_INPUT")kind="wait";
        TerminalHint=null;
        LastSignal=new TurnEdge{Agent=Agent,Session=session,Turn=Open.Turn,At=at,Kind=kind,Family=family};
        batch.Add(new AgentNotice{Edge=LastSignal});
    }
    void Reset(){
        offset=anchorStart=0;Skipped=0;LastUserStep=lastStep=-1;
        Open=LastSignal=null;TerminalHint=LastFamily=null;writes.Clear();waiting.Clear();
    }
    // A running result may be rewritten before the next append. Verify
    // the entire last complete record, even if its status precedes a long
    // common suffix. Store only a change detector and byte offsets.
    const uint Seed=2166136261;
    static uint Hash(uint stamp,byte[] bytes,int pos,int end){
        unchecked{for(;pos<end;pos++)stamp=(stamp^bytes[pos])*16777619;}
        return stamp;
    }
    bool Matches(Stream stream,byte[] bytes,CancellationToken token){
        if(offset==0)return true;
        if(stream.Length<offset)return false;
        stream.Position=anchorStart;
        uint stamp=Seed;
        while(stream.Position<offset){
            token.ThrowIfCancellationRequested();
            int n=stream.Read(bytes,0,(int)Math.Min(bytes.Length,offset-stream.Position));
            if(n==0)return false;
            stamp=Hash(stamp,bytes,0,n);
        }
        return stamp==anchor;
    }
    internal List<AgentNotice> Read(CancellationToken token,bool reset=false,HistoryScan scan=null){
        token.ThrowIfCancellationRequested();
        var batch=new List<AgentNotice>();
        using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,65536,FileOptions.SequentialScan))
        using(var line=new MemoryStream()){
            var bytes=new byte[65536];
            if(reset||!Matches(stream,bytes,token))Reset();
            long length=stream.Length;
            stream.Position=offset;
            uint stamp=Seed;
            bool over=false;
            while(stream.Position<length){
                token.ThrowIfCancellationRequested();
                int n=stream.Read(bytes,0,(int)Math.Min(bytes.Length,length-stream.Position));
                if(n==0)break;
                for(int pos=0;pos<n;){
                    token.ThrowIfCancellationRequested();
                    int end=Array.IndexOf(bytes,(byte)10,pos,n-pos);
                    int size=(end<0?n:end)-pos;
                    stamp=Hash(stamp,bytes,pos,end<0?n:end+1);
                    if(line.Length+size>MaxLine)over=true;
                    if(!over)line.Write(bytes,pos,size);
                    if(end<0)break;
                    pos=end+1;
                    if(over)Skipped++;
                    else if(line.Length>0){
                        try{Parse(json.DeserializeObject(Utf8.GetString(line.GetBuffer(),0,(int)line.Length).TrimStart('\ufeff')) as Map,batch);}
                        catch(ArgumentException){Skipped++;}
                        catch(InvalidOperationException){Skipped++;}
                        catch(FormatException){Skipped++;}
                        catch(OverflowException){Skipped++;}
                        if(scan!=null){
                            foreach(var notice in batch)if(notice.Credit!=null)scan.Add(notice.Credit);
                            batch.Clear();
                        }
                    }
                    anchorStart=offset;anchor=stamp;offset=stream.Position-n+pos;
                    stamp=Seed;over=false;line.SetLength(0);
                }
            }
            // A torn line is re-read at the next poll, including split UTF-8.
        }
        return batch;
    }
}
