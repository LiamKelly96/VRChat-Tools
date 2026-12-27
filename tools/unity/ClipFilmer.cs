// Films avatar toggles in Play mode with a camera of its own: no menu, no editor windows. Frames go to Temp, one file per clip.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

[InitializeOnLoad]
public static class ClipFilmer
{
    class Clip { public string param, prefab, file; public float len; public Color back, floor; public float[][] cam; }
    const string Key = "ClipFilm"; static bool Q => SessionState.GetBool("ClipQuick", false); static int FPS => Q ? 15 : 30; static int W => Q ? 640 : 1920; static int H => Q ? 720 : 1080;
    // camera: time, position x y z, look at x y z, field of view. Eases from one line to the next
    const string Only = "", HideOther = "Chiffon_kisekae"; // Only: film just this toggle, such as "TheLiquor". HideOther: another avatar in the scene, hidden while filming so Gesture Manager takes the right one
    static readonly Clip[] All = {
        new Clip { param = "NapoleonDance", prefab = "NapoleonDance", file = "Napoleon_Dance", len = 134.4f, back = new Color(.055f, .06f, .125f), floor = new Color(.20f, .15f, .12f), cam = new[] { K(0f,0f,.92f,5.4f,0f,.66f,0f,16f), K(9f,0f,.95f,3.2f,0f,.82f,0f,17f), K(15.8f,0f,.95f,3.2f,0f,.82f,0f,17f), K(18.4f,0f,.92f,5.4f,0f,.66f,0f,16f), K(128.3f,0f,.92f,5.4f,0f,.66f,0f,16f), K(129.5f,2.5f,1.35f,7.4f,2.6f,.75f,-.4f,36f), K(132.7f,2.5f,1.35f,7.4f,2.6f,.75f,-.4f,36f), K(134.4f,0f,.92f,5.4f,0f,.66f,0f,16f) } },
        new Clip { param = "NobodyLook", prefab = "NobodyLook", file = "Nobody_Look", len = 24.55f, back = new Color(.185f, .105f, .07f), floor = new Color(.10f, .085f, .08f), cam = new[] { K(0f,0f,.95f,2.7f,0f,.83f,0f,18f), K(9.8f,0f,.95f,2.6f,0f,.84f,0f,18f), K(10.45f,.55f,1.1f,4.8f,.55f,.85f,0f,24f), K(11.4f,1.6f,1.15f,6.0f,1.6f,.72f,0f,25f), K(11.8f,1.6f,1.15f,6.0f,1.6f,.72f,0f,25f), K(12.4f,0f,.95f,2.7f,0f,.86f,0f,19f), K(15.5f,0f,.95f,2.7f,0f,.84f,0f,20f), K(16.5f,.7f,1.05f,4.4f,.8f,.72f,0f,24f), K(18.6f,3.1f,.95f,3.8f,3.05f,.52f,-.2f,23f), K(19.6f,3.1f,.95f,3.8f,3.05f,.55f,-.2f,23f), K(21.9f,.5f,1.0f,3.6f,.4f,.74f,0f,24f), K(22.6f,0f,.95f,2.7f,0f,.82f,0f,19f), K(24.55f,0f,.95f,2.7f,0f,.83f,0f,18f) } },
        new Clip { param = "TheLiquor", prefab = "TheLiquor", file = "The_Liquor", len = 59.7f, back = new Color(.38f, .47f, .33f), floor = new Color(.24f, .34f, .18f), cam = new[] { K(0f,0.15f,1f,3f,0.1f,0.74f,0.05f,23f), K(2.1f,0f,0.97f,2.7f,0.02f,0.86f,0f,17f), K(6.8f,0f,0.97f,2.7f,0.02f,0.84f,0f,18f), K(7.6f,0.12f,1f,3f,0.15f,0.82f,0f,22f), K(8.9f,0.1f,1f,3f,0.1f,0.82f,0f,21f), K(10.4f,0f,0.98f,2.6f,0.02f,0.89f,0f,15.5f), K(11.4f,0f,0.98f,2.6f,0.02f,0.88f,0f,16f), K(12.2f,0f,0.98f,2.7f,0f,0.82f,0f,19f), K(13.1f,0.02f,0.98f,2.6f,0.04f,0.89f,0f,15f), K(14f,0f,0.98f,2.6f,0.05f,0.88f,0f,15f), K(14.9f,-1f,1f,2.4f,0.05f,0.92f,0.03f,14.5f), K(16.2f,-1.05f,1f,2.4f,0.05f,0.92f,0.03f,14f), K(17f,0f,1f,2.9f,0.1f,0.86f,0f,21f), K(19.5f,0f,0.98f,2.8f,0f,0.85f,0f,19f), K(21f,0f,0.98f,2.6f,0f,0.88f,0f,16f), K(28.2f,0f,0.98f,2.6f,0f,0.87f,0f,16.5f), K(28.9f,0f,0.98f,2.8f,0.04f,0.85f,0f,21f), K(29.9f,0.02f,0.98f,2.6f,0f,0.88f,0f,16f), K(35.2f,0f,0.98f,2.7f,0f,0.86f,0f,17.5f), K(37f,-0.05f,0.98f,2.8f,-0.04f,0.85f,0f,20f), K(38.6f,0f,0.98f,2.7f,-0.02f,0.87f,0f,18f), K(40.2f,0f,1f,2.9f,0f,0.86f,0f,23f), K(42.3f,0f,1f,2.9f,0f,0.86f,0f,22.5f), K(43.6f,0f,0.98f,2.7f,0f,0.86f,0f,17f), K(45.5f,0f,0.98f,2.7f,0.02f,0.85f,0f,17.5f), K(46.05f,0.2f,1f,2.9f,0.1f,0.76f,0.05f,21.5f), K(46.8f,0.15f,1f,2.9f,0.08f,0.8f,0.03f,20f), K(47.4f,0f,0.98f,2.5f,0.02f,0.9f,0f,15f), K(48.4f,0f,0.98f,2.5f,0f,0.91f,0f,14.5f), K(49.8f,0.03f,0.98f,2.6f,0.06f,0.92f,0f,16.5f), K(52f,0.03f,0.98f,2.6f,0.05f,0.92f,0f,16f), K(53.1f,-0.7f,1f,2.4f,0.04f,0.94f,0.03f,15f), K(56.2f,-0.75f,1f,2.4f,0.04f,0.94f,0.03f,14.5f), K(57.4f,0.2f,1f,3f,0.1f,0.76f,0.05f,22f), K(59.7f,0.15f,1f,3f,0.1f,0.74f,0.05f,23f) } } };
    static readonly Clip[] Clips = Only == "" ? All : All.Where(c => c.param == Only).ToArray();
    static float[] K(params float[] v) { return v; }

