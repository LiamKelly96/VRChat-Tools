// Stops the Scene view getting stuck as if a mouse button were still held, and writes down what was holding it: WorldTools_Reports/mouse.txt
// Every half second it asks Windows whether a button is really down. If none is but Unity thinks one is, it lets go.
// World Tools > Mouse is stuck does the same at once, along with everything else worth resetting.
#if UNITY_EDITOR
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Runtime.InteropServices; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
[InitializeOnLoad]
public static class WorldMouse
{
#if UNITY_EDITOR_WIN
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k); static bool Down(int k) { return (GetAsyncKeyState(k) & 0x8000) != 0; }
#else
    static bool Down(int k) { return true; }
#endif
    const string Log = "WorldTools_Reports/mouse.txt"; static readonly Queue<string> past = new Queue<string>(); static double next, since; static int held; static readonly BindingFlags S = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly Type Motion = typeof(SceneView).Assembly.GetType("UnityEditor.SceneViewMotion");
    static WorldMouse() { SceneView.beforeSceneGui += Watch; EditorApplication.update += Tick; }
    // Looking and flying are "clutch" shortcuts: they start when a button goes down and end when it comes up. If Unity is busy at that moment it never hears the end, and won't start another.
    const BindingFlags I = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static object Trigger() { try { var t = typeof(SceneView).Assembly.GetType("UnityEditor.ShortcutManagement.ShortcutIntegration"); var c = t.GetProperty("instance", S).GetValue(null); return c.GetType().GetProperty("trigger", I)?.GetValue(c) ?? c.GetType().GetFields(I).Where(f => f.FieldType.Name == "Trigger").Select(f => f.GetValue(c)).FirstOrDefault(); } catch { return null; } }
    static int Clutches(System.Text.StringBuilder to = null)
    {
        int n = 0; var t = Trigger(); if (t == null) { to?.AppendLine("   no shortcut trigger found"); return 0; }
        foreach (var f in t.GetType().GetFields(I)) { var o = f.GetValue(t); var c = o as System.Collections.ICollection; if (c != null && f.Name.Contains("Clutch")) { n += c.Count; if (to != null) foreach (var x in c) { var v = x.GetType().GetProperty("Value")?.GetValue(x); to.AppendLine("   clutch " + x.GetType().GetProperty("Key")?.GetValue(x) + " = " + (v == null ? "" : string.Join(" ", v.GetType().GetProperties(I).Where(p => p.GetIndexParameters().Length == 0).Select(p => { try { return p.Name + ":" + p.GetValue(v); } catch { return ""; } })))); } } to?.AppendLine("   trigger " + f.Name + " = " + (c != null ? c.Count + " items" : o)); }
        to?.AppendLine("   trigger can: " + string.Join(", ", t.GetType().GetMethods(I | BindingFlags.DeclaredOnly).Select(m => m.Name))); return n;
    }
    static bool AnyKey() { for (int k = 1; k < 255; k++) if (k != 144 && k != 145 && k != 20 && Down(k)) return true; return false; }
    static object Mover(SceneView v) { return v ? typeof(SceneView).GetFields(I).Where(f => f.FieldType == Motion).Select(f => f.GetValue(v)).FirstOrDefault() : null; }
    static bool Buttons() { return Down(1) || Down(2) || Down(4); }
    static void Watch(SceneView v)
    {
        var e = Event.current; if (e.type == EventType.Repaint || e.type == EventType.Layout) return; if (past.Count > 80) past.Dequeue();
        past.Enqueue(DateTime.Now.ToString("HH:mm:ss.fff") + " " + e.rawType + " button " + e.button + (e.isKey ? " key " + e.keyCode : "") + " mods " + e.modifiers + " held by " + GUIUtility.hotControl + " tool " + Tools.viewTool + " active " + Tools.viewToolActive + " focus " + (EditorWindow.focusedWindow ? EditorWindow.focusedWindow.GetType().Name : "none"));
    }
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return; next = EditorApplication.timeSinceStartup + .5; if (EditorApplication.isPlaying) return;
        bool stuck = !Buttons() && (GUIUtility.hotControl != 0 || Tools.viewToolActive && !Down(0x12) && Tools.current != Tool.View || Clutches() > 0 && !AnyKey()); if (!stuck) { since = 0; return; } if (since == 0) { since = EditorApplication.timeSinceStartup; return; } if (EditorApplication.timeSinceStartup - since < 1) return;
        since = 0; Free("by itself");
    }
    static string State()
    {
        var v = SceneView.lastActiveSceneView; var b = new System.Text.StringBuilder("held by " + GUIUtility.hotControl + ", keyboard " + GUIUtility.keyboardControl + ", view tool active " + Tools.viewToolActive + ", tool " + Tools.current + "/" + Tools.viewTool + ", typing " + EditorGUIUtility.editingTextField + ", cursor " + Cursor.lockState + ", keys down: left " + Down(1) + " right " + Down(2) + " middle " + Down(4) + " shift " + Down(16) + " ctrl " + Down(17) + " alt " + Down(18) + (v ? ", zoom " + v.size + ", speed " + v.cameraSettings.speed + ", turning locked " + v.isRotationLocked : "") + "\n");
        if (Motion != null) foreach (var f in Motion.GetFields(S)) { object o = null; try { o = f.GetValue(null); } catch { } if (!f.IsLiteral && !f.Name.StartsWith("k_")) b.AppendLine("   " + f.Name + " = " + o); } var mv = Mover(v); if (mv != null) { foreach (var f in Motion.GetFields(I)) b.AppendLine("   view " + f.Name + " = " + f.GetValue(mv)); b.AppendLine("   view can: " + string.Join(", ", Motion.GetMethods(I | S | BindingFlags.DeclaredOnly).Select(m => m.Name).Distinct())); } Clutches(b); return b.ToString();
    }
    static void Free(string how)
    {
        Directory.CreateDirectory("WorldTools_Reports");         string before = State(); GUIUtility.hotControl = 0; GUIUtility.keyboardControl = 0; EditorGUIUtility.editingTextField = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; EditorGUIUtility.SetWantsMouseJumping(0); var used = new List<string>();
        if (Motion != null) foreach (var n in new[] { "CompleteSceneViewMotionTool", "ResetMotion", "ResetDragState", "DeactivateFlyModeContext" }) { var m = Motion.GetMethods(S).FirstOrDefault(x => x.Name == n && x.GetParameters().Length == 0); if (m != null) try { m.Invoke(null, null); used.Add(n); } catch (Exception e) { used.Add(n + " failed " + (e.InnerException ?? e).Message); } }
        var v = SceneView.lastActiveSceneView; Action<object, string> call = (o, n) => { var m = o?.GetType().GetMethods(I).FirstOrDefault(x => x.Name == n && x.GetParameters().Length == 0); if (m != null) try { m.Invoke(o, null); used.Add(n); } catch (Exception e) { used.Add(n + " failed " + (e.InnerException ?? e).Message); } }; call(Trigger(), "ResetActiveClutches"); call(Mover(v), "CompleteSceneViewMotionTool"); call(Mover(v), "ResetMotion");
        if (v) { v.Focus(); v.Repaint(); } used.Add("clutches left " + Clutches()); File.AppendAllText(Log, "\n==== " + DateTime.Now + " freed " + how + "\n" + before + "used " + string.Join(", ", used) + "\n" + string.Join("\n", past) + "\n");
    }
    [MenuItem("World Tools/Mouse is stuck", false, 201)] static void Now() { Free("from the menu"); }
    [MenuItem("World Tools/Save a safety copy of the scene", false, 202)] static void Copy() { var s = EditorSceneManager.GetActiveScene(); Directory.CreateDirectory("SceneBackups"); Directory.CreateDirectory("WorldTools_Reports"); string p = "SceneBackups/unsaved_copy_" + DateTime.Now.ToString("yyyy-MM-dd_HHmm") + ".unity"; bool ok = EditorSceneManager.SaveScene(s, p, true); File.WriteAllText("WorldTools_Reports/copy.txt", ok + " " + p); }
}
#endif
