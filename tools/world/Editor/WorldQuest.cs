// World Tools > Make Quest version of this scene
//
// Makes a second scene, "<this scene> Quest", for uploading the same world for Quest and Android. The PC scene isn't changed.
// In the copy: Unity's own heavy materials become VRChat's mobile ones, realtime shadows and post processing go off, and mirrors get smaller.
// Textures get Quest sizes and formats, which only count when building for Android. Custom shaders are left alone and listed in the report.
// Change the PC scene, then run it again to renew the Quest one. Anything you changed by hand in the Quest scene is replaced.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Components;
using VRC.SDKBase.Editor.BuildPipeline;

public static class WorldQuest
{
    public const string Ending = " Quest.unity";
    static string To(string from) { return Path.ChangeExtension(from, null) + Ending; }

    [MenuItem("World Tools/Make Quest version of this scene", false, 70)]
    static void Menu()
    {
        string from = SceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(from)) { EditorUtility.DisplayDialog("World Tools", "Save the scene first.", "OK"); return; }
        if (from.EndsWith(Ending)) { EditorUtility.DisplayDialog("World Tools", "This is the Quest scene. Open the PC scene first.", "OK"); return; }
        if (File.Exists(To(from)) && !EditorUtility.DisplayDialog("World Tools", "Replace the Quest scene with a fresh one made from this scene? Changes made by hand in the Quest scene are lost.", "Replace", "Cancel")) return;
        Make();
    }

    /// Returns the report. Saves the open scene, then leaves the Quest scene open.
    public static string Make()
    {
        var log = new StringBuilder(); Scene pc = SceneManager.GetActiveScene(); if (string.IsNullOrEmpty(pc.path) || pc.path.EndsWith(Ending)) return "open and save the PC scene first";
        EditorSceneManager.SaveScene(pc); string to = To(pc.path); if (File.Exists(to)) AssetDatabase.DeleteAsset(to); if (!AssetDatabase.CopyAsset(pc.path, to)) return WorldTools.Report("quest.txt", "couldn't copy the scene");
        Scene q = EditorSceneManager.OpenScene(to, OpenSceneMode.Single); Materials(log, WorldTools.Folder("Quest/" + WorldTools.FileName(Path.GetFileNameWithoutExtension(pc.path)))); Rest(log); Textures(log);
        EditorSceneManager.MarkSceneDirty(q); EditorSceneManager.SaveScene(q); AssetDatabase.SaveAssets(); log.AppendLine("READY " + to + "\nIn the VRChat SDK, choose Android and upload this scene to the same world."); return WorldTools.Report("quest.txt", log.ToString());
    }

    static IEnumerable<T> All<T>() where T : Component { return SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)); }
    static bool Unitys(string shader) { return shader == "Standard" || shader == "Standard (Specular setup)" || shader.StartsWith("Autodesk") || shader.StartsWith("Legacy Shaders/") || shader.StartsWith("Mobile/"); }

    static void Materials(StringBuilder log, string dir)
    {
        var map = new Dictionary<Material, Material>(); var left = new Dictionary<string, HashSet<string>>(); int slots = 0;
        void Leave(Material m, string why) { HashSet<string> h; if (!left.TryGetValue(why, out h)) left[why] = h = new HashSet<string>(); h.Add(m.name); }
        Material Swap(Material m)
        {
            if (m == null) return null; Material n; if (map.TryGetValue(m, out n)) return n; map[m] = m; string s = m.shader.name;
            if (s.StartsWith("VRChat/Mobile/") || s.StartsWith("UI/") || s.StartsWith("TextMeshPro/") || s.StartsWith("FX/Mirror") || s.StartsWith("Skybox/")) return m;
            if (!Unitys(s)) { Leave(m, "custom shader, check it on Quest: " + s); return m; }
            bool standard = s.StartsWith("Standard") || s.StartsWith("Autodesk"); float mode = standard && m.HasProperty("_Mode") ? m.GetFloat("_Mode") : 0; if (mode == 1 || s.Contains("Cutout")) { Leave(m, "cut-out, no mobile version: " + s); return m; }
            string want = s.Contains("Additive") ? "VRChat/Mobile/Particles/Additive" : mode >= 2 || s.Contains("Transparent") || s.Contains("Alpha Blended") ? "VRChat/Mobile/Particles/Alpha Blended" : s.Contains("Particles") ? null : "VRChat/Mobile/Standard Lite";
            Shader sh = want != null ? Shader.Find(want) : null; if (sh == null) { Leave(m, "no mobile version found: " + s); return m; }
            n = new Material(m) { shader = sh, enableInstancing = true }; if (!m.IsKeywordEnabled("_EMISSION")) n.DisableKeyword("_EMISSION"); n.globalIlluminationFlags = m.globalIlluminationFlags; if (want.Contains("Particles")) n.renderQueue = -1;
            AssetDatabase.CreateAsset(n, AssetDatabase.GenerateUniqueAssetPath(dir + WorldTools.FileName(m.name) + ".mat")); return map[m] = n;
        }
        AssetDatabase.DeleteAsset(dir.TrimEnd('/')); Directory.CreateDirectory(dir); AssetDatabase.Refresh();
        foreach (Renderer r in All<Renderer>().ToArray())
        {
            var ms = r.sharedMaterials; bool any = false; for (int i = 0; i < ms.Length; i++) { Material n = Swap(ms[i]); if (n != ms[i]) { ms[i] = n; any = true; slots++; } }
            if (any) { r.sharedMaterials = ms; Keep(r); }
        }
        // Udon scripts that hold materials (buttons, for example) should use the copies too.
        foreach (UdonSharp.UdonSharpBehaviour b in All<UdonSharp.UdonSharpBehaviour>().ToArray())
        {
            var so = new SerializedObject(b); var p = so.GetIterator(); bool any = false; while (p.Next(true)) { if (p.propertyType != SerializedPropertyType.ObjectReference) continue; var m = p.objectReferenceValue as Material; if (m == null) continue; Material n = Swap(m); if (n != m) { p.objectReferenceValue = n; any = true; } }
            if (any) { so.ApplyModifiedPropertiesWithoutUndo(); WorldTools.Save(b); Keep(b); }
        }
        log.AppendLine("materials swapped for mobile ones: " + map.Count(k => k.Key != k.Value) + ", in " + slots + " places"); foreach (var l in left) log.AppendLine("left as is, " + l.Key + ": " + string.Join(", ", l.Value.Take(15)) + (l.Value.Count > 15 ? " and " + (l.Value.Count - 15) + " more" : ""));
    }
    static void Keep(Object o) { EditorUtility.SetDirty(o); if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o); }

    static void Rest(StringBuilder log)
    {
        int shadows = 0, mirrors = 0, post = 0; long tris = 0; foreach (Light l in All<Light>()) if (l.lightmapBakeType != LightmapBakeType.Baked && l.shadows != LightShadows.None) { l.shadows = LightShadows.None; Keep(l); shadows++; }
        foreach (var m in All<VRCMirrorReflection>()) { var so = new SerializedObject(m); Choose(so, "mirrorResolution", "X512"); Choose(so, "maximumAntialiasing", "X2"); so.ApplyModifiedPropertiesWithoutUndo(); Keep(m); mirrors++; }
        foreach (Behaviour b in All<Behaviour>()) if (b != null && b.enabled && b.GetType().Name.StartsWith("PostProcess")) { b.enabled = false; Keep(b); post++; }
        foreach (Renderer r in All<Renderer>()) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; Mesh m = WorldCheck.MeshOf(r); if (m != null) for (int i = 0; i < m.subMeshCount; i++) tris += m.GetIndexCount(i) / 3; }
        var live = All<Light>().Where(l => l.enabled && l.gameObject.activeInHierarchy && l.lightmapBakeType != LightmapBakeType.Baked).ToArray(); log.AppendLine("realtime shadows switched off " + shadows + ", mirrors made smaller " + mirrors + ", post processing switched off " + post); if (live.Length > 0) log.AppendLine("still " + live.Length + " realtime or mixed lights, best baked: " + string.Join(", ", live.Take(15).Select(l => WorldTools.PathOf(l.transform))));
        log.AppendLine("triangles " + tris.ToString("N0") + (tris > 100000 ? ", which is a lot for Quest. Try Simplify on the heaviest (see Check > World health)" : ""));
    }
    static void Choose(SerializedObject so, string field, string value) { var p = so.FindProperty(field); if (p == null) return; int i = System.Array.IndexOf(p.enumNames, value); if (i >= 0) p.enumValueIndex = i; }

    static void Textures(StringBuilder log)
    {
        int n = 0; foreach (Texture x in WorldCheck.Textures())
        {
            var t = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(x)) as TextureImporter; if (t == null || t.textureType == TextureImporterType.Lightmap || !t.assetPath.StartsWith("Assets/")) continue;
            var a = t.GetPlatformTextureSettings("Android"); if (a.overridden) continue; // someone already chose
            a.overridden = true; a.maxTextureSize = Mathf.Min(1024, t.maxTextureSize); a.format = t.textureType == TextureImporterType.NormalMap ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6; t.SetPlatformTextureSettings(a); t.SaveAndReimport(); n++;
        }
        log.AppendLine("textures given Quest settings: " + n);
    }
}

/// The two scenes share one world, so uploading the wrong one would replace the other's look. This asks first.
class WorldQuestGuard : IVRCSDKBuildRequestedCallback
{
    public int callbackOrder => -49;
    public bool OnBuildRequested(VRCSDKRequestedBuildType type, BuildTarget target)
    {
        if (type != VRCSDKRequestedBuildType.Scene) return true; string path = SceneManager.GetActiveScene().path; bool quest = path.EndsWith(WorldQuest.Ending), mobile = target == BuildTarget.Android || target == BuildTarget.iOS;
        if (quest && !mobile) return EditorUtility.DisplayDialog("World Tools", "This is the Quest scene, but the SDK is set to Windows. Uploading it would replace your PC world with the lighter look.", "Upload anyway", "Cancel");
        if (!quest && mobile && File.Exists(Path.ChangeExtension(path, null) + WorldQuest.Ending)) return EditorUtility.DisplayDialog("World Tools", "This is the PC scene, but the SDK is set to Android. There is a Quest version of this scene.", "Upload anyway", "Cancel");
        return true;
    }
}
