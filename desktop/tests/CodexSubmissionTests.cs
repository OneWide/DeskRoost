using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

static class CodexSubmissionTests {
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static readonly DateTime Now=DateTime.Today.AddHours(12);
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static string Header(string id,object source,string thread="user"){
        return Json.Serialize(new {type="session_meta",payload=new {id=id,source=source,thread_source=thread}});
    }
    static string Submit(string session,string turn,int minutes=-2){
        return Json.Serialize(new {
            timestamp=Now.AddMinutes(minutes).ToUniversalTime().ToString("o"),type="event_msg",
            payload=new {type="item_completed",thread_id=session,turn_id=turn,
                item=new {type="UserMessage",id="fixture",content=new[]{new {text="fixture-private.py"}}}}
        });
    }
    static string Write(){
        return Json.Serialize(new {
            timestamp=Now.AddMinutes(-1).ToUniversalTime().ToString("o"),type="event_msg",
            payload=new {type="item_completed",thread_id="main",turn_id="first",item=new {
                type="FileChange",status="completed",changes=new Dictionary<string,object>{{"demo.py",new {type="add"}}}
            }}
        });
    }
    static int Main(){
        string root=Path.Combine(Path.GetTempPath(),"Lighthouse-submit-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var files=new List<string>();
        Action<string[]> add=records=>{
            var path=Path.Combine(root,"rollout-"+files.Count+".jsonl");
            files.Add(path);
            File.WriteAllText(path,string.Join("\r\n",records),new UTF8Encoding(true));
        };
        try{
            string header=Header("main","cli"), prompt=Submit("main","first");
            add(new[]{header,Submit("main","",-1),Submit("other","wrong-thread"),Submit("main",null),
                Submit("main","old",-7*1440),Submit("main","future",10),Submit(null,"missing"),
                prompt.Replace("item_completed","item_started"),prompt.Replace("event_msg","response_item"),
                prompt.Replace("\"UserMessage\"","\"UserMessage\",\"status\":\"failed\""),
                prompt.Replace("\"UserMessage\"","\"AgentMessage\""),prompt.Substring(0,prompt.Length-8),prompt});
            // The two parent records inside this child must never override its own header.
            add(new[]{Header("child",new {subagent=new {thread_spawn=new {}}}),Submit("child","nested"),
                       header,Submit("main","inherited")});
            add(new[]{Header("child","subagent"),Submit("child","nested")});
            add(new[]{Header("child","cli","subagent"),Submit("child","nested")});
            add(new[]{prompt,Write()});
            add(new[]{"{\"type\":\"session_meta\",\"payload\":",prompt});
            add(new[]{Header("","cli"),prompt});
            add(new[]{Header("second","cli").Replace("\"thread_source\"", "\"instructions\":\""+new string('x',70000)+"\",\"thread_source\""),
                       Submit("second","other",-3)});
            var read=CodexHistory.Read(root,Now,CancellationToken.None);
            var submissions=read.Rows.Where(r=>r.Submitted).ToArray();
            Check(read.Rows.Count==3 && submissions.Length==2,"only primary, well-formed user submissions");
            Check(submissions.All(r=>r.Items!=null && r.Items.Length==0),"prompt contents do not produce file activity");
            Check(submissions[0].Turn==CodexHistory.Key("second","other") && submissions[0].At==Now.AddMinutes(-3),
                  "thread identity isolated per file, long headers and local dates");
            var edit=read.Rows.Single(r=>!r.Submitted);
            Check(submissions[1].Turn==CodexHistory.Key("main","first") && edit.Turn==submissions[1].Turn &&
                  edit.Items.Contains("python"),"same hook key, legacy edit without metadata");
            Check(!Json.Serialize(read.Rows).Contains("fixture-private"),"no raw prompt retained");
            Console.WriteLine("Codex submissions: thread ownership, child history, malformed rows, dates and edit compatibility passed.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}
        finally{
            foreach(var path in files)File.Delete(path);
            Directory.Delete(root);
        }
    }
}
