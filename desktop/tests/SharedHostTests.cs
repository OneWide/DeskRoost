using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

// One real subprocess holds two independent, synthetic rollouts. Reopening A
// changes only the open handle, not the log or the process identity.
internal static class SharedHostTests {
    static string Home(Guid id){
        return Path.Combine(Path.GetTempPath(),"Lighthouse-shared-"+id.ToString("N"));
    }
    static string Log(Guid id,string session){
        return Path.Combine(Home(id),"sessions","rollout-"+session+".jsonl");
    }
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static StreamWriter Open(Guid id,string session,bool reopen){
        return new StreamWriter(new FileStream(Log(id,session),reopen?FileMode.Append:FileMode.CreateNew,
            FileAccess.Write,FileShare.ReadWrite|FileShare.Delete),new UTF8Encoding(false)){AutoFlush=true};
    }
    static void Write(StreamWriter writer,string kind){
        writer.WriteLine("{\"timestamp\":\""+DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture)+
            "\",\"type\":\"event_msg\",\"payload\":{\"type\":\""+kind+"\",\"turn_id\":\"quiet\"}}");
    }
    static void Ready(string state){Console.WriteLine(state);Console.Out.Flush();}
    static int Hold(Guid id){
        using(var b=Open(id,"b",false)){
            using(var a=Open(id,"a",false)){
                Thread.Sleep(50);
                a.WriteLine("{\"type\":\"session_meta\",\"payload\":{\"id\":\"a\",\"source\":\"cli\"}}");
                b.WriteLine("{\"type\":\"session_meta\",\"payload\":{\"id\":\"b\",\"source\":\"cli\"}}");
                Write(a,"task_started");Write(b,"task_started");
                Ready("ready");
                if(Console.ReadLine()!="release-a")return 0;
            }
            Ready("released");
            if(Console.ReadLine()!="finish-b")return 0;
            Write(b,"task_complete");
            Ready("finished");
            if(Console.ReadLine()!="reopen-a")return 0;
            using(var a=Open(id,"a",true)){
                Ready("reopened");
                Console.ReadLine(); // Parent closes stdin after the last assertion.
            }
        }
        return 0;
    }
    static void Sync(Process child,string command,string expected){
        if(command!=null)child.StandardInput.WriteLine(command);
        var reply=child.StandardOutput.ReadLineAsync();
        Check(reply.Wait(6000)&&reply.Result==expected,"child did not reach "+expected);
    }
    static TurnEdge Next(TaskFeed feed,Activity activity,Process child,string kind,int timeout){
        var timer=Stopwatch.StartNew();
        do {
            Check(!child.HasExited&&!feed.Fault,"the shared host and task feed must stay alive");
            TurnEdge e;
            if(feed.Take(out e)){
                Check(e.Kind==kind,"expected "+kind+", got "+e.Kind);
                Check(activity.Observe(e,DateTime.Now,feed.Since),"activity rejected "+kind);
                return e;
            }
            Thread.Sleep(50);
        }while(timer.ElapsedMilliseconds<timeout);
        throw new Exception("timed out waiting for "+kind);
    }
    static void Match(TurnEdge e,string session){
        Check(e.Session==CodexHistory.Key(session,"") && e.Turn==CodexHistory.Key(session,"quiet"),
            "wrong session or turn for "+e.Kind);
    }
    static void Exercise(Guid id){
        var probe=new WindowsHostProbe("SharedHostTests");
        var activity=new Activity(Home(id),new[]{"docs"});
        var config=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--hold "+id.ToString("N")){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
        };
        using(var child=Process.Start(config)){
            try {
                Sync(child,null,"ready");
                foreach(var session in new[]{"a","b"}){
                    var owners=probe.Find(Log(id,session),DateTime.Now);
                    Check(owners!=null&&owners.Length==1&&owners[0].Id==child.Id,"shared owner missing for "+session);
                }
                using(var feed=new TaskFeed(Path.GetDirectoryName(Log(id,"a")),probe)){
                    var first=Next(feed,activity,child,"start",6000);
                    var second=Next(feed,activity,child,"start",6000);
                    bool aFirst=first.Session==CodexHistory.Key("a","");
                    Match(first,aFirst?"a":"b");Match(second,aFirst?"b":"a");
                    Check(activity.Phase(DateTime.Now)=="busy","both tasks should be active");

                    Sync(child,"release-a","released");
                    var timer=Stopwatch.StartNew();
                    Match(Next(feed,activity,child,"detached",15000),"a");
                    Check(activity.Phase(DateTime.Now)=="busy"&&activity.EndOrder(DateTime.Now)==0,
                        "A losing its handle must not end B or celebrate");
                    Console.WriteLine("Shared host: A detached after {0} ms while B stayed busy.",timer.ElapsedMilliseconds);

                    Sync(child,"finish-b","finished");
                    Match(Next(feed,activity,child,"end",5000),"b");
                    Check(activity.Phase(DateTime.Now)=="end","only B has a normal finish");
                    Thread.Sleep(3200);
                    Check(activity.Phase(DateTime.Now)!="busy" && activity.EndOrder(DateTime.Now)==0,
                        "A must not keep the room busy after B finishes");

                    Sync(child,"reopen-a","reopened");
                    timer.Restart();
                    Match(Next(feed,activity,child,"attached",15000),"a");
                    Check(activity.Phase(DateTime.Now)=="busy" && !child.HasExited,
                        "the original host reclaiming A must restore only that turn");
                    Check(activity.Today(DateTime.Now)==0&&activity.Books==0&&activity.CompanionDays==0&&
                        activity.Items(DateTime.Now).Length==0&&activity.LastSeen==DateTime.MinValue,
                        "file ownership transitions must not create hooks, work credits or growth");
                    Console.WriteLine("Shared host: B finished and A reattached after {0} ms with no extra growth.",timer.ElapsedMilliseconds);
                }
            }finally{
                if(!child.HasExited)child.StandardInput.Close();
                activity.Flush();
                Check(child.WaitForExit(4000)&&child.ExitCode==0,"shared test process did not exit cleanly");
            }
        }
    }
    static int Main(string[] args){
        try{
            if(args.Length==2&&args[0]=="--hold")return Hold(Guid.ParseExact(args[1],"N"));
            var id=Guid.NewGuid();
            var dir=Path.GetDirectoryName(Log(id,"a"));
            Directory.CreateDirectory(dir);
            try{Exercise(id);}
            finally{
                File.Delete(Log(id,"a"));File.Delete(Log(id,"b"));Directory.Delete(dir);
                File.Delete(Path.Combine(Home(id),"activity.json"));Directory.Delete(Home(id));
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
