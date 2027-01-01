using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Synthetic weekly and archived rollouts. Never use a user's Codex directories.
static class HistoryTests {
    const string Session = "12345678-1234-4321-9000-0123456789ab";
    const string Turn = "aaaaaaaa-bbbb-4ccc-8ddd-123456789ab1";
    const string Other = "aaaaaaaa-bbbb-4ccc-8ddd-123456789ab2";
    // Known outputs of SceneTableHook.TurnKey for the above fixture IDs.
    const string FirstHash = "18f8769ec23ab7421239f5cf1f04dac7";
    const string OtherHash = "1b65c3bd53c506eee48bae054a380d74";
    const string Private = "fixture-private";
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    static readonly string[] Known = {"python","typescript","react","markdown","docs","rust","latex","java"};
    static void Check(bool ok,string what) { if(!ok) throw new Exception(what); }

    static string Line(DateTime time,object changes,string turn=Turn,string session=Session,
            string status="completed",string itemType="FileChange",string kind="event_msg",string evt="item_completed") {
        var item=new {type=itemType,id="fixture",changes=changes,status=status,stdout=Private,stderr=""};
        return Json.Serialize(new {
            timestamp=time.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'",System.Globalization.CultureInfo.InvariantCulture),
            type=kind,payload=new {type=evt,thread_id=session,turn_id=turn,item=item}
        });
    }

