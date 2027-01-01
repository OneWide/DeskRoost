using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;

// Synthetic local dates and a temporary profile. No agents or real logs required.
static class PartnerProgressTests {
    static readonly string[] Known=Partners.Ids.Where(id=>id!="idle")
        .Concat(new[]{"docs","json","react"}).ToArray();
    static readonly DateTime Epoch=new DateTime(2024,1,1,12,0,0);
    static DateTime At(int day) { return Epoch.AddDays(day); }
    static HistoryEntry Row(int day,int number,params string[] items) {
        return new HistoryEntry {
            Agent=new[]{"codex","dsh","antigravity"}[number%3],
            Turn="126"[number%3]+number.ToString("x31"),At=At(day),Items=items
        };
    }
    static void Check(bool ok,string why) { if (!ok) throw new Exception(why); }
    static Activity Reload(Activity a,string dir) {
        a.Flush();
        Check(!a.SaveFailed,"save fixture");
        var b=new Activity(dir,Known);
        Check(!b.SaveFailed,"reload fixture");
        return b;
    }
    static HistoryEntry[] Summaries(HistoryEntry[] rows,DateTime now) {
        // Use the same per-agent daily compaction as the three archive readers.
        return rows.GroupBy(row=>row.Agent).SelectMany(group=>{
            var scan=new HistoryScan(group.Key,now,true);
            foreach (var row in group) scan.Add(row);
            scan.CommitFile(CancellationToken.None);
            return scan.Finish(CancellationToken.None).Rows;
        }).ToArray();
    }
    static void Hook(Activity a,int day,int number,string phase,params string[] items) {
        var json=new JavaScriptSerializer().Serialize(new {
            turn=Row(day,number).Turn,phase=phase,family="gpt",evidence="selected",items=items
        });
        Check(a.Receive(json,true,At(day)),"live hook");
    }
    static void Cycle(string dir) {
        var a=new Activity(dir,Known);
        try {
            Check(a.Progress("idle",At(0)).Level==1 && a.Progress("idle",At(0)).Days==0,
                "a new lamp is visible without free days");
            var history=Enumerable.Range(0,32).Select(i=>Row(i,i,"java"))
                .Concat(Enumerable.Range(32,7).Select(i=>Row(i,i,"python")))
                .Concat(Enumerable.Range(39,40).Select(i=>{
                    var row=Row(i,i);
                    row.Submitted=true;
                    return row;
                }))
                .Concat(Enumerable.Range(79,40).Select(i=>Row(i,i,"json","docs","react")))
                .Concat(Enumerable.Range(120,28).SelectMany(i=>new[]{
                    Row(i,i,"rust","go"),Row(i,200+i,"rust"),Row(i,400+i,"markdown")
                })).ToArray();
            var summaries=Summaries(history,At(147));
            a.ImportArchive(summaries.Reverse(),At(147));
            Check(a.Progress("python",At(31)).Best==0 && a.Progress("python",At(31)).Away==0,
                "no absence or future credit before first use");
            Check(a.Progress("python",At(119)).Away==0,"chat and unrelated writes do not age partners");
            for (int away=0;away<=28;away++) {
                var p=a.Progress("python",At(119+away));
                int level=away<14 ? 3 : away<21 ? 2 : away<28 ? 1 : 0;
                int next=away<14 ? 14 : away<21 ? 21 : away<28 ? 28 : 0;
                Check(p.Days==7 && p.Away==away && p.Level==level && p.Best==3 &&
                    p.NextAway==next && p.RecoverDays==3-level,"wrong absence at day "+away);
            }
            a.PinnedPartner="python";
            Check(a.ImportArchive(summaries,At(147))==0,"duplicates do not change the cycle");
            a=Reload(a,dir);
            Check(a.Progress("python",At(500)).Level==0 && a.Progress("python",At(500)).Away==28 &&
                a.PythonStage==3 && a.PartnerStage("python")==3 && a.Front(At(500))=="python",
                "dormancy keeps the historical unlock and desk pin across a long offline gap");
            Hook(a,500,600,"tool","docs");
            Hook(a,500,600,"end");
            Check(!a.CanBookmark(At(500)),"sleeping snake does not deliver bookmarks");
            Hook(a,500,603,"tool","python");
            a.Credit(Row(500,604,"python","sql"),At(500),true);
            a.Credit(Row(500,605,"python"),At(500),true);
            var first=a.Progress("python",At(500));
            Check(first.Days==8 && first.Away==0 && first.Level==1 && first.NextAway==28,
                "three agents on one return date restore only one level");
            a.Credit(Row(501,607,"rust"),At(501),true);
            a=Reload(a,dir);
            Check(a.Progress("python",At(501)).Level==1 && a.Progress("python",At(501)).Away==1,
                "no free recovery on another partner's day");
            a.Credit(Row(502,608,"python"),At(502),true);
            Check(a.Progress("python",At(502)).Level==2,"second return day");
            Hook(a,503,609,"tool","python","docs");
            Hook(a,503,609,"end");
            Check(a.Progress("python",At(503)).Level==3 && a.CanBookmark(At(503)),
                "third return day restores the full appearance and action");
            a.Clear();
            Check(a.Progress("python",At(503)).Best==0 && a.Progress("idle",At(503)).Days==0,
                "clear invalidates the same-day cache");
        } finally { a.Flush(); }
    }
    static void Backfill(string dir) {
        var a=new Activity(dir,Known);
        try {
            var history=Enumerable.Range(0,35).Select(i=>Row(i,i,i<7 ? "latex" : "css"));
            a.ImportArchive(history,At(50));
            Check(a.Progress("latex",At(50)).Level==0,"dormant before late history arrives");
            var returned=Row(20,401,"latex");
            a.ImportArchive(new[]{returned},At(50));
            var p=a.Progress("latex",At(50));
            Check(p.Level==2 && p.Away==14 && p.Days==8,
                "late write supersedes another language on the same day, then replays the rest");
            a.ImportArchive(new[]{Row(34,402,"latex")},At(50));
            p=a.Progress("latex",At(50));
            Check(p.Level==3 && p.Away==0 && p.Days==9,"same-day cache refresh after backfill");
            a.Clear();
        } finally { a.Flush(); }
    }
    static void Lifetime(string dir) {
        var a=new Activity(dir,Known);
        try {
            var rows=Enumerable.Range(1,393).Select(i=>Row(i,i,i<=365 ? "typescript" : "cpp"));
            a.ImportArchive(rows,At(393));
            int[] thresholds={14,30,60,100,365};
            foreach (int day in new[]{1,2,3,6,7,13,14,29,30,59,60,99,100,364,365}) {
                int rank=thresholds.Count(i=>i<=day);
                int best=day<3 ? 1 : day<7 ? 2 : 3;
                foreach (string id in new[]{"typescript","idle"}) {
                    var p=a.Progress(id,At(day));
                    Check(p.Days==day && p.Best==best && p.Level==best && p.Rank==rank &&
                        p.Next==thresholds.FirstOrDefault(i=>i>day),id+" milestone at "+day);
                }
            }
            a=Reload(a,dir);
            var bird=a.Progress("typescript",At(393));
            var lamp=a.Progress("idle",At(393));
            Check(bird.Rank==5 && bird.Next==0 && bird.Level==0 && bird.Days==365,
                "all earned milestones survive dormancy");
            Check(lamp.Days==393 && lamp.Level==3 && lamp.Away==0 && lamp.NextAway==0,
                "the lamp follows companion dates without decay");
            a.Clear();
        } finally { a.Flush(); }
    }
    static void Legacy(string dir) {
        var old=new JavaScriptSerializer().Serialize(new {
            version=2,books=12,companionDays=100,activeDays=new {rust=100},days=new object[0]
        });
        File.WriteAllText(Path.Combine(dir,"activity.json"),old);
        var a=new Activity(dir,Known);
        try {
            var partial=Enumerable.Range(0,40).Select(i=>Row(i,i,i<10 ? "rust" : "sql"));
            a.ImportArchive(partial,At(60));
            a=Reload(a,dir);
            var crab=a.Progress("rust",At(60));
            Check(crab.Days==100 && crab.Rank==4 && crab.Level==3 && crab.Away==0 &&
                File.ReadAllText(Path.Combine(dir,"activity.before-v0.9.json"))==old,
                "unknown dates keep legacy credit without invented absences");
            a.ImportArchive(Enumerable.Range(61,14).Select(i=>Row(i,i,"sql")),At(74));
            crab=a.Progress("rust",At(74));
            Check(crab.Level==2 && crab.Days==100 && crab.Away==14,"new dates after migration age normally");
            a.Clear();
        } finally { a.Flush(); }
    }
    static int Main() {
        string dir=Path.Combine(Path.GetTempPath(),"DeskRoost-progress-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try {
            Cycle(dir); Backfill(dir); Lifetime(dir); Legacy(dir);
            Console.WriteLine("Progress: shared workdays, decay, recovery, archive repair and milestones passed.");
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine(ex);
            return 1;
        } finally {
            foreach (string name in new[]{"activity.json","activity.before-v0.9.json"})
                File.Delete(Path.Combine(dir,name));
            Directory.Delete(dir);
        }
    }
}
