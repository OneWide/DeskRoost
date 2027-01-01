using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Each scenario runs on an injected clock, synthetic presence writer and
// synthetic summary dictionary. No real database, process or profile is used.
internal static class AntigravityFeedTests {
    const string A="11111111-2222-4333-8444-555555555551";
    const string B="11111111-2222-4333-8444-555555555552";
    const string Agent="antigravity";
    const string Prefix="CASCADE_RUN_STATUS_";
    static readonly DateTime Since=DateTime.Today.AddHours(12);
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
    static DateTime At(long ms){return Since.AddMilliseconds(ms);}
    static void Check(bool ok,string test){if(!ok)throw new Exception(test);}
    sealed class FakeProbe:IHostProbe {
        internal bool? Live=true,Held=true;
        public HostStamp[] Find(string path,DateTime startedAt){
            Check(path.EndsWith(".lock"),"presence lock");
            return new[]{new HostStamp{Id=42,Created=123}};
        }
        public bool? Alive(HostStamp stamp){return Live;}
        public bool? Holds(string path,HostStamp[] original){return Held;}
    }
    sealed class Fixture:IDisposable {
        internal readonly Dictionary<string,AgStatus> Rows=new Dictionary<string,AgStatus>(StringComparer.OrdinalIgnoreCase);
        internal readonly FakeProbe Probe=new FakeProbe();
        internal readonly List<AgentNotice> Notices=new List<AgentNotice>();
        internal readonly string Root=Path.Combine(Path.GetTempPath(),"SceneTable-ag-feed-"+Guid.NewGuid().ToString("N"));
        internal readonly AntigravityMonitor Monitor;
        internal readonly Activity Stats;
        internal bool Offline;
        internal string Sender {get{return Path.Combine(Root,"language_server.log");}}
        DateTime now;
        internal Fixture(){
            Directory.CreateDirectory(Path.Combine(Root,"brain"));
            Stats=new Activity(Root,new[]{"python","docs","markdown"});
            Monitor=new AntigravityMonitor(Root,Since,notice=>{
                Notices.Add(notice);
                if(notice.Edge!=null){
                    Check(notice.Edge.Agent==Agent,"preserve source on every edge");
                    Stats.Observe(notice.Edge,now,Since);
                }else{
                    Check(notice.Credit.Agent==Agent,"preserve credit source");
                    Stats.Credit(notice.Credit,now,true);
                }
            },Probe,file=>Offline?null:Rows,Sender);
        }
        internal AgStatus Index(string id,string status,long step,int start){
            return Rows[id]=new AgStatus{Id=id,Status=Prefix+status,LastUserStep=step,
                LastUserAt=At(start),Modified=At(start)};
        }
        internal string Log(string id){
            string dir=Path.Combine(Root,"brain",id,".system_generated","logs");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir,"transcript.jsonl");
        }
        internal void Poll(int ms,string phase=null){
            now=At(ms);Monitor.Poll(now,ms,CancellationToken.None);
            string actual=Stats.Phase(now,Agent);
            if(phase!=null)Check(actual==phase,"at "+ms+"ms expected "+phase+" got "+actual);
        }
        internal int Count(string kind){
            return Notices.Count(x=>x.Edge!=null&&x.Edge.Kind==kind);
        }
        internal int Credits(){return Notices.Count(x=>x.Credit!=null);}
        public void Dispose(){
            Stats.Flush();
            File.Delete(Sender);
            File.Delete(Path.Combine(Root,"activity.json"));
            foreach(var id in new[]{A,B}){
                string folder=Path.Combine(Root,"brain",id);
                if(!Directory.Exists(folder))continue;
                File.Delete(Log(id));
                Directory.Delete(Path.Combine(folder,".system_generated","logs"));
                Directory.Delete(Path.Combine(folder,".system_generated"));
                Directory.Delete(folder);
            }
            Directory.Delete(Path.Combine(Root,"brain"));
            Directory.Delete(Root);
        }
    }
    static string Line(int step,int ms,string type,string status="DONE",object[] calls=null){
        return new JavaScriptSerializer().Serialize(new{step_index=step,created_at=At(ms).ToUniversalTime().ToString("o"),
            type=type,status=status,source=type=="USER_INPUT"?"USER_EXPLICIT":"MODEL",tool_calls=calls})+"\n";
    }
    static void Boundaries(){
        using(var f=new Fixture()){
            var s=f.Index(A,"IDLE",5,-10000);
            File.WriteAllText(f.Log(A),Line(5,-10000,"USER_INPUT"),Utf8);
            f.Index(B,"RUNNING",0,0).Child=true;
            File.WriteAllText(f.Log(B),Line(0,0,"USER_INPUT"),Utf8);
            f.Poll(0,"idle");
            Check(f.Notices.Count==0,"cold finished task and child stay silent");
            s.Status=Prefix+"RUNNING";
            f.Poll(100,"busy");
            s.Status=Prefix+"WAITING_FOR_APPROVAL";f.Poll(500,"wait");f.Poll(700,"wait");
            s.Status=Prefix+"STREAMING";f.Poll(1000,"busy");
            s.Status=Prefix+"IDLE";s.NotFullyIdle=true;
            f.Poll(2000,"busy");f.Poll(7000,"busy");
            s.NotFullyIdle=false;s.Modified=At(7000);
            f.Poll(7100,"busy");f.Poll(8000,"busy");
            s.Status=Prefix+"RUNNING";f.Poll(8100,"busy");
            s.Status=Prefix+"IDLE";f.Poll(8500,"busy");f.Poll(9699,"busy");f.Poll(9700,"end");
            f.Poll(14000,"idle");
            Check(f.Count("end")==1&&f.Count("wait")==1&&f.Credits()==0&&f.Stats.Today(Since)==0,
                "only one stable idle edge and no index-only growth");
        }
    }
    static void Replay(){
        using(var f=new Fixture()){
            var s=f.Index(A,"IDLE",20,-30000);
            string log=f.Log(A);
            string input=Line(22,1000,"USER_INPUT")+Line(23,1000,"PLANNER_RESPONSE","DONE",
                new object[]{new{name="write_file",args=new{Path="synthetic.md"}}})+Line(24,1000,"GENERIC");
            File.WriteAllText(log,input,Utf8);
            f.Poll(1100);f.Poll(4500,"busy");
            Check(f.Count("end")==0&&f.Credits()==2,"stale idle cannot finish a newer prompt");
            s.LastUserStep=22;s.LastUserAt=At(1000);s.Modified=At(900);f.Poll(4600,"busy");
            s.Status=Prefix+"RUNNING";f.Poll(4700,"busy");
            File.WriteAllText(log,input,Utf8);
            File.SetLastWriteTimeUtc(log,DateTime.UtcNow.AddMinutes(-2));
            f.Poll(4900,"busy");
            Check(f.Credits()==2&&f.Count("start")==1&&f.Stats.Books==1&&f.Stats.Today(Since)==1,
                "rewritten transcript must not replay growth");
            f.Offline=true;f.Poll(5000,"busy");f.Poll(10999,"busy");
            Check(f.Monitor.Unavailable,"missing index marked unavailable");
            f.Poll(11000,"idle");
            Check(f.Count("detached")==1&&f.Count("end")==0,"unknown is distinct from success");
            f.Offline=false;f.Poll(12000,"busy");
            Check(f.Count("attached")==1&&!f.Monitor.Unavailable,"matched index restores activity");
            s.Killed=true;f.Poll(12500,"abort");f.Poll(16000,"idle");
            Check(f.Count("abort")==1&&f.Count("end")==0,"killed writer cannot celebrate");
        }
    }
    static void Hosts(){
        using(var f=new Fixture()){
            var status=f.Index(A,"RUNNING",11,-10000);
            f.Poll(0,"busy");
            f.Probe.Held=false;f.Poll(2000,"busy");f.Poll(4000,"busy");f.Poll(6000,"idle");
            f.Probe.Held=true;f.Poll(8000,"busy");
            Check(f.Count("detached")==1&&f.Count("attached")==1,"presence loss and recovery");
            f.Probe.Live=false;f.Poll(9000,"busy");f.Poll(11000,"busy");f.Poll(12000,"idle");
            status.Status=Prefix+"IDLE";status.Modified=At(13000);
            f.Poll(13000,"idle");f.Poll(15000,"idle");
            Check(f.Count("lost")==1&&f.Count("end")==0&&f.Credits()==0,"dead host never awards progress");
        }
    }
    static void LaggingTranscript(){
        using(var f=new Fixture()){
            File.WriteAllText(f.Log(A),Line(20,1000,"USER_INPUT"),Utf8);
            var s=f.Index(A,"RUNNING",20,1000);
            f.Poll(1100);
            s.LastUserAt=At(2145);s.LastUserStep=24;
            f.Poll(2200);
            s.Modified=At(4200);s.Status=Prefix+"IDLE";
            f.Poll(4200);f.Poll(5400,"end");f.Poll(9400,"idle");
            Check(f.Count("start")==2&&f.Count("end")==1&&f.Credits()==1,"older transcript must not resurrect a retired turn");
            File.AppendAllText(f.Log(A),Line(24,2000,"USER_INPUT"),Utf8);
            f.Poll(10200,"idle");
            Check(f.Count("start")==2&&f.Credits()==2,"late transcript earns credit without restarting work");
        }
    }
    static void SeparateDisconnects(){
        using(var f=new Fixture()){
            f.Index(A,"RUNNING",8,-10000);
            f.Poll(0,"busy");
            f.Probe.Held=false;f.Offline=true;f.Poll(1000);f.Poll(2000);f.Poll(4000);f.Poll(6000,"idle");f.Poll(7000,"idle");
            f.Offline=false;f.Poll(8000,"idle");
            Check(f.Count("attached")==0,"an available summary must not override a released lock");
            f.Probe.Held=true;f.Poll(10000,"busy");
            Check(f.Count("attached")==1,"both connection checks restored");
        }
    }
    static void Failure(string type,string status,string terminal){
        using(var f=new Fixture()){
            var s=f.Index(A,"RUNNING",7,1000);
            f.Poll(1000);
            File.WriteAllText(f.Log(A),Line(7,1000,"USER_INPUT")+Line(8,2000,type,status),Utf8);
            f.Poll(2000);
            s.Status=Prefix+"IDLE";s.Modified=At(3000);
            f.Poll(3000);f.Poll(4200,terminal);f.Poll(8000,"idle");
            Check(f.Count("start")==1&&f.Count(terminal)==1&&f.Count("end")==0&&f.Credits()==1,
                "index precedes transcript with "+terminal);
        }
    }
    static string Hint(string id,int ms){
        return "ERROR: logging before google.Init: I"+At(ms).ToString("MMdd HH:mm:ss.ffffff",System.Globalization.CultureInfo.InvariantCulture)+
            "    5360 agentbrowser.go:817] Recorded user message sender window \""+B+
            "\" for root_conversation_id=\""+id+"\"\r\n";
    }
    static void EarlySubmit(){
        using(var f=new Fixture()){
            f.Index(A,"IDLE",188,-20000);
            var marker=Hint(A,1154);
            File.WriteAllText(f.Sender,Hint(A,-3000)+"unrelated "+marker+marker.TrimEnd(),Utf8);
            f.Poll(1200,"idle");
            File.AppendAllText(f.Sender,"\n",Utf8);
            f.Poll(1350,"start");
            f.Offline=true;
            File.AppendAllText(f.Sender,marker,Utf8);
            f.Poll(3700,"start");f.Poll(10800,"busy");
            Check(f.Count("start")==1&&f.Credits()==0,"one prompt from a complete, fresh, matching desktop record");
            File.WriteAllText(f.Log(A),Line(203,1000,"USER_INPUT"),Utf8);
            f.Poll(11800,"busy");f.Poll(19000,"busy");
            Check(f.Stats.TaskRows(At(19000)).Length==1&&f.Credits()==1,"real input takes over pending turn despite unavailable index");
            f.Offline=false;
            var s=f.Index(A,"BUSY",203,1182);
            f.Poll(20000,"busy");
            s.Status=Prefix+"IDLE";s.Modified=At(25714);
            f.Poll(25800,"busy");f.Poll(27000,"end");f.Poll(31000,"idle");
            Check(f.Count("end")==1&&f.Credits()==1&&f.Stats.Today(Since)==1,"one credit and one end after delayed transcript");
        }
        using(var f=new Fixture()){
            f.Index(B,"RUNNING",11,1000).Child=true;
            File.WriteAllText(f.Sender,Hint(B,1000),Utf8);
            f.Poll(1100,"idle");
            File.AppendAllText(f.Sender,Hint(A,1200),Utf8);
            f.Poll(1300,"start");
            f.Poll(5000,"busy");
            f.Poll(93000,"idle");
            Check(f.Count("start")==1&&f.Count("lost")==1&&f.Count("end")==0&&f.Credits()==0,
                "known children and unconfirmed signals cannot book work");
        }
        using(var f=new Fixture()){
            File.WriteAllText(f.Sender,Hint(A,1154),Utf8);
            var s=f.Index(A,"RUNNING",3,1182);
            f.Poll(1300,"start");f.Poll(140000,"busy");
            Check(f.Count("start")==1,"real running state overrides pending deadline");
            s.Status=Prefix+"CANCELING";f.Poll(140500,"abort");
            Check(f.Count("abort")==1&&f.Count("end")==0,"canceling is not success");
        }
    }
    static int Main(){
        EarlySubmit();
        Boundaries();Replay();Hosts();LaggingTranscript();SeparateDisconnects();
        Failure("ERROR_MESSAGE","DONE","error");
        Failure("GENERIC","CANCELED","abort");
        Console.WriteLine("Antigravity feed: stable idle, stale index, waits, replay, child filtering, loss and recovery passed.");
        return 0;
    }
}
