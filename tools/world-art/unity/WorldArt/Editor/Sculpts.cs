// Turns the sculpted models in Assets/WorldArt_Made/Sculpts (made by the scripts in sculpt/) into Unity meshes, materials and rigs.
// Each one is <name>.bytes (skin, bones, blend shapes), <name>.png (colour) and <name>_maps.png (bumps, shine, glow).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WorldArt
{
public static class Sculpts
{
    const string From = "Assets/WorldArt_Made/Sculpts/", To = "Assets/WorldArt_Made/Models/Sculpted/", Mats = "Assets/WorldArt_Made/Materials/Sculpted/";
    public class Rig { public Mesh mesh; public Material mat; public string[] bones; public int[] parents; public Vector3[] at; }
    static readonly Dictionary<string, Rig> ready = new Dictionary<string, Rig>();
    public static void Forget() { ready.Clear(); }

    public static Rig Load(string name)
    {
        Rig rig; if (ready.TryGetValue(name, out rig) && rig.mesh != null) return rig; Directory.CreateDirectory(To); Directory.CreateDirectory(Mats); rig = new Rig();
        using (var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(From + name + ".bytes"))))
        {
            if (r.ReadInt32() != 7) throw new IOException(name + " isn't a sculpt file"); int nv = r.ReadInt32(), nf = r.ReadInt32(), nb = r.ReadInt32(), ns = r.ReadInt32(); Vector3 V3() { return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); } string Str() { return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); }
            var v = new Vector3[nv]; for (int i = 0; i < nv; i++) v[i] = V3(); var n = new Vector3[nv]; for (int i = 0; i < nv; i++) n[i] = V3(); var uv = new Vector2[nv]; for (int i = 0; i < nv; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            var w = new BoneWeight[nv]; for (int i = 0; i < nv; i++) { w[i].weight0 = r.ReadSingle(); w[i].weight1 = r.ReadSingle(); w[i].weight2 = r.ReadSingle(); w[i].weight3 = r.ReadSingle(); } for (int i = 0; i < nv; i++) { w[i].boneIndex0 = r.ReadInt32(); w[i].boneIndex1 = r.ReadInt32(); w[i].boneIndex2 = r.ReadInt32(); w[i].boneIndex3 = r.ReadInt32(); }
            var t = new int[nf * 3]; for (int i = 0; i < t.Length; i++) t[i] = r.ReadInt32(); rig.bones = new string[nb]; rig.parents = new int[nb]; rig.at = new Vector3[nb]; var bind = new Matrix4x4[nb]; for (int i = 0; i < nb; i++) { rig.bones[i] = Str(); rig.parents[i] = r.ReadInt32(); rig.at[i] = V3(); bind[i] = Matrix4x4.TRS(rig.at[i], Quaternion.Euler(V3()), Vector3.one).inverse; }
            string path = To + name + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool isNew = m == null; if (isNew) m = new Mesh(); m.Clear(); m.ClearBlendShapes(); m.name = name; m.vertices = v; m.normals = n; m.uv = uv; m.triangles = t; m.boneWeights = w; m.bindposes = bind;
            for (int s = 0; s < ns; s++) { string sn = Str(); var d = new Vector3[nv]; for (int i = 0; i < nv; i++) d[i] = V3(); m.AddBlendShapeFrame(sn, 100, d, null, null); } m.RecalculateTangents(); m.RecalculateBounds(); m.Optimize(); if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); rig.mesh = m;
        }
        rig.mat = Look(name); ready[name] = rig; return rig;
    }

    /// A sculpt as an ordinary object that doesn't bend.
    public static GameObject Prop(string label, string name, Transform parent, Vector3 pos)
    {
        var rig = Load(name); var g = new GameObject(label); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.AddComponent<MeshFilter>().sharedMesh = rig.mesh; g.AddComponent<MeshRenderer>().sharedMaterial = rig.mat; return g;
    }

    /// A character turned to stone, arms where you put them. For statues.
    /// Where the hands of the last statue meet, before it is scaled up.
    public static Vector3 Hands = new Vector3(0, .5f, .3f);
    public static GameObject Statue(string label, string name, Transform parent, Vector3 pos, Quaternion turn, float size, Vector3 leftArm, Vector3 rightArm, Vector3 headTurn)
    {
        var t = new GameObject("tmp"); Transform[] b; var s = Place(name, t.transform, out b); b.First(q => q.name == "Left arm").localRotation = Quaternion.Euler(leftArm); b.First(q => q.name == "Right arm").localRotation = Quaternion.Euler(rightArm); b.First(q => q.name == "Head").localRotation = Quaternion.Euler(headTurn); string path = To + label.Replace(" ", "") + ".asset"; var baked = new Mesh(); s.BakeMesh(baked); { int la = System.Array.FindIndex(s.bones, q => q.name == "Left arm"), ra = System.Array.FindIndex(s.bones, q => q.name == "Right arm"); var w = s.sharedMesh.boneWeights; var pv = baked.vertices; var toRoot = Matrix4x4.TRS(s.transform.localPosition, s.transform.localRotation, Vector3.one); var hit = new List<(float far, Vector3 at)>(); foreach (int arm in new[] { la, ra }) { var piv = s.transform.InverseTransformPoint(s.bones[arm].position); for (int k = 0; k < pv.Length; k++) if (w[k].boneIndex0 == arm && w[k].weight0 > .7f) hit.Add(((pv[k] - piv).magnitude, pv[k])); } if (hit.Count > 8) { var best = hit.OrderByDescending(q => q.far).Take(hit.Count / 6).ToList(); Hands = Vector3.zero; foreach (var q in best) Hands += toRoot.MultiplyPoint3x4(q.at) / best.Count; Hands.x = 0; } } var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m == null) { m = baked; AssetDatabase.CreateAsset(m, path); } else { EditorUtility.CopySerialized(baked, m); m.name = label; } Object.DestroyImmediate(t);
        string mp = Mats + "stone_" + name + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(mp); if (mat == null) { mat = new Material(Load(name).mat); AssetDatabase.CreateAsset(mat, mp); } mat.CopyPropertiesFromMaterial(Load(name).mat); mat.SetFloat("_Variant", 6); mat.SetFloat("_Fuzz", 0); EditorUtility.SetDirty(mat);
        var g = new GameObject(label); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = turn; g.transform.localScale = Vector3.one * size; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; return g;
    }

    static Material Look(string name)
    {
        string p = Mats + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find("World Art/Sculpted")) { enableInstancing = true }; AssetDatabase.CreateAsset(m, p); } m.shader = Shader.Find("World Art/Sculpted");
        m.SetTexture("_MainTex", Tex(From + name + ".png", true, 1024)); m.SetTexture("_Maps", Tex(From + name + "_maps.png", false, 512)); EditorUtility.SetDirty(m); return m;
    }

    public static Texture2D Tex(string path, bool colour, int size, bool cutout = false)
    {
        var im = (TextureImporter)AssetImporter.GetAtPath(path); if (im == null) { AssetDatabase.ImportAsset(path); im = (TextureImporter)AssetImporter.GetAtPath(path); }
        if (im.sRGBTexture != colour || im.maxTextureSize != size || !im.streamingMipmaps || im.textureCompression != (colour ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ)) { im.sRGBTexture = colour; im.maxTextureSize = size; im.mipmapEnabled = true; im.streamingMipmaps = true; im.wrapMode = TextureWrapMode.Clamp; im.alphaSource = colour && !cutout ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; im.alphaIsTransparency = cutout && colour; im.mipMapsPreserveCoverage = cutout && colour; im.textureCompression = colour ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ; im.anisoLevel = 4; im.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// Puts a rigged copy under parent. bones comes back in the file's order.
    public static SkinnedMeshRenderer Place(string name, Transform parent, out Transform[] bones)
    {
        var rig = Load(name); bones = new Transform[rig.bones.Length]; for (int i = 0; i < bones.Length; i++) { var g = new GameObject(rig.bones[i]); g.transform.SetParent(rig.parents[i] < 0 ? parent : bones[rig.parents[i]], false); g.transform.localPosition = rig.parents[i] < 0 ? rig.at[i] : rig.at[i] - rig.at[rig.parents[i]]; bones[i] = g.transform; }
        var o = new GameObject("Skin"); o.transform.SetParent(parent, false); var s = o.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = rig.mesh; s.sharedMaterial = rig.mat; s.bones = bones; s.rootBone = bones[0]; var b = rig.mesh.bounds; b.Expand(.5f); s.localBounds = b; s.quality = SkinQuality.Bone4; s.updateWhenOffscreen = false; s.lightProbeUsage = LightProbeUsage.Off; s.reflectionProbeUsage = ReflectionProbeUsage.Off; return s;
    }
}
}
