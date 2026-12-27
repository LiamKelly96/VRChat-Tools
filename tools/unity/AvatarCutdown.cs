// Makes a cut-down copy of an avatar: one outfit always on, the other outfits gone, the Radial Inventory (RISV4) outfit menu gone, every other toggle kept.
// The original is never changed. The copy gets its own FX controller, menu and parameters, and no blueprint ID, so it uploads as a new avatar.
// Edit the settings below, then: Tools > Avatar Cutdown > 1 Make the copy, then 2 Test the copy. Results go to AvatarCutdown/ in the project folder.
#if UNITY_EDITOR
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Security.Cryptography; using System.Text;
using UnityEditor; using UnityEditor.Animations; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Animations; using UnityEngine.Playables; using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components; using VRC.SDK3.Avatars.ScriptableObjects;
public static class AvatarCutdown
{
    const string Source = "Chiffon_kisekae", Copy = "Chiffon_Animations", Keep = "2 Chrome Decay", Prefix = "RISV4", Dir = "Assets/AvatarCutdown/Generated/", Out = "AvatarCutdown/", Picture = "PepeSilvia"; // Picture: the toggle to photograph for the upload picture
    static readonly string[] Remove = { "1 casual sweats ", "3 stay home", "Christmas_ToyMaker_Pants" };
    // the clip an outfit's own switch plays while that outfit is off. Its body shapes are set on the copy for good, because the switch is gone.
    const string BodyClip = "Assets/OutfitRetargetingSystem/Outputs/finalized_20261219_213614_Christmas_ToyMaker_Pants/blund up.anim";
    static readonly string[] Toggles = { "PepeSilvia", "AngoGablogian", "StartedBlasting", "TransporterOfGods", "WrongBasement", "BrainImplosion", "NapoleonDance", "NobodyLook", "TheLiquor" };

