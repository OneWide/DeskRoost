using System;
using System.IO;

// Synthetic local-clock events only. No pipe, filesystem watcher or Codex logs.
internal static class PresenceTests {
    static readonly DateTime Since = new DateTime(2027, 1, 7, 12, 0, 0, DateTimeKind.Local);
    static DateTime At(int second) { return Since.AddSeconds(second); }
    static string Turn(int n) { return "1" + n.ToString("x31"); }
    static void Check(bool ok, string reason) {
        if (!ok) throw new Exception(reason);
    }
    static void Phase(Activity a, int second, string expected, string reason) {
        string actual = a.Phase(At(second));
        Check(actual == expected, reason + " at " + second + "s, expected " + expected + ", got " + actual);
    }
    static void Log(Activity a, string kind, int turn, int when, int session=1, int? readAt=null) {
        a.Observe(new TurnEdge {
            Session = "0" + session.ToString("x31"), Turn = Turn(turn), Kind = kind, At = At(when)
        }, At(readAt ?? when), Since);
    }
    static void Hook(Activity a, string phase, int turn, int when, bool document=false) {
        string message = "{\"turn\":\"" + Turn(turn) + "\",\"phase\":\"" + phase +
            "\",\"family\":\"gpt\",\"evidence\":\"" + (phase == "model" ? "observed" : "selected") +
            "\",\"items\":[" + (document ? "\"docs\"" : "") + "]}";
        Check(a.Receive(message, true, At(when)), "invalid synthetic hook");
    }
    static void Uncredited(Activity a) {
        Check(a.Today(Since)==0 && a.CompanionDays==0 && a.Books==0 && a.Items(Since).Length==0,
            "observing task state must not generate work or growth");
    }
    static void LogOnly(Activity a) {
        Log(a,"start",1,1);
        Phase(a,5,"busy","no hooks during long thinking");
        Phase(a,901,"busy","no hooks during a long command");
        Check(a.EndOrder(At(901))==0,"silence must not trigger completion");
        Log(a,"end",1,902);
        Phase(a,902,"end","explicit completion");
        long order=a.EndOrder(At(902));
        Log(a,"end",1,902,readAt:903);
        Check(order>0 && a.EndOrder(At(903))==order,"duplicate completion must not restart animation");
        Phase(a,906,"idle","completion expires");
        Log(a,"start",1,1,readAt:907);
        Phase(a,912,"idle","replayed start must not revive a finished task");
        Uncredited(a);
    }
    static void Recovery(Activity a) {
        Log(a,"start",1,-80,readAt:0);
        Log(a,"end",1,-1,readAt:0);
        Phase(a,0,"idle","completed history is silent even when a second old");
        Check(a.EndOrder(At(0))==0,"no historical celebration");
        Log(a,"start",2,-100,session:2,readAt:0);
        Phase(a,5,"busy","recover an in-flight task");
        Log(a,"abort",2,8,session:2);
        string phase=a.Phase(At(8));
        Check((phase=="idle" || phase=="abort") && a.EndOrder(At(8))==0,
            "interruption must not award a finish animation");
        Phase(a,12,"idle","aborted task stays closed");
        Log(a,"start",3,14);
        Phase(a,24,"busy","new work after recovery");
        a.ForgetTasks();
        Phase(a,25,"idle","disabling observation releases active tasks");
        Uncredited(a);
    }
    static void Concurrent(Activity a) {
        Log(a,"start",1,1);
        Log(a,"start",2,30); // Missing completion for the previous task in this session.
        Log(a,"end",1,29,readAt:36);
        Phase(a,37,"busy","late completion for superseded turn cannot close its successor");
        Log(a,"end",2,40);
        Phase(a,44,"idle","superseded turn never resurfaces");
        Log(a,"start",3,45);
        Log(a,"start",4,50,session:2);
        Log(a,"end",4,60,session:2);
        Phase(a,60,"busy","an independent session is still working");
        Check(a.EndOrder(At(60))==0,"no celebration over another active task");
        Log(a,"end",3,70);
        Phase(a,70,"end","last active session completes");
        Phase(a,74,"idle","both sessions finished");
        Log(a,"start",5,80);
        Log(a,"start",6,90);
        Log(a,"end",6,100);
        Phase(a,105,"idle","a missing older end must not leave the session busy forever");
        Log(a,"start",7,110);
        Log(a,"start",8,111,session:2);
        string key="0"+1.ToString("x31");
        a.Observe(new TurnEdge{Session=key,Turn=key,Kind="abort",At=At(112)},At(112),Since);
        Phase(a,116,"busy","legacy abort cannot affect another session");
        Log(a,"end",8,117,session:2);
        Phase(a,121,"idle","session-only abort releases the correct task");
        Uncredited(a);
    }
    static void Mixed(Activity a) {
        Log(a,"start",1,1);
        Hook(a,"start",1,2);
        Hook(a,"tool",1,3,true);
        Phase(a,4,"tool","foreground tool pulse");
        Phase(a,7,"busy","tool pulse expires into the running task");
        Hook(a,"model",1,9);
        Phase(a,10,"model","model pulse");
        Phase(a,13,"busy","model return is not a task end");
        Hook(a,"wait",1,15);
        Phase(a,30,"wait","permission request has priority");
        Phase(a,620,"busy","a timed-out confirmation is not completion");
        Hook(a,"tool",1,630,true);
        Log(a,"end",1,640);
        long order=a.EndOrder(At(640));
        Hook(a,"end",1,641);
        Check(order>0 && a.EndOrder(At(641))==order,"late Stop cannot duplicate completion");
        Hook(a,"tool",1,650,true);
        Phase(a,650,"idle","late hook cannot restart a completed task");
        Check(a.Today(Since)==1 && a.CompanionDays==1 && a.Books==1 && a.ActiveDays("docs")==1,
            "log first and hook second must credit exactly one real turn");

        Hook(a,"start",2,660);
        Log(a,"start",2,659,readAt:661);
        Phase(a,670,"busy","delayed log establishes ongoing work");
        Hook(a,"end",2,680);
        order=a.EndOrder(At(680));
        Log(a,"end",2,680,readAt:681);
        Check(order>0 && a.EndOrder(At(681))==order,"late log cannot duplicate Stop");
        Phase(a,684,"idle","late log does not extend the finish");
        Check(a.Today(Since)==2 && a.CompanionDays==1 && a.Books==1,"hook first must not double count");
        Log(a,"start",3,700);
        Hook(a,"error",3,701);
        Phase(a,705,"busy","a failed model attempt is not a task completion");
        Hook(a,"model",3,709);
        Phase(a,715,"busy","automatic retry keeps the same task");
        Log(a,"end",3,720);
        Phase(a,724,"idle","recovered task completes normally");
    }
    static void LostHost(Activity a) {
        // A recovered task can lose its host before any hook arrives.
        Log(a,"start",1,-70,readAt:0);
        Phase(a,1,"busy","recovered active task");
        Log(a,"lost",1,2);
        Phase(a,2,"idle","confirmed exit is silent immediately");
        Check(a.EndOrder(At(2))==0 && !a.CanBookmark(At(2)),"host exit is not a successful finish");
        Log(a,"lost",1,2,readAt:3);
        Log(a,"start",1,-70,readAt:4);
        Log(a,"end",1,5);
        Phase(a,5,"idle","replayed records cannot revive an exited host");
        Hook(a,"start",1,6);
        Hook(a,"tool",1,7,true);
        Hook(a,"wait",1,8);
        Phase(a,8,"idle","late hooks cannot revive the lost turn");
        Hook(a,"end",1,9);
        Phase(a,9,"idle","late Stop cannot celebrate a lost turn");
        Uncredited(a);
        Log(a,"start",2,10);
        Hook(a,"start",2,11);
        Hook(a,"wait",2,12);
        Phase(a,15,"wait","new work can request confirmation");
        Log(a,"lost",2,16);
        Phase(a,16,"idle","host exit clears a pending permission request");
        Hook(a,"tool",2,17,true);
        Check(a.Today(Since)==1 && a.CompanionDays==1 && a.Books==0 && a.ActiveDays("docs")==0,
            "preserve the real submission without crediting a post-exit write");
    }
    static void LostScope(Activity a) {
        Log(a,"start",1,10);
        Log(a,"lost",1,9,readAt:11);
        Phase(a,12,"busy","exit predating the task is stale");
        Log(a,"lost",1,13,session:2);
        Log(a,"lost",2,14);
        Phase(a,15,"busy","host exit requires exact session and turn");
        Log(a,"start",2,16);
        Log(a,"lost",1,17);
        Phase(a,18,"busy","old host exit must not close the replacement turn");
        Log(a,"start",3,19,session:2);
        Log(a,"lost",2,20);
        Phase(a,21,"busy","an independent host is still working");
        Log(a,"lost",3,22,session:2);
        Phase(a,22,"idle","both hosts have exited");
        Log(a,"start",4,25);
        Log(a,"lost",4,25);
        Phase(a,25,"idle","exit at the same timestamp as start is valid");
        Uncredited(a);
    }
    static void TerminalWins(Activity a) {
        Log(a,"start",1,1);
        Log(a,"end",1,10);
        long order=a.EndOrder(At(10));
        Log(a,"lost",1,11);
        Check(order>0 && a.EndOrder(At(11))==order,"a normal completion wins over an exit notification");
        Phase(a,13,"idle","late exit must not extend the original finish");
        Log(a,"start",2,20);
        Log(a,"abort",2,21);
        string interrupted=a.Phase(At(21));
        Log(a,"lost",2,22);
        Phase(a,22,interrupted,"an explicit abort wins over an exit notification");
        Check(a.EndOrder(At(22))==0,"an abort must not become a successful finish");
        Uncredited(a);
        Log(a,"start",3,30);
        Hook(a,"end",3,31);
        order=a.EndOrder(At(31));
        Log(a,"lost",3,32);
        Check(order>0 && a.EndOrder(At(32))==order,"a hook Stop wins over an exit notification");
        Phase(a,34,"idle","no second finish after Stop");
    }
    sealed class SimulatedProbe : IHostProbe {
        internal bool? Live=true;
        internal bool? Held=true;
        public bool? Holds(string path,HostStamp[] original){return Held;}
        internal int Lookups;
        public HostStamp[] Find(string path,DateTime startedAt){
            Lookups++;
            return new[]{new HostStamp{Id=40,Created=123}};
        }
        public bool? Alive(HostStamp stamp){
            Check(stamp.Id==40 && stamp.Created==123,"recheck the original process instance");
            return Live;
        }
    }
    static void GracePeriod(Activity a) {
        var probe=new SimulatedProbe();
        int lost=0;
        var tracker=new TaskHosts(probe,Since,e=>{
            if(e.Kind=="lost")lost++;
            a.Observe(e,e.At,Since);
        });
        string session="0"+1.ToString("x31");
        tracker.Observe("first",new TurnEdge{Kind="start",Session=session,Turn=Turn(1),At=At(0)},At(0),0);
        probe.Live=false;
        tracker.Poll(At(1),1000);
        probe.Live=null;
        tracker.Poll(At(2),2000);
        tracker.Poll(At(12),12000);
        Phase(a,12,"busy","a denied or uncertain probe must not terminate work");
        probe.Live=true;
        tracker.Poll(At(22),22000);
        Check(lost==0 && probe.Lookups==1,"a pinned owner is not rebound");
        probe.Live=false;
        tracker.Poll(At(23),23000);
        tracker.Poll(At(25),25000);
        tracker.Observe("first",new TurnEdge{Kind="end",Session=session,Turn=Turn(1),At=At(25)},At(25),25000);
        tracker.Poll(At(26),26000);
        Phase(a,26,"end","a real finish during the grace period wins");
        Check(lost==0,"completed watches must be discarded");
        Uncredited(a);
    }
    static void SharedProcess(Activity a){
        var probe=new SimulatedProbe();
        var tracker=new TaskHosts(probe,Since,e=>a.Observe(e,e.At,Since));
        string session="0"+1.ToString("x31");
        tracker.Observe("one",new TurnEdge{Kind="start",Session=session,Turn=Turn(1),At=At(0)},At(0),0);
        probe.Held=false;
        tracker.Poll(At(2),2000);
        tracker.Poll(At(4),4000);
        Phase(a,4,"busy","two transient misses are not evidence of detachment");
        probe.Held=null;
        tracker.Poll(At(6),6000);
        probe.Held=false;
        tracker.Poll(At(8),8000);
        tracker.Poll(At(10),10000);
        Phase(a,10,"busy","uncertain query resets the absence streak");
        tracker.Poll(At(12),12000);
        Phase(a,12,"idle","released session is excluded from busy");
        Check(a.TaskRows(At(12)).Length==1&&a.TaskRows(At(12))[0].Detached&&a.EndOrder(At(12))==0,"keep uncertain without completion");
        probe.Held=true;
        tracker.Poll(At(14),14000);
        Phase(a,14,"busy","reattach without generating a new submission");
        Log(a,"start",2,15,session:2);
        Log(a,"detached",1,16);
        Phase(a,16,"busy","one detached conversation cannot end a second");
        Log(a,"end",1,17);
        Log(a,"attached",1,18);
        Log(a,"end",2,19,session:2);
        Phase(a,23,"idle","cannot reactivate after a terminal record");
        Uncredited(a);
    }
    static void ManualDisplay(Activity a){
        Log(a,"start",1,1);
        Log(a,"start",2,2,session:2);
        a.MuteTurn(Turn(1),true);
        Phase(a,3,"busy","per-turn hide must leave the other session visible");
        Log(a,"end",2,4,session:2);
        Phase(a,8,"idle","a hidden task must not reappear on its own");
        Hook(a,"tool",1,9,true);
        Phase(a,9,"idle","a hidden task stays hidden during a hook");
        Check(a.Books==1 && a.TaskRows(At(9))[0].Muted,"hiding the display preserves actual work");
        a.MuteTurn(Turn(1),false);
        Phase(a,13,"busy","manual restore");
        a.MuteTurn(Turn(1),true);
        Log(a,"start",3,14);
        Phase(a,18,"busy","hiding a turn does not hide the next turn");
        Check(a.TaskRows(At(18)).Length==1&&!a.TaskRows(At(18))[0].Muted,"new turn shown normally");
    }
    static void Run(Action<Activity> test) {
        string dir=Path.Combine(Path.GetTempPath(),"Lighthouse-presence-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var a=new Activity(dir,new[]{"docs","python"});
        try { test(a); }
        finally {
            a.Flush();
            File.Delete(Path.Combine(dir,"activity.json"));
            Directory.Delete(dir);
        }
    }
    static int Main() {
        try {
            Run(LogOnly); Run(Recovery); Run(Concurrent); Run(Mixed);
            Run(LostHost); Run(LostScope); Run(TerminalWins); Run(GracePeriod);
            Run(SharedProcess);Run(ManualDisplay);
            Console.WriteLine("Presence: quiet tasks, recovery, interruption, concurrency, hook ordering and host exits passed.");
            return 0;
        } catch(Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
