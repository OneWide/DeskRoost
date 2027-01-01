using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

// Only the synthetic database inside a fresh temporary folder is writable.
static class AntigravityIndexTests {
    const string Library="winsqlite3.dll";
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CharSet=CharSet.Unicode,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern int sqlite3_open16(string path,out IntPtr db);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern int sqlite3_exec(IntPtr db,string query,IntPtr callback,IntPtr arg,IntPtr err);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern int sqlite3_close(IntPtr db);
    static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
    static void Execute(IntPtr db,string sql){
        Check(sqlite3_exec(db,sql,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero)==0,"fixture SQL");
    }
    static void Execute(string file,string sql){
        IntPtr db=IntPtr.Zero;
        try{
            Check(sqlite3_open16(file,out db)==0,"fixture open");
            Execute(db,sql);
        }finally{if(db!=IntPtr.Zero)sqlite3_close(db);}
    }
    const string First="aaaaaaab-cccc-4040-beef-0123456789ab";
    const string Second="aaaaaaab-cccc-4040-beef-0123456789ac";
    const string Third="aaaaaaab-cccc-4040-beef-0123456789ad";
    sealed class FakeProbe:IHostProbe {
        public HostStamp[] Find(string path,DateTime startedAt){return new[]{new HostStamp{Id=42,Created=123}};}
        public bool? Alive(HostStamp stamp){return true;}
        public bool? Holds(string path,HostStamp[] owners){return true;}
    }
    static byte[] Snapshot(string file){
        using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
        using(var data=new MemoryStream()){stream.CopyTo(data);return data.ToArray();}
    }
    static Dictionary<string,AgStatus> ReadLive(string file,string expected){
        byte[] main=Snapshot(file),wal=Snapshot(file+"-wal");
        Check(wal.Length>32&&File.Exists(file+"-shm"),"live WAL fixture");
        var rows=AntigravityIndex.Read(file);
        Check(rows!=null&&rows[First].LastUserStep==140&&rows[First].Status=="CASCADE_RUN_STATUS_"+expected,
            "must read the latest committed WAL state: "+expected);
        Check(main.SequenceEqual(Snapshot(file))&&wal.SequenceEqual(Snapshot(file+"-wal"))&&File.Exists(file+"-shm"),
            "reader must not checkpoint, truncate or remove the live WAL");
        return rows;
    }
    static void LiveWal(string file){
        string root=Path.GetDirectoryName(file),brain=Path.Combine(root,"brain"),folder=Path.Combine(brain,First);
        string system=Path.Combine(folder,".system_generated"),logs=Path.Combine(system,"logs"),log=Path.Combine(logs,"transcript.jsonl");
        var since=DateTime.Today.AddHours(12);
        string start=since.AddSeconds(1).ToUniversalTime().ToString("o",CultureInfo.InvariantCulture);
        string finish=since.AddSeconds(6).ToUniversalTime().ToString("o",CultureInfo.InvariantCulture);
        var notices=new List<AgentNotice>();
        string expected="RUNNING";
        var activity=new Activity(root,new string[0]);
        DateTime now=since;
        var monitor=new AntigravityMonitor(root,since,notice=>{
            notices.Add(notice);
            if(notice.Edge!=null)activity.Observe(notice.Edge,now,since);
        },new FakeProbe(),path=>ReadLive(path,expected));
        Action<int,string> poll=(second,phase)=>{
            now=since.AddSeconds(second);
            monitor.Poll(now,second*1000,CancellationToken.None);
            Check(activity.Phase(now,"antigravity")==phase,"WAL phase at "+second+"s should be "+phase);
        };
        IntPtr writer=IntPtr.Zero;
        try{
            Directory.CreateDirectory(brain);
            Check(sqlite3_open16(file,out writer)==0,"WAL writer open");
            Execute(writer,"PRAGMA journal_mode=WAL; PRAGMA wal_autocheckpoint=0;");
            Execute(writer,"BEGIN IMMEDIATE; UPDATE conversation_summaries SET status='CASCADE_RUN_STATUS_RUNNING',"+
                "last_user_input_step_index=140,last_user_input_time='"+start+"',last_modified_time='"+start+
                "' WHERE conversation_id='"+First+"'; COMMIT;");
            poll(1,"start");
            poll(4,"busy");
            Check(notices.Count==1&&notices[0].Edge!=null&&notices[0].Edge.Kind=="start",
                "committed RUNNING starts work before the transcript exists, without growth");
            Directory.CreateDirectory(logs);
            var utf8=new UTF8Encoding(false);
            File.WriteAllText(log,"{\"step_index\":140,\"created_at\":\""+start+"\",\"type\":\"USER_INPUT\","+
                "\"source\":\"USER_EXPLICIT\",\"status\":\"DONE\"}\n",utf8);
            poll(5,"busy");
            File.AppendAllText(log,"{\"step_index\":141,\"created_at\":\""+start+"\",\"type\":\"PLANNER_RESPONSE\","+
                "\"source\":\"MODEL\",\"status\":\"DONE\"}\n",utf8);
            poll(6,"busy");
            Execute(writer,"BEGIN IMMEDIATE; UPDATE conversation_summaries SET status='CASCADE_RUN_STATUS_IDLE',"+
                "last_modified_time='"+finish+"' WHERE conversation_id='"+First+"';");
            poll(7,"busy");
            poll(8,"busy");
            Check(!notices.Any(n=>n.Edge!=null&&n.Edge.Kind=="end"),"new steps and uncommitted IDLE cannot end work");
            Execute(writer,"COMMIT;");
            expected="IDLE";
            poll(9,"busy");
            poll(11,"end");
            Check(notices.Count(n=>n.Edge!=null&&n.Edge.Kind=="start")==1&&
                notices.Count(n=>n.Edge!=null&&n.Edge.Kind=="end")==1&&
                notices.Count(n=>n.Credit!=null&&n.Credit.Submitted&&n.Credit.Turn==notices[0].Edge.Turn)==1,
                "delayed transcript credits the same turn once, committed IDLE ends it once");
        }finally{
            int rc=writer==IntPtr.Zero?0:sqlite3_close(writer);
            if(File.Exists(log))File.Delete(log);
            foreach(string dir in new[]{logs,system,folder,brain})if(Directory.Exists(dir))Directory.Delete(dir);
            Check(rc==0,"WAL writer close");
        }
        var before=File.ReadAllBytes(file);
        for(int i=0;i<2;i++){
            var rows=AntigravityIndex.Read(file);
            Check(rows!=null&&rows[First].Status=="CASCADE_RUN_STATUS_IDLE"&&rows[First].LastUserStep==140&&
                before.SequenceEqual(File.ReadAllBytes(file))&&Directory.GetFileSystemEntries(root).Length==1,
                "checkpointed index remains readable without recreating sidecars");
        }
    }
    static int Main(){
        // Leave room for the nested transcript under long sandbox TEMP paths.
        string dir=Path.Combine(Path.GetTempPath(),"AG 汉字 # %20 "+Guid.NewGuid().ToString("N").Substring(0,20));
        string file=Path.Combine(dir,"conversation_summaries.db");
        Directory.CreateDirectory(dir);
        try{
            Check(AntigravityIndex.Read(null)==null && AntigravityIndex.Read("summary.db")==null &&
                AntigravityIndex.Read(@"\\unused\share\summary.db")==null,"local paths only");
            Check(AntigravityIndex.Read(file)==null&&!File.Exists(file),"absent index");
            File.WriteAllText(file,"not SQLite");
            Check(AntigravityIndex.Read(file)==null,"not a database");
            File.Delete(file);
            Execute(file,"CREATE TABLE unrelated (n INTEGER);");
            Check(AntigravityIndex.Read(file)==null,"unsupported schema");
            Execute(file,"CREATE TABLE conversation_summaries (conversation_id TEXT,status TEXT,nesting_depth INTEGER,"+
                "parent_conversation_id TEXT,not_fully_idle NUMERIC,killed NUMERIC,last_user_input_step_index INTEGER,"+
                "last_modified_time DATETIME,last_user_input_time DATETIME);");
            var empty=AntigravityIndex.Read(file);
            Check(empty!=null&&empty.Count==0,"empty index differs from inaccessible");
            Execute(file,"INSERT INTO conversation_summaries VALUES "+
                "('"+First+"','CASCADE_RUN_STATUS_IDLE',0,'',0,0,132,'2026-11-09 13:03:45.123456789+08:00','2026-11-09 05:03:00.1234567+00:00'),"+
                "('"+Second+"','CASCADE_RUN_STATUS_RUNNING',1,'',1,0,-1,'2026-11-09T05:03:45Z','0001-01-01 00:00:00+00:00'),"+
                "('"+Third+"','CASCADE_RUN_STATUS_IDLE',0,'"+First+"',0,1,4294967299,'2026-11-09 05:03:45+00:00',NULL);");
            byte[] before=File.ReadAllBytes(file);
            var stamp=File.GetLastWriteTimeUtc(file);
            var rows=AntigravityIndex.Read(file);
            Check(rows!=null&&rows.Count==3,"index row count");
            var first=rows[First.ToUpperInvariant()];
            Check(first.Id==First&&first.Status=="CASCADE_RUN_STATUS_IDLE"&&!first.Child&&!first.NotFullyIdle&&
                !first.Killed&&first.LastUserStep==132,"read status");
            var utc=new DateTime(2026,11,9,5,3,0,DateTimeKind.Utc);
            Check(first.Modified==utc.AddSeconds(45).AddTicks(1234567).ToLocalTime()&&
                first.LastUserAt==utc.AddTicks(1234567).ToLocalTime(),"local times");
            Check(rows[Second].Child&&rows[Second].NotFullyIdle&&rows[Second].LastUserAt==DateTime.MinValue&&
                rows[Second].LastUserStep==-1&&rows[Second].Status=="CASCADE_RUN_STATUS_RUNNING","child and sentinel");
            Check(rows[Third].Killed&&rows[Third].Child&&rows[Third].LastUserStep==4294967299L,"parent and integer width");
            foreach(var suffix in new[]{"-wal","-shm","-journal"}){
                File.WriteAllText(file+suffix,"temporary");
                try{Check(AntigravityIndex.Read(file)==null,"unfinished snapshot");}
                finally{File.Delete(file+suffix);}
            }
            using(var locked=new FileStream(file,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                Check(AntigravityIndex.Read(file)==null,"locked snapshot");
            Check(Directory.GetFileSystemEntries(dir).Length==1&&stamp==File.GetLastWriteTimeUtc(file)&&
                File.ReadAllBytes(file).SequenceEqual(before),"no writes and no sidecars");
            LiveWal(file);
            Console.WriteLine("Antigravity status index: snapshots, live WAL, delayed transcript, ownership, local time and privacy passed.");
            return 0;
        }finally{
            foreach(var suffix in new[]{"","-wal","-shm","-journal"})File.Delete(file+suffix);
            Directory.Delete(dir);
        }
    }
}
