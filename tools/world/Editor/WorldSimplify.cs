// World Tools > Simplify the selected meshes: makes lighter copies of heavy models. The originals aren't changed, and Undo puts them back.
// Pictures and baked light stay in place, and hard edges stay hard, so a mesh full of seams can't always reach the target.
#if UNITY_EDITOR
using System; using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine;

public static class WorldSimplify
{
    [MenuItem("World Tools/Simplify the selected meshes/To half", false, 52)] static void Half() { Go(Selection.gameObjects, .5f); }
    [MenuItem("World Tools/Simplify the selected meshes/To a quarter", false, 53)] static void Quarter() { Go(Selection.gameObjects, .25f); }
    public static string Go(GameObject[] roots, float ratio)
    {
        var s = new System.Text.StringBuilder(); var done = new Dictionary<Mesh, Mesh>();
        foreach (MeshFilter f in roots.SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)).Distinct())
        {
            Mesh m = f.sharedMesh; if (m == null || m.vertexCount < 60) continue; if (!m.isReadable) { s.AppendLine("skipped, turn on Read/Write in its import settings: " + m.name); continue; }
            Mesh n; if (!done.TryGetValue(m, out n)) { n = Make(m, ratio); done[m] = n; AssetDatabase.CreateAsset(n, AssetDatabase.GenerateUniqueAssetPath(WorldTools.Folder("Meshes") + WorldTools.FileName(m.name) + " light.asset")); s.AppendLine(m.name + ": " + m.triangles.Length / 3 + " -> " + n.triangles.Length / 3 + " triangles"); }
            Undo.RecordObject(f, "Simplify"); f.sharedMesh = n; if (PrefabUtility.IsPartOfPrefabInstance(f)) PrefabUtility.RecordPrefabInstancePropertyModifications(f);
        }
        AssetDatabase.SaveAssets(); if (s.Length == 0) s.AppendLine("Nothing to simplify in the selection."); return WorldTools.Report("simplify.txt", s.ToString());
    }
    public static Mesh Make(Mesh m, float ratio)
    {
        var p = m.vertices; var nn = m.normals; if (nn.Length != p.Length) { var c = UnityEngine.Object.Instantiate(m); c.RecalculateNormals(); nn = c.normals; UnityEngine.Object.DestroyImmediate(c); } var u0 = m.uv; var u1 = m.uv2; var col = m.colors32; var maps = new List<Vector2[]>(); var tol = new List<float>(); if (u0.Length == p.Length) { maps.Add(u0); tol.Add(.02f); } if (u1.Length == p.Length) { maps.Add(u1); tol.Add(.004f); }
        long U(Vector2[] a, int v) => a.Length == p.Length ? ((long)Mathf.RoundToInt(a[v].x * 8192) << 24) ^ (uint)(Mathf.RoundToInt(a[v].y * 8192) & 0xffffff) : 0;
        long N(int v) => ((long)Mathf.RoundToInt(nn[v].x * 8) + 8) * 1024 + ((long)Mathf.RoundToInt(nn[v].y * 8) + 8) * 32 + Mathf.RoundToInt(nn[v].z * 8) + 8;
        var r = MeshSimplify.Run(new MeshSimplify.In { p = p, n = nn, ratio = ratio, tri = Enumerable.Range(0, m.subMeshCount).Select(i => m.GetTriangles(i)).ToArray(), maps = maps.ToArray(), tol = tol.ToArray(), seam = v => (U(u0, v), U(u1, v) * 31 ^ N(v) << 40 ^ (col.Length == p.Length ? (long)(col[v].r << 16 | col[v].g << 8 | col[v].b) : 0)) });
        T[] Pick<T>(T[] a) => a.Length == p.Length ? r.src.Select(i => a[i]).ToArray() : new T[0];
        var o = new Mesh { name = m.name + " light", indexFormat = r.src.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; o.vertices = Pick(p); o.normals = r.n; o.colors32 = Pick(col); o.uv = Pick(u0); o.uv2 = Pick(u1); o.uv3 = Pick(m.uv3); o.uv4 = Pick(m.uv4); o.subMeshCount = m.subMeshCount; for (int i = 0; i < m.subMeshCount; i++) o.SetTriangles(r.tri[i], i); o.RecalculateBounds(); o.RecalculateTangents(); return o;
    }
}


