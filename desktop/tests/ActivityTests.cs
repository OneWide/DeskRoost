using System;
using System.IO;
using System.Linq;

// Run desktop/build.ps1 -Tests.
static class ActivityTests {
    static readonly string[] known = { "python", "rust", "docs", "react", "typescript" };
    static string Signal(string phase, char id = '1', string family = "gpt", string evidence = "selected", string items = "") {
        return "{\"phase\":\"" + phase + "\",\"turn\":\"" + new string(id,32) +
            "\",\"family\":\"" + family + "\",\"evidence\":\"" + evidence + "\",\"items\":[" + items + "]}";
    }
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static HistoryEntry Row(DateTime at, char id, params string[] items) {
        return new HistoryEntry { At=at, Turn=new string(id,32), Items=items };
    }
    static void Growth(string dir, DateTime now) {
        string file = Path.Combine(dir, "activity.json"), backup = Path.Combine(dir, "activity.before-v0.5.json");
        int today = (int)(now.Ticks / TimeSpan.TicksPerDay);
        string old = "{\"version\":1,\"books\":27,\"days\":[" +
            "{\"date\":" + (today-9) + ",\"turns\":3,\"items\":[],\"marks\":[]}," +
            "{\"date\":" + (today-1) + ",\"turns\":0,\"items\":[\"python\",\"python\",\"docs\"],\"marks\":[]}," +
            "{\"date\":" + today + ",\"turns\":0,\"items\":[\"docs\",\"rust\"],\"marks\":[]}]}";
        File.WriteAllText(file,old);
        var a = new Activity(dir,known);
        try {
            a.Flush();
            Check(!a.SaveFailed && File.ReadAllText(backup)==old && File.ReadAllText(file).Contains("\"version\":3"),
                "opening a v1 aggregate alone must migrate and preserve the original");
            Check(a.CompanionDays==3 && a.Today(now)==0 && a.ActiveDays("docs")==2 && a.Books==27,
                "existing chat days and history-only dates count once, books are independent");
            Check(a.PythonStage==2 && a.LegacyPython && a.ActiveDays("python")==1,"legacy snake retains appearance only");
            a.PythonByLamp=true;
            Check(!a.PythonByLamp,"legacy appearance does not grant advanced actions");
            a.Receive(Signal("start",'1'),true,now);
            a.Receive(Signal("tool",'1',"gpt","selected","\"python\",\"rust\""),true,now);
            a.Flush();
            a=new Activity(dir,known);
            Check(a.CompanionDays==3 && a.ActiveDays("python")==2 && a.ActiveDays("rust")==1 && a.PythonStage==2,
                "rolling window drops an old day without reducing totals");
            Check(a.Import(new[]{Row(now,'1',"python","rust")},now)==0 && File.ReadAllText(backup)==old,
                "v3 restart does not re-migrate or replace backup");
            DateTime tomorrow=now.AddDays(1);
            a.Receive(Signal("start",'1'),true,tomorrow);
            a.Receive(Signal("tool",'1',"gpt","selected","\"python\",\"rust\""),true,tomorrow);
            Check(a.CompanionDays==3 && a.ActiveDays("python")==2 && a.Today(tomorrow)==0,
                "replayed prompt and write after midnight and restart");
            a.Clear();
            a.Flush();
            Check(a.PythonStage==0 && !a.LegacyPython && !File.Exists(file) && !File.Exists(backup),
                "clear removes growth data and automatic migration backup");

            a.Receive(Signal("model",'a'),true,now);
            a.Receive(Signal("wait",'a'),true,now);
            a.Receive(Signal("tool",'a',"gpt","selected","\"python\""),false,now);
            a.Receive(Signal("error",'a'),true,now);
            Check(a.CompanionDays==0 && a.ActiveDays("python")==0 && a.EndOrder(now)==0,
                "model status, waits, errors and disabled categories grant no growth");
            a.Receive(Signal("start",'b'),false,now);
            a.Receive(Signal("start",'c'),false,now);
            Check(a.CompanionDays==1 && a.PythonStage==0,"ordinary chat counts once with collection disabled");
            var credit = Row(now,'1',"python","docs");
            a.Import(new[]{credit,credit,Row(now,'2',"python")},now);
            Check(!a.LegacyPython && a.CompanionDays==1 && a.ActiveDays("python")==1 && a.PythonStage==1 && a.Books==1,
                "one day of multiple Python turns hatches the egg once");
            a.PinPython=true;
            a.PythonByLamp=true;
            Check(a.PinPython && !a.PythonByLamp,"position choice requires three real days");
            var later=now.AddDays(12);
            a.Import(new HistoryEntry[0],later);
            a.Flush();
            a=new Activity(dir,known);
            Check(a.RecentDays("python",later)==0 && a.Items(later).Length==0 && a.PinPython &&
                a.PythonStage==1 && a.CompanionDays==1,"sleep and pin across an empty week");
            var backfill=new[]{Row(later.AddDays(-3),'3',"python","rust"),Row(later.AddDays(-5),'4',"python","react")};
            Check(a.Import(backfill,later)==4 && a.Import(backfill.Reverse(),later)==0 &&
                a.PythonStage==2 && a.ActiveDays("python")==3 && a.RecentDays("python",later)==2 &&
                a.CompanionDays==3 && a.ActiveDays("react")==1 && a.Today(later)==0,"out-of-order growth and transition");
            a.PythonByLamp=true;
            a.Flush();
            a=new Activity(dir,known);
            Check(a.PythonByLamp && a.PinPython && a.PythonStage==2,"persistent location and pin");
            for(int i=0;i<4;i++) {
                DateTime day=later.AddDays(i*2);
                char id=(char)('5'+i);
                a.Receive(Signal("start",id),true,day);
                a.Receive(Signal("tool",id,"gpt","selected","\"docs\",\"python\""),true,day);
                a.Receive(Signal("tool",id,"gpt","selected","\"docs\",\"python\""),true,day);
                Check(!a.CanBookmark(day) && a.EndOrder(day)==0,"no decorative action during work");
                a.Receive(Signal("end",id),true,day);
                long order=a.EndOrder(day);
                a.Receive(Signal("end",id),true,day);
                Check(a.CompanionDays==4+i && a.ActiveDays("python")==4+i && a.Books==2+i && order>0 &&
                    a.EndOrder(day)==order && a.CanBookmark(day)==(i==3),"one finish and book per document turn");
            }
            var finish=later.AddDays(6);
            Check(a.PythonStage==3 && a.ActiveDays("python")==7 && a.RecentDays("python",finish)==4 &&
                !a.CanBookmark(finish.AddSeconds(3)) && a.EndOrder(finish.AddSeconds(3))==0,"permanent seventh-day action");
            a.Receive(Signal("wait",'9'),true,finish);
            Check(!a.CanBookmark(finish) && a.EndOrder(finish)==0,"permission request wins over bookmark");
            a.Receive(Signal("end",'9'),true,finish);
            Check(!a.CanBookmark(finish),"finishing without a document");
            a.Flush();
            a=new Activity(dir,known);
            a.Receive(Signal("tool",'8',"gpt","selected","\"docs\""),true,finish);
            a.Receive(Signal("end",'8'),true,finish);
            Check(!a.CanBookmark(finish) && a.Books==5,"replayed document cannot grant another bookmark");
            a.Receive(Signal("tool",'a',"gpt","selected","\"docs\""),true,finish.AddDays(12));
            a.Receive(Signal("end",'a'),true,finish.AddDays(12));
            Check(a.CanBookmark(finish.AddDays(12)) && a.RecentDays("python",finish.AddDays(12))==0,
                "a new document can call the sleeping companion");
            a.Clear();a.Flush();
            Check(a.CompanionDays==0 && a.ActiveDays("python")==0 && !a.PythonByLamp && !a.PinPython && !File.Exists(file),
                "reset totals, preferences and the active file");
            // Protect unreadable and future stores from the next hook.
            foreach (string bad in new[]{"{broken", "{}", "{\"version\":4,\"books\":27,\"days\":[]}",
                "{\"version\":3,\"books\":27,\"days\":[]}",
                "{\"version\":1,\"books\":-1,\"days\":[]}", "{\"version\":1,\"books\":27}",
                "{\"version\":1,\"books\":27,\"days\":[{}]}"}) {
                File.WriteAllText(file,bad);
                a=new Activity(dir,known);
                a.Receive(Signal("start"),true,now);
                a.Flush();
                Check(a.SaveFailed && File.ReadAllText(file)==bad,"preserve invalid or newer data on disk");
            }
        } finally { a.Flush(); }
    }
    static void Presence(string dir,DateTime t) {
        var a=new Activity(dir,known);
        try{
            a.Receive(Signal("start",'1'),true,t);
            a.Receive(Signal("tool",'1'),true,t.AddSeconds(2));
            Check(a.Phase(t.AddSeconds(4))=="tool","recent tool activity");
            Check(a.Phase(t.AddSeconds(5))=="idle","lost Stop must not leave typing visible");
            Check(a.Phase(t.AddMinutes(8))=="idle","no old activity after a long silence");
            a.Receive(Signal("model",'1',"gpt","observed"),true,t.AddSeconds(9));
            Check(a.Phase(t.AddSeconds(9))=="model"&&a.Phase(t.AddSeconds(12))=="idle",
                "one completed model request is a brief signal");
            a.Receive(Signal("tool",'1',"gpt","selected","\"docs\""),true,t.AddSeconds(16));
            Check(a.Today(t)==1&&a.Books==1&&a.Phase(t.AddSeconds(16))=="tool",
                "quiet time does not end or duplicate a real turn");
            a.Receive(Signal("start",'2'),true,t.AddSeconds(20));
            Check(a.Phase(t.AddSeconds(23))=="idle","unanswered submit stops animating");
            a.Receive(Signal("end",'2'),true,t.AddSeconds(24));
            Check(a.Phase(t.AddSeconds(24))=="end"&&a.Phase(t.AddSeconds(27))=="idle",
                "stale older activity cannot mask a newer end");
            a.Receive(Signal("end",'1'),true,t.AddSeconds(30));
            a.Receive(Signal("tool",'1',"gpt","selected","\"docs\""),true,t.AddSeconds(34));
            Check(a.Phase(t.AddSeconds(34))=="idle"&&a.Today(t)==2&&a.Books==1,
                "late tool must not revive a finished turn");
            a.Receive(Signal("error",'3'),true,t.AddSeconds(35));
            a.Receive(Signal("end",'3'),true,t.AddSeconds(36));
            a.Receive(Signal("model",'3',"gpt","observed"),true,t.AddSeconds(40));
            Check(a.Phase(t.AddSeconds(40))=="idle","Stop after an error still closes the turn");
            a.Receive(Signal("wait",'4'),true,t.AddMinutes(1));
            Check(a.Phase(t.AddMinutes(2))=="wait"&&a.Phase(t.AddMinutes(11))=="idle",
                "confirmation has a separate timeout");
        }finally{a.Clear();a.Flush();}
    }
    static int Main() {
        string dir = Path.Combine(Path.GetTempPath(), "SceneTable-activity-" + Guid.NewGuid().ToString("N"));
        string file = Path.Combine(dir, "activity.json");
        Directory.CreateDirectory(dir);
        var a = new Activity(dir, known);
        DateTime t = new DateTime(2026, 12, 31, 23, 58, 0);
        try {
            Presence(dir,t.Date.AddHours(8));
            Check(a.LastSeen == DateTime.MinValue && a.Phase(t) == "idle", "empty room");
            string start = Signal("start");
            foreach (string bad in new [] { null, "", "{}", "null", start + "x",
                start + new string(' ', 2048), start.Replace("}", ",\"private\":\"text\"}"),
                start.Replace("}", ",\"phase\":\"end\"}"), start.Replace("[]","[\"unknown\"]"),
                start.Replace("[]","[[]]"), start.Replace("[]","null"), start.Replace("[]","\"python\""),
                start.Replace("\"turn\"", "\"__type\""), start.Replace("\"phase\"","\"items\""),
                Signal("bad"), Signal("tool",'a',"gpt","unknown"), Signal("tool",'g'),
                Signal("tool",'a',"unknown","unknown","\"alien\""), Signal("start",'a',"gpt","observed","\"docs\"") })
                Check(!a.Receive(bad, true, t), "reject malformed event");
            Check(a.LastSeen == DateTime.MinValue && a.Today(t) == 0, "rejections have no side effects");

            Check(a.Receive(start, true, t) && a.Receive(start, true, t), "start");
            Check(a.Today(t) == 1 && a.LastSeen == t && a.Evidence(t) == "selected", "turn counted once");
            a.Receive(Signal("wait"), true, t);
            a.Receive(Signal("model",'1',"gpt","observed"), true, t);
            a.Receive(Signal("start",'2',"other"), true, t);
            Check(a.Phase(t) == "wait" && a.Evidence(t) == "observed" && a.Family(t) == "gpt", "wait precedence");
            string docs = Signal("tool",'1',"unknown","unknown","\"python\",\"docs\",\"docs\"");
            a.Receive(docs, false, t);
            Check(a.Books == 0 && a.Items(t).Length == 0, "disabled item recording");
            a.Receive(docs, true, t);
            a.Receive(docs, true, t);
            Check(a.Books == 1 && a.Items(t).SequenceEqual(new [] {"docs","python"}), "item order and dedup");
            a.Receive(Signal("end"), true, t);
            Check(a.Phase(t) == "start" && a.Family(t) == "other", "foreground returns to running turn");
            a.Receive(Signal("error",'2'), true, t);
            a.Receive(Signal("start",'2'), true, t);
            a.Receive(Signal("tool",'2',"unknown","unknown","\"rust\""), true, t);
            Check(a.Phase(t) == "error" && a.Items(t)[0] == "rust" && a.Today(t) == 2, "late result stays ended");
            a.Receive(Signal("model",'2',"gpt","observed"), true, t);
            Check(a.Phase(t) == "model" && a.Today(t) == 2, "successful model retry");
            a.Receive(Signal("end",'2'), true, t);
            a.Receive(Signal("model",'2',"gpt","observed"), true, t);
            Check(a.Phase(t) == "end", "late model result cannot reopen a stopped turn");
            Check(a.Phase(t.AddSeconds(4)) == "idle", "finish timeout");
            a.Receive(Signal("start",'0'), true, t);
            a.Receive(Signal("end",'0'), true, t);
            a.Receive(Signal("start",'0'), true, t);
            Check(a.Today(t) == 4 && a.Phase(t.AddMinutes(11)) == "idle", "legacy session reuse and inactivity");
            a.Flush();
            Check(!a.SaveFailed && File.Exists(file), "persisted progress");
            string raw = File.ReadAllText(file);
            Check(!raw.Contains("gpt") && !raw.Contains("turn\"") && !raw.Contains(new string('1',32)), "no model or turn in save");
            a = new Activity(dir, known);
            Check(a.Today(t) == 4 && a.Books == 1 && a.LastSeen == DateTime.MinValue && a.Phase(t) == "idle", "restore aggregate");
            var tomorrow = t.AddMinutes(3);
            Check(a.Today(tomorrow) == 0 && a.Items(tomorrow).Length == 3, "day rollover");
            a.Receive(Signal("tool",'3',"unknown","unknown","\"docs\",\"typescript\",\"react\""), true, tomorrow);
            Check(a.Today(tomorrow) == 1 && a.Books == 2 && a.Items(tomorrow).Length == 5, "unknown model adds items");
            Check(a.Items(t.AddDays(7)).SequenceEqual(new [] {"react","typescript","docs"}), "seven-day shelf");
            Check(a.Items(t.AddDays(8)).Length == 0 && a.Books == 2, "permanent books");
            for (int i=0; i<160; i++) {
                a.Receive(Signal("start",'0'), true, tomorrow);
                a.Receive(Signal("end",'0'), true, tomorrow);
            }
            a.Flush();
            a = new Activity(dir, known);
            Check(a.Today(tomorrow) == 161 && a.Today(t) == 4 && a.Books == 2, "coalesced writes");
            a.Clear();
            a.Flush();
            Check(a.Today(t) == 0 && a.LastSeen == DateTime.MinValue && !File.Exists(file), "clear");
            a.Receive(Signal("tool",'1',"gpt","selected","\"python\",\"docs\""),true,t);
            a.Receive(Signal("wait",'1'),true,t);
            var rows = new[] {
                Row(t.AddDays(-7),'3',"docs","rust"), Row(t.AddSeconds(1),'4',"docs","rust"),
                Row(t.AddDays(-6),'6',"react","docs"), Row(t.AddMinutes(-4),'5',"typescript","private-name"),
                Row(t.AddMinutes(-2),'1',"docs","python","rust","rust"), Row(t.AddMinutes(-1),'5',"typescript"),
                Row(t,'5',"unknown"), Row(t,'g',"docs"), null
            };
            Check(a.Import(rows,t)==4,"only valid new turn-item pairs");
            Check(a.Today(t)==1 && a.LastSeen==t && a.Phase(t)=="wait","history cannot fake a live turn");
            Check(a.Books==2 && a.Items(t).SequenceEqual(new[]{"docs","python","typescript","rust","react"}),"real-time priority");
            Check(a.Import(rows.Reverse(),t)==0 && a.Books==2,"reverse replay");
            a.Flush();
            raw=File.ReadAllText(file);
            Check(!raw.Contains("private-name") && !raw.Contains(new string('5',32)), "no original identifiers");
            a=new Activity(dir,known);
            Check(a.Import(rows,t)==0 && a.LastSeen==DateTime.MinValue && a.Today(t)==1 && a.Books==2,"restart and replay");
            a.Receive(Signal("tool",'6',"gpt","selected","\"docs\",\"react\""),true,t);
            Check(a.Books==2 && a.Items(t)[0]=="docs","late live duplicate");
            Check(a.Import(new[]{Row(tomorrow,'1',"docs","rust"),Row(tomorrow,'7',"docs")},tomorrow)==1,"cross-midnight dedup");
            Check(a.Books==3 && a.Today(tomorrow)==0 && !a.Items(tomorrow).Contains("react"),"books survive expiry");
            a.Clear();a.Flush();
            Check(a.Import(new[]{Row(t,'1',"docs")},t)==1 && a.Books==1,"clear also resets marks");
            a.Clear();a.Flush();
            int date=(int)(t.Ticks/TimeSpan.TicksPerDay);
            File.WriteAllText(file,"{\"version\":1,\"books\":8,\"days\":[{\"date\":"+date+",\"turns\":4,\"items\":[\"docs\"]}]}");
            a=new Activity(dir,known);
            Check(a.Import(new[]{Row(t,'1',"docs"),Row(t,'2',"docs")},t)==2 && a.Books==9 && a.Today(t)==4,"legacy shelf migration");
            for (int i=0;i<2;i++) {
                a.Receive(Signal("start",'0'),true,t);
                a.Receive(Signal("tool",'0',"gpt","selected","\"docs\""),true,t);
                a.Receive(Signal("end",'0'),true,t);
            }
            Check(a.Books==11,"session fallback must distinguish subsequent live turns");
            a.Flush();
            a.Clear();a.Flush();
            File.WriteAllText(file, "{broken");
            a = new Activity(dir, known);
            Check(a.Books == 0 && a.Items(t).Length == 0 && a.SaveFailed, "malformed data");
            Growth(dir,t);
            Console.WriteLine("Activity: live signals, history merge, privacy, replay, migration, permanent growth, actions and reset passed.");
            return 0;
        } catch (Exception e) {
            Console.Error.WriteLine(e.ToString());
            return 1;
        } finally {
            a.Flush();
            if (File.Exists(file)) File.Delete(file);
            File.Delete(Path.Combine(dir,"activity.before-v0.5.json"));
            Directory.Delete(dir);
        }
    }
}
