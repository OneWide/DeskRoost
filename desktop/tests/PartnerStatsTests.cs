using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

// Tests operate on synthetic turn keys and disposable profiles only.
static class PartnerStatsTests {
    static readonly string[] Known = Partners.Ids.Where(id=>id!="idle")
        .Concat(new[]{"react","json","docs","pdf","chat"}).ToArray();
    static readonly DateTime Now=new DateTime(2027,3,8,16,0,0);
    static void Check(bool condition,string reason) {
        if (!condition) throw new Exception(reason);
    }
    static HistoryEntry Entry(int number,int age,params string[] items) {
        var agent=new[]{"codex","dsh","antigravity"}[number%3];
        var prefix=new[]{"1","2","6"}[number%3];
        return new HistoryEntry{Agent=agent,Turn=prefix+number.ToString("x31"),
            At=Now.AddDays(-age),Items=items};
    }
    static void Write(Activity a,int index,string item,DateTime at,bool enabled=true) {
        var row=Entry(index,0,item);
        var json=new JavaScriptSerializer().Serialize(new{
            turn=row.Turn,phase="tool",family="gpt",evidence="selected",items=row.Items
        });
        Check(a.Receive(json,enabled,at),"hook decoding");
    }
    static string Mark(string turn,string item){
        using(var hash=SHA256.Create())
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(turn+"|"+item)),0,12);
    }
    static Activity Reload(Activity a,string dir) {
        a.Flush();
        Check(!a.SaveFailed,"disk write failed");
        a=new Activity(dir,Known);
        Check(!a.SaveFailed,"cannot restore profile");
        return a;
    }
    static void Weekly(string dir) {
        var a = new Activity(dir,Known);
        try {
            Check(a.Front(Now)=="idle" && a.PartnerStage("idle")==1,"first start");
            a.PinnedPartner="rust";
            Check(a.PinnedPartner==null,"do not pin a locked companion");
            Write(a,3,"python",Now,false);
            Check(a.ActiveDays("python")==0 && a.WriteTurns("python",Now)==0,"collection disabled");
            var rows=new[]{
                Entry(3,6,"typescript","typescript","react"), Entry(4,3,"rust"),
                Entry(5,0,"rust"), Entry(6,1,"typescript"), Entry(7,7,"rust"),
                Entry(8,-1,"rust"), Entry(9,0,"json","react")
            };
            a.Import(rows.Reverse(),Now);
            Check(a.Front(Now)=="rust" && a.WriteTurns("typescript",Now)==2 &&
                a.WriteTurns("rust",Now)==2 && a.WriteTurns("react",Now)==2,
                "initial tie uses newest write, each type credited once per turn");
            Write(a,12,"typescript",Now);
            Write(a,12,"typescript",Now);
            a.Credit(Entry(13,0,"rust"),Now,true);
            Check(a.Front(Now)=="typescript" && a.WriteTurns("typescript",Now)==3 &&
                a.WriteTurns("rust",Now)==3 && a.PartnerStage("typescript")==2,
                "live leader retains a tie, new contributors share the same date");
            a=Reload(a,dir);
            Check(a.Front(Now)=="typescript" && a.Import(rows,Now)==0,"tie survives reboot and replay");
            a.PinnedPartner="typescript";
            a.Import(new[]{Entry(14,0,"rust")},Now);
            Check(a.Front(Now)=="typescript" && a.WriteTurns("rust",Now)==4,"pin does not block counting");
            a=Reload(a,dir);
            Check(a.PinnedPartner=="typescript" && a.Front(Now.AddDays(10))=="typescript","persistent pin");
            a.PinnedPartner="react";
            Check(a.PinnedPartner=="typescript","a shelf item cannot occupy the desk");
            a.PinnedPartner=null;
            Check(a.Front(Now)=="rust" && a.WriteTurns("typescript",Now.AddDays(1))==2 &&
                a.Front(Now.AddDays(7))=="idle","automatic seating and local-date expiry");
            a.PinnedPartner="idle";
            Check(a.Front(Now)=="idle","lamp pin");
            a.Clear();
            Check(a.PinnedPartner==null && a.PartnerStage("typescript")==0,"clear preferences and stages");
        } finally { a.Flush(); }
    }
    static void Archive(string dir) {
        var a=new Activity(dir,Known);
        try {
            var oldChat=Entry(19,20);
            oldChat.Submitted=true;
            var rows=new[]{
                Entry(3,16,"rust","go","docs"),Entry(4,16,"rust"),Entry(5,15,"rust"),
                Entry(6,13,"rust","docs"),Entry(7,9,"rust"),Entry(8,8,"rust"),
                Entry(9,7,"rust"),Entry(10,6,"rust"),Entry(11,0,"go","docs"),
                Entry(12,0,"go"),Entry(13,0,"go"),Entry(14,0,"go","docs"),
                oldChat, Entry(15,40,"unknown"),Entry(16,-90,"python"),null
            };
            Check(a.ImportArchive(rows,Now)>0,"archive contributes without live hooks");
            Check(a.Front(Now)=="go" && a.WriteTurns("go",Now)==4 && a.WriteTurns("rust",Now)==1,
                "three agents vote, old activity cannot steal the desk");
            Check(a.ActiveDays("rust")==7 && a.PartnerStage("rust")==3 &&
                a.ActiveDays("go")==2 && a.CompanionDays==9 && a.PartnerStage("idle")==3,
                "type-day and companion-day union after full history");
            Check(a.Books==2 && a.ActiveDays("docs")==3 && a.Today(Now)==0 &&
                a.LastSeen==DateTime.MinValue && a.Phase(Now)=="idle","old growth cannot mint books or tasks");
            Check(a.ImportArchive(rows.Reverse(),Now)==0,"reverse archive is idempotent");
            a=Reload(a,dir);
            string raw=File.ReadAllText(Path.Combine(dir,"activity.json"));
            Check(!raw.Contains("unknown") && !raw.Contains(rows[0].Turn),"privacy in calendar");
            Check(a.ImportArchive(rows,Now.AddDays(8))==0 && a.Front(Now.AddDays(8))=="idle" &&
                a.ActiveDays("rust")==7 && a.CompanionDays==9 && a.Books==2,"aging out and rescanning");
            var future=Now.AddDays(10);
            Write(a,21,"go",future);
            Check(a.PartnerStage("go")==2 && a.Front(future)=="go","new day after historical import");
            a.Clear();
            // No current window at all. Keep an older-only import even if the
            // clear and import are coalesced by the worker.
            var archiveOnly=rows.Where(r=>r!=null&&r.At.Date<Now.Date.AddDays(-6));
            a.ImportArchive(archiveOnly,Now);
            a=Reload(a,dir);
            Check(a.Front(Now)=="idle" && a.ActiveDays("rust")==6 &&
                a.PartnerStage("rust")==2 && a.CompanionDays==7,"archive without recent records");
            a.PinnedPartner="rust";
            Check(a.Front(Now)=="rust","a dormant, unlocked companion may be pinned");
            a.Clear();
            var cross=Entry(24,7,"java");
            var later=Entry(24,6,"java");
            a.ImportArchive(new[]{cross,later},Now);
            Check(a.ActiveDays("java")==1 && a.WriteTurns("java",Now)==1,"midnight at weekly boundary");
            a.ImportArchive(new[]{cross,later},Now.AddDays(9));
            Check(a.ActiveDays("java")==1 && a.CompanionDays==1,"same multi-day turn stays one credit");
            a.Clear();
        } finally {a.Flush();}
    }
    static void Migrate(string dir) {
        var file=Path.Combine(dir,"activity.json");
        var backup=Path.Combine(dir,"activity.before-v0.9.json");
        var today=(int)(Now.Ticks/TimeSpan.TicksPerDay);
        var rows=new[]{ Entry(3,0,"rust"),Entry(4,0,"rust"),Entry(5,0,"rust"),Entry(6,0,"python") };
        var old=new JavaScriptSerializer().Serialize(new{
            version=2,books=19,companionDays=4,pinPython=true,pythonByLamp=true,
            activeDays=new {rust=3,python=3},
            days=new[]{new{date=today,companion=true,turns=4,items=new[]{"rust","python"},
                marks=rows.Select(r=>Mark(r.Turn,r.Items[0])).ToArray()}}
        });
        File.WriteAllText(file,old);
        var a = new Activity(dir,Known);
        try {
            a.Flush();
            Check(File.ReadAllText(backup)==old && a.WriteTurns("rust",Now)==1 && a.PythonByLamp,
                "migration backup and guaranteed lower bound");
            Write(a,9,"rust",Now);
            Check(a.WriteTurns("rust",Now)==2,"a new live write retains the legacy contribution");
            a=Reload(a,dir);
            a.Import(rows.Take(2),Now);
            Check(a.WriteTurns("rust",Now)==3,"partial repair");
            a=Reload(a,dir);
            a.Import(rows.Concat(new[]{Entry(9,0,"rust")}),Now);
            Check(a.WriteTurns("rust",Now)==4 && a.Front(Now)=="rust" &&
                a.WriteTurns("python",Now)==1 && a.ActiveDays("rust")==3,"all old turns counted once");
            var older=Enumerable.Range(1,5).Select(n=>Entry(30+n,n+10,"rust","python")).ToArray();
            a.ImportArchive(older.Take(2),Now);
            Check(a.ActiveDays("rust")==3 && a.CompanionDays==4,"known legacy totals are floors");
            a.ImportArchive(older,Now);
            Check(a.ActiveDays("rust")==6 && a.ActiveDays("python")==6 && a.CompanionDays==6,
                "additional old dates beyond the floor");
            Write(a,42,"rust",Now.AddDays(1));
            a=Reload(a,dir);
            a.ImportArchive(older.Concat(rows),Now.AddDays(10));
            Check(a.ActiveDays("rust")==7 && a.CompanionDays==7 && a.Books==19 &&
                a.Front(Now.AddDays(10))=="python" && a.PinPython && File.ReadAllText(backup)==old,
                "new dates, backup, books and sleeping snake survive rescans");
            a.Clear();a.Flush();
            Check(!File.Exists(backup) && !File.Exists(file),"erase v2 backup and active save");
        } finally { a.Flush(); }
    }
    static int Main() {
        string dir=Path.Combine(Path.GetTempPath(),"DeskRoost-partners-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try {
            Weekly(dir);Archive(dir);Migrate(dir);
            Console.WriteLine("Partners: pooled writes, ties, pins, migration, archive merge, aging and replay passed.");
            return 0;
        }catch(Exception ex) {
            Console.Error.WriteLine(ex);
            return 1;
        }finally{
            foreach (var name in new[]{"activity.json","activity.before-v0.9.json"}) File.Delete(Path.Combine(dir,name));
            Directory.Delete(dir);
        }
    }
}