    static VRCAvatarDescriptor Find(string n) { return UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>(true).FirstOrDefault(a => a.name == n && !a.transform.parent); }
    static Transform Child(Transform t, string n) { return t.Cast<Transform>().FirstOrDefault(c => c.name.Trim() == n.Trim()); }
    static void Log(string s) { Directory.CreateDirectory(Out); File.WriteAllText(Out + "log.txt", DateTime.Now + "\n" + s); Debug.Log(s); }
    static string Print(GameObject g) // a fingerprint of every object and component, to prove the original did not change
    {
        var sb = new StringBuilder(); foreach (var t in g.GetComponentsInChildren<Transform>(true)) { sb.Append(t.name).Append(t.gameObject.activeSelf); foreach (var c in t.GetComponents<Component>()) if (c) sb.Append(EditorJsonUtility.ToJson(c)); }
        using (var m = MD5.Create()) return BitConverter.ToString(m.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()))).Replace("-", "") + " objects " + g.GetComponentsInChildren<Transform>(true).Length;
    }
    static string Files(IEnumerable<UnityEngine.Object> os) { using (var m = MD5.Create()) return string.Join(" ", os.Select(o => BitConverter.ToString(m.ComputeHash(File.ReadAllBytes(AssetDatabase.GetAssetPath(o)))).Replace("-", "").Substring(0, 8))); }
    static T Clone<T>(T a, string name) where T : UnityEngine.Object { var p = AssetDatabase.GetAssetPath(a); var q = Dir + name + Path.GetExtension(p); if (!AssetDatabase.CopyAsset(p, q)) throw new Exception("could not copy " + p); return AssetDatabase.LoadAssetAtPath<T>(q); }
    static bool IsRis(VRCExpressionsMenu m, int depth = 0) { return m && depth < 6 && (m.controls.Any(c => c.parameter != null && (c.parameter.name ?? "").StartsWith(Prefix)) || m.controls.Any(c => IsRis(c.subMenu, depth + 1))); }

    [MenuItem("Tools/Avatar Cutdown/1 Make the copy")]
    public static void Make()
    {
        GameObject go = null; var sb = new StringBuilder();
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Unity is in play mode.");
            var scene = SceneManager.GetActiveScene(); if (scene.isDirty) throw new Exception("The scene has unsaved changes. Save it first.");
            var src = Find(Source); if (!src) throw new Exception("No avatar called " + Source); if (Find(Copy)) throw new Exception(Copy + " is already in the scene.");
            foreach (var n in Remove.Concat(new[] { Keep })) if (!Child(src.transform, n)) throw new Exception("No outfit called '" + n + "'");
            Directory.CreateDirectory(Out); File.Copy(scene.path, Out + "scene_before_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity");
            var fx0 = src.baseAnimationLayers.First(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX).animatorController; var shared = new UnityEngine.Object[] { fx0, src.expressionsMenu, src.expressionParameters }; string p0 = Print(src.gameObject), f0 = Files(shared);

            Selection.activeGameObject = src.gameObject; Unsupported.DuplicateGameObjectsUsingPasteboard(); go = Selection.activeGameObject; if (!go || go == src.gameObject) { go = null; throw new Exception("Unity did not duplicate the avatar."); }
            go.name = Copy; go.transform.position = src.transform.position + src.transform.right * 1.5f; var d = go.GetComponent<VRCAvatarDescriptor>(); sb.AppendLine("still linked to its prefab: " + PrefabUtility.IsAnyPrefabInstanceRoot(go));
            foreach (var n in Remove) { UnityEngine.Object.DestroyImmediate(Child(go.transform, n).gameObject); sb.AppendLine("removed " + n); }
            Child(go.transform, Keep).gameObject.SetActive(true);

            AssetDatabase.DeleteAsset(Dir.TrimEnd('/')); Directory.CreateDirectory(Dir); AssetDatabase.Refresh();
            var fx = (AnimatorController)Clone(fx0, Copy + "_FX"); for (int i = fx.layers.Length - 1; i >= 0; i--) if (fx.layers[i].name.StartsWith(Prefix)) { sb.AppendLine("removed layer " + fx.layers[i].name); fx.RemoveLayer(i); }
            foreach (var p in fx.parameters.Where(p => p.name.StartsWith(Prefix)).ToArray()) fx.RemoveParameter(p); EditorUtility.SetDirty(fx);
            var par = Clone(src.expressionParameters, Copy + "_Parameters"); sb.AppendLine("removed parameters " + string.Join(", ", par.parameters.Where(p => p.name.StartsWith(Prefix)).Select(p => p.name))); par.parameters = par.parameters.Where(p => !p.name.StartsWith(Prefix)).ToArray(); EditorUtility.SetDirty(par);
            var menu = Clone(src.expressionsMenu, Copy + "_Menu"); sb.AppendLine("removed menu " + string.Join(", ", menu.controls.Where(c => IsRis(c.subMenu)).Select(c => c.name))); menu.controls = menu.controls.Where(c => !IsRis(c.subMenu)).ToList(); menu.Parameters = par; EditorUtility.SetDirty(menu);
            var ls = d.baseAnimationLayers; for (int i = 0; i < ls.Length; i++) if (ls[i].type == VRCAvatarDescriptor.AnimLayerType.FX) ls[i].animatorController = fx; d.baseAnimationLayers = ls; d.expressionsMenu = menu; d.expressionParameters = par; EditorUtility.SetDirty(d); PrefabUtility.RecordPrefabInstancePropertyModifications(d);
            var pm = go.GetComponent<VRC.Core.PipelineManager>(); sb.AppendLine("original's upload ID " + src.GetComponent<VRC.Core.PipelineManager>().blueprintId); pm.blueprintId = ""; EditorUtility.SetDirty(pm); PrefabUtility.RecordPrefabInstancePropertyModifications(pm);

            var bc = AssetDatabase.LoadAssetAtPath<AnimationClip>(BodyClip); if (!bc) throw new Exception("No clip " + BodyClip);
            foreach (var b in AnimationUtility.GetCurveBindings(bc)) { var t = go.transform.Find(b.path); var r = t ? t.GetComponent<SkinnedMeshRenderer>() : null; if (!r || !b.propertyName.StartsWith("blendShape.")) { sb.AppendLine("  skipped " + b.path + " " + b.propertyName); continue; } int k = r.sharedMesh.GetBlendShapeIndex(b.propertyName.Substring(11)); if (k < 0) continue; var cv = AnimationUtility.GetEditorCurve(bc, b); float v = cv[cv.length - 1].value, was = r.GetBlendShapeWeight(k); if (Mathf.Abs(v - was) > .01f) { r.SetBlendShapeWeight(k, v); sb.AppendLine("  " + b.path + " " + b.propertyName + " " + was + " to " + v); } EditorUtility.SetDirty(r); PrefabUtility.RecordPrefabInstancePropertyModifications(r); }

            AssetDatabase.SaveAssets(); string p1 = Print(src.gameObject), f1 = Files(shared); sb.AppendLine("original before " + p0 + " | " + f0).AppendLine("original after  " + p1 + " | " + f1); if (p0 != p1 || f0 != f1) throw new Exception("The original changed, so nothing was saved.\n" + sb);
            EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new Exception("could not save the scene"); sb.AppendLine("children: " + string.Join(", ", go.transform.Cast<Transform>().Select(t => t.name + (t.gameObject.activeSelf ? "" : " (off)")))).AppendLine("copy objects " + go.GetComponentsInChildren<Transform>(true).Length); Log(sb + "COPY OK\n");
        }
        catch (Exception e) { if (go) UnityEngine.Object.DestroyImmediate(go); Log("FAILED " + e); throw; }
    }

    // Takes the toggles in the Toggles list, and the Animations submenu, off the original once the copy has them. Only the scene changes: the toggles' own files stay, because the copy uses them.
    [MenuItem("Tools/Avatar Cutdown/3 Take the toggles off the original")]
    public static void TakeOff()
    {
        var sb = new StringBuilder("TAKE OFF\n"); var scene = SceneManager.GetActiveScene(); bool touched = false; string backup = "";
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Unity is in play mode."); if (scene.isDirty) throw new Exception("The scene has unsaved changes. Save it first.");
            var src = Find(Source); var cp = Find(Copy); if (!src || !cp) throw new Exception("Both avatars need to be in the scene.");
            foreach (var n in Toggles.Concat(new[] { "Animations Menu" })) if (!Child(cp.transform, n)) throw new Exception("The copy has no " + n + ", so nothing was removed.");
            backup = Out + "scene_before_takeoff_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity"; File.Copy(scene.path, backup); string c0 = Print(cp.gameObject), id = src.GetComponent<VRC.Core.PipelineManager>().blueprintId; var kids = src.transform.Cast<Transform>().Select(t => t.name).ToArray();
            touched = true; foreach (var n in Toggles.Concat(new[] { "Animations Menu" })) { var t = Child(src.transform, n); if (!t) { sb.AppendLine("not there: " + n); continue; } UnityEngine.Object.DestroyImmediate(t.gameObject); sb.AppendLine("removed " + n); }
            string c1 = Print(cp.gameObject); sb.AppendLine("copy before " + c0).AppendLine("copy after  " + c1); if (c0 != c1) throw new Exception("The copy changed, so nothing was saved."); if (src.GetComponent<VRC.Core.PipelineManager>().blueprintId != id) throw new Exception("The upload ID changed.");
            EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new Exception("could not save the scene"); sb.AppendLine("upload ID " + id).AppendLine("left on the original: " + string.Join(", ", src.transform.Cast<Transform>().Select(t => t.name + (t.gameObject.activeSelf ? "" : " (off)")))).AppendLine("backup " + backup).AppendLine("TAKE OFF OK"); File.WriteAllText(Out + "takeoff.txt", sb.ToString()); Debug.Log(sb);
        }
        catch (Exception e) { File.WriteAllText(Out + "takeoff.txt", sb + "FAILED " + e); if (touched) EditorSceneManager.OpenScene(scene.path); throw; }
    }

    [MenuItem("Tools/Avatar Cutdown/2 Test the copy")]
    public static void Test()
    {
        GameObject go = null, cam = null, lamp = null; var g = default(PlayableGraph); var sb = new StringBuilder("TEST\n");
        try
        {
            var src = Find(Copy); var org = Find(Source); sb.AppendLine("upload IDs: original '" + org.GetComponent<VRC.Core.PipelineManager>().blueprintId + "', copy '" + src.GetComponent<VRC.Core.PipelineManager>().blueprintId + "'");
            int stray = 0, missing = 0; foreach (var c in src.GetComponentsInChildren<Component>(true)) { if (!c) { missing++; continue; } var so = new SerializedObject(c); var it = so.GetIterator(); while (it.Next(true)) if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue) { var o = it.objectReferenceValue; var t = o is GameObject go1 ? go1.transform : o is Component c1 ? c1.transform : null; if (t && t.gameObject.scene.IsValid() && t.IsChildOf(org.transform)) { stray++; sb.AppendLine("  points at the original: " + c.name + "." + it.propertyPath); } } }
            sb.AppendLine("links back to the original " + stray + ", missing scripts " + missing);
            go = UnityEngine.Object.Instantiate(src.gameObject); go.name = "Cutdown_Test"; go.transform.SetPositionAndRotation(new Vector3(200, 0, 0), Quaternion.identity); go.SetActive(true); nadena.dev.ndmf.AvatarProcessor.ProcessAvatar(go); var d = go.GetComponent<VRCAvatarDescriptor>();
            sb.AppendLine("params: " + string.Join(", ", d.expressionParameters.parameters.Select(p => p.name)) + "  synced bits " + d.expressionParameters.CalcTotalCost() + "/256"); sb.AppendLine("menu: " + string.Join(" | ", d.expressionsMenu.controls.Select(c => c.name + (c.subMenu ? " [" + string.Join(", ", c.subMenu.controls.Select(k => k.name)) + "]" : ""))));
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.forceMatrixRecalculationPerRender = true; r.updateWhenOffscreen = true; }
            lamp = new GameObject("l"); var li = lamp.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = .6f; lamp.transform.rotation = Quaternion.Euler(35, 200, 0); cam = new GameObject("c"); var c0 = cam.AddComponent<Camera>(); c0.clearFlags = CameraClearFlags.SolidColor; c0.backgroundColor = new Color(.35f, .4f, .45f); c0.nearClipPlane = .02f; c0.fieldOfView = 26;
            const int W = 480, H = 640, N = 12; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; c0.targetTexture = rt; var tex = new Texture2D(W * 6, H * 2, TextureFormat.RGB24, false); int shot = 0; var hip = go.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            Action<Vector3> snap = from => { if (shot >= N) return; var q = hip.position; q.y = .72f; cam.transform.position = q + from; cam.transform.LookAt(q); c0.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), shot % 6 * W, (1 - shot / 6) * H); RenderTexture.active = null; shot++; };
            Action photo = () => { const int PW = 1200, PH = 900; var r2 = new RenderTexture(PW, PH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; var t2 = new Texture2D(PW, PH, TextureFormat.RGB24, false); var q = hip.position; q.y = .98f; cam.transform.position = q + new Vector3(.25f, .05f, 2.3f); cam.transform.LookAt(q); c0.targetTexture = r2; c0.Render(); RenderTexture.active = r2; t2.ReadPixels(new Rect(0, 0, PW, PH), 0, 0); RenderTexture.active = null; c0.targetTexture = rt; File.WriteAllBytes(Out + "picture.png", t2.EncodeToPNG()); };
            snap(new Vector3(0, .1f, 3.6f)); snap(new Vector3(2.5f, .1f, 2.5f)); snap(new Vector3(0, .1f, -3.6f)); snap(new Vector3(0, -.3f, 2f));
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null; var ctl = d.baseAnimationLayers.ToDictionary(l => l.type, l => l.animatorController);
            g = PlayableGraph.Create("Cutdown"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual); var pA = AnimatorControllerPlayable.Create(g, ctl[VRCAvatarDescriptor.AnimLayerType.Action]); var pF = AnimatorControllerPlayable.Create(g, ctl[VRCAvatarDescriptor.AnimLayerType.FX]); var mix = AnimationLayerMixerPlayable.Create(g, 2); g.Connect(pA, 0, mix, 0); g.Connect(pF, 0, mix, 1); mix.SetInputWeight(0, 1); mix.SetInputWeight(1, 1);
            var mask = new AvatarMask(); for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false); mix.SetLayerMaskFromAvatarMask(1, mask); AnimationPlayableOutput.Create(g, "o", an).SetSourcePlayable(mix); g.Play();
            Action<float> run = s => { for (float x = 0; x < s; x += .02f) g.Evaluate(.02f); }; Func<string, bool> sound = n => { var t = go.transform.Find(n); return t && t.GetComponentsInChildren<AudioSource>(true).Any(a => a.gameObject.activeInHierarchy && a.enabled); }; Func<bool> outfit = () => { var t = Child(go.transform, Keep); return t && t.gameObject.activeSelf; };
            run(.5f); int good = 0; foreach (var n in Toggles) { bool before = sound(n); pA.SetBool(n, true); pF.SetBool(n, true); run(6); bool on = sound(n), wear = outfit(); int others = Toggles.Count(o => o != n && sound(o)); snap(new Vector3(0, .2f, 4.2f)); if (n == Picture) photo(); pA.SetBool(n, false); pF.SetBool(n, false); run(1.5f); bool after = sound(n); bool ok = !before && on && !after && wear && others == 0; if (ok) good++; sb.AppendLine("  " + n + (ok ? ": ok" : ": PROBLEM") + " (off " + before + ", on " + on + ", off again " + after + ", outfit on " + wear + ", others playing " + others + ")"); }
            tex.Apply(); File.WriteAllBytes(Out + "stills.jpg", tex.EncodeToJPG(88)); sb.AppendLine(good + " of " + Toggles.Length + " toggles ok").AppendLine("play mode " + EditorApplication.isPlaying + ", unsaved changes " + SceneManager.GetActiveScene().isDirty).AppendLine("TEST DONE"); File.WriteAllText(Out + "test.txt", sb.ToString()); Debug.Log(sb);
        }
        catch (Exception e) { File.WriteAllText(Out + "test.txt", sb + "TEST FAILED " + e); throw; }
        finally { if (g.IsValid()) g.Destroy(); foreach (var o in new[] { go, cam, lamp }) if (o) UnityEngine.Object.DestroyImmediate(o); nadena.dev.ndmf.AvatarProcessor.CleanTemporaryAssets(); }
    }
}
#endif
