using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Exercise both readers and a real Windows semaphore exclusively in a fresh
// synthetic profile. No hook connections or live assistant data are needed.
static class SharedActivityTests {
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static readonly DateTime Epoch=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
    static readonly string[] Known={"python","docs","markdown","rust","latex"};
    static void Check(bool pass,string label){if(!pass)throw new Exception(label);}
    static string Row(int seq,string type,object data){
        return Json.Serialize(new{type=type,seq=seq,time=(long)(DateTime.UtcNow-Epoch).TotalMilliseconds,data=data})+"\n";
    }
    // A standard Zstd frame with one raw block. Small deterministic fixtures
    // need neither a native encoder nor a checked-in log file.
    internal static void Append(string file,string data){
        byte[] raw=Encoding.UTF8.GetBytes(data);
        using(var w=new BinaryWriter(new FileStream(file,FileMode.Append,FileAccess.Write,FileShare.ReadWrite))){
            w.Write(0xfd2fb528u);w.Write((byte)0xa0);w.Write(raw.Length);
            w.Write(BitConverter.GetBytes(raw.Length*8+1),0,3);w.Write(raw);
        }
    }
    static void Drain(DshFeed feed,Activity a,Func<bool> until,string why,int limit=4500){
        var sw=Stopwatch.StartNew();
        while(sw.ElapsedMilliseconds<limit){
            AgentNotice ev;
            while(feed.Take(out ev)){
                var now=DateTime.Now;
                if(ev.Edge!=null)a.Observe(ev.Edge,now,feed.Since);
                else a.Credit(ev.Credit,now,true);
            }
            if(until())return;
            Thread.Sleep(25);
        }
        throw new Exception(why+" (fault="+feed.Fault+")");
    }
    static int Main(){
        string dir=Path.Combine(Path.GetTempPath(),"SceneTable-Duo-"+Guid.NewGuid().ToString("N"));
        string root=Path.Combine(dir,"sessions"),host=Path.Combine(root,"--workspace--"),sub=Path.Combine(host,"session-private");
        Directory.CreateDirectory(sub);
        string file=Path.Combine(sub,"session.v4.jsonl.zstd");
        var a=new Activity(dir,Known);
        try{
            string header=Json.Serialize(new{type="session",id="session-private",version=4,isSeeded=false,delegationDepth=0})+"\n";
            Append(file,header);
            var now=DateTime.Now;
            string key=CodexHistory.Key("session-private","1");
            string session=CodexHistory.Key("session-private","");
            var codex=new[]{new HistoryEntry{Turn=key,At=now,Items=new string[0],Submitted=true},
                            new HistoryEntry{Turn=key,At=now,Items=new[]{"python","docs","markdown"}}};
            a.Observe(new TurnEdge{Kind="start",At=now,Session=session,Turn=key},now,now);
            a.Import(codex,now);
            Check(a.Receive(Json.Serialize(new{turn=key,phase="start",family="gpt",evidence="selected",items=new string[0]}),true,now),"live Codex replay");
            Check(a.Today(now)==1&&a.Books==1&&a.CompanionDays==1,"Codex history before its live hook");
            using(var feed=new DshFeed(root)){
                using(var holder=new Semaphore(0,1,DshLease.Name(file))){
                    Check(DshLease.Exists(file)==true,"observe dsh session without taking the lease");
                    Thread.Sleep(120);
                    Append(file,Row(0,"turn/start",new{turn=1})+
                        Row(1,"user/message",new{source=new{kind="user"}})+
                        Row(2,"tool/call",new{turn=1,name="apply_patch",callId="call1",arguments=Json.Serialize(new{input="*** Begin Patch\n*** Add File: private.py\n*** Add File: journal.tex\n*** End Patch"})})+
                        Row(3,"tool/result",new{turn=1,message=new{role="tool",toolCallId="call1"}})+
                        Row(4,"approval/asked",new{id="ask1"}));
                    Drain(feed,a,()=>a.Phase(DateTime.Now,"dsh")=="wait","two seats in flight");
                    now=DateTime.Now;
                    Check(a.Phase(now,"codex")!="wait"&&a.Phase(now,"codex")!="idle"&&a.TaskRows(now).Length==2,"independent actions");
                    Check(a.Today(now)==2&&a.Books==2&&a.CompanionDays==1&&a.ActiveDays("python")==1&&a.PythonStage==1,"two books, one shared day");
                    var row=a.TaskRows(now).Single(r=>r.Agent=="dsh");
                    a.MuteTurn(row.Key,true);
                    Check(a.Phase(now,"dsh")=="idle"&&a.Phase(now,"codex")!="idle","hide dsh only");
                    a.MuteTurn(row.Key,false);
                    Append(file,Row(5,"approval/decided",new{id="ask1"}));
                    Drain(feed,a,()=>a.Phase(DateTime.Now,"dsh")=="busy","approval resumes");
                    Check(!holder.WaitOne(0),"read-only lease query must not release a writer");
                }
                Check(DshLease.Exists(file)==false,"writer exited");
                Drain(feed,a,()=>a.Phase(DateTime.Now,"dsh")=="idle","dsh lease loss",8500);
                Check(a.Phase(DateTime.Now,"codex")=="busy"&&a.TaskRows(DateTime.Now).Single(r=>r.Agent=="dsh").Detached,"Codex survives dsh detach");
                using(var holder=new Semaphore(0,1,DshLease.Name(file))){
                    Drain(feed,a,()=>a.Phase(DateTime.Now,"dsh")=="busy","dsh reattach");
                    Append(file,Row(6,"turn/end",new{turn=1,reason=new{kind="completed"}}));
                    Drain(feed,a,()=>a.Phase(DateTime.Now,"dsh")=="end","dsh successful finish");
                    Check(a.Phase(DateTime.Now,"codex")=="busy","one finish cannot stop Codex");
                }
            }
            now=DateTime.Now;
            var records=DshHistory.Read(root,now,CancellationToken.None);
            Check(records.Files==1&&records.Skipped==0&&records.Rows.Count==2,"compressed scan");
            Check(a.Import(codex.Concat(records.Rows),now)==0,"live credits deduplicate during import");
            a.Flush();
            string saved=File.ReadAllText(Path.Combine(dir,"activity.json"));
            Check(!saved.Contains("session-private")&&!saved.Contains("private.py")&&!saved.Contains("journal.tex"),"no transcript or filenames");
            a=new Activity(dir,Known);
            Check(a.Import(records.Rows.Concat(codex),now)==0 && a.Books==2 && a.Today(now)==2 && a.CompanionDays==1,"restart deduplication");
            Check(a.Phase(now)=="idle","no animation replay");
            Console.WriteLine("Shared activity: independent seats, lease loss/recovery, 2 turns, 2 books, 1 day, restart and repeat import passed.");
            return 0;
        }finally{
            a.Flush();
            File.Delete(file);File.Delete(Path.Combine(dir,"activity.json"));
            Directory.Delete(sub);Directory.Delete(host);Directory.Delete(root);Directory.Delete(dir);
        }
    }
}
