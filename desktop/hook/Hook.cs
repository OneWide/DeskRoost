using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string, object>;

// Codex runs this process for exactly one hook input. No output or policy decision.
internal static class SceneTableHook {
    const int Limit = 4 * 1024 * 1024;
    static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    static readonly Dictionary<string, string> Phases = new Dictionary<string, string> {
        {"UserPromptSubmit","start"}, {"PermissionRequest","wait"},
        {"PreToolUse","tool"}, {"PostToolUse","tool"},
        {"PostModelRequest","model"}, {"Stop","end"}, {"Interrupt","end"}
    };

    static object Get(Map map, string key) {
        object value;
        return map != null && map.TryGetValue(key, out value) ? value : null;
    }

    static string StringField(Map map, string key) {
        return Get(map, key) as string ?? "";
    }

    static string TurnKey(string session, string turn) {
        // First digit tells the receiver whether this identifies a turn or just a
        // legacy session. Never expose the original ID to the desktop process.
        string key = session.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + session + turn;
        using (SHA256 hash = SHA256.Create()) {
            byte[] bytes = hash.ComputeHash(Utf8.GetBytes(key));
            return (turn.Length == 0 ? "0" : "1") +
                BitConverter.ToString(bytes, 0, 16).Replace("-", "").Substring(0, 31).ToLowerInvariant();
        }
    }

    static string Family(string model) {
        if (model.Length == 0 || model.Length > 160) return "unknown";
        string slug = model.Trim().ToLowerInvariant();
        if (!Regex.IsMatch(slug, @"\A(?:[a-z0-9._-]+/)?[a-z0-9][a-z0-9.:_-]*\z") || slug.Contains("..")) return "unknown";
        slug = slug.Substring(slug.LastIndexOf('/') + 1);
        if (Regex.IsMatch(slug, @"^(openai\.)?(gpt|chatgpt|codex|o[134])([-._:0-9]|$)")) return "gpt";
        if (Regex.IsMatch(slug, @"^(claude|deepseek|qwen|gemini|glm|llama|grok|kimi|mistral|minimax|mimo)([-._:0-9]|$)")) return "other";
        return "unknown";
    }

    static List<string> Items(Map input, string eventName) {
        var ids = new List<string>();
        if (eventName != "PostToolUse" || StringField(input,"tool_name") != "apply_patch") return ids;
        Map response = Get(input,"tool_response") as Map;
        if (Object.Equals(Get(response,"success"),false) || Object.Equals(Get(response,"is_error"),true) ||
            Get(response,"error") != null || StringField(response,"status") == "failed") return ids;
        string patch = StringField(Get(input,"tool_input") as Map,"command").TrimEnd();
        if (!patch.EndsWith("\n*** End Patch", StringComparison.Ordinal)) return ids;
        // Only explicit Add/Update headers in a complete patch are eligible.
        // Never treat shell commands, diff lines, or removals as file writes.
        using (var reader = new StringReader(patch)) {
            if (reader.ReadLine() != "*** Begin Patch") return ids;
            int scanned = 0;
            string line;
            while (scanned < 50 && ids.Count < 16 && (line = reader.ReadLine()) != null) {
                if (line == "*** End Patch") break;
                if (!line.StartsWith("*** Add File: ",StringComparison.Ordinal) &&
                    !line.StartsWith("*** Update File: ",StringComparison.Ordinal)) continue;
                scanned++;
                string name = line.Substring(line.IndexOf(':')+1).Trim();
                foreach (string id in FileTypes.Identify(name)) {
                    if (!ids.Contains(id) && ids.Count < 16) ids.Add(id);
                }
            }
        }
        return ids;
    }

    static string Translate(string raw) {
        var json = new JavaScriptSerializer { MaxJsonLength = Limit, RecursionLimit = 64 };
        var input = json.DeserializeObject(raw) as Map;
        if (input == null || !String.IsNullOrEmpty(StringField(input,"agent_id"))) return null;
        string phase;
        string evt = StringField(input,"hook_event_name");
        if (!Phases.TryGetValue(evt, out phase)) return null;

        string session = StringField(input,"session_id").Trim();
        string turn = StringField(input,"turn_id").Trim();
        if (session.Length == 0 || session.Length > 512 || turn.Length > 512) return null;
        string family = Family(StringField(input,"model"));
        string status = StringField(input,"status");
        bool observed = evt == "PostModelRequest" && status == "completed";
        if (evt == "PostModelRequest" && status == "failed") phase = "error";
        if (evt == "PostModelRequest" && status == "cancelled") phase = "end";
        return json.Serialize(new {
            phase = phase,
            turn = TurnKey(session, turn),
            family = family,
            evidence = family == "unknown" ? "unknown" : (observed ? "observed" : "selected"),
            items = Items(input, evt)
        });
    }

    private static void Main() {
        try {
            using (var stream = Console.OpenStandardInput())
            using (var memory = new MemoryStream()) {
                var buffer = new byte[8192];
                int n;
                while ((n = stream.Read(buffer, 0, buffer.Length)) > 0) {
                    if (memory.Length + n > Limit) return;
                    memory.Write(buffer,0,n);
                }
                if (memory.Length == 0) return;
                string payload = Translate(Utf8.GetString(memory.GetBuffer(),0,(int)memory.Length).TrimStart('\uFEFF'));
                if (payload == null) return;
                byte[] bytes = Utf8.GetBytes(payload + "\n");
                using (var pipe = new NamedPipeClientStream(".", DesktopIdentity.PipeName,
                    PipeDirection.Out, PipeOptions.Asynchronous, TokenImpersonationLevel.Anonymous)) {
                    pipe.Connect(150);
                    var pending = pipe.BeginWrite(bytes,0,bytes.Length,null,null);
                    if (pending.AsyncWaitHandle.WaitOne(150)) pipe.EndWrite(pending);
                }
            }
        } catch (Exception) {
            // A malformed payload, offline desktop, or busy pipe never affects Codex.
        }
    }
}
