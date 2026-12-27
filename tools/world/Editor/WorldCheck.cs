// World Tools > Check: reads the open scene and writes reports. Nothing is changed.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Components;

public static class WorldCheck
{
    static IEnumerable<T> All<T>(bool hidden = true) where T : Component { return SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(hidden)); }
    static string P(Component c) { return WorldTools.PathOf(c.transform); }

    [MenuItem("World Tools/Check/World health", false, 30)] public static void Menu() { Health(); }
    public static string Health()
    {
        var s = new StringBuilder(); var warn = new List<string>(); s.AppendLine("scene " + SceneManager.GetActiveScene().path);
        var world = All<VRCSceneDescriptor>().ToArray(); if (world.Length != 1) warn.Add("the scene has " + world.Length + " VRC Scene Descriptors, it needs exactly 1"); else if (world[0].spawns == null || world[0].spawns.Length == 0 || world[0].spawns.All(x => x == null)) warn.Add("no spawn point is set");
        long tris = 0; var mats = new Dictionary<Material, long>(); var rows = new List<(long, string)>(); int live = 0;
        foreach (Renderer r in All<Renderer>(false)) { if (!r.enabled) continue; live++; Mesh m = MeshOf(r); long n = 0; if (m != null) for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3; tris += n; rows.Add((n, P(r))); foreach (Material x in r.sharedMaterials) if (x != null) { long v; mats.TryGetValue(x, out v); mats[x] = v + 1; } else warn.Add("empty material slot: " + P(r)); }
        s.AppendLine("renderers " + live + ", triangles " + tris.ToString("N0") + ", materials " + mats.Count);
        foreach (GameObject g in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject)) { int k = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g); if (k > 0) warn.Add(k + " missing script(s): " + WorldTools.PathOf(g.transform)); }
        var lights = All<Light>(false).Where(l => l.enabled && l.lightmapBakeType != LightmapBakeType.Baked).ToArray(); s.AppendLine("realtime or mixed lights " + lights.Length + (lights.Length > 0 ? ": " + string.Join(", ", lights.Take(20).Select(P)) : "")); if (lights.Count(l => l.shadows != LightShadows.None) > 1) warn.Add("more than one realtime light casts shadows, which is slow");
        foreach (var m in All<VRCMirrorReflection>()) if (m.gameObject.activeInHierarchy) warn.Add("mirror is on from the start, which halves the frame rate for everyone who sees it: " + P(m));
        foreach (var p in All<VRCPickup>()) { if (p.GetComponent<Collider>() == null) warn.Add("pickup has no collider: " + P(p)); if (p.GetComponent<VRCObjectSync>() == null) warn.Add("pickup isn't synced, others won't see it move: " + P(p)); }
        foreach (var c in All<Canvas>()) if (c.renderMode == RenderMode.WorldSpace && c.GetComponentInChildren<UnityEngine.UI.Selectable>(true) != null) { if (c.GetComponent<VRCUiShape>() == null) warn.Add("canvas needs a VRC Ui Shape to be clickable: " + P(c)); if (c.gameObject.layer == 5) warn.Add("canvas is on the UI layer, so it only works with the menu open: " + P(c)); }
        foreach (var a in All<AudioSource>()) if (a.spatialBlend > 0 && a.maxDistance > 100 && a.playOnAwake) warn.Add("sound can be heard " + a.maxDistance.ToString("0") + " m away: " + P(a));
        var tex = Textures(); long mem = tex.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)); s.AppendLine("textures " + tex.Count + ", about " + (mem / 1048576) + " MB in memory here"); s.AppendLine("lightmaps " + LightmapSettings.lightmaps.Length);
        s.AppendLine("\n== to look at: " + warn.Count); foreach (string w in warn.Take(100)) s.AppendLine("- " + w);
        s.AppendLine("\n== most triangles"); foreach (var r in rows.OrderByDescending(r => r.Item1).Take(20)) s.AppendLine(r.Item1.ToString("N0") + "  " + r.Item2);
        s.AppendLine("\n== biggest textures"); foreach (Texture t in tex.OrderByDescending(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)).Take(20)) s.AppendLine((UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t) / 1048576f).ToString("0.0") + " MB  " + t.width + "x" + t.height + "  " + AssetDatabase.GetAssetPath(t));
        s.AppendLine("\n== shaders"); foreach (var g in mats.GroupBy(m => m.Key.shader.name).OrderByDescending(g => g.Sum(m => m.Value))) s.AppendLine(g.Sum(m => m.Value) + " uses, " + g.Count() + " materials  " + g.Key);
        return WorldTools.Report("health.txt", s.ToString());
    }

    public static Mesh MeshOf(Renderer r) { var k = r as SkinnedMeshRenderer; if (k != null) return k.sharedMesh; var f = r.GetComponent<MeshFilter>(); return f != null ? f.sharedMesh : null; }
    public static List<Texture> Textures()
    {
        var set = new HashSet<Texture>(); foreach (Material m in All<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct()) foreach (int id in m.GetTexturePropertyNameIDs()) { Texture t = m.GetTexture(id); if (t != null && !(t is RenderTexture)) set.Add(t); }
        return set.ToList();
    }

    [MenuItem("World Tools/Check/List everything in the scene", false, 31)] public static void ListMenu() { List(); }
    /// One line per object: path, on or off, place, turn, size, mesh, materials, components. For reading a scene without opening it.
    public static string List()
    {
        var s = new StringBuilder("path\ton\tposition\trotation\tscale\tmesh\tmaterials\tcomponents\n");
        foreach (Transform t in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
        {
            var r = t.GetComponent<Renderer>(); Mesh m = r != null ? MeshOf(r) : null;
            s.AppendLine(string.Join("\t", WorldTools.PathOf(t), t.gameObject.activeInHierarchy ? "on" : "off", t.position.ToString("F2"), t.eulerAngles.ToString("F0"), t.lossyScale.ToString("F2"), m != null ? m.name + "/" + m.vertexCount : "", r != null ? string.Join("|", r.sharedMaterials.Select(x => x != null ? x.name : "none")) : "", string.Join(",", t.GetComponents<Component>().Where(c => c != null && !(c is Transform) && !(c is Renderer) && !(c is MeshFilter)).Select(c => c.GetType().Name))));
        }
        System.IO.Directory.CreateDirectory(WorldTools.Reports); System.IO.File.WriteAllText(WorldTools.Reports + "scene.tsv", s.ToString()); Debug.Log("World Tools: " + WorldTools.Reports + "scene.tsv"); return s.ToString();
    }
}
