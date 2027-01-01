using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

// Synthetic transcript only. No dependency on an Antigravity installation.
static class AntigravityReaderTests {
    const string Id="0badcafe-99ab-4321-baaa-1300fadef00d";
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    static readonly CancellationToken Token=CancellationToken.None;
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
    static string Row(int step,string type,string status="DONE",string source="MODEL",string model=null,
        object[] calls=null,string error=null,string content="fixture-private.py",int? exit=null){
        return Json.Serialize(new{step_index=step,type=type,source=source,status=status,
            created_at="2026-09-15T12:01:02Z",content=content,model=model,tool_calls=calls,error=error,exit_code=exit})+"\n";
    }
    static string Start(int step){return Row(step,"USER_INPUT",source:"USER_EXPLICIT");}
    static string Plan(int step,string model,params object[] calls){
        return Row(step,"PLANNER_RESPONSE",model:model,calls:calls);
    }
    static object Call(string tool,string file){return new{name=tool,args=new{Path=file}};}
    static string Result(int step,string status="DONE",string content="Done"){
        return Row(step,"GENERIC",status,content:content);
    }
    static IEnumerable<string> Items(IEnumerable<AgentNotice> batch){
        return batch.Where(x=>x.Credit!=null).SelectMany(x=>x.Credit.Items);
    }
    static void Tools(string file){
        var text=Row(0,"USER_INPUT",source:"SYSTEM")+Plan(1,"gpt-5",Call("write_file","ignore.rs"))+
            Result(2)+Start(3)+Row(4,"SYSTEM_MESSAGE",source:"SYSTEM")+
            Plan(5,"gemini-4-neon-high",Call("run_command","ignore.sql"),Call("read_file","read.go"),
                Call("write_file",Json.Serialize(@"C:\fixture-private\文档.tsx")),Call("edit_file","bad.js"),
                new{name="replace_file_content",args=new{TargetFile="old.md"}},
                new{name="multi_replace_file_content",args=new{TargetFile="old.cs"}},
                new{name="write_to_file",args=new{TargetFile="old.tex"}})+
            Result(6)+Result(7)+Result(8)+Row(9,"GENERIC",error:"Denied")+Result(10)+Result(11)+Result(12)+
            Plan(13,"claude-opus-5",Call("edit_file","bad.java"),Call("edit_file","bad.js"),
                Call("write_file","bad.docx"),Call("write_file","bad.ts"),Call("write_file","bad.go"),
                Call("write_file","bad.cpp"),Call("write_file","bad.rs"),Call("write_file",Json.Serialize("good.py")))+
            Result(14,"RUNNING")+Result(15,"ERROR")+Result(16,"CANCELED")+Result(17,content:"Created\nError: no edits")+
            Result(18,content:"写入失败")+Row(19,"GENERIC",exit:1)+Result(21)+Result(21);
        File.WriteAllText(file,text,Utf8);
        var reader=new AntigravityReader(file,Id);
        var batch=reader.Read(Token);
        var start=batch.First().Edge;
        var prompt=batch.Single(x=>x.Credit!=null&&x.Credit.Submitted).Credit;
        Check(reader.Open==start&&start.Kind=="start"&&start.Family==null&&reader.LastUserStep==3,"explicit input only");
        Check(Regex.IsMatch(start.Session,"^7[0-9a-f]{31}$")&&Regex.IsMatch(start.Turn,"^6[0-9a-f]{31}$"),"opaque keys");
        Check(start.Session==AntigravityReader.SessionKey(Id.ToUpperInvariant()) &&
            start.Turn==AntigravityReader.TurnKey(Id.ToUpperInvariant(),3),"stable case-independent keys");
        Check(prompt.At==new DateTime(2026,9,15,12,1,2,DateTimeKind.Utc).ToLocalTime()&&
            prompt.At.Kind==DateTimeKind.Local&&prompt.Items.Length==0,"local time and empty submission");
        Check(batch.All(x=>x.Edge!=null ? x.Edge.Agent=="antigravity"&&x.Edge.Session==start.Session&&x.Edge.Turn==start.Turn :
            x.Credit.Agent=="antigravity"&&x.Credit.Turn==start.Turn),"consistent agent, session and turn");
        Check(Items(batch).SequenceEqual(new[]{"typescript","react","docs","markdown","csharp","docs","latex","python"}),
            "exact call slots and successful writes only");
        Check(batch.Where(x=>x.Edge!=null&&x.Edge.Family!=null).Select(x=>x.Edge.Family).SequenceEqual(new[]{"gemini","claude"})&&
            reader.LastSignal.Kind=="tool"&&reader.LastSignal.Family==null&&reader.LastFamily=="claude","model-only evidence");
        Check(reader.Read(Token).Count==0&&reader.Skipped==0,"idle reread");
        File.AppendAllText(file,text,Utf8);
        Check(reader.Read(Token).Count==0&&reader.LastUserStep==3,"duplicate rows");
        var replay=reader.Read(Token,true);
        Check(replay.Count==batch.Count&&Items(batch).SequenceEqual(Items(replay))&&reader.Open.Turn==start.Turn,"stable reset");
    }
    static void Incremental(string file){
        File.WriteAllText(file,Start(0),Utf8);
        var reader=new AntigravityReader(file,Id);
        Check(reader.Read(Token).Count==2&&reader.LastSignal==null&&reader.LastFamily==null,"start only");
        byte[] bytes=Utf8.GetBytes(Plan(1,"gemini",Call("write_file","鲸鱼.rs")));
        int cut=Array.IndexOf(bytes,Utf8.GetBytes("鲸")[0])+1;
        Check(cut>0,"split Unicode fixture");
        using(var f=new FileStream(file,FileMode.Append,FileAccess.Write))f.Write(bytes,0,cut);
        Check(reader.Read(Token).Count==0&&reader.Read(Token).Count==0&&reader.Skipped==0,"torn line");
        using(var f=new FileStream(file,FileMode.Append,FileAccess.Write))f.Write(bytes,cut,bytes.Length-cut);
        Check(reader.Read(Token).Single().Edge.Kind=="tool","complete UTF-8");
        string prefix=File.ReadAllText(file,Utf8),suffix=new string('x',74000);
        File.AppendAllText(file,Result(2,"RUNNING",suffix),Utf8);
        Check(!Items(reader.Read(Token)).Any(),"wait for a successful result");
        File.WriteAllText(file,prefix+Result(2,"DONE",suffix)+Plan(3,"gpt-oss-120b"),Utf8);
        var batch=reader.Read(Token);
        Check(Items(batch).Single()=="rust"&&reader.LastSignal.Kind=="model"&&reader.LastFamily=="gpt","rewritten tail before append");
        File.WriteAllText(file,"{bad}\n"+Start(10)+Plan(11,"other-model")+Plan(12,null),Utf8);
        batch=reader.Read(Token);
        Check(reader.Skipped==1&&reader.LastUserStep==10&&reader.LastFamily=="other"&&reader.LastSignal.Family==null&&
            !Items(batch).Any(),"shorter log and invalid row recovery");
        bool canceled=false;
        try{reader.Read(new CancellationToken(true));}catch(OperationCanceledException){canceled=true;}
        Check(canceled,"cooperative cancellation");
    }
    static void Lifecycle(string file){
        File.WriteAllText(file,Start(0)+Plan(1,"gemini",Call("ask_user_question","ignored.py")),Utf8);
        var reader=new AntigravityReader(file,Id);
        Check(reader.Read(Token).Last().Edge.Kind=="wait","question");
        File.AppendAllText(file,Result(2)+Row(3,"ERROR_MESSAGE",source:"SYSTEM")+Row(4,"SYSTEM_MESSAGE"),Utf8);
        Check(reader.Read(Token).Single().Edge.Kind=="busy"&&reader.TerminalHint=="error","DONE error message");
        File.AppendAllText(file,Plan(5,"claude",Call("edit_file","ignored.py")),Utf8);
        reader.Read(Token);
        Check(reader.TerminalHint==null&&reader.LastFamily=="claude","retry recovery");
        File.AppendAllText(file,Result(6,"CANCELED"),Utf8);
        Check(!Items(reader.Read(Token)).Any()&&reader.TerminalHint=="abort","cancel");
        string first=reader.Open.Turn;
        File.AppendAllText(file,Start(7),Utf8);
        Check(reader.Read(Token).Count==2&&reader.Open.Turn!=first&&reader.LastFamily==null&&reader.LastSignal==null&&
            reader.TerminalHint==null,"fresh turn state");
        File.AppendAllText(file,Plan(8,"unknown",Call("write_file","x.rs"),Call("write_file","y.cs"))+Start(9)+Result(10),Utf8);
        Check(!Items(reader.Read(Token)).Any()&&reader.LastFamily==null,"no cross-turn results");
    }
    static void Archive(){
        string root=Path.Combine(Path.GetTempPath(),"DeskRoost-archive-"+Guid.NewGuid().ToString("N"));
        string logs=Path.Combine(root,"brain",Id,".system_generated","logs");
        Directory.CreateDirectory(logs);
        string file=Path.Combine(logs,"transcript.jsonl");
        var old=new DateTime(2026,9,15,12,1,2,DateTimeKind.Utc).ToLocalTime();
        var now=old.AddDays(16);
        try{
            string text=Start(0)+Plan(1,"gemini",Call("write_file","a.sql"),Call("edit_file","b.sql"),
                Call("write_file","x.py"))+Result(2)+Result(3)+Result(4,"ERROR")+
                Start(5)+Plan(6,"claude",Call("write_file","x.css"))+Result(7);
            string recent=(Start(8)+Plan(9,"gemini",Call("write_file","a.ts"))+Result(10))
                .Replace("2026-09-15","2026-09-30");
            File.WriteAllText(file,text+recent,Utf8);
            File.SetLastWriteTime(file,now);
            var roots=new[]{root};
            var all=AntigravityHistory.ReadArchive(roots,now,Token).Rows;
            var week=AntigravityHistory.Read(roots,now,Token).Rows;
            Check(all.Count==3&&week.Count==2&&all[0].At==old.Date&&all[0].Submitted&&
                all[0].Items.SequenceEqual(new[]{"css","sql"}),"daily union of successful AG edits");
            Check(all.All(r=>r.Agent=="antigravity"&&r.Turn.Length==32&&r.Turn[0]=='6')&&
                all[1].Turn==AntigravityReader.TurnKey(Id,8)&&all[2].Turn==week[1].Turn&&
                all.SelectMany(r=>r.Items).Contains("typescript"),"preserve original recent transcript identities");
            bool cancelled=false;
            try{AntigravityHistory.ReadArchive(roots,now,new CancellationToken(true));}
            catch(OperationCanceledException){cancelled=true;}
            Check(cancelled,"archive cancellation");
        }finally{
            File.Delete(file);
            for(var dir=new DirectoryInfo(logs);dir!=null;dir=dir.Parent){
                dir.Delete(false);
                if(dir.FullName==root)break;
            }
        }
    }
    static void Main(){
        string file=Path.GetTempFileName();
        try{Tools(file);Incremental(file);Lifecycle(file);Archive();Console.WriteLine("Antigravity reader tests passed");}
        finally{File.Delete(file);}
    }
}
