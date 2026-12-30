// Gives every model its own unwrapped, painted texture.
// Paint.Save writes the shape of each model to PaintWork/<name>.raw. paint/ unwraps it, works out the shading and paints it, and puts the result in Assets/WorldArt_Made/Painted.
// The next build picks those up. Until a model has been painted (or after its shape changes) it uses the plain look, so nothing is ever missing.
// Things there are lots of, like trees and houses, are drawn once as a stamp and copied, so the copies share one texture.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WorldArt
{
/// Import settings for painted pictures, set before Unity first reads them.
public class PaintedPictures : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Paint.Done)) return; var im = (TextureImporter)assetImporter; bool colour = !assetPath.EndsWith("_maps.png"); im.sRGBTexture = colour; im.maxTextureSize = 2048; im.mipmapEnabled = true; im.streamingMipmaps = true; im.wrapMode = TextureWrapMode.Clamp; im.anisoLevel = 6; im.alphaIsTransparency = false;
        im.alphaSource = colour ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; im.textureCompression = colour ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ; im.crunchedCompression = colour; im.compressionQuality = 80;
    }
}

public partial class Paint
{
    public const string Work = "PaintWork/", Done = "Assets/WorldArt_Made/Painted/";
    struct Bit { public Atlas atlas; public int index, part; public bool unrolled; } // one per triangle
    readonly List<Bit> own = new List<Bit>(); int part; bool inPiece;
    /// Everything drawn between Piece() and EndPiece() is unwrapped together, such as one roof.
    public void Piece() { inPiece = true; } public void EndPiece() { inPiece = false; part++; }

    class Shape { public string key; public int start, count; public ulong hash; public List<Vector3> cardV, cardN; public List<Color> cardC; public List<Vector2> cardU; }
    class Atlas
    {
        public string name; public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Color> c = new List<Color>(); public List<Vector4> u = new List<Vector4>(); public List<int> part = new List<int>(); public List<bool> rolled = new List<bool>(); public Dictionary<string, Shape> shapes = new Dictionary<string, Shape>();
        public Dictionary<string, (int start, int count, ulong hash)> baked; public Vector2[] uv; public byte[] page; public Material[] looks;
        /// Texture coordinates for a shape, if it has been painted and hasn't changed since.
        public int Ready(Shape s) { (int start, int count, ulong hash) b; return baked != null && looks != null && baked.TryGetValue(s.key, out b) && b.count == s.count && b.hash == s.hash ? b.start : -1; }
    }
    static readonly Dictionary<string, Atlas> atlases = new Dictionary<string, Atlas>(); static readonly Dictionary<Mesh, Material[]> looks = new Dictionary<Mesh, Material[]>(); static bool Skip(string n) { return new[] { "Drop", "BiteRing", "Glint", "Foam", "Event", "Beam", "Neon_glass", "Lookout_solid", "PondWater", "Water_", "Falls_", "BubblePoint", "Gazebo_floor", "Plate_", "TreeTrunkSolid", "SpringWater", "Neon_liftlight", "Neon_lift_", "Fish_" }.Any(n.StartsWith); }
    public static void Begin() { atlases.Clear(); looks.Clear(); if (!AssetDatabase.IsValidFolder("Assets/WorldArt_Made")) AssetDatabase.CreateFolder("Assets", "WorldArt_Made"); Rng = new System.Random(7); Directory.CreateDirectory(Work); Directory.CreateDirectory(Done); }
    public static Material[] Looks(Mesh m) { Material[] l; return m != null && looks.TryGetValue(m, out l) ? l : null; }