    static FileStream fs; static Transform av; static Camera cam; static RenderTexture rt; static Texture2D tx; static Material floor; static GameObject aud; static object mod; static float fx; static int last = -1, idx, n, wait, stage;
    static ClipFilmer() { EditorApplication.update += Tick; }
    static void Log(string s) { Directory.CreateDirectory("Film_Temp"); File.AppendAllText("Film_Temp/log.txt", s + "\n"); Debug.Log("[Film] " + s); }
    [MenuItem("Tools/Film Clips/3 Quick close look")] static void ArmQ() { SessionState.SetBool("ClipQuick", true); Go(); }
    [MenuItem("Tools/Film Clips/1 Film all")] static void Arm() { SessionState.SetBool("ClipQuick", false); Go(); }
    static void Go() { var other = HideOther == "" ? null : GameObject.Find(HideOther); if (other) { other.SetActive(false); SessionState.SetBool("ClipHid", true); } Log("ARMED " + DateTime.Now); SessionState.SetBool("PepeRec", false); SessionState.SetBool("AngoRec", false); SessionState.SetBool(Key, true); EditorApplication.isPlaying = true; }
    [MenuItem("Tools/Film Clips/2 Stop play mode")] static void Stop() { SessionState.SetBool(Key, false); fs?.Dispose(); fs = null; EditorApplication.isPlaying = false; }
    const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
    static System.Reflection.FieldInfo Field(Type t, string f) { for (; t != null; t = t.BaseType) { var x = t.GetField(f, BF | System.Reflection.BindingFlags.DeclaredOnly); if (x != null) return x; } return null; }
    static void Set(string name, float v) { var d = (System.Collections.IDictionary)Field(mod.GetType(), "Params").GetValue(mod); var p = d[name]; var m = p.GetType().GetMethods(BF).First(x => x.Name == "Set" && x.GetParameters().Length == 3 && x.GetParameters()[1].ParameterType == typeof(float)); m.Invoke(p, new object[] { mod, v, null }); }
    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

