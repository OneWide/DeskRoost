using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

internal static class TurnReaderTests {
    const string Session="12345678-1234-4321-9000-0123456789ab", Turn="aaaaaaaa-bbbb-4ccc-8ddd-123456789ab1";
    const string Stamp="2026-12-31T13:45:11.123Z";
    const string Begin="{\"timestamp\":\""+Stamp+"\",\"type\":\"event_msg\",\"payload\":{";
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
    static string Meta(string source) {
        return "{\"type\":\"session_meta\",\"payload\":{\"id\":\""+Session+"\",\"source\":"+source+
            ",\"base_instructions\":\""+new string('x',17000)+"\"}}\n";
    }
    static string Event(string kind,string id,string extra="") {
        return Begin+"\"type\":\""+kind+"\","+extra+"\"turn_id\":\""+id+"\"}}";
    }
    static void Check(bool b,string what) {if(!b)throw new Exception(what);}
    static int Main(){
        string path=Path.Combine(Path.GetTempPath(),"rollout-"+Guid.NewGuid().ToString("N")+".jsonl");
        try{
            var reader=new TurnReader(path);
            var seen=new List<TurnEdge>();
            Func<bool> read=()=>reader.Read(seen.Add,CancellationToken.None);
            Check(!read(),"missing file should retry");
            var meta=Meta("\"cli\"");
            File.WriteAllText(path,meta.Substring(0,53),Utf8);
            Check(!read(),"partial header should retry");
            File.AppendAllText(path,meta.Substring(53),Utf8);
            Check(read() && seen.Count==0,"header without tasks");
            string start=Event("task_started",Turn,"\"turn_attribution\":{\"turn_id\":\"nested\"},\"root_turn_id\":\""+Turn+"\",");
            File.AppendAllText(path,start.Substring(0,start.Length-2),Utf8);
            Check(read() && read() && seen.Count==0,"partial event");
            File.AppendAllText(path,"}}\r\n",Utf8);
            Check(read() && read() && seen.Count==1 && seen[0].Kind=="start","commit on complete event");
            Check(seen[0].Session==CodexHistory.Key(Session,"") && seen[0].Turn=="18f8769ec23ab7421239f5cf1f04dac7" &&
                seen[0].At.ToUniversalTime()==new DateTime(2026,12,31,13,45,11,123,DateTimeKind.Utc),"key and local time");
            File.AppendAllText(path,"{malformed}\n"+Event("task_started","child","\"root_turn_id\":\""+Turn+"\",")+"\n"+
                Event("turn_aborted","child","\"turn_attribution\":{\"root_turn_id\":\""+Turn+"\"},")+"\n"+
                Event("task_complete",Turn).Replace("event_msg","response_item")+"\n"+
                Event("task_started","")+"\n"+start.Replace(Stamp,"bad-date")+"\n",Utf8);
            Check(read() && seen.Count==1,"foreign, malformed or nested events");
            string completed=Event("task_complete",Turn,
                "\"last_agent_message\":\"Unicode 模拟 \\\"turn_id\\\":\\\"forged\\\" \\\\ "+new string('q',760000)+"\",");
            File.AppendAllText(path,completed+"\n"+Event("turn_started","t2")+"\n"+Event("turn_aborted","t2"),Utf8);
            Check(read() && read() && seen.Count==4 && seen[1].Kind=="end" && seen[1].Turn==seen[0].Turn &&
                seen[2].Kind=="start" && seen[3].Kind=="abort","oversized escaped message and unterminated final line");
            File.AppendAllText(path,"\n"+Event("turn_complete","t3")+"\n"+Event("task_aborted","t4")+"\n",Utf8);
            Check(read() && seen.Count==6 && seen[4].Kind=="end" && seen[5].Kind=="abort","late newline and aliases");
            File.WriteAllText(path,Meta("{\"subagent\":{\"thread_spawn\":{}}}")+start+"\n",Utf8);
            Check(read() && seen.Count==6,"truncated to subagent");
            File.WriteAllText(path,meta+completed+"\n"+start+"\n",Utf8);
            Check(read() && seen.Count==7 && seen[6].Kind=="start","regrown file recovers newest transition");
            using(var f=new StreamWriter(path,true,Utf8)){
                var block=Event("item_completed","opaque","\"item\":{\"text\":\""+new string('x',64000)+"\"},");
                for(int i=0;i<190;i++)f.WriteLine(block);
                f.WriteLine("not-json");
            }
            seen.Clear();
            reader=new TurnReader(path);
            Check(read() && read() && seen.Count==1 && seen[0].Kind=="start","recover >10MB behind end of file");
            File.AppendAllText(path,completed+"\n",Utf8);
            Check(read() && seen.Count==2 && seen[1].Kind=="end","append after recovery");
            reader=new TurnReader(path);
            Check(read() && seen.Count==3 && seen[2].Kind=="end","recover a terminal record larger than a window");
            File.AppendAllText(path,Begin+"\"type\":\"turn_aborted\",\"reason\":\"interrupted\"}}\n",Utf8);
            Check(read()&&seen.Count==4&&seen[3].Kind=="abort"&&seen[3].Turn==seen[3].Session,"legacy abort");
            bool cancelled=false;
            try{reader.Read(seen.Add,new CancellationToken(true));}catch(OperationCanceledException){cancelled=true;}
            Check(cancelled,"cancellation");
            Console.WriteLine("Turn reader: partial writes, tail recovery, identity, terminal events, subagents and rotation passed.");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        finally{File.Delete(path);}
    }
}
