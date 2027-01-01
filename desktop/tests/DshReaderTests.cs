using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Synthetic DSH v4 JSONL only. Never open a user's session directory.
static class DshReaderTests {
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    static readonly CancellationToken Token=CancellationToken.None;
    const long EpochMs=1795900000000L;
    const string Session="session-fixture-private";
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
    static string Header(bool seed=false,int depth=0,string origin=null) {
        return Json.Serialize(new {type="session",version=4,id=Session,createdAt=EpochMs,
            isSeeded=seed,delegationDepth=depth,origin=origin})+"\n";
    }
    static string Row(int seq,string type,object data) {
        var e=new Dictionary<string,object>{{"type",type},{"seq",seq},{"time",EpochMs+seq},{"data",data}};
        if(type=="tool/result"||type=="user/message"||type=="assistant/message")e["surfaceOp"]="append";
        return Json.Serialize(e)+"\n";
    }
    static string Start(int seq,int n=1){return Row(seq,"turn/start",new {turn=n});}
    static string End(int seq,string reason,int n=1){return Row(seq,"turn/end",new {turn=n,reason=new {kind=reason}});}
    static string Prompt(int seq,string kind="user"){
        return Row(seq,"user/message",new {role="user",source=new {kind=kind},
            content=new[]{new {type="text",text="fixture-private.sql"}}});
    }
    static string Call(int seq,string id,string tool,object args){
        return Row(seq,"tool/call",new {turn=1,step=1,callId=id,name=tool,arguments=Json.Serialize(args)});
    }
    static string Result(int seq,string id,bool error=false,bool stopped=false){
        var msg=new Dictionary<string,object>{
            {"id","m"+seq},{"role","tool"},{"toolCallId",id},{"source",new {kind="tool",callId=id}},
            {"content",new[]{new {type="text",text="fixture-private.sql"}}}
        };
        // isError may be absent from a successful v4 result.
        if(error)msg["isError"]=true;
        return Row(seq,"tool/result",new {turn=1,step=1,message=msg,meta=new {stopped=stopped}});
    }
    static IEnumerable<string> Items(IEnumerable<AgentNotice> rows){
        return rows.Where(r=>r.Credit!=null).SelectMany(r=>r.Credit.Items);
    }
    static void Tools(string file){
        const string patch="*** Begin Patch\n*** Add File: UI.tsx\n+sample\n*** Update File: notes.md\n@@\n-x\n+y\n*** Delete File: old.java\n*** End Patch";
        var text=Header()+Start(0)+Prompt(1,"context")+Prompt(2)+Prompt(3)+
            Row(4,"step/start",new {turn=1,step=1})+
            Row(5,"assistant/message",new {turn=1,step=1,message=new {role="assistant",content=new object[0]}})+
            Call(6,"bad","write",new {file_path="fail.c"})+Call(7,"good","write",new {file_path="fixture-private.py"})+
            Result(8,"good")+Result(9,"bad",true)+Result(10,"bad")+Result(11,"good")+
            Call(12,"read","read",new {file_path="secret.pdf"})+Result(13,"read")+
            Call(14,"patch","apply_patch",new {input=patch})+Result(15,"patch")+
            Call(16,"partial","apply_patch",new {input="*** Add File: ignored.java"})+Result(17,"partial",stopped:true)+
            Call(18,"view","str_replace_editor",new {command="view",path="ignore.java"})+Result(19,"view")+
            Call(20,"edit","edit",new {file_path="lib.rs"})+Result(21,"edit")+
            Call(22,"insert","str_replace_editor",new {command="insert",path="style.css"})+Result(23,"insert")+
            Call(24,"run","run_code",new {code="sample.java"})+
            Row(25,"tool/ptc-dispatch",new {rootCallId="run",parentCallId="run",subCallId="a",name="write",
                arguments=new {file_path="series.cpp"},isError=false})+
            Row(26,"tool/ptc-dispatch",new {rootCallId="run",parentCallId="run",subCallId="b",name="edit",
                arguments=new {file_path="ignored.java"},isError=true})+Result(27,"run")+
            Call(28,"pending","write",new {file_path="pending.java"})+
            Row(29,"step/end",new {turn=1,step=1})+End(30,"completed")+Result(31,"pending");
        File.WriteAllText(file,text,Utf8);
        var reader=new DshReader(file);
        var rows=reader.Read(Token);
        var start=rows.First().Edge;
        Check(start.Kind=="start" && rows.Last().Edge.Kind=="end" && reader.Open==null,"balanced boundaries");
        Check(rows.Any(r=>r.Edge!=null && r.Edge.Kind=="model") && rows.Any(r=>r.Edge!=null && r.Edge.Kind=="tool"),"model and tool pulses");
        var submit=rows.Single(r=>r.Credit!=null&&r.Credit.Submitted).Credit;
        var t=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddMilliseconds(EpochMs+2).ToLocalTime();
        Check(submit.At==t && submit.Items.Length==0 && submit.Turn==start.Turn,"human prompt once, local time");
        Check(start.Turn!=CodexHistory.Key(Session,"1") && start.Session!=CodexHistory.Key(Session,""),"separate identity namespaces");
        Check(rows.All(r=>r.Edge!=null ? r.Edge.Turn==start.Turn && r.Edge.Session==start.Session :
            r.Credit.Turn==start.Turn && !r.Credit.Turn.Contains("fixture")),"single opaque turn key");
        var expected=new[]{"python","rust","css","cpp","typescript","react","docs","markdown"};
        var found=Items(rows).ToArray();
        Check(found.Length==expected.Length && new HashSet<string>(found).SetEquals(expected),"only successful file mutations");
        Check(reader.Read(Token).Count==0,"same bytes produce no notices");
        var replay=reader.Read(Token,true);
        Check(replay.Count==rows.Count && replay.First().Edge.Turn==start.Turn && Items(replay).SequenceEqual(found),"stable full reread");
        File.AppendAllText(file,Start(0)+Prompt(2)+End(30,"completed"),Utf8);
        Check(reader.Read(Token).Count==0 && reader.Open==null,"duplicate sequence ignored");
    }
    static void Incremental(string file){
        File.WriteAllText(file,Header()+Start(0)+Row(1,"approval/asked",new {id="first"})+
            Call(2,"q","ask_user_question",new {questions=new object[0]}),Utf8);
        var reader=new DshReader(file);
        var first=reader.Read(Token);
        Check(reader.Open!=null && reader.LastWait!=null && first.Last().Edge.Kind=="wait","wait for question and approval");
        File.AppendAllText(file,Row(3,"approval/decided",new {id="first"})+End(4,"completed",2),Utf8);
        Check(reader.Read(Token).Last().Edge.Kind=="wait" && reader.Open!=null && reader.LastWait!=null,
            "one approval and a foreign turn cannot clear a question");
        File.AppendAllText(file,Result(5,"q")+Row(6,"step/end",new {turn=1,step=1}),Utf8);
        Check(reader.Read(Token).Last().Edge.Kind!="wait" && reader.LastWait==null && reader.Open!=null,"step end is not a terminal");
        File.AppendAllText(file,Row(7,"approval/asked",new {id="single"})+
            Row(8,"approval/decided",new {id="single"}),Utf8);
        Check(reader.Read(Token).Select(r=>r.Edge.Kind).SequenceEqual(new[]{"wait","busy"}),"approval lifecycle");
        var bytes=Utf8.GetBytes(Call(9,"late","write",new {file_path="鲸鱼.tex"}));
        int cut=Array.IndexOf(bytes,Utf8.GetBytes("鲸")[0])+1;
        Check(cut>0,"UTF-8 split fixture");
        using(var append=new FileStream(file,FileMode.Append,FileAccess.Write))append.Write(bytes,0,cut);
        Check(reader.Read(Token).Count==0 && reader.Read(Token).Count==0 && reader.Skipped==0,"torn UTF-8 line waits");
        using(var append=new FileStream(file,FileMode.Append,FileAccess.Write))append.Write(bytes,cut,bytes.Length-cut);
        Check(reader.Read(Token).Single().Edge.Kind=="tool","incremental tool call");
        File.AppendAllText(file,Result(10,"late")+End(11,"interrupted"),Utf8);
        var closed=reader.Read(Token);
        Check(Items(closed).Contains("latex") && closed.Last().Edge.Kind=="abort" && reader.Open==null,"split result, interrupted recovery");
        File.AppendAllText(file,Start(12,2)+End(13,"aborted",2)+Start(14,3)+End(15,"error",3),Utf8);
        var next=reader.Read(Token);
        Check(next.Select(r=>r.Edge.Kind).SequenceEqual(new[]{"start","abort","start","error"}) &&
              next.First().Edge.Turn!=first.First().Edge.Turn,"cancel and error are distinct from successful completion");
        bool cancelled=false;
        try{reader.Read(new CancellationToken(true));}catch(OperationCanceledException){cancelled=true;}
        Check(cancelled,"cancelled read");
    }
    static void Branches(string file){
        foreach(string header in new[]{Header(depth:1),Header(origin:"subagent"),Header(seed:true),Header().Replace("\"version\":4","\"version\":99")}){
            File.WriteAllText(file,header+Start(0)+Prompt(1)+End(2,"completed"),Utf8);
            var ignored=new DshReader(file);
            Check(ignored.Read(Token).Count==0 && ignored.Open==null,"skip child, unresolved fork and unknown format");
        }
        File.WriteAllText(file,Header(seed:true,origin:"side")+Start(0)+Prompt(1)+
            Row(2,"session/end-seed",new {inherited=true})+Start(3,2)+Prompt(4)+End(5,"completed",2)+
            Row(6,"session/end-seed",new {inherited=true})+End(7,"forked",2)+
            Start(8,3)+Prompt(9)+Row(10,"session/end-seed",new {})+End(11,"completed",3),Utf8);
        var reader=new DshReader(file);
        var rows=reader.Read(Token);
        Check(rows.Count==3 && rows[0].Edge.Kind=="start" && rows[1].Credit.Submitted && rows[2].Edge.Kind=="end",
            "only live events beyond the last tagged inheritance boundary");
        File.WriteAllText(file,Header()+"{bad json}\n"+Start(0),Utf8);
        Check(reader.Read(Token).Single().Edge.Kind=="start" && reader.Skipped==1,"truncation resets cursor and malformed line is isolated");
    }
    static void Destinations(string file){
        const string move="*** Begin Patch\n*** Update File: old.py\n*** Move to: new.rs\n@@\n-a\n+b\n*** End Patch";
        File.WriteAllText(file,Header()+Start(0)+Call(1,"mv","apply_patch",new {input=move})+Result(2,"mv")+
            Call(3,"run","run_code",new {code="sample"})+
            Row(4,"tool/ptc-dispatch",new {name="document_convert",rootCallId="run",parentCallId="run",subCallId="doc",
                arguments=new {input="source.docx"},meta=new {path="source.docx",file="temporary.pdf"},isError=false})+
            Result(5,"run")+End(6,"completed"),Utf8);
        var categories=Items(new DshReader(file).Read(Token)).ToArray();
        Check(categories.SequenceEqual(new[]{"rust"}),"count move destination only, exclude temporary Office conversion");
    }
    static void Archive(string root){
        string space=Path.Combine(root,"project"),session=Path.Combine(space,"main");
        Directory.CreateDirectory(session);
        string file=Path.Combine(session,"session.v4.jsonl.zstd");
        var written=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddMilliseconds(EpochMs).ToLocalTime();
        var now=written.AddDays(30);
        try{
            string old=Header()+Start(0)+Prompt(1)+Call(2,"ignore","write",new {file_path="discarded.py"})+
                Result(3,"ignore")+Row(4,"session/end-seed",new {inherited=true})+
                Start(5)+Prompt(6)+Call(7,"a","write",new{file_path="module.go"})+Result(8,"a")+
                Call(9,"b","edit",new{file_path="main.go"})+Result(10,"b")+
                Call(11,"c","write",new{file_path="failed.java"})+Result(12,"c",true)+End(13,"completed");
            string fresh=Start(14)+Prompt(15)+Call(16,"x","write",new{file_path="new.cpp"})+
                Result(17,"x")+End(18,"completed");
            for(int i=14;i<=18;i++)
                fresh=fresh.Replace((EpochMs+i).ToString(),(EpochMs+i+29*86400000L).ToString());
            // Each part is a standard Zstd frame containing one raw block.
            using(var output=new BinaryWriter(File.Create(file))){
                foreach(string part in new[]{old,fresh}){
                    var bytes=Utf8.GetBytes(part);
                    output.Write(0xfd2fb528u);output.Write((byte)0xa0);output.Write(bytes.Length);
                    output.Write(BitConverter.GetBytes(bytes.Length*8+1),0,3);output.Write(bytes);
                }
            }
            File.SetLastWriteTime(file,now);
            var all=DshHistory.ReadArchive(root,now,Token).Rows;
            var week=DshHistory.Read(root,now,Token).Rows;
            Check(all.Count==3&&week.Count==2&&all[0].At==written.Date&&all[0].Submitted&&
                all[0].Items.SequenceEqual(new[]{"go"}),"archive discards inherited work and unions successful writes");
            Check(all.All(r=>r.Agent=="dsh"&&r.Turn.Length==32&&r.Turn[0]=='2')&&all[1].Submitted&&
                all[2].Items.Single()=="cpp"&&all[2].Turn==week[1].Turn,"recent compressed turn identity");
            bool cancelled=false;
            try{DshHistory.ReadArchive(root,now,new CancellationToken(true));}
            catch(OperationCanceledException){cancelled=true;}
            Check(cancelled,"archive cancellation");
        }finally{File.Delete(file);Directory.Delete(session);Directory.Delete(space);}
    }
    static int Main(){
        string dir=Path.Combine(Path.GetTempPath(),"Lighthouse-dsh-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string file=Path.Combine(dir,"session.v4.jsonl");
        try{
            Tools(file);Incremental(file);Branches(file);Destinations(file);Archive(dir);
            Console.WriteLine("DSH v4: submissions, file tools, branch ownership, waits, endings, incremental reads and replay passed.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex.ToString());return 1;}
        finally{File.Delete(file);Directory.Delete(dir);}
    }
}