/// Removes triangles one edge at a time, cheapest first. Corners are only ever moved onto existing corners, so colours, pictures, seams and bones stay valid.
static class MeshSimplify
{
    /// create WorldTools_Reports/stop to abort from outside
    static void Beat(System.Diagnostics.Stopwatch w, double limit) { if (System.IO.File.Exists("WorldTools_Reports/stop")) throw new Exception("stopped from outside"); }
    public class In { public Vector3[] p, n; public int[][] tri; public long[] part; public Func<int, (long, long)> seam; public float[] look; public int lookN; public bool[] free, locked; public float ratio = .5f; public float maxCost = 1e9f; public Vector2[][] maps; public float[] tol; }
    public class Res { public int[] src; public Vector3[] n; public List<int>[] tri; public int from, to; }
    struct E { public double c; public int u, v, a, b; }
    public static Res Run(In s)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); int beat = 0; int V = s.p.Length; var bounds = new Bounds(V > 0 ? s.p[0] : Vector3.zero, Vector3.zero); foreach (var q in s.p) bounds.Encapsulate(q); double cell = Math.Max(1e-5, bounds.size.magnitude * 2e-6); var pid = new int[V]; var pd = new Dictionary<(long, long, long, long), int>(V); var P = new List<Vector3>(); for (int i = 0; i < V; i++) { var k = ((long)Math.Round(s.p[i].x / cell / 8), (long)Math.Round(s.p[i].y / cell / 8), (long)Math.Round(s.p[i].z / cell / 8), s.part == null ? 0 : s.part[i]); if (!pd.TryGetValue(k, out int id)) { pd[k] = id = P.Count; P.Add(s.p[i]); } pid[i] = id; }
        var wd = new Dictionary<(int, int, long, long), int>(V); var wP = new List<int>(); var wS = new List<int>(); var wN = new List<Vector3>(); var F = new List<int>(); var fs = new List<int>(); for (int t = 0; t < s.tri.Length; t++) { var ix = s.tri[t]; for (int i = 0; i + 2 < ix.Length; i += 3) { int a = pid[ix[i]], b = pid[ix[i + 1]], c = pid[ix[i + 2]]; if (a == b || b == c || a == c) continue; for (int q = 0; q < 3; q++) { int v = ix[i + q]; var (k0, k1) = s.seam(v); var k = (pid[v], t, k0, k1); if (!wd.TryGetValue(k, out int w)) { wd[k] = w = wP.Count; wP.Add(pid[v]); wS.Add(v); wN.Add(Vector3.zero); } wN[w] += s.n[v]; F.Add(w); } fs.Add(t); } }
        int nP = P.Count, nF = fs.Count; var f = F.ToArray(); var wp = wP.ToArray(); var ws = wS.ToArray(); var dead = new bool[nF]; var adj = new List<int>[nP]; for (int i = 0; i < nP; i++) adj[i] = new List<int>(6); for (int i = 0; i < nF; i++) for (int q = 0; q < 3; q++) adj[wp[f[i * 3 + q]]].Add(i);
        var Q = new double[nP * 10]; void Plane(int v, double a, double b, double c, double d, double w) { int o = v * 10; Q[o] += a * a * w; Q[o + 1] += a * b * w; Q[o + 2] += a * c * w; Q[o + 3] += a * d * w; Q[o + 4] += b * b * w; Q[o + 5] += b * c * w; Q[o + 6] += b * d * w; Q[o + 7] += c * c * w; Q[o + 8] += c * d * w; Q[o + 9] += d * d * w; }
        double Err(int o, Vector3 p) { double x = p.x, y = p.y, z = p.z; o *= 10; return Q[o] * x * x + 2 * Q[o + 1] * x * y + 2 * Q[o + 2] * x * z + 2 * Q[o + 3] * x + Q[o + 4] * y * y + 2 * Q[o + 5] * y * z + 2 * Q[o + 6] * y + Q[o + 7] * z * z + 2 * Q[o + 8] * z + Q[o + 9]; }
        var ed = new Dictionary<(int, int), (int n, int f, int a, int b)>(nF * 2); for (int i = 0; i < nF; i++) { var p0 = P[wp[f[i * 3]]]; var p1 = P[wp[f[i * 3 + 1]]]; var p2 = P[wp[f[i * 3 + 2]]]; var c = Vector3.Cross(p1 - p0, p2 - p0); float ar = c.magnitude; if (ar < 1e-12f) continue; c /= ar; double w = Math.Pow(ar * .5, .48), d = -Vector3.Dot(c, p0); for (int q = 0; q < 3; q++) { Plane(wp[f[i * 3 + q]], c.x, c.y, c.z, d, w); int a = f[i * 3 + q], b = f[i * 3 + (q + 1) % 3], pa = wp[a], pb = wp[b]; var k = pa < pb ? (pa, pb) : (pb, pa); int wa = pa < pb ? a : b, wb = pa < pb ? b : a; if (ed.TryGetValue(k, out var e)) ed[k] = (e.n + (e.a == wa && e.b == wb ? 1 : 100), i, wa, wb); else ed[k] = (1, i, wa, wb); } }
        foreach (var kv in ed) if (kv.Value.n != 2) { int i = kv.Value.f; var p0 = P[wp[f[i * 3]]]; var c = Vector3.Cross(P[wp[f[i * 3 + 1]]] - p0, P[wp[f[i * 3 + 2]]] - p0).normalized; var a = P[kv.Key.Item1]; var b = P[kv.Key.Item2]; var m = Vector3.Cross(b - a, c); float l = m.magnitude; if (l < 1e-9f) continue; m /= l; double w = Math.Pow(l * l, .48) * (kv.Value.n == 1 ? 3 : 1); double d = -Vector3.Dot(m, a); Plane(kv.Key.Item1, m.x, m.y, m.z, d, w); Plane(kv.Key.Item2, m.x, m.y, m.z, d, w); } ed = null;
        var lockP = new bool[nP]; if (s.locked != null) for (int i = 0; i < V; i++) if (s.locked[i]) lockP[pid[i]] = true;
        float Look(int a, int b) { if (s.look == null) return 0; float r = 0; int x = ws[a] * s.lookN, y = ws[b] * s.lookN; for (int i = 0; i < s.lookN; i++) { float d = s.look[x + i] - s.look[y + i]; r += d * d; } return r; }
        var mapA = new List<int>(); var mapB = new List<int>(); var vw = new List<int>();
        bool Try(int u, int v, out double cost)
        {
            cost = Err(u, P[v]) + Err(v, P[v]); if (cost < 0) cost = 0; if (adj[u].Count + adj[v].Count > 26) return false; mapA.Clear(); mapB.Clear(); vw.Clear(); int keep = 0; float area = 0; foreach (var i in adj[u]) { if (dead[i]) continue; int a = f[i * 3], b = f[i * 3 + 1], c = f[i * 3 + 2]; int wu = wp[a] == u ? a : wp[b] == u ? b : c; int wv = wp[a] == v ? a : wp[b] == v ? b : wp[c] == v ? c : -1; if (wv < 0) { keep++; continue; } int k = mapA.IndexOf(wu); if (k < 0) { mapA.Add(wu); mapB.Add(wv); } }
            if (keep == 0) return false; bool gathered = false; var pv = P[v]; var pu = P[u]; foreach (var i in adj[u])
            {
                if (dead[i]) continue; int a = f[i * 3], b = f[i * 3 + 1], c = f[i * 3 + 2], pa = wp[a], pb = wp[b], pc = wp[c]; if (pa == v || pb == v || pc == v) continue; int wu = pa == u ? a : pb == u ? b : c; if (mapA.IndexOf(wu) < 0)
                {
                    if (s.free == null || !s.free[ws[wu]]) return false; if (!gathered) { gathered = true; foreach (var j in adj[v]) if (!dead[j]) for (int q = 0; q < 3; q++) { int w = f[j * 3 + q]; if (wp[w] == v && s.free[ws[w]] && !vw.Contains(w)) vw.Add(w); } } int best = -1; float bd = 9e9f; foreach (var w in vw) { if (fs[i] != wSub(w)) continue; float d = Look(wu, w) + (1 - Vector3.Dot(wN[wu].normalized, wN[w].normalized)) * .05f; if (d < bd) { bd = d; best = w; } } if (best < 0) return false; mapA.Add(wu); mapB.Add(best);
                }
                var o0 = P[pa]; var o1 = P[pb]; var o2 = P[pc]; var n0 = Vector3.Cross(o1 - o0, o2 - o0); if (pa == u) o0 = pv; else if (pb == u) o1 = pv; else o2 = pv; var n1 = Vector3.Cross(o1 - o0, o2 - o0); float m0 = n0.magnitude, m1 = n1.magnitude; area += m0 * .5f; if (m0 > 1e-10f && (m1 < 1e-10f || Vector3.Dot(n0, n1) < .3f * m0 * m1)) return false;
            }
            // pictures and light must still land where they did: the removed corner has to read the same spot off the new triangles
            if (s.maps != null) for (int q = 0; q < mapA.Count; q++)
                {
                    float best = 9e9f; int hit = -1; float ba = 0, bb = 0, bc = 0; int wa = 0, wb = 0, wc = 0; foreach (var i in adj[u])
                    {
                        if (dead[i]) continue; int a = f[i * 3], b = f[i * 3 + 1], c = f[i * 3 + 2]; if (wp[a] == v || wp[b] == v || wp[c] == v) continue; int k = wp[a] == u ? a : wp[b] == u ? b : c; if (k != mapA[q]) continue; if (a == k) a = mapB[q]; else if (b == k) b = mapB[q]; else c = mapB[q];
                        var A = P[wp[a]]; var e0 = P[wp[b]] - A; var e1 = P[wp[c]] - A; var e2 = pu - A; float d00 = Vector3.Dot(e0, e0), d01 = Vector3.Dot(e0, e1), d11 = Vector3.Dot(e1, e1), d20 = Vector3.Dot(e2, e0), d21 = Vector3.Dot(e2, e1), den = d00 * d11 - d01 * d01; if (den < 1e-14f) continue; float y = (d11 * d20 - d01 * d21) / den, z = (d00 * d21 - d01 * d20) / den, x = 1 - y - z; float outside = Mathf.Max(0, -x) + Mathf.Max(0, -y) + Mathf.Max(0, -z); if (outside < best) { best = outside; hit = i; ba = x; bb = y; bc = z; wa = a; wb = b; wc = c; }
                    }
                    if (hit < 0) continue; if (best > .02f) return false; for (int m = 0; m < s.maps.Length; m++) { var t = s.maps[m]; if (t == null) continue; var at = t[ws[wa]] * ba + t[ws[wb]] * bb + t[ws[wc]] * bc; if ((at - t[ws[mapA[q]]]).magnitude > s.tol[m]) return false; }
                }
            for (int q = 0; q < mapA.Count; q++) cost += Look(mapA[q], mapB[q]) * (pu - pv).sqrMagnitude * Math.Pow(area + 1e-9, .48) * .8; return true;
        }
        var sub = new int[wp.Length]; for (int i = 0; i < nF; i++) for (int q = 0; q < 3; q++) sub[f[i * 3 + q]] = fs[i]; int wSub(int w) => sub[w];
        var ver = new int[nP]; var mine = new int[nP]; var gone = new bool[nP]; var H = new List<E>(nP * 2); void Push(E e) { H.Add(e); int i = H.Count - 1; while (i > 0) { int q = (i - 1) >> 1; if (H[q].c <= H[i].c) break; var t = H[q]; H[q] = H[i]; H[i] = t; i = q; } } E Pop() { var r = H[0]; int l = H.Count - 1; H[0] = H[l]; H.RemoveAt(l); int i = 0; while (true) { int c = i * 2 + 1; if (c >= l) break; if (c + 1 < l && H[c + 1].c < H[c].c) c++; if (H[i].c <= H[c].c) break; var t = H[c]; H[c] = H[i]; H[i] = t; i = c; } return r; }
        var nb = new List<int>(); void Best(int u) { if (gone[u] || lockP[u]) return; nb.Clear(); foreach (var i in adj[u]) if (!dead[i]) for (int q = 0; q < 3; q++) { int w = wp[f[i * 3 + q]]; if (w != u && !nb.Contains(w)) nb.Add(w); } double bc = 1e300; int bv = -1; foreach (var v in nb) { double lo = Err(u, P[v]); if (lo >= bc) continue; if (Try(u, v, out var c) && c < bc) { bc = c; bv = v; } } if (bv >= 0) Push(new E { c = bc + 1e-12 * (P[u] - P[bv]).sqrMagnitude, u = u, v = bv, a = ++mine[u], b = ver[bv] }); else mine[u]++; }
        for (int i = 0; i < nP; i++) { if ((i & 4095) == 0) Beat(clock, 240); Best(i); } int live = nF, goal = (int)(nF * s.ratio); var ring = new List<int>(); while (live > goal && H.Count > 0)
        {
            var e = Pop(); if ((++beat & 1023) == 0) { Beat(clock, 0); if (clock.Elapsed.TotalSeconds > 420) break; } if (gone[e.u] || mine[e.u] != e.a) continue; if (gone[e.v] || ver[e.v] != e.b) { Best(e.u); continue; } if (e.c > s.maxCost) break; if (!Try(e.u, e.v, out var c2)) continue; int U = e.u, W = e.v; foreach (var i in adj[U]) { if (dead[i]) continue; bool both = wp[f[i * 3]] == W || wp[f[i * 3 + 1]] == W || wp[f[i * 3 + 2]] == W; if (both) { dead[i] = true; live--; continue; } for (int q = 0; q < 3; q++) if (wp[f[i * 3 + q]] == U) f[i * 3 + q] = mapB[mapA.IndexOf(f[i * 3 + q])]; adj[W].Add(i); }
            for (int q = 0; q < 10; q++) Q[W * 10 + q] += Q[U * 10 + q]; gone[U] = true; adj[U] = null; adj[W].RemoveAll(i => dead[i]); ver[W]++; ring.Clear(); ring.Add(W); foreach (var i in adj[W]) for (int q = 0; q < 3; q++) { int w = wp[f[i * 3 + q]]; if (!ring.Contains(w)) ring.Add(w); } foreach (var w in ring) { if (w != W) ver[w]++; } foreach (var w in ring) { adj[w].RemoveAll(i => dead[i]); Best(w); }
        }
        var res = new Res { from = nF, to = live, tri = new List<int>[s.tri.Length] }; for (int i = 0; i < s.tri.Length; i++) res.tri[i] = new List<int>(); var outId = new int[wp.Length]; for (int i = 0; i < outId.Length; i++) outId[i] = -1; var src = new List<int>(); var nn = new List<Vector3>(); for (int i = 0; i < nF; i++) { if (dead[i]) continue; for (int q = 0; q < 3; q++) { int w = f[i * 3 + q]; if (outId[w] < 0) { outId[w] = src.Count; src.Add(ws[w]); nn.Add(wN[w].sqrMagnitude > 1e-9f ? wN[w].normalized : s.n[ws[w]]); } res.tri[fs[i]].Add(outId[w]); } } res.src = src.ToArray(); res.n = nn.ToArray(); return res;
    }
}
#endif
