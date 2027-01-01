using System.Security.Principal;
public static class DesktopIdentity {
    public static string PipeName {
        get {
            using (var current = WindowsIdentity.GetCurrent()) {
                return "SceneTable.Codex.1." + current.User.Value;
            }
        }
    }
}
