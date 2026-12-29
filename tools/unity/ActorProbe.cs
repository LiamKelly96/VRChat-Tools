// Looks at a character before it is used as a second performer in a toggle: writes its bones and face shapes, says how far each shape really moves, and photographs every one. Changes nothing.
// Set the two paths, put it in any Editor folder and run Tools > Actor Probe > Look at the character. surface.bin holds the shape of a model that may be paid for, so keep it off GitHub.
#if UNITY_EDITOR
using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEngine;
public static class ActorProbe
{
    const string Model = "Assets/MyCharacter/Character.fbx", Prefab = "Assets/MyCharacter/Character.prefab", Out = "ActorProbe/";
    [MenuItem("Tools/Actor Probe/Look at the character")]
    public static void Go()
    {
        Directory.CreateDirectory(Out); var sb = new StringBuilder(); var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab); var src = pf ? pf : AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        var go = Object.Instantiate(src); go.transform.SetPositionAndRotation(new Vector3(300, 0, 0), Quaternion.identity); var made = new System.Collections.Generic.List<Object> { go };
        try
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var sm = r as SkinnedMeshRenderer; var m = sm ? sm.sharedMesh : r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null; var sh = m ? Enumerable.Range(0, m.blendShapeCount).Select(i => m.GetBlendShapeName(i) + "=" + (sm ? sm.GetBlendShapeWeight(i) : 0)).ToArray() : new string[0];
                sb.AppendLine("renderer " + AnimationUtility.CalculateTransformPath(r.transform, go.transform) + " on " + r.gameObject.activeInHierarchy + " verts " + (m ? m.vertexCount : 0) + " tris " + (m ? m.triangles.Length / 3 : 0) + " bounds " + r.bounds.size.ToString("F3") + " mats " + string.Join(",", r.sharedMaterials.Select(x => x ? x.name + ":" + x.shader.name : "null")) + " shapes " + string.Join(" ", sh)); }
            var an = go.GetComponent<Animator>(); foreach (HumanBodyBones b in System.Enum.GetValues(typeof(HumanBodyBones))) { if (b == HumanBodyBones.LastBone || !an) continue; var t = an.GetBoneTransform(b); if (t) sb.AppendLine("bone " + b + " " + (t.position - go.transform.position).ToString("F4") + " " + AnimationUtility.CalculateTransformPath(t, go.transform)); }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) sb.AppendLine("node " + AnimationUtility.CalculateTransformPath(t, go.transform) + " scale " + t.localScale.ToString("F3"));
            foreach (var sm in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) for (int k = 0; k < sm.sharedMesh.blendShapeCount; k++) { var dv = new Vector3[sm.sharedMesh.vertexCount]; sm.sharedMesh.GetBlendShapeFrameVertices(k, 0, dv, null, null); int big = Enumerable.Range(0, dv.Length).OrderByDescending(i => dv[i].magnitude).First(); sb.AppendLine("shape " + sm.sharedMesh.GetBlendShapeName(k) + " moves " + dv.Count(x => x.magnitude > .0005f) + " points, most " + dv[big].magnitude.ToString("F4") + " m at " + sm.sharedMesh.vertices[big].ToString("F3")); }
            var s0 = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(x => x.sharedMesh ? x.sharedMesh.vertexCount : 0).First(); var bm = new Mesh(); s0.BakeMesh(bm, true); var M = Matrix4x4.Translate(-go.transform.position) * s0.transform.localToWorldMatrix;
            using (var w = new BinaryWriter(File.Create(Out + "surface.bin"))) { var v = bm.vertices; var ti = bm.triangles; w.Write(s0.name); w.Write(v.Length); w.Write(ti.Length); foreach (var p in v) { var q = M.MultiplyPoint3x4(p); w.Write(q.x); w.Write(q.y); w.Write(q.z); } foreach (var i in ti) w.Write(i); }
            var lamp = new GameObject("l"); made.Add(lamp); var li = lamp.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = .8f; lamp.transform.rotation = Quaternion.Euler(30, 200, 0); var cam = new GameObject("c"); made.Add(cam); var c = cam.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.4f, .45f, .5f); c.nearClipPlane = .02f;
            const int W = 420; var ms = s0.sharedMesh; int n = ms.blendShapeCount + 5, K = 5, R = (n + K - 1) / K; var rt = new RenderTexture(W, W, 24) { antiAliasing = 4 }; c.targetTexture = rt; var tex = new Texture2D(W * K, W * R, TextureFormat.RGB24, false); var hd = an ? an.GetBoneTransform(HumanBodyBones.Head).position - go.transform.position : new Vector3(0, 1.1f, 0);
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < ms.blendShapeCount; k++) s0.SetBlendShapeWeight(k, i - 5 == k ? 100 : 0);
                Vector3 f, a; float fov = 30; if (i == 0) { f = new Vector3(0, .75f, 3.2f); a = new Vector3(0, .7f, 0); } else if (i == 1) { f = new Vector3(3.2f, .75f, 0); a = new Vector3(0, .7f, 0); } else if (i == 2) { f = new Vector3(0, .75f, -3.2f); a = new Vector3(0, .7f, 0); } else if (i == 3) { f = hd + new Vector3(.75f, .1f, .5f); a = hd + Vector3.up * .08f; } else { f = hd + new Vector3(0, .08f, .9f); a = hd + Vector3.up * .08f; }
                cam.transform.position = go.transform.position + f; cam.transform.LookAt(go.transform.position + a); c.fieldOfView = fov; c.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, W), i % K * W, (R - 1 - i / K) * W); RenderTexture.active = null;
            }
            tex.Apply(); File.WriteAllBytes(Out + "look.jpg", tex.EncodeToJPG(90)); File.WriteAllText(Out + "info.txt", sb.ToString()); Debug.Log("actor probe done");
        }
        finally { foreach (var o in made) Object.DestroyImmediate(o); }
    }
}
#endif