    static int Main() {
        try { return Run(); }
        catch(Exception e) { Console.Error.WriteLine(e.GetType().Name+" "+e.Message); return 1; }
    }
    static string Patch(DateTime when,string name,string turn,bool success,string status) {
        return Json.Serialize(new {
            timestamp=when.ToUniversalTime().ToString("o"),type="event_msg",
            payload=new {type="patch_apply_end",turn_id=turn,success=success,status=status,call_id="fixture",
                changes=new Dictionary<string,object>{{name,new {type="update",unified_diff=Private}}}}
        });
    }
    static void Archive(string root,DateTime now) {
        string sessions=Path.Combine(root,"sessions"),archive=Path.Combine(root,"archived_sessions");
        Directory.CreateDirectory(archive);
        string old=Path.Combine(archive,"rollout-old.jsonl"),child=Path.Combine(archive,"rollout-subagent.jsonl");
        string recent=Path.Combine(sessions,"rollout-new.jsonl");
        string header=Json.Serialize(new{type="session_meta",payload=new{id=Session,source="cli"}});
        var past=now.AddDays(-75);
        var token=CancellationToken.None;
        try{
            File.WriteAllLines(old,new[]{header,
                Line(past,null,itemType:"UserMessage"),
                Patch(past,"old.tsx",Turn,true,"completed"),
                Patch(past,"other.tsx",Turn,true,"completed"),
                Patch(past,"obsolete.py",Turn,true,"completed"),
                Patch(past.AddDays(1),"new.py",Turn,true,"completed"),
                Patch(past,"invalid.java",Turn,true,"declined"),
                Patch(past,"invalid.go",Turn,false,"completed"),
                Patch(past,"invalid.cpp","",true,"completed"),
                Patch(DateTime.Today.AddYears(-100),"too-old.cpp",Other,true,"completed"),
                Patch(now.AddDays(1),"future.java",Other,true,"completed"),
                Line(past,new Dictionary<string,object>{{"new.rs",new {type="add"}}},Other)
            });
            File.SetLastWriteTime(old,past);
            File.WriteAllLines(child,new[]{header.Replace("\"cli\"","\"subagent\""),
                Patch(past,"child.java",Turn,true,"completed"),
                Line(past,new Dictionary<string,object>{{"child.cpp",new {type="add"}}})});
            var data=CodexHistory.ReadArchive(sessions,now,token);
            Check(!data.Missing && data.Rows.Count==2,"archived-only profile, compacted per date");
            var first=data.Rows.First();
            Check(first.Submitted && first.Agent=="codex" && first.At.Date==past.Date &&
                first.Items.SequenceEqual(new[]{"react","rust","typescript"}),"archive union, move late writes and exclude failed/child edits");
            Check(!data.Rows.Last().Submitted && data.Rows.Last().Items.SequenceEqual(new[]{"python"}) &&
                data.Rows.All(row=>row.Turn.Length==32&&row.Turn[0]=='1') &&
                !Json.Serialize(data.Rows).Contains(Private),"daily opaque summaries");
            Directory.CreateDirectory(sessions);
            File.WriteAllLines(recent,new[]{header,Patch(now.AddDays(-7),"old.js",Turn,true,"completed"),
                Patch(now.Date.AddDays(-6),"new.js",Turn,true,"completed"),
                Patch(now.AddMinutes(-1),"new.ts",Other,true,"completed"),
                Line(now.AddSeconds(-50),new Dictionary<string,object>{{"new.ts",new {type="add"}}},Other)});
            var week=CodexHistory.Read(sessions,now,token);
            var all=CodexHistory.ReadArchive(sessions,now,token);
            Check(week.Rows.Count==3 && week.Rows[0].Turn==FirstHash && week.Rows[1].Turn==OtherHash &&
                week.Rows[2].Turn==OtherHash && all.Rows.Count==5 &&
                Json.Serialize(all.Rows.Skip(2).ToArray())==Json.Serialize(week.Rows),
                "recent original turn keys survive across archive boundary");
            var activity=new Activity(root,Known);
            try{
                activity.ImportArchive(all.Rows,now);
                Check(activity.ActiveDays("typescript")==2 && activity.WriteTurns("typescript",now)==1 &&
                    activity.WriteTurns("rust",now)==0 && activity.Import(week.Rows,now)==0 &&
                    activity.ImportArchive(all.Rows,now)==0 && activity.WriteTurns("typescript",now)==1,
                    "patch_apply_end and item_completed give one vote, archive unlocks without extra votes");
            }finally{activity.Flush();}
            bool cancelled=false;
            try{CodexHistory.ReadArchive(sessions,now,new CancellationToken(true));}
            catch(OperationCanceledException){cancelled=true;}
            Check(cancelled,"archive cancellation");
        }finally{
            File.Delete(old);File.Delete(child);File.Delete(recent);File.Delete(Path.Combine(root,"activity.json"));
            Directory.Delete(archive);
            if(Directory.Exists(sessions))Directory.Delete(sessions);
            Directory.Delete(root);
        }
    }
    static int Run() {
        var now=DateTime.Today.AddHours(13);
        var recent=now.AddMinutes(-12);
        var boundary=now.Date.AddDays(-6);
        string root=Path.Combine(Path.GetTempPath(),"场景 "+Guid.NewGuid().ToString("N").Substring(0,16));
        string sessions=Path.Combine(root,"sessions");
        string dateDir=Path.Combine(sessions,now.ToString("yyyy"),now.ToString("MM"),now.ToString("dd"));
        Directory.CreateDirectory(dateDir);
        string log=Path.Combine(dateDir,"rollout-"+now.ToString("yyyy-MM-dd'T'HH-mm-ss")+"-"+Session+".jsonl");
        string ignored=Path.Combine(dateDir,"other.jsonl");
        string file=Path.Combine(root,"activity.json");
        var a=new Activity(root,Known);
        try {
            Archive(Path.Combine(root,"synthetic"),now);
            var excluded=new Dictionary<string,object>{{"ignore.java",new {type="add",content="ignored"}}};
            // Cross normal input-buffer boundaries and include a filename with spaces and Unicode.
            string code=Line(recent,new Dictionary<string,object>{
                { @"C:\仓库\fixture-private\my file.py",new {type="update",unified_diff=new string('x',145000)+Private} },
                { "ui/hello.TSX",new {type="add",content=Private} },
                { "old.java",new {type="delete",content=Private} },
                { "unknown.unknown",new {type="add",content="fake.java"} }
            });
            string notes=Line(recent.AddSeconds(30),new Dictionary<string,object>{
                { "readme.md",new {type="add",content=Private} },
                { "more.md",new {type="update",unified_diff=Private} }
            });
            string past=Line(boundary,new Dictionary<string,object>{
                { "old.java",new {type="update",move_path="main.rs",unified_diff=Private} },
                { "draft.tex",new {type="update",unified_diff=Private} }
            },Other);
            var invalid=new [] {
                Line(boundary.AddSeconds(-1),excluded),Line(now.AddMinutes(5),excluded),
                Line(recent,excluded,status:"failed"),Line(recent,excluded,status:"declined"),
                Line(recent,excluded,status:"in_progress"),Line(recent,excluded,kind:"response_item"),
                Line(recent,excluded,evt:"agent_message"),Line(recent,excluded,itemType:"CommandExecution"),
                Line(recent,excluded,turn:""),Line(recent,excluded,session:""),
                Line(recent,excluded).Replace("\"thread_id\":\""+Session+"\",",""),
                Line(recent,excluded).Replace("\"turn_id\":\""+Turn+"\",",""),
                Line(recent,null),Line(recent,"broken"),
                Json.Serialize(new { type="response_item", payload=new { type="message", content=Line(recent,excluded) }}),
                Line(recent,excluded).Substring(0,235),"{broken", ""
            };
            var utf8=new UTF8Encoding(false);
            File.WriteAllText(ignored,Line(recent,excluded)+"\n",utf8);
            using(var writer=new StreamWriter(log,false,utf8)) {
                writer.Write(code+"\r\n"+string.Join("\n",invalid)+"\n");
                // A single over-limit edit must not suppress later eligible lines.
                string big=Line(recent,excluded);
                int offset=big.IndexOf("ignored",StringComparison.Ordinal);
                writer.Write(big.Substring(0,offset));
                string block=new string('x',65536);
                for(int i=0;i<129;i++)writer.Write(block);
                writer.Write(big.Substring(offset)+"\n"+notes+"\r\n"+code+"\n"+past);
            }
            var read=CodexHistory.Read(sessions,now,CancellationToken.None);
            Check(read.Skipped>0,"oversized line skipped");
            var rows=read.Rows;
            Check(rows.All(r=>r.Turn==FirstHash||r.Turn==OtherHash),"discard missing and unknown identifiers");
            Check(rows.Any(r=>r.At==recent&&r.Turn==FirstHash&&r.Items.Contains("python")),"local time and live turn hash");
            Check(rows.Any(r=>r.At==boundary&&r.Turn==OtherHash&&r.Items.Contains("rust")),"local midnight cutoff");
            Check(new HashSet<string>(rows.SelectMany(r=>r.Items)).SetEquals(Known.Where(id=>id!="java")),
                "only eligible file changes, including TSX and document pairs");
            Check(a.Import(rows,now)==8&&a.Books==2,"eight unique turn/category pairs, two document turns");
            Check(a.CompanionDays==2 && a.ActiveDays("docs")==2 && a.ActiveDays("python")==1 &&
                a.ActiveDays("typescript")==1 && a.ActiveDays("java")==0 && a.PythonStage==1,
                "real history credits only dates and categories of completed edits");
            Check(a.Import(rows,now)==0&&a.Today(now)==0&&a.LastSeen==DateTime.MinValue,"no duplicate activity or simulated turns");
            a.Flush();
            var save=File.ReadAllText(file,Encoding.UTF8);
            foreach(string s in new[]{Private,Turn,Session,FirstHash,OtherHash,"readme.md","仓库"})
                Check(!save.Contains(s),"no raw metadata in save");
            a=new Activity(root,Known);
            var next=CodexHistory.Read(sessions,now,CancellationToken.None);
            Check(a.Import(next.Rows,now)==0&&a.Books==2,"restart and rescan are idempotent");
            Check(a.CompanionDays==2 && a.RecentDays("docs",now.AddDays(1))==1 && a.ActiveDays("docs")==2 &&
                a.ActiveDays("rust")==1 && !a.CanBookmark(now),"backfill grows the shelf without replaying gestures");
            bool cancelled=false;
            try{ CodexHistory.Read(sessions,now,new CancellationToken(true)); }
            catch(OperationCanceledException){ cancelled=true; }
            Check(cancelled,"cancelled scan must not return partial changes");
            Console.WriteLine("History tests passed: local dates, bounded records, file changes, privacy, restart and cancellation.");
            return 0;
        } finally {
            a.Flush();
            foreach(string path in new[]{log,ignored,file})File.Delete(path);
            for(var d=new DirectoryInfo(dateDir);d!=null;d=d.Parent) {
                d.Delete(false);
                if(d.FullName==root)break;
            }
        }
    }
}
