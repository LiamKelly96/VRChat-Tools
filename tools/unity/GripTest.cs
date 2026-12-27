// Tries hand grips on a small prop and photographs them side by side: palm, three-quarter and back views. For finding one that looks natural without rebuilding a toggle.
// Edit the avatar name and the prop's mesh and material below, write GripTest/grips.txt in the project folder, then run Tools > Grip Test > Try grips. The picture is GripTest/grips.jpg.
#if UNITY_EDITOR
using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.SceneManagement; using System.Globalization;
public static class GripTest
{
    const string Avatar = "Chiffon_Animations", PropMesh = "Assets/TheLiquor/Generated/Liquor_Breathalyzer.asset", PropMat = "Assets/TheLiquor/Generated/Liquor_Plastic.mat";
    // grips.txt: one try per line, 5 fingers x (1, 2, 3, spread), then along, away, forward offset of the prop in mm, then degrees turned towards the thumb. Left hand; 1 is straight, -1 is curled
    [MenuItem("Tools/Grip Test/Try grips")]
    public static void Go()
    {
        var a = SceneManager.GetActiveScene().GetRootGameObjects().First(x => x.name == Avatar); var go = Object.Instantiate(a); go.transform.SetPositionAndRotation(new Vector3(300, 0, 0), Quaternion.identity); var an = go.GetComponent<Animator>(); GameObject cam = null, lamp = null;
        try
        {
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.forceMatrixRecalculationPerRender = true; r.updateWhenOffscreen = true; if (r.name.Contains("Sleeve")) r.enabled = false; }
            var hp = new HumanPoseHandler(an.avatar, go.transform); var hand = an.GetBoneTransform(HumanBodyBones.LeftHand); var hr = Quaternion.Inverse(hand.rotation); var p0 = hand.position; var pose = new HumanPose(); hp.GetHumanPose(ref pose); var names = HumanTrait.MuscleName; string[] fn = { "Thumb", "Index", "Middle", "Ring", "Little" };
            var dev = new GameObject("d", typeof(MeshFilter), typeof(MeshRenderer)); dev.transform.SetParent(go.transform); dev.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(PropMesh); dev.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(PropMat);
            lamp = new GameObject("l"); var li = lamp.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = .5f; cam = new GameObject("c"); var c = cam.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.42f, .3f, .27f); c.nearClipPlane = .01f; c.fieldOfView = 24;
            var L = File.ReadAllLines("GripTest/grips.txt").Where(x => x.Trim() != "").ToArray(); const int W = 300; var rt = new RenderTexture(W, W, 24) { antiAliasing = 4 }; c.targetTexture = rt; var tex = new Texture2D(W * L.Length, W * 3, TextureFormat.RGB24, false);
            for (int k = 0; k < L.Length; k++)
            {
                var v = L[k].Split(new[] { ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries).Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); for (int i = 55; i < names.Length; i++) if (names[i].StartsWith("Left")) { int f = System.Array.IndexOf(fn, names[i].Split(' ')[1]), q = names[i].Contains("Spread") ? 3 : names[i].Contains(" 1 ") ? 0 : names[i].Contains(" 2 ") ? 1 : 2; pose.muscles[i] = v[f * 4 + q]; }
                hp.SetHumanPose(ref pose); var dq = hand.rotation * hr; dev.transform.position = hand.position + dq * new Vector3(-v[20], -v[21], v[22]) * .001f; dev.transform.rotation = dq * Quaternion.AngleAxis(v.Length > 23 ? v[23] : 0, Vector3.up) * Quaternion.LookRotation(Vector3.down, Vector3.left);
                for (int s = 0; s < 3; s++) { var at = hand.position + dq * new Vector3(-.06f, -.01f, 0); var from = s == 0 ? new Vector3(-.02f, -.42f, .0f) : s == 1 ? new Vector3(.05f, -.26f, .32f) : new Vector3(.02f, .42f, 0); cam.transform.position = at + dq * from; cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position, dq * Vector3.left); lamp.transform.rotation = cam.transform.rotation * Quaternion.Euler(20, 25, 0); c.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, W), k * W, (2 - s) * W); RenderTexture.active = null; }
            }
            tex.Apply(); File.WriteAllBytes("GripTest/grips.jpg", tex.EncodeToJPG(90)); hp.Dispose();
        }
        finally { Object.DestroyImmediate(go); if (cam) Object.DestroyImmediate(cam); if (lamp) Object.DestroyImmediate(lamp); }
    }
}
#endif
