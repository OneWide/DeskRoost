using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

// Both parent and child are HostExitTests.exe. Only the child owns the
// synthetic log, so a process-name-only fallback would leave the room busy.
internal static class HostExitTests {
    const string HostName="HostExitTests";
    static string Home(Guid id) {
        return Path.Combine(Path.GetTempPath(),"Lighthouse-host-"+id.ToString("N"));
    }
    static string Log(Guid id) {
        return Path.Combine(Home(id),"sessions","rollout-fixture.jsonl");
    }
    static void Check(bool ok,string message) {
        if(!ok)throw new Exception(message);
    }
    static int Hold(Guid id) {
        using(var stream=new FileStream(Log(id),FileMode.CreateNew,FileAccess.Write,FileShare.ReadWrite|FileShare.Delete))
        using(var writer=new StreamWriter(stream,new UTF8Encoding(false))) {
            Thread.Sleep(50); // Keep the event later than process creation even on coarse clocks.
            DateTime at=DateTime.UtcNow;
            writer.WriteLine("{\"type\":\"session_meta\",\"payload\":{\"id\":\"host-fixture\",\"source\":\"cli\"}}");
            writer.WriteLine("{\"timestamp\":\""+at.ToString("o",CultureInfo.InvariantCulture)+
                "\",\"type\":\"event_msg\",\"payload\":{\"type\":\"task_started\",\"turn_id\":\"quiet\"}}");
            writer.Flush();
            Console.WriteLine(at.Ticks.ToString(CultureInfo.InvariantCulture));
            Console.Out.Flush();
            Console.ReadLine(); // EOF when the parent closes stdin. No terminal record.
        }
        return 0;
    }
    static void Pump(TaskFeed feed,Activity a) {
        TurnEdge edge;
        while(feed.Take(out edge)) {
            a.Observe(edge,DateTime.Now,feed.Since);
            Check(a.EndOrder(DateTime.Now)==0,"host exit must not trigger a completion animation");
        }
    }
    static void NoCredit(Activity a) {
        Check(a.Today(DateTime.Now)==0 && a.CompanionDays==0 && a.Books==0 &&
            a.Items(DateTime.Now).Length==0 && a.LastSeen==DateTime.MinValue,
            "host checks must not simulate a submission, hook or file write");
    }
    static void Exercise(Guid id) {
        string dir=Path.GetDirectoryName(Log(id));
        var probe=new WindowsHostProbe(HostName);
        var a=new Activity(Home(id),new[]{"docs"});
        var config=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--hold "+id.ToString("N")){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
        };
        using(var child=Process.Start(config)) {
            try{
                var ready=child.StandardOutput.ReadLineAsync();
                Check(ready.Wait(6000)&&ready.Result!=null,"synthetic host did not open the log");
                var started=new DateTime(long.Parse(ready.Result,CultureInfo.InvariantCulture),DateTimeKind.Utc).ToLocalTime();
                var owners=probe.Find(Log(id),started);
                Check(owners!=null&&owners.Length==1&&owners[0].Id==child.Id,"file owner must match only the child");
                var stale=owners[0];
                stale.Created--;
                Check(probe.Alive(stale)==false,"a reused PID cannot keep an old task alive");
                var newer=probe.Find(Log(id),child.StartTime.AddSeconds(-2));
                Check(newer!=null&&newer.Length==0,"a newly opened app cannot claim an old orphan");
                using(var feed=new TaskFeed(dir,probe)){
                    var timer=Stopwatch.StartNew();
                    do {
                        Thread.Sleep(50);Pump(feed,a);
                    }while(a.Phase(DateTime.Now)!="busy"&&timer.ElapsedMilliseconds<5000);
                    Check(!feed.Fault&&a.Phase(DateTime.Now)=="busy","live owner must recover the active task");
                    Thread.Sleep(1250);Pump(feed,a);
                    Check(a.Phase(DateTime.Now)=="busy","live owner with no hook activity");
                    child.StandardInput.Close();
                    Check(child.WaitForExit(4000)&&child.ExitCode==0,"synthetic host did not exit normally");
                    timer.Restart();
                    do {
                        Thread.Sleep(50);Pump(feed,a);
                    }while(a.LastTaskSignal!="lost"&&timer.ElapsedMilliseconds<9000);
                    Check(!feed.Fault&&a.LastTaskSignal=="lost"&&a.Phase(DateTime.Now)=="idle",
                        "unfinished task remained busy after its owner exited");
                    Check(timer.ElapsedMilliseconds>=2200,"host exit skipped the final-record grace period");
                    Console.WriteLine("Host exit: idle after {0} ms while same-name parent remains alive.",timer.ElapsedMilliseconds);
                }
                NoCredit(a);
                owners=probe.Find(Log(id),started);
                Check(owners!=null&&owners.Length==0,"same-name parent was mistaken for the former owner");
                // A fresh Activity has no memory of the earlier lost event.
                var restored=new Activity(Home(id),new[]{"docs"});
                using(var feed=new TaskFeed(dir,probe)){
                    var timer=Stopwatch.StartNew();
                    while(timer.ElapsedMilliseconds<1800){
                        Thread.Sleep(50);Pump(feed,restored);
                        Check(!feed.Fault&&restored.Phase(DateTime.Now)=="idle","restart revived orphaned task");
                    }
                }
                NoCredit(restored);
                Console.WriteLine("Host exit: cold orphan recovery, no completion and no growth passed.");
            }finally{
                if(!child.HasExited){child.StandardInput.Close();child.WaitForExit(4000);}
                a.Flush();
            }
        }
    }
    static int Main(string[] args) {
        try {
            if(args.Length==2&&args[0]=="--hold")return Hold(Guid.ParseExact(args[1],"N"));
            var id=Guid.NewGuid();
            string dir=Path.GetDirectoryName(Log(id));
            Directory.CreateDirectory(dir);
            try{Exercise(id);}
            finally{
                File.Delete(Log(id));Directory.Delete(dir);
                File.Delete(Path.Combine(Home(id),"activity.json"));Directory.Delete(Home(id));
            }
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
