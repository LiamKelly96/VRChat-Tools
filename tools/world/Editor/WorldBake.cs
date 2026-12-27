// World Tools > Bake lighting: sets the scene's light baking up well for VRChat and starts it. Draft is for looking, Good is for uploading.
// Writes WorldTools_Reports/bake.txt so Claude can tell when it is finished. Bakes on the processor, because the graphics card baker stalls when the card is busy.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WorldBake
{
    [MenuItem("World Tools/Bake lighting/Draft", false, 60)] static void Draft() { Bake(false); }
    [MenuItem("World Tools/Bake lighting/Good", false, 61)] static void Good() { Bake(true); }
    [MenuItem("World Tools/Bake lighting/Stop", false, 62)] public static void Stop() { Lightmapping.Cancel(); Lightmapping.bakeCompleted -= Done; Status("stopped"); }

    [MenuItem("World Tools/Bake lighting/Mark the selection as still, so light bakes onto it", false, 63)] static void Still() { foreach (GameObject g in Selection.gameObjects) MarkStill(g); }
    /// Things that move, get picked up or play animations are skipped.
    public static int MarkStill(GameObject root)
    {
        int n = 0; foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.GetComponentInParent<Rigidbody>(true) != null || r.GetComponentInParent<Animator>(true) != null || InDoor(r.transform)) continue;
            Undo.RecordObject(r.gameObject, "Mark as still"); GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic); n++;
        }
        return n;
    }
    static bool InDoor(Transform t) { foreach (WorldDoor d in Object.FindObjectsOfType<WorldDoor>(true)) if (d.hinge != null && t.IsChildOf(d.hinge)) return true; foreach (WorldBounce b in Object.FindObjectsOfType<WorldBounce>(true)) if (b.squash != null && t.IsChildOf(b.squash)) return true; return false; }

    public static bool Bake(bool good)
    {
        Scene s = SceneManager.GetActiveScene(); if (Lightmapping.isRunning) { Status("already baking"); return false; }
        if (string.IsNullOrEmpty(s.path)) { Status("save the scene first"); Debug.LogWarning("World Tools: save the scene first."); return false; }
        Settings(good); Lightmapping.bakeCompleted -= Done; Lightmapping.bakeCompleted += Done; Status("baking since " + System.DateTime.Now.ToString("HH:mm:ss"));
        if (Lightmapping.BakeAsync()) return true; Lightmapping.bakeCompleted -= Done; Status("failed to start"); return false;
    }
    public static LightingSettings Settings(bool good)
    {
        Scene s = SceneManager.GetActiveScene(); LightingSettings l;
        if (!Lightmapping.TryGetLightingSettings(out l) || l == null) { l = new LightingSettings { name = s.name + " Lighting" }; AssetDatabase.CreateAsset(l, AssetDatabase.GenerateUniqueAssetPath(System.IO.Path.ChangeExtension(s.path, null) + " Lighting.lighting")); Lightmapping.lightingSettings = l; }
        l.bakedGI = true; l.realtimeGI = false; l.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU; l.lightmapMaxSize = good ? 2048 : 1024; l.lightmapPadding = 4; l.lightmapResolution = good ? 25 : 8;
        l.directSampleCount = good ? 64 : 16; l.indirectSampleCount = good ? 512 : 64; l.environmentSampleCount = good ? 128 : 32; l.maxBounces = good ? 4 : 2; l.ao = true; l.aoMaxDistance = .5f;
        // Clean the grain off instead of blurring it.
        l.filteringMode = LightingSettings.FilterMode.Advanced; l.denoiserTypeDirect = l.denoiserTypeIndirect = l.denoiserTypeAO = LightingSettings.DenoiserType.OpenImage; l.filterTypeDirect = LightingSettings.FilterType.None; l.filterTypeIndirect = l.filterTypeAO = LightingSettings.FilterType.Gaussian; l.filteringGaussRadiusIndirect = l.filteringGaussRadiusAO = 2;
        l.directionalityMode = LightmapsMode.NonDirectional; l.lightmapCompression = LightmapCompression.NormalQuality; EditorUtility.SetDirty(l); return l;
    }
    static void Done() { Lightmapping.bakeCompleted -= Done; EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); Status("done " + System.DateTime.Now.ToString("HH:mm:ss") + ", lightmaps " + LightmapSettings.lightmaps.Length + ". Save the scene to keep it."); }
    static void Status(string t) { WorldTools.Report("bake.txt", t + "\n"); }
}
