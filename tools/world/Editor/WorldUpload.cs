// World Tools > Upload: checks, test builds and uploads a world from menus, so the SDK panel doesn't need clicking. For any world project with the VRChat Worlds SDK 3.10. You have to be signed in to the SDK already.
// Write WorldUpload/target.txt in the project folder first, one setting per line. Each is checked against what's open, so the wrong world can't go up:
//   name=My World                        its name on VRChat
//   scene=Assets/My World.unity          the scene that has to be open, with nothing unsaved
//   platform=StandaloneWindows64         or Android for Quest
//   id=wrld_...                          the upload ID the world has to have. A first upload has to be done in the SDK panel
// Results go in WorldUpload/log.txt. An upload keeps the world's name, picture and who can see it as they were.
#if UNITY_EDITOR
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.SceneManagement; using VRC.SDK3.Editor; using VRC.SDKBase.Editor.Api;
public static class WorldUpload
{
    const string Dir = "WorldUpload/"; static bool busy;
    static void Say(string s) { Directory.CreateDirectory(Dir); File.AppendAllText(Dir + "log.txt", DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n"); }
    static string Why(Exception e) { var v = e as VRC.SDKBase.Editor.ValidationException ?? e.InnerException as VRC.SDKBase.Editor.ValidationException; return (v != null ? string.Join(" | ", v.Errors) + " " : "") + e; }
    static string Get(string k) { if (!File.Exists(Dir + "target.txt")) throw new Exception("write " + Dir + "target.txt first"); var l = File.ReadAllLines(Dir + "target.txt").FirstOrDefault(q => q.StartsWith(k + "=")); if (l == null || l.Length == k.Length + 1) throw new Exception("target.txt has no " + k); return l.Substring(k.Length + 1).Trim(); }
    static string Target()
    {
        if (EditorApplication.isPlaying) throw new Exception("Unity is in Play mode"); var s = SceneManager.GetActiveScene(); if (s.path != Get("scene")) throw new Exception("wrong scene open: " + s.path); if (s.isDirty) throw new Exception("the scene has unsaved changes"); if (EditorUserBuildSettings.activeBuildTarget.ToString() != Get("platform")) throw new Exception("wrong platform: " + EditorUserBuildSettings.activeBuildTarget);
        var p = UnityEngine.Object.FindObjectsOfType<VRC.Core.PipelineManager>(true); if (p.Length != 1) throw new Exception("found " + p.Length + " upload IDs in the scene"); if (p[0].blueprintId != Get("id")) throw new Exception("the scene's upload ID isn't the one in target.txt"); return p[0].blueprintId;
    }
    static IVRCSdkWorldBuilderApi Builder() => VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out var b) ? b : throw new Exception("open the SDK panel first: VRChat SDK > Show Control Panel");
    static async System.Threading.Tasks.Task<VRCWorld> Online(string id) { var w = await VRCApi.GetWorld(id, true); if (w.Name != Get("name")) throw new Exception("that ID belongs to " + w.Name); return w; }
    static string Tell(VRCWorld w) => w.Name + ", " + w.ReleaseStatus + ", version " + w.Version + ", updated " + w.UpdatedAt.ToString("yyyy-MM-dd HH:mm");
    // VRChat asks once per Unity session for the owner to confirm they have the rights to what's in the world. That's theirs to answer, so this looks but never answers it.
    static bool Agreed(string id) => SessionState.GetString("VRCSdkControlPanel.CopyrightAgreement.ContentList", "").Split(';').Contains(id);
    static async void Do(string what, Func<System.Threading.Tasks.Task> f) { if (busy) { Say(what + " FAILED still busy with the last one"); return; } busy = true; try { await f(); } catch (Exception e) { Say(what + " FAILED " + Why(e)); } finally { busy = false; } }

    [MenuItem("World Tools/Upload/1 Check", false, 90)]
    public static void Check() => Do("CHECK", async () => { var id = Target(); Say("CHECK signed in: " + (VRC.Core.APIUser.IsLoggedIn ? VRC.Core.APIUser.CurrentUser.displayName : "no")); Say("CHECK OK " + Tell(await Online(id))); Say("CHECK ownership agreement " + (Agreed(id) ? "already accepted" : "not accepted") + " in this Unity session"); });
    [MenuItem("World Tools/Upload/2 Test build", false, 91)]
    public static void TestBuild() => Do("BUILD", async () => { Target(); Say("BUILD starting"); var p = await Builder().Build(); Say("BUILD OK " + (new FileInfo(p).Length / 1048576f).ToString("F1") + " MB"); });
    [MenuItem("World Tools/Upload/3 Upload", false, 92)]
    public static void Upload() => Do("UPLOAD", async () => { var id = Target(); var w = await Online(id); if (!Agreed(id)) throw new Exception("the owner has to accept VRChat's ownership agreement first: SDK panel > Build & Publish, then OK"); Say("UPLOAD starting on " + Tell(w)); await Builder().BuildAndUpload(w); Say("UPLOAD OK " + Tell(await Online(id))); });
}
#endif
