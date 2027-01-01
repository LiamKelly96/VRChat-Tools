// World Tools > Add: ready-made doors, teleports, mirrors, seats and so on, already wired up, placed where the Scene view is looking.
// Also makes sure each script in Udon/ has its Udon program, which VRChat needs.
using System;
using System.IO;
using System.Linq;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Components;

[InitializeOnLoad]
public static class WorldTools
{
    public const string Reports = "WorldTools_Reports/";
    static readonly Type[] Scripts = { typeof(WorldDoor), typeof(WorldTeleport), typeof(WorldButton), typeof(WorldSeat), typeof(WorldBounce), typeof(WorldReturn), typeof(WorldQuietZone), typeof(WorldDimmer), typeof(WorldViewPanel) };

    static WorldTools() { EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) Programs(); }; }

    // ------------------------------------------------------------ shared by the other tools

    public static string PathOf(Transform t) { string s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
    /// Every report goes to WorldTools_Reports/ in the project folder, where Claude can read it.
    public static string Report(string file, string text) { Directory.CreateDirectory(Reports); File.WriteAllText(Reports + file, text); Debug.Log("World Tools: " + Reports + file + "\n" + text); return text; }
    /// Folder for things the tools make, such as copied materials and simplified meshes.
    public static string Folder(string name) { string p = "Assets"; foreach (string part in ("WorldTools_Made/" + name).Split('/')) { if (!AssetDatabase.IsValidFolder(p + "/" + part)) AssetDatabase.CreateFolder(p, part); p += "/" + part; } return p + "/"; }
    public static string FileName(string s) { foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Trim(); }
    /// Copies the settings you see in the Inspector to the Udon program. Needed after changing a field from code.
    public static void Save(UdonSharpBehaviour b) { EditorUtility.SetDirty(b); UdonSharpEditorUtility.CopyProxyToUdon(b); var u = UdonSharpEditorUtility.GetBackingUdonBehaviour(b); if (u != null) EditorUtility.SetDirty(u); }

    public static int Programs()
    {
        int made = 0;
        var have = AssetDatabase.FindAssets("t:UdonSharpProgramAsset").Select(g => AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(AssetDatabase.GUIDToAssetPath(g))).Where(a => a != null).Select(a => a.sourceCsScript).ToList();
        foreach (Type t in Scripts)
        {
            MonoScript script = AssetDatabase.FindAssets(t.Name + " t:MonoScript").Select(g => AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(s => s != null && s.GetClass() == t);
            if (script == null || have.Contains(script)) continue;
            var a = ScriptableObject.CreateInstance<UdonSharpProgramAsset>(); a.sourceCsScript = script;
            AssetDatabase.CreateAsset(a, Path.ChangeExtension(AssetDatabase.GetAssetPath(script), ".asset")); made++;
        }
        if (made > 0) { AssetDatabase.SaveAssets(); UdonSharpProgramAsset.CompileAllCsPrograms(true); }
        return made;
    }

    [MenuItem("World Tools/Recompile Udon scripts", false, 200)]
    public static void Recompile() { Programs(); UdonSharpProgramAsset.CompileAllCsPrograms(true); Report("udon.txt", "Udon script errors: " + UdonSharpProgramAsset.AnyUdonSharpScriptHasError() + "\n"); }

    // ------------------------------------------------------------ Add

    static Vector3 Spot()
    {
        SceneView v = SceneView.lastActiveSceneView; if (v == null || v.camera == null) return Vector3.zero;
        RaycastHit hit; if (Physics.Raycast(v.camera.transform.position, v.camera.transform.forward, out hit, 60f)) return hit.point;
        return v.pivot;
    }
    static GameObject New(string name, Vector3 at) { var g = new GameObject(name); g.transform.position = at; Undo.RegisterCreatedObjectUndo(g, "Add " + name); return g; }
    static GameObject Shape(PrimitiveType p, string name, Transform parent, Vector3 pos, Vector3 size, Material m, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(p); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = size;
        if (m != null) g.GetComponent<Renderer>().sharedMaterial = m; if (!collider) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
    }
    static Material Mat(string name, Color c, bool glow = false)
    {
        string path = Folder("Materials") + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m != null) return m;
        m = new Material(Shader.Find("Standard")) { color = c, enableInstancing = true }; if (glow) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 1.5f); }
        AssetDatabase.CreateAsset(m, path); return m;
    }
    static T Udon<T>(GameObject g) where T : UdonSharpBehaviour { Programs(); return UdonSharpUndo.AddComponent<T>(g); }
    static GameObject Done(GameObject g) { Selection.activeGameObject = g; EditorSceneManager.MarkSceneDirty(g.scene); return g; }

    [MenuItem("World Tools/Add/Door", false, 10)] public static void MenuDoor() { Door(Spot()); }
    public static GameObject Door(Vector3 at)
    {
        var root = New("Door", at); var hinge = new GameObject("Hinge").transform; hinge.SetParent(root.transform, false); hinge.localPosition = new Vector3(-.45f, 0, 0);
        var panel = Shape(PrimitiveType.Cube, "Panel", hinge, new Vector3(.45f, 1.05f, 0), new Vector3(.9f, 2.1f, .05f), Mat("Door", new Color(.42f, .27f, .17f)));
        Shape(PrimitiveType.Sphere, "Handle", hinge, new Vector3(.82f, 1f, -.05f), Vector3.one * .07f, Mat("Handle", new Color(.8f, .7f, .4f)), false);
        var d = Udon<WorldDoor>(panel); d.hinge = hinge; Save(d); return Done(root);
    }

    [MenuItem("World Tools/Add/Pair of walk-through teleports", false, 11)] public static void MenuTeleports() { Teleports(Spot()); }
    public static GameObject Teleports(Vector3 at)
    {
        var root = New("Teleports", at); var m = Mat("Portal", new Color(.3f, .7f, 1f), true); var gate = new WorldTeleport[2]; var exits = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var g = new GameObject(i == 0 ? "Gate A" : "Gate B"); g.transform.SetParent(root.transform, false); g.transform.localPosition = new Vector3(i * 4f, 0, 0);
            var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.center = new Vector3(0, 1.1f, 0); c.size = new Vector3(1.2f, 2.2f, .3f);
            Shape(PrimitiveType.Cube, "Left", g.transform, new Vector3(-.65f, 1.1f, 0), new Vector3(.1f, 2.2f, .1f), m); Shape(PrimitiveType.Cube, "Right", g.transform, new Vector3(.65f, 1.1f, 0), new Vector3(.1f, 2.2f, .1f), m); Shape(PrimitiveType.Cube, "Top", g.transform, new Vector3(0, 2.25f, 0), new Vector3(1.4f, .1f, .1f), m);
            exits[i] = new GameObject("Arrive here").transform; exits[i].SetParent(g.transform, false); exits[i].localPosition = new Vector3(0, 0, -1.2f); exits[i].localRotation = Quaternion.Euler(0, 180, 0); gate[i] = Udon<WorldTeleport>(g);
        }
        for (int i = 0; i < 2; i++) { gate[i].exit = exits[1 - i]; Save(gate[i]); }
        return Done(root);
    }

    [MenuItem("World Tools/Add/Button that switches the selected objects", false, 12)] public static void MenuButton() { Button(Spot(), Selection.gameObjects.Where(g => g.scene.IsValid()).ToArray()); }
    public static GameObject Button(Vector3 at, GameObject[] targets)
    {
        var root = New("Button", at); Shape(PrimitiveType.Cylinder, "Post", root.transform, new Vector3(0, .5f, 0), new Vector3(.12f, .5f, .12f), Mat("Post", new Color(.25f, .25f, .28f)));
        var cap = Shape(PrimitiveType.Sphere, "Cap", root.transform, new Vector3(0, 1.05f, 0), new Vector3(.18f, .12f, .18f), Mat("Button off", new Color(.5f, .12f, .12f)));
        var b = Udon<WorldButton>(cap); b.targets = targets; b.startsOn = targets.Length > 0 && targets[0].activeSelf; b.cap = cap.GetComponent<MeshRenderer>(); b.offMaterial = Mat("Button off", new Color(.5f, .12f, .12f)); b.onMaterial = Mat("Button on", new Color(.2f, .9f, .4f), true); Save(b); return Done(root);
    }

    [MenuItem("World Tools/Add/Mirror with a button", false, 13)] public static void MenuMirror() { Mirror(Spot()); }
    public static GameObject Mirror(Vector3 at)
    {
        var root = New("Mirror", at); var glass = Shape(PrimitiveType.Quad, "Glass", root.transform, new Vector3(0, 1.3f, 0), new Vector3(3f, 2.2f, 1f), null, false); glass.layer = 4;
        string path = Folder("Materials") + "Mirror.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find("FX/MirrorReflection")); AssetDatabase.CreateAsset(m, path); } glass.GetComponent<Renderer>().sharedMaterial = m;
        var so = new SerializedObject(glass.AddComponent<VRCMirrorReflection>()); var layers = so.FindProperty("m_ReflectLayers"); if (layers != null) layers.intValue = ~((1 << 4) | (1 << 5) | (1 << 10) | (1 << 12) | (1 << 19)); so.ApplyModifiedPropertiesWithoutUndo(); // everything but water, menus and your own headless body
        var button = Button(at, new[] { glass }); button.name = "Mirror button"; button.transform.SetParent(root.transform, false); button.transform.localPosition = new Vector3(1.9f, 0, -.4f);
        var b = button.GetComponentInChildren<WorldButton>(); b.startsOn = false; b.autoOffDistance = 8f; b.textOff = "Mirror on"; b.textOn = "Mirror off";
        b.others = UnityEngine.Object.FindObjectsOfType<WorldButton>(true).Where(o => o != b && o.targets != null && o.targets.Any(t => t != null && t.GetComponent<VRCMirrorReflection>() != null)).ToArray();
        foreach (WorldButton o in b.others) { o.others = (o.others ?? new WorldButton[0]).Append(b).Distinct().ToArray(); Save(o); }
        glass.SetActive(false); Save(b); return Done(root);
    }

    [MenuItem("World Tools/Add/Seat", false, 14)] public static void MenuSeat() { Seat(Spot()); }
    public static GameObject Seat(Vector3 at)
    {
        var g = New("Seat", at); var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.center = new Vector3(0, .45f, 0); c.size = new Vector3(.55f, .3f, .55f);
        Shape(PrimitiveType.Cube, "Cushion (replace me)", g.transform, new Vector3(0, .22f, 0), new Vector3(.55f, .44f, .55f), Mat("Cushion", new Color(.35f, .4f, .6f)));
        var sit = new GameObject("Sit here").transform; sit.SetParent(g.transform, false); sit.localPosition = new Vector3(0, .44f, 0); var leave = new GameObject("Stand here").transform; leave.SetParent(g.transform, false); leave.localPosition = new Vector3(0, 0, .75f);
        var st = g.AddComponent<VRCStation>(); st.stationEnterPlayerLocation = sit; st.stationExitPlayerLocation = leave; st.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize; st.canUseStationFromStation = true; st.seated = true;
        var s = Udon<WorldSeat>(g); s.sit = sit; s.InteractionText = "Sit"; Save(s); return Done(g);
    }

    [MenuItem("World Tools/Add/Bouncer", false, 15)] public static void MenuBouncer() { Bouncer(Spot()); }
    public static GameObject Bouncer(Vector3 at)
    {
        var g = New("Bouncer", at); var look = Shape(PrimitiveType.Cylinder, "Pad", g.transform, new Vector3(0, .1f, 0), new Vector3(1.2f, .1f, 1.2f), Mat("Bouncer", new Color(.9f, .35f, .6f)));
        var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.center = new Vector3(0, .45f, 0); c.size = new Vector3(1f, .5f, 1f); var b = Udon<WorldBounce>(g); b.squash = look.transform; Save(b); return Done(g);
    }

    [MenuItem("World Tools/Add/Turn the selected object into a pickup that returns", false, 16)]
    public static void MenuPickup() { var g = Selection.activeGameObject; if (g == null || !g.scene.IsValid()) { EditorUtility.DisplayDialog("World Tools", "Select an object in the scene first.", "OK"); return; } Pickup(g); }
    public static GameObject Pickup(GameObject g)
    {
        if (g.GetComponent<Collider>() == null) { var c = g.AddComponent<MeshCollider>(); c.convex = true; } foreach (var m in g.GetComponents<MeshCollider>()) m.convex = true;
        GameObjectUtility.SetStaticEditorFlags(g, 0); if (g.GetComponent<Rigidbody>() == null) g.AddComponent<Rigidbody>(); if (g.GetComponent<VRCPickup>() == null) g.AddComponent<VRCPickup>(); if (g.GetComponent<VRCObjectSync>() == null) g.AddComponent<VRCObjectSync>();
        if (g.GetComponent<WorldReturn>() == null) Save(Udon<WorldReturn>(g)); return Done(g);
    }

    [MenuItem("World Tools/Add/Quiet zone (speakers under the selection are only heard inside)", false, 17)] public static void MenuQuiet() { Quiet(Spot(), Selection.gameObjects.SelectMany(g => g.GetComponentsInChildren<AudioSource>(true)).Distinct().ToArray()); }
    public static GameObject Quiet(Vector3 at, AudioSource[] speakers)
    {
        var g = New("Quiet zone", at); g.layer = 2; var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.center = new Vector3(0, 1.5f, 0); c.size = new Vector3(6, 3, 6); var q = Udon<WorldQuietZone>(g); q.room = c; q.speakers = speakers; Save(q); return Done(g);
    }

    [MenuItem("World Tools/Add/Light dimmer for the selected room", false, 18)] public static void MenuDimmer() { Dimmer(Spot(), Selection.activeGameObject); }
    public static GameObject Dimmer(Vector3 at, GameObject room)
    {
        var g = New("Light dimmer", at + Vector3.up * 1.3f); g.transform.localScale = Vector3.one * .002f; var cv = g.AddComponent<Canvas>(); cv.renderMode = RenderMode.WorldSpace; g.AddComponent<GraphicRaycaster>(); var rt = (RectTransform)g.transform; rt.sizeDelta = new Vector2(320, 110);
        g.AddComponent<VRCUiShape>(); var bc = g.GetComponent<BoxCollider>(); if (bc == null) bc = g.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(320, 110, 1);
        var back = new GameObject("Back", typeof(RectTransform)).AddComponent<Image>(); back.transform.SetParent(g.transform, false); back.color = new Color(.08f, .09f, .12f, .92f); back.rectTransform.sizeDelta = new Vector2(320, 110);
        var text = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>(); text.transform.SetParent(g.transform, false); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 28; text.alignment = TextAnchor.MiddleCenter; text.color = Color.white; text.text = "Lights  100%"; text.rectTransform.sizeDelta = new Vector2(300, 40); text.rectTransform.anchoredPosition = new Vector2(0, 26);
        var s = DefaultControls.CreateSlider(new DefaultControls.Resources()); s.transform.SetParent(g.transform, false); var sr = (RectTransform)s.transform; sr.sizeDelta = new Vector2(270, 32); sr.anchoredPosition = new Vector2(0, -22); var slider = s.GetComponent<Slider>(); slider.value = 1f; slider.navigation = new Navigation { mode = Navigation.Mode.None };
        foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0; // on the UI layer it would only work with the menu open
        var d = Udon<WorldDimmer>(g); d.slider = slider; d.label = text;
        d.lights = (room != null ? room.GetComponentsInChildren<Light>(true) : UnityEngine.Object.FindObjectsOfType<Light>()).Where(l => l.lightmapBakeType != LightmapBakeType.Baked).ToArray();
        d.renderers = room != null ? room.GetComponentsInChildren<Renderer>(true).Where(r => (r is MeshRenderer || r is SkinnedMeshRenderer) && r.GetComponent<VRCMirrorReflection>() == null).ToArray() : new Renderer[0]; Save(d);
        UnityEventTools.AddStringPersistentListener(slider.onValueChanged, UdonSharpEditorUtility.GetBackingUdonBehaviour(d).SendCustomEvent, nameof(WorldDimmer.SliderChanged)); return Done(g);
    }
}
