// Test builds and uploads an avatar from menus, for PC or Quest, and says plainly what happened. For any avatar project with the VRChat Avatars SDK 3.10.
// Put it in any Editor folder. Write AvatarUpload/target.txt in the project folder first, one setting per line. Every line is checked against what's open, so the wrong avatar can't go up:
//   object=My Avatar                     its name in the scene, at the top level
//   name=My Avatar                       its name on VRChat
//   scene=Assets/My Avatar.unity         the scene that has to be open
//   platform=StandaloneWindows64         or Android for Quest
//   id=avtr_...                          the upload ID the avatar has to have, or  new  for a first upload
//   picture=AvatarUpload/picture.png     only for a first upload, 1200 x 900
//   visibility=private                   only used by "4 Set visibility". public shows it to everyone, so only when the owner says so
// Results go in AvatarUpload/log.txt. An upload keeps the avatar as private or public as it already was, and a first upload is always private.
// PC and Quest versions of one avatar share an ID: upload each from its own scene and platform.
#if UNITY_EDITOR
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement; using VRC.SDK3A.Editor; using VRC.SDKBase.Editor.Api;
public static class AvatarUpload
{
    const string Dir = "AvatarUpload/"; static bool busy;
    static void Say(string s) { Directory.CreateDirectory(Dir); File.AppendAllText(Dir + "log.txt", DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n"); }
    static string Why(Exception e) { var v = e as VRC.SDKBase.Editor.ValidationException ?? e.InnerException as VRC.SDKBase.Editor.ValidationException; return (v != null ? string.Join(" | ", v.Errors) + " " : "") + e; }
    static Dictionary<string, string> Read() { if (!File.Exists(Dir + "target.txt")) throw new Exception("write " + Dir + "target.txt first"); return File.ReadAllLines(Dir + "target.txt").Where(l => l.Contains('=')).ToDictionary(l => l.Substring(0, l.IndexOf('=')).Trim(), l => l.Substring(l.IndexOf('=') + 1).Trim()); }
    static string Get(Dictionary<string, string> t, string k) => t.TryGetValue(k, out var v) && v != "" ? v : throw new Exception("target.txt has no " + k);
    static GameObject Target(Dictionary<string, string> t, out string id)
    {
        if (EditorApplication.isPlaying) throw new Exception("Unity is in Play mode"); var s = SceneManager.GetActiveScene(); if (s.path != Get(t, "scene")) throw new Exception("wrong scene open: " + s.path); if (s.isDirty) throw new Exception("the scene has unsaved changes"); if (EditorUserBuildSettings.activeBuildTarget.ToString() != Get(t, "platform")) throw new Exception("wrong platform: " + EditorUserBuildSettings.activeBuildTarget); if (!VRC.Core.APIUser.IsLoggedIn) throw new Exception("not signed in to VRChat");
        var all = s.GetRootGameObjects().Where(g => g.name == Get(t, "object") && g.activeInHierarchy).ToArray(); if (all.Length != 1) throw new Exception("found " + all.Length + " active objects called " + Get(t, "object")); id = all[0].GetComponent<VRC.Core.PipelineManager>().blueprintId ?? ""; string want = Get(t, "id"); if (want == "new" ? id.Trim() != "" : id != want) throw new Exception("the avatar's upload ID is '" + id + "', not " + want); return all[0];
    }
    static IVRCSdkAvatarBuilderApi Builder() => VRCSdkControlPanel.TryGetBuilder<IVRCSdkAvatarBuilderApi>(out var b) ? b : throw new Exception("open the SDK panel first: VRChat SDK > Show Control Panel");
    static async System.Threading.Tasks.Task<VRCAvatar> Online(string id, string name) { var a = await VRCApi.GetAvatar(id, true); if (a.Name != name) throw new Exception("that ID belongs to " + a.Name); return a; }
    static string Tell(VRCAvatar a) => a.Name + ", " + a.ReleaseStatus + ", version " + a.Version + ", platforms " + string.Join(" and ", (a.UnityPackages ?? new List<VRCUnityPackage>()).Select(u => u.Platform).Distinct());
    static async void Do(string what, Func<System.Threading.Tasks.Task> f) { if (busy) { Say(what + " FAILED still busy with the last one"); return; } busy = true; try { await f(); } catch (Exception e) { Say(what + " FAILED " + Why(e)); } finally { busy = false; } }

    [MenuItem("Tools/Avatar Upload/1 Check")]
    public static void Check() => Do("CHECK", async () => { var t = Read(); Target(t, out var id); Say("CHECK OK " + (id == "" ? "a new avatar" : Tell(await Online(id, Get(t, "name"))))); });
    [MenuItem("Tools/Avatar Upload/2 Test build")]
    public static void TestBuild() => Do("BUILD", async () => { var g = Target(Read(), out _); var p = await Builder().Build(g); Say("BUILD OK " + (new FileInfo(p).Length / 1048576f).ToString("F2") + " MB"); });
    [MenuItem("Tools/Avatar Upload/3 Upload")]
    public static void Upload() => Do("UPLOAD", async () =>
    {
        var t = Read(); var g = Target(t, out var id); var b = Builder(); string name = Get(t, "name");
        if (id == "") { string pic = Path.GetFullPath(Get(t, "picture")); if (!File.Exists(pic)) throw new Exception("no picture at " + pic); Say("UPLOAD starting, new and private"); await b.BuildAndUpload(g, new VRCAvatar { Name = name, Description = "", Tags = new List<string>(), ReleaseStatus = "private" }, pic); EditorSceneManager.SaveScene(g.scene); id = g.GetComponent<VRC.Core.PipelineManager>().blueprintId; }
        else { var a = await Online(id, name); Say("UPLOAD starting on " + Tell(a)); await b.BuildAndUpload(g, a); }
        Say("UPLOAD OK " + id + " " + Tell(await Online(id, name)));
    });
    [MenuItem("Tools/Avatar Upload/4 Set visibility")]
    public static void Visibility() => Do("VISIBILITY", async () => { var t = Read(); string v = Get(t, "visibility"); if (v != "private" && v != "public") throw new Exception("visibility has to be private or public"); Target(t, out var id); if (id == "") throw new Exception("upload it first"); var a = await Online(id, Get(t, "name")); Say("VISIBILITY was " + a.ReleaseStatus); a.ReleaseStatus = v; await VRCApi.UpdateAvatarInfo(id, a); Say("VISIBILITY OK " + Tell(await Online(id, a.Name))); });
}
#endif