    static Atlas Get(string name)
    {
        Atlas a; if (atlases.TryGetValue(name, out a)) return a; a = new Atlas { name = name }; atlases[name] = a; string f = Done + name + ".bytes"; if (!File.Exists(f)) return a;
        using (var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(f)))) { if (r.ReadInt32() != 12) return a; int ns = r.ReadInt32(), nv = r.ReadInt32(), np = r.ReadInt32(); a.looks = new Material[np]; a.baked = new Dictionary<string, (int, int, ulong)>(); for (int i = 0; i < ns; i++) { string k = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); int st = r.ReadInt32(), ct = r.ReadInt32(); a.baked[k] = (st, ct, r.ReadUInt64()); } a.uv = new Vector2[nv]; for (int i = 0; i < nv; i++) a.uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); a.page = r.ReadBytes(nv / 3); }
        const string dir = "Assets/WorldArt_Made/Materials/Painted"; if (!AssetDatabase.IsValidFolder("Assets/WorldArt_Made/Materials")) AssetDatabase.CreateFolder("Assets/WorldArt_Made", "Materials"); if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/WorldArt_Made/Materials", "Painted"); for (int k = 0; k < a.looks.Length; k++) { string p = dir + "/" + name + "_" + k + ".mat", tx = Done + name + "_" + k; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find("World Art/Sculpted")) { enableInstancing = true }; AssetDatabase.CreateAsset(m, p); } m.SetTexture("_MainTex", Tex(tx + ".png", true)); m.SetTexture("_Maps", Tex(tx + "_maps.png", false)); m.SetFloat("_Fuzz", 0); m.SetFloat("_Glow", 1.4f); if (GrainLook != null) { m.SetFloat("_Detail", 1); m.SetTexture("_Grain", GrainLook); m.SetTexture("_Bumps", BumpLook); } EditorUtility.SetDirty(m); a.looks[k] = m; } return a;
    }
    static Texture2D Tex(string path, bool colour)
    {
        if (AssetImporter.GetAtPath(path) == null) AssetDatabase.ImportAsset(path); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static ulong Hash(List<Vector3> v, List<Color> c, int from, int n) { ulong h = 14695981039346656037; void Eat(int x) { h = (h ^ (uint)x) * 1099511628211; } for (int i = from; i < from + n; i++) { Eat(Mathf.RoundToInt(v[i].x * 500)); Eat(Mathf.RoundToInt(v[i].y * 500)); Eat(Mathf.RoundToInt(v[i].z * 500)); Color32 k = c[i]; Eat(k.r << 16 | k.g << 8 | k.b); } return h; }
    Shape Add(Atlas a, string key) { var s = new Shape { key = key, start = a.v.Count, count = v.Count, hash = Hash(v, c, 0, v.Count) }; a.v.AddRange(v); a.n.AddRange(Soften(v, t)); a.c.AddRange(c); for (int i = 0; i < v.Count; i++) { var q = u[i]; if (q.z < 0) q.z = Guess(a.name, c[i]); a.u.Add(q); } foreach (var b in own) { a.part.Add(b.part); a.rolled.Add(b.unrolled); } a.shapes[key] = s; return s; }

    /// Draws something once under this key, then copies it wherever it's wanted. Copies share a texture called atlas.
    public void Stamp(string atlas, string key, Matrix4x4 to, Action<Paint> draw)
    {
        var a = Get(atlas); Shape s; if (!a.shapes.TryGetValue(key, out s)) { var keep = Rng; int seed = 17; foreach (char ch in atlas + key.TrimEnd('~')) seed = seed * 31 + ch; Rng = new System.Random(seed); var p = new Paint(); draw(p); Rng = keep; s = p.Add(a, key); s.cardV = p.lv; s.cardN = p.ln; s.cardC = p.lc; s.cardU = p.lu; }
        to = at * to; for (int i = 0; i < s.count; i++) { v.Add(to.MultiplyPoint3x4(a.v[s.start + i])); c.Add(a.c[s.start + i]); u.Add(a.u[s.start + i]); t.Add(v.Count - 1); if (i % 3 == 0) own.Add(new Bit { atlas = a, index = s.start + i, part = 0 }); }
        int k = lv.Count; for (int i = 0; i < s.cardV.Count; i++) { lv.Add(to.MultiplyPoint3x4(s.cardV[i])); ln.Add(to.MultiplyVector(s.cardN[i]).normalized); lc.Add(s.cardC[i]); lu.Add(s.cardU[i]); } for (int i = 0; i < s.cardV.Count; i += 4) lt.AddRange(new[] { k + i, k + i + 2, k + i + 1, k + i, k + i + 3, k + i + 2 });
    }

    Mesh Finish(string name)
    {
        const string dir = "Assets/WorldArt_Made/Models"; if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/WorldArt_Made", "Models"); string path = dir + "/" + name + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool isNew = m == null; if (isNew) m = new Mesh(); m.Clear(); m.name = name;
        var nrm = Soften(v, t); var fineUv = new Vector3[v.Count + lv.Count]; var uv = new Vector3[v.Count + lv.Count]; var groups = new Dictionary<Material, List<int>>(); var plain = new List<int>();
        // whatever isn't a stamp gets a texture of its own
        Atlas mine = null; Shape whole = null; if (!Skip(name) && own.Any(b => b.atlas == null)) { var q = new Paint(); for (int i = 0; i < own.Count; i++) if (own[i].atlas == null) { q.own.Add(own[i]); for (int k = 0; k < 3; k++) { q.t.Add(q.v.Count); q.v.Add(v[i * 3 + k]); q.c.Add(c[i * 3 + k]); q.u.Add(u[i * 3 + k]); } } mine = Get(name); mine.shapes.Clear(); mine.v.Clear(); mine.n.Clear(); mine.c.Clear(); mine.u.Clear(); mine.part.Clear(); mine.rolled.Clear(); whole = q.Add(mine, "all"); }
        var lo = Vector3.one * 1e9f; var hi = -lo; foreach (var q in v) { lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); } float big = v.Count > 0 ? (hi - lo).magnitude : 9, fine = big < .7f ? 5 : big < 1.6f ? 2.2f : big < 3.2f ? 1.4f : 1; int mineAt = 0, mineFrom = whole != null ? mine.Ready(whole) : -1; var from = new Dictionary<(Atlas, int), int>();
        for (int i = 0; i < own.Count; i++)
        {
            for (int k = 0; k < 3; k++) { var w = u[i * 3 + k]; int mt = w.z < 0 ? Guess(name, c[i * 3 + k]) : (int)w.z; float per = fine / Metres[mt]; fineUv[i * 3 + k] = new Vector3(w.x * per, w.y * per, mt); } var b = own[i]; Atlas a = b.atlas; int start = -1; if (a == null) { if (mineFrom >= 0) { a = mine; start = mineFrom + mineAt; } mineAt += 3; }
            else { var key = (a, b.index); if (!from.TryGetValue(key, out start)) { start = -1; foreach (var s in a.shapes.Values) if (b.index >= s.start && b.index < s.start + s.count) { int r0 = a.Ready(s); if (r0 >= 0) start = r0 + b.index - s.start; break; } from[key] = start; } }
            List<int> into; if (start >= 0) { var lk = a.looks[a.page[start / 3]]; if (!groups.TryGetValue(lk, out into)) groups[lk] = into = new List<int>(); for (int k = 0; k < 3; k++) uv[i * 3 + k] = a.uv[start + k]; }
            else { into = plain; for (int k = 0; k < 3; k++) uv[i * 3 + k] = fineUv[i * 3 + k]; }
            into.Add(i * 3); into.Add(i * 3 + 1); into.Add(i * 3 + 2);
        }
        var vs = new List<Vector3>(v); vs.AddRange(lv); var ns = new List<Vector3>(nrm); ns.AddRange(ln); var cs = c.Concat(lc).Select(x => { var l = x.linear; l.a = x.a; return l; }).ToList(); for (int i = 0; i < lv.Count; i++) uv[v.Count + i] = lu[i];
        m.indexFormat = vs.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16; m.SetVertices(vs); m.SetNormals(ns); m.SetColors(cs); m.SetUVs(0, uv); m.SetUVs(1, fineUv); var mats = new List<Material>(); var tris = new List<List<int>>(); if (plain.Count > 0) { mats.Add(null); tris.Add(plain); } foreach (var g in groups) { mats.Add(g.Key); tris.Add(g.Value); } if (lv.Count > 0) { mats.Add(LeafLook); tris.Add(lt.Select(q => q + v.Count).ToList()); }
        m.subMeshCount = Mathf.Max(1, tris.Count); for (int i = 0; i < tris.Count; i++) m.SetTriangles(tris[i], i); m.RecalculateTangents(); m.RecalculateBounds(); if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); looks[m] = mats.ToArray(); return m;
    }
    public static Material LeafLook; public static Texture2DArray GrainLook, BumpLook;

    /// Writes out every shape that needs painting. Returns how many are waiting.
    public static string WriteWork()
    {
        var todo = new List<string>(); foreach (var a in atlases.Values.Where(q => q.v.Count > 0))
        {
            if (a.shapes.Values.All(s => a.Ready(s) >= 0)) continue; todo.Add(a.name);
            using (var w = new BinaryWriter(File.Create(Work + a.name + ".raw"))) { w.Write(11); w.Write(a.shapes.Count); w.Write(a.v.Count); foreach (var s in a.shapes.Values) { var b = System.Text.Encoding.UTF8.GetBytes(s.key); w.Write(b.Length); w.Write(b); w.Write(s.start); w.Write(s.count); w.Write(s.hash); } for (int i = 0; i < a.v.Count; i++) { w.Write(a.v[i].x); w.Write(a.v[i].y); w.Write(a.v[i].z); w.Write(a.n[i].x); w.Write(a.n[i].y); w.Write(a.n[i].z); w.Write(a.u[i].x); w.Write(a.u[i].y); var k = a.c[i]; Color32 q = new Color(k.r, k.g, k.b, 1); w.Write(q.r); w.Write(q.g); w.Write(q.b); w.Write((byte)(k.a < .25f ? 0 : Mathf.Abs(k.a - .5f) < .1f ? 1 : 2)); w.Write((int)a.u[i].z); w.Write(a.part[i / 3] * 2 + (a.rolled[i / 3] ? 1 : 0)); } }
        }
        File.WriteAllLines(Work + "todo.txt", todo); return todo.Count + " of " + atlases.Values.Count(q => q.v.Count > 0) + " models still need painting";
    }
}
}
