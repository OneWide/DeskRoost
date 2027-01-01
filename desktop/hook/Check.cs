using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string, object>;

// Verifies the packaged mapper using synthetic data, without opening a pipe.
static class VerifyHook {
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    static MethodInfo translate;
    static readonly Map sample = new Map {
        {"session_id","fixture-private-session"},{"turn_id","fixture-private-turn"},
        {"model","gpt-5.4"},{"prompt","fixture-private-prompt"},{"cwd","fixture-private-directory"},
        {"tool_name","apply_patch"},{"tool_input",new Map{
            {"command",String.Join("\r\n", new [] {
                "*** Begin Patch","*** Add File: fixture-private-file.py","+secret.md",
                "*** Update File: hello.TSX","*** Delete File: skip.java",
                "*** Add File: test.rs","*** Update File: report.tex","*** End Patch"
            })}
        }}
    };
    static Map Run(string evt) {
        sample["hook_event_name"] = evt;
        var output = translate.Invoke(null,new object[]{Json.Serialize(sample)}) as string;
        if (output==null) return null;
        if (output.Contains("fixture-private") || output.Contains("gpt-5.4")) throw new Exception("Private data leaked.");
        return (Map)Json.DeserializeObject(output);
    }
    static void Check(bool result, string message) {
        if (!result) throw new Exception(message);
    }
    static int Main(string[] args) {
        try {
            string root = Path.Combine(args[0],"plugins","lighthouse");
            translate = Assembly.Load(File.ReadAllBytes(Path.Combine(root,"SceneTableHook.exe")))
                .GetType("SceneTableHook").GetMethod("Translate",BindingFlags.NonPublic | BindingFlags.Static);
            var config = (Map)Json.DeserializeObject(File.ReadAllText(Path.Combine(root,"hooks","hooks.json")));
            var hooks = (Map)config["hooks"];
            var expected = new Dictionary<string,string> {
                {"UserPromptSubmit","start"},{"PreToolUse","tool"},{"PermissionRequest","wait"},
                {"PostToolUse","tool"},{"PostModelRequest","model"},{"Stop","end"},{"Interrupt","end"}
            };
            string turn = null;
            foreach (var pair in expected) {
                Map msg = Run(pair.Key);
                Check(hooks.ContainsKey(pair.Key) && (string)msg["phase"]==pair.Value, pair.Key);
                if (turn==null) turn = (string)msg["turn"];
                Check(turn.Length==32 && turn[0]=='1' && (string)msg["turn"]==turn,"Turn key");
                Check((string)msg["family"]=="gpt" && (string)msg["evidence"]=="selected","Selection hint");
                string items = String.Join(",",(object[])msg["items"]);
                Check(items==(pair.Key=="PostToolUse"?"python,typescript,react,rust,docs,latex":""),"Unexpected items: "+items);
            }
            sample["tool_response"]=new Map{{"success",false}};
            Check(((object[])Run("PostToolUse")["items"]).Length==0,"Failed write");
            sample["status"]="completed";
            Check((string)Run("PostModelRequest")["evidence"]=="observed","Call evidence");
            sample["status"]="failed";
            Check((string)Run("PostModelRequest")["phase"]=="error","Failure");
            sample.Remove("turn_id");
            sample["model"]="opaque-deployment";
            var fallback=Run("Stop");
            Check(((string)fallback["turn"])[0]=='0' && (string)fallback["family"]=="unknown","Legacy fallback");
            sample["agent_id"]="subagent";
            Check(Run("Stop")==null,"Subagent");
            Console.WriteLine("Codex hook mapping, identity, privacy, and file categories passed.");
            return 0;
        } catch (Exception ex) {Console.Error.WriteLine(ex.Message);return 1;}
    }
}