    static void Tick()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && !SessionState.GetBool(Key, false) && SessionState.GetBool("ClipHid", false)) { var o = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(x => x.name == HideOther); if (o) o.SetActive(true); SessionState.SetBool("ClipHid", false); Log("other avatar shown again " + (o && o.activeSelf) + ", playing " + EditorApplication.isPlaying); }
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Key, false) || Time.frameCount == last) return; last = Time.frameCount;
        try
        {
            if (!av)
            {
                if (Time.frameCount == 30) Selection.activeGameObject = null; if (Time.frameCount == 40) { Selection.activeGameObject = GameObject.Find("GestureManager"); foreach (var w in Resources.FindObjectsOfTypeAll<EditorWindow>().Where(x => x.GetType().FullName == "nadena.dev.ndmf.ui.ErrorReportWindow")) w.Close(); } if (Time.frameCount < 90) return; Application.runInBackground = true; AudioListener.volume = 0;
                var gm = GameObject.Find("GestureManager").GetComponents<MonoBehaviour>().First(x => x.GetType().Name == "GestureManager"); mod = Field(gm.GetType(), "Module").GetValue(gm); if (mod == null) { if (Time.frameCount > 900) throw new Exception("Gesture Manager has not taken control of the avatar"); return; }
                var d = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>().First(x => x.name.StartsWith("Chiffon_Animations")); av = d.transform; var an = av.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate; foreach (var r in av.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
                foreach (var l0 in UnityEngine.Object.FindObjectsOfType<Light>()) if (!l0.transform.IsChildOf(av)) l0.enabled = false;
                var lamp = new GameObject("FilmLamp"); var l = lamp.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = .62f; l.color = new Color(1, .97f, .92f); l.shadows = LightShadows.Soft; l.shadowStrength = .55f; lamp.transform.rotation = av.rotation * Quaternion.Euler(42, 205, 0);
                var g = GameObject.CreatePrimitive(PrimitiveType.Plane); g.name = "FilmFloor"; UnityEngine.Object.Destroy(g.GetComponent<Collider>()); g.transform.SetPositionAndRotation(av.position + Vector3.down * .003f, av.rotation); g.transform.localScale = Vector3.one * 8; floor = new Material(Shader.Find("Standard")); floor.SetFloat("_Glossiness", .12f); g.GetComponent<Renderer>().sharedMaterial = floor;
                cam = new GameObject("FilmCamera").AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = .05f; cam.farClipPlane = 60; cam.allowHDR = false; rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; cam.targetTexture = rt; tx = new Texture2D(W, H, TextureFormat.RGB24, false);
                QualitySettings.shadowDistance = 14; QualitySettings.shadowResolution = ShadowResolution.VeryHigh; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 7.5f; RenderSettings.fogEndDistance = 17; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.50f, .50f, .52f);
                idx = 0; stage = 0; wait = 45; Time.captureFramerate = FPS; Log("READY at " + av.position); return;
            }
            if (idx >= Clips.Length) return; var c = Clips[idx];
            if (wait-- > 0) return;
            if (stage == 0)
            {
                aud = av.Find(c.prefab + "/Audio").gameObject; cam.backgroundColor = RenderSettings.fogColor = c.back; floor.color = c.floor; fs = new FileStream("Film_Temp/" + (Q ? "q_" : "") + c.file + ".mjpeg", FileMode.Create); n = -1; Set(c.param, 1); stage = 1; return;
            }
            if (stage == 1)
            {
                if (n < 0) { if (!aud.activeSelf) { if (--n < -90) throw new Exception(c.param + " did not start"); return; } n = 0; Log("START " + c.file); }
                float t = n / (float)FPS; if (t >= c.len) { fs.Dispose(); fs = null; Log("DONE " + c.file + " frames " + n); Set(c.param, 0); idx++; stage = 0; wait = 60; if (idx >= Clips.Length) { Time.captureFramerate = 0; EditorApplication.isPlaying = false; SessionState.SetBool(Key, false); Log("ALL DONE " + DateTime.Now); } return; }
                int i = 0; while (i < c.cam.Length - 2 && c.cam[i + 1][0] <= t) i++; var a = c.cam[i]; var b = c.cam[i + 1]; float u = S((t - a[0]) / (b[0] - a[0])); Func<int, float> v = q => Mathf.Lerp(a[q], b[q], u);
                float hx = av.InverseTransformPoint(av.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips).position).x; if (n == 0) fx = 0; if (t < 128.4f) fx += (hx - fx) * .045f; float ox = c.param == "NapoleonDance" ? fx * .6f * (1 - S((t - 128.3f) / 1.2f)) : 0; if (c.param == "NapoleonDance" && n % 15 == 0 && t > 128) Log("x " + t + " " + hx);
                cam.transform.position = av.TransformPoint(new Vector3(v(1) + ox, v(2), v(3))); cam.transform.LookAt(av.TransformPoint(new Vector3(v(4) + ox, v(5), v(6))), Vector3.up); cam.fieldOfView = v(7); if (Q) { var hc = av.GetComponent<Animator>(); var ch = (hc.GetBoneTransform(HumanBodyBones.Hips).position + hc.GetBoneTransform(HumanBodyBones.Head).position) / 2; cam.transform.position = ch + av.TransformDirection(new Vector3(.35f, .25f, 2.6f)); cam.transform.LookAt(ch); cam.fieldOfView = 25; } cam.Render(); RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null; var j = tx.EncodeToJPG(93); fs.Write(j, 0, j.Length); n++; if (n % 300 == 0) Log("  " + c.file + " " + t.ToString("F0") + "s");
            }
        }
        catch (Exception e) { Log("FAILED " + e); SessionState.SetBool(Key, false); Time.captureFramerate = 0; fs?.Dispose(); fs = null; }
    }
}
