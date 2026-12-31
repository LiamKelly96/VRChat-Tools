// The parts of World Art you call from your own builder: objects, materials, pools and waterfalls.
// Start with Kit.Begin(), build with new Paint() and Kit.Model(...), and finish with Kit.End(), which says how many models still need painting.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WorldArt
{
public static class Kit
{
    const string Made = "Assets/WorldArt_Made"; static Material plain;
    public static void Begin()
    {
        foreach (var d in new[] { "", "/Models", "/Materials", "/Painted", "/Sculpts" }) Directory.CreateDirectory(Made + d); AssetDatabase.Refresh(); Paint.Begin(); Sculpts.Forget(); plain = Mat("Plain", "World Art/Plain");
        Paint.LeafLook = Mat("Leaves", "World Art/Leaves", m => { m.SetTexture("_MainTex", Leaf("Leaves", true)); m.SetTexture("_Bumps", Leaf("Leaves_b", false)); }); Daylight();
    }
    /// Writes out what needs painting, and returns a line such as "3 of 8 models still need painting".
    public static string End() { string s = Paint.WriteWork(); AssetDatabase.SaveAssets(); return s; }

    /// For things smaller than about half a metre, such as a cup or a fishing reel. It's drawn at ten times the size, so it gets a sharp painting, and saved at its real size.
    /// Give sizes in metres as usual. If draw sets p.at, start it with Kit.Big: p.at = Kit.Big * Matrix4x4.TRS(...).
    public static readonly Matrix4x4 Big = Matrix4x4.Scale(Vector3.one * 10);
    public static Mesh Small(string name, Action<Paint> draw)
    {
        var p = new Paint(); p.at = Big; draw(p); p.at = Matrix4x4.identity; var m = p.Save(name); m.vertices = m.vertices.Select(v => v * .1f).ToArray(); m.RecalculateBounds(); EditorUtility.SetDirty(m); return m;
    }

    /// Sky and water colours for the editor. In the world, ArtDaylight sets the same ones.
    public static void Daylight()
    {
        void C(string n, string hex, float k = 1) { Shader.SetGlobalVector(n, (Vector4)(Paint.Hex(hex).linear * k)); } C("_UdonSkyTop", "#2F7FD6"); C("_UdonSkyMiddle", "#7FBDF0"); C("_UdonSkyLow", "#CFE9F2"); C("_UdonWaterDeep", "#1F6FA8"); C("_UdonWaterLit", "#4FC0D0"); C("_UdonGlitter", "#FFF0D0", 1.1f);
        var sun = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : new Vector3(.4f, .8f, .3f); Shader.SetGlobalVector("_UdonSunDir", new Vector4(sun.x, sun.y, sun.z, 0)); Shader.SetGlobalFloat("_UdonNight", 0); Shader.SetGlobalVector("_UdonWeather", new Vector4(.4f, 0, 0, 0));
    }
    static Texture2D Leaf(string name, bool colour) { return Sculpts.Tex("Assets/WorldArt/Textures/" + name + ".png", colour, 2048, true); }

    public static GameObject Obj(string name, Transform parent, Vector3 pos = default) { var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos; return g; }
    public static GameObject Model(string name, Transform parent, Vector3 pos, Mesh mesh, bool still = true, Material m = null)
    {
        var g = Obj(name, parent, pos); g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); var looks = Paint.Looks(mesh); if (looks == null || m) mr.sharedMaterials = Enumerable.Repeat(m ? m : plain, Mathf.Max(1, mesh.subMeshCount)).ToArray(); else mr.sharedMaterials = looks.Length == 0 ? new[] { plain } : looks.Select(q => q ? q : plain).ToArray();
        if (still) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic); return g;
    }
    public static Material Mat(string name, string shader, Action<Material> set = null)
    {
        string p = Made + "/Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find(shader)) { enableInstancing = true }; AssetDatabase.CreateAsset(m, p); } if (set != null) set(m); EditorUtility.SetDirty(m); return m;
    }

    public static Mesh Sheet(string name, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<Color32> c, List<int> t) { string path = "Assets/WorldArt_Made/Models/" + name + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool isNew = m == null; if (isNew) m = new Mesh(); m.Clear(); m.name = name; m.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); return m; }
    /// The surface of a pool. It spreads from the middle until it meets the ground, so there's never a dry ring or a hard edge. H gives the height of the ground at x, z.
    /// splash is where a waterfall lands: x, z of the spot, with y as its reach.
    public static Mesh PoolMesh(string name, Vector2 mid, Vector2 size, float y, Func<float, float, float> H, Vector3? splash = null)
    {
        float step = Mathf.Clamp(Mathf.Max(size.x, size.y) / 26, .22f, .5f); int nx = Mathf.CeilToInt(size.x * 1.45f / step), nz = Mathf.CeilToInt(size.y * 1.45f / step), W = nx * 2 + 1, D = nz * 2 + 1; var deep = new float[W, D]; var wet = new bool[W, D];
        for (int a = 0; a < W; a++) for (int b = 0; b < D; b++) { float x = (a - nx) * step, z = (b - nz) * step; deep[a, b] = new Vector2(x / size.x, z / size.y).magnitude > 1.45f ? -1 : y - H(mid.x + x, mid.y + z); }
        var go = new Queue<Vector2Int>(); for (int a = nx - 2; a <= nx + 2; a++) for (int b = nz - 2; b <= nz + 2; b++) if (a >= 0 && b >= 0 && a < W && b < D) { wet[a, b] = true; go.Enqueue(new Vector2Int(a, b)); } while (go.Count > 0) { var q = go.Dequeue(); if (deep[q.x, q.y] < 0) continue; foreach (var o in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.one, -Vector2Int.one, new Vector2Int(1, -1), new Vector2Int(-1, 1) }) { var r = q + o; if (r.x < 0 || r.y < 0 || r.x >= W || r.y >= D || wet[r.x, r.y]) continue; wet[r.x, r.y] = true; go.Enqueue(r); } }
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color32>(); var t = new List<int>(); var at = new int[W, D]; for (int a = 0; a < W; a++) for (int b = 0; b < D; b++) { at[a, b] = -1; if (!wet[a, b]) continue; at[a, b] = v.Count; var p = new Vector3((a - nx) * step, 0, (b - nz) * step); v.Add(p); n.Add(Vector3.up); uv.Add(new Vector2(p.x, p.z)); float ch = 0; if (splash != null) ch = Mathf.Clamp01(1.15f - new Vector2(p.x + mid.x - splash.Value.x, p.z + mid.y - splash.Value.z).magnitude / splash.Value.y); c.Add(new Color32((byte)(255 * Mathf.Clamp01(deep[a, b] / 1.3f)), (byte)(255 * ch), 0, 255)); }
        for (int a = 0; a + 1 < W; a++) for (int b = 0; b + 1 < D; b++) { int q = at[a, b], r = at[a, b + 1], s = at[a + 1, b + 1], u = at[a + 1, b]; if (q >= 0 && r >= 0 && s >= 0) t.AddRange(new[] { q, r, s }); if (q >= 0 && s >= 0 && u >= 0) t.AddRange(new[] { q, s, u }); } return Sheet(name, v, n, uv, c, t);
    }
    public static Material WaterMat(string name, string deep, string lit, float shine, string foam = "#FFFFFF", float clear = .75f, float height = .4f) { return Mat(name, "World Art/Water", m => { m.SetFloat("_Own", deep == null ? 0 : 1); if (deep != null) { m.SetColor("_OwnDeep", Paint.Hex(deep)); m.SetColor("_OwnLit", Paint.Hex(lit)); } m.SetColor("_Foam", Paint.Hex(foam)); m.SetFloat("_Shine", shine); m.SetFloat("_Scale", 1.7f); m.SetFloat("_Height", height); m.SetFloat("_Speed", .7f); m.SetFloat("_Clear", clear); m.SetFloat("_Sea", 0); m.renderQueue = -1; m.SetTexture("_Waves", Pic("Waves")); }); }
    public static Texture2D Pic(string name) { string path = "Assets/WorldArt/Textures/" + name + ".png"; var im = (TextureImporter)AssetImporter.GetAtPath(path); if (im == null) { AssetDatabase.ImportAsset(path); im = (TextureImporter)AssetImporter.GetAtPath(path); } if (im.sRGBTexture || !im.streamingMipmaps) { im.sRGBTexture = false; im.streamingMipmaps = true; im.mipmapEnabled = true; im.wrapMode = name == "Spray" || name == "Flame" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; im.anisoLevel = 6; im.alphaSource = TextureImporterAlphaSource.FromInput; im.textureCompression = TextureImporterCompression.CompressedHQ; im.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(path); }
    /// A sheet of falling water. line gives how far out (x) and how high (y) the water is, from the lip to the pool, for each place across it (-1 to 1).
    public static GameObject FallSheet(Transform root, string name, Vector3 at, Vector3 dir, float width, Func<float, List<Vector2>> line, string water, string white, float shine, float thick = .55f, float flare = .12f)
    {
        dir.y = 0; dir.Normalize(); var side = Vector3.Cross(Vector3.up, dir); int M = Mathf.Clamp(Mathf.RoundToInt(width / .38f), 8, 22), N = 26; var g = Obj(name, root); var v = new List<Vector3>(); var nr = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color32>(); var t = new List<int>();
        for (int layer = 0; layer < 2; layer++)
        {
            int start = v.Count; float w = width * (layer == 0 ? 1 : .8f); for (int b = 0; b <= M; b++)
            {
                float u = b / (float)M * 2 - 1; var l = line(u * w / width); float len = 0; var run = new float[l.Count]; for (int k = 1; k < l.Count; k++) run[k] = len += (l[k] - l[k - 1]).magnitude; float drop = l[0].y - l[l.Count - 1].y;
                for (int a = 0; a <= N; a++) { float want = len * a / N; int k = 1; while (k < l.Count - 1 && run[k] < want) k++; var q = Vector2.Lerp(l[k - 1], l[k], Mathf.InverseLerp(run[k - 1], run[k], want)); float down = Mathf.Clamp01((l[0].y - q.y) / Mathf.Max(.1f, drop)); float lump = (Mathf.PerlinNoise(u * width * .8f + layer * 7 + 3, a * .16f + 5) - .5f) * .34f * down + layer * (.06f + .16f * down); v.Add(at + dir * (q.x + lump - u * u * .22f * down) + side * u * w * .5f * (1 + flare * down) + Vector3.up * (q.y - at.y + (a == 0 ? 0 : .02f))); var tan = (l[k] - l[k - 1]).normalized; nr.Add((dir * -tan.y + Vector3.up * tan.x).normalized); uv.Add(new Vector2(u * w * .5f + layer * 5.3f, -want)); float lip = Mathf.Clamp01(1 - Mathf.Abs(want - .9f) / .9f) * .55f, foot = Mathf.Pow(Mathf.Clamp01(1 - (len - want) / Mathf.Max(1.2f, len * .3f)), 1.5f); c.Add(new Color32((byte)(255 * Mathf.Max(lip, foot)), (byte)(255 * Mathf.Abs(u)), (byte)(255 * Mathf.Clamp01(want / .5f) * (layer == 0 ? 1 : .62f)), 255)); }
            }
            for (int b = 0; b < M; b++) for (int a = 0; a < N; a++) { int q = start + b * (N + 1) + a; t.AddRange(new[] { q, q + 1, q + N + 2, q, q + N + 2, q + N + 1 }); }
        }
        var m = Mat("Falls " + water.Substring(1), "World Art/Falls", q => { q.SetColor("_Color", Paint.Hex(water)); q.SetColor("_White", Paint.Hex(white)); q.SetFloat("_Shine", shine); q.SetFloat("_Thick", thick); q.SetTexture("_Threads", Pic("Falls")); q.renderQueue = -1; }); var s = Model(name, g.transform, Vector3.zero, Sheet("Falls_" + root.name.Replace(" ", "") + "_" + name.Replace(" ", ""), v, nr, uv, c, t), false, m); s.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; return g;
    }
    /// Soft puffs: mist and thrown spray, or falling drops with threads on.
    public static ParticleSystem Spray(Transform parent, string name, Vector3 at, Vector3 box, string colour, float shine, float rate, float life, float size, float grow, Vector2 up, float gravity, float alpha, bool threads = false, Vector3 push = default)
    {
        var g = Obj(name, parent, at); var ps = g.AddComponent<ParticleSystem>(); var mn = ps.main; mn.startLifetime = new ParticleSystem.MinMaxCurve(life * .7f, life * 1.2f); mn.startSpeed = 0; mn.startSize = new ParticleSystem.MinMaxCurve(size * .6f, size * 1.25f); mn.startRotation = threads ? 0 : new ParticleSystem.MinMaxCurve(0, 6.28f); mn.maxParticles = Mathf.CeilToInt(rate * life * 1.3f) + 4; mn.simulationSpace = ParticleSystemSimulationSpace.Local; mn.prewarm = true; mn.gravityModifier = gravity; mn.startColor = new Color(1, 1, 1, alpha); var em = ps.emission; em.rateOverTime = rate; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local; float wide = threads ? .12f : .35f + up.y * .22f; vel.x = new ParticleSystem.MinMaxCurve(push.x - wide, push.x + wide); vel.y = new ParticleSystem.MinMaxCurve(up.x, up.y); vel.z = new ParticleSystem.MinMaxCurve(push.z - wide, push.z + wide);
        var co = ps.colorOverLifetime; co.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(.7f, .5f), new GradientAlphaKey(0, 1) }); co.color = gr; var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1 / grow, 1, 1)); if (!threads) { var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-.5f, .5f); } var ts = ps.textureSheetAnimation; ts.enabled = true; ts.numTilesX = 2; ts.numTilesY = 2; ts.frameOverTime = new ParticleSystem.MinMaxCurve(0); ts.startFrame = new ParticleSystem.MinMaxCurve(0, .99f);
        var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = threads ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard; if (threads) { r.lengthScale = 2.4f; r.velocityScale = .07f; } r.maxParticleSize = 1.4f; r.sharedMaterial = Mat("Spray " + colour.Substring(1) + (shine > .3f ? " lit" : ""), "World Art/Spray", q => { q.SetColor("_Color", Paint.Hex(colour)); q.SetFloat("_Shine", shine); q.SetTexture("_MainTex", Pic("Spray")); }); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return ps;
    }
}
}
