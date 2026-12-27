// Lets Claude work in Unity through text files instead of clicking around. For any Unity project, avatar or world.
// Put it in any Editor folder. Everything goes through ClaudeQueue/ in the project folder:
//   queue.txt   one menu path per line, such as  Tools/My Tool/Build  or  wait 5  or  status. Lines run top to bottom and are removed as they start.
//   log.txt     what ran, whether Unity accepted it, how long it took, and any errors it caused.
//   status.txt  written by "status": play mode, compiling, open scene, unsaved changes, script errors.
// Tested on an avatar project with refreshes, builds and tests. It waits while Unity is compiling or importing, and never does anything unless queue.txt has something in it.
#if UNITY_EDITOR
using System; using System.IO; using System.Linq; using System.Collections.Generic; using UnityEditor; using UnityEngine; using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class ClaudeQueue
{
    const string Dir = "ClaudeQueue/", Q = Dir + "queue.txt", L = Dir + "log.txt"; static double next; static readonly List<string> errors = new List<string>();
    static ClaudeQueue() { Directory.CreateDirectory(Dir); EditorApplication.update += Tick; Application.logMessageReceived += (m, s, t) => { if ((t == LogType.Error || t == LogType.Exception) && errors.Count < 20) errors.Add(m.Split('\n')[0]); }; }
    static void Note(string s) { File.AppendAllText(L, DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n"); }
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return; next = EditorApplication.timeSinceStartup + 1;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Q)) return;
        string[] all; try { all = File.ReadAllLines(Q).Select(x => x.Trim()).Where(x => x != "").ToArray(); if (all.Length == 0) return; File.WriteAllLines(Q, all.Skip(1).ToArray()); } catch (IOException) { return; } // still being written
        string a = all[0]; float wait;
        if (a.StartsWith("wait ") && float.TryParse(a.Substring(5), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out wait)) { next = EditorApplication.timeSinceStartup + wait; Note(a); return; }
        if (a == "status") { Status(); return; }
        errors.Clear(); var t = DateTime.Now; bool ok = false; try { ok = EditorApplication.ExecuteMenuItem(a); } catch (Exception e) { errors.Add(e.ToString()); }
        Note((ok ? "ran " : "NOT FOUND OR GREYED OUT ") + a + " " + (DateTime.Now - t).TotalSeconds.ToString("0.0") + "s" + string.Concat(errors.Select(e => "\n    error: " + e))); next = EditorApplication.timeSinceStartup + 1;
    }
    [MenuItem("Tools/Claude Queue/Write status")]
    public static void Status()
    {
        var s = SceneManager.GetActiveScene();
        File.WriteAllText(Dir + "status.txt", DateTime.Now + "\nplay mode " + EditorApplication.isPlaying + "\ncompiling " + EditorApplication.isCompiling + "\nscript errors " + EditorUtility.scriptCompilationFailed + "\nscene " + s.path + "\nunsaved changes " + s.isDirty + "\nplatform " + EditorUserBuildSettings.activeBuildTarget + "\nunity " + Application.unityVersion + "\n");
        Note("status written");
    }
}
#endif
