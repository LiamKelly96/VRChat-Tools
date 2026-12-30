// Builds low-poly painted shapes from rings, so posts, planks, fish and boots are proper rounded forms. Everything added ends up as one mesh.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WorldArt
{
public partial class Paint
{
    readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>(); readonly List<Vector4> u = new List<Vector4>();
    // ---- what things are made of. Each corner carries texture coordinates in metres and the number of a material in Textures/Mats.
    public static readonly string[] Mats = { "plain", "wood", "bark", "stone", "plaster", "roof", "leaf", "cloth", "metal", "candy", "sponge", "snow", "cobble", "thatch", "mush", "panel", "crystal", "grass", "sand", "dirt", "rock", "moss" };
    static readonly float[] Metres = { 2.2f, 1.3f, 1.6f, 2.6f, 2.2f, 1.7f, 1.3f, .55f, 1.2f, 1.8f, 1.1f, 2.4f, 1.9f, 1.2f, 1.8f, 2.6f, 1.5f, 2, 3, 2.5f, 5, 1.6f };
    /// Says what a colour is made of. Without this, Paint guesses from the colour and the name of the model.
    public static Color As(Color x, string mat) { x.a = 100 + Array.IndexOf(Mats, mat); return x; }
    public static Color As(string hex, string mat) { return As(Hex(hex), mat); }
    /// Which way wood grain and roof tiles run. Up, unless told otherwise.
    public Vector3 grain = Vector3.up;
    static int Guess(string model, Color x)
    {
        if (x.a < .25f) return 0; float h, s, b; Color.RGBToHSV(x, out h, out s, out b); if (Mathf.Abs(x.a - .5f) < .1f) return s < .36f && b > .85f ? 11 : 6; bool Is(params string[] n) { return n.Any(q => model.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0); } bool wooden = h > .03f && h < .135f && s > .24f && b < .84f, grey = s < .2f;
        if (Is("Boulder", "Crag", "Rocks", "needle", "gate", "FloatRock", "Statue", "giant")) return 3; if (Is("City", "Neon", "SkyCar", "Array", "Drone", "Hover")) return grey || (h > .5f && h < .72f && b < .5f) ? 15 : wooden ? 1 : 0; if (Is("Cave")) return wooden ? 1 : grey || b < .5f ? 3 : 14;
        if (Is("Magic_tree", "Twisted") && b < .5f && s < .6f) return 2; if (Is("Candy", "Doughnut", "Jelly")) return wooden ? 10 : grey && b > .9f ? 11 : 9; if (Is("Bobber", "Reel", "Spool")) return grey ? 8 : 0; if (Is("Viking") && grey) return b > .9f ? 11 : 3; if (Is("Lounger", "Hammock")) return wooden ? 1 : 7;
        if (wooden) return 1; if (grey) return b > .82f ? 4 : 3; return 0;
    }
    // ---- leaves: cut-out cards, drawn with their own material
    readonly List<Vector3> lv = new List<Vector3>(), ln = new List<Vector3>(); readonly List<Color> lc = new List<Color>(); readonly List<Vector2> lu = new List<Vector2>(); readonly List<int> lt = new List<int>();
    /// One card. sprite: 0 leaves, 1 fir branch, 2 grass, 3 blossom, 4 frond, 5 broad leaves. foot is the middle of its bottom edge.
    public void Card(Vector3 foot, Vector3 right, Vector3 up, int sprite, Color x, Vector3 n0, Vector3 n1)
    {
        int k = lv.Count; x.a = 1; float a = sprite % 3 / 3f + .003f, b = 1 - (sprite / 3 + 1) / 2f + .004f; Vector3 P(Vector3 q) { return at.MultiplyPoint3x4(q); } lv.Add(P(foot - right)); lv.Add(P(foot + right)); lv.Add(P(foot + right + up)); lv.Add(P(foot - right + up)); foreach (var n in new[] { n0, n0, n1, n1 }) { ln.Add(at.MultiplyVector(n).normalized); lc.Add(x); } lu.Add(new Vector2(a, b)); lu.Add(new Vector2(a + .327f, b)); lu.Add(new Vector2(a + .327f, b + .492f)); lu.Add(new Vector2(a, b + .492f)); lt.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
    }
    static System.Random Local(Vector3 p) { return new System.Random(Mathf.RoundToInt(p.x * 977 + p.y * 131 + p.z * 613)); }
    void Clump(Vector3 mid, Vector3 size, Color x)
    {
        float h, s, b; Color.RGBToHSV(x, out h, out s, out b); if (s < .36f && b > .85f) return; int sprite = h < .06f || h > .85f ? 3 : h > .4f ? 5 : 0; var rng = Local(mid); float R2(float a, float c) { return a + (float)rng.NextDouble() * (c - a); } float mean = (size.x + size.y + size.z) / 3; int n = Mathf.Clamp((int)(17 + mean * 9), 18, 54);
        for (int i = 0; i < n; i++) { float y = 1 - (i + .5f) * 1.98f / n, q = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)), a = i * 2.4f + R2(-.3f, .3f); var d = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); var on = mid + Vector3.Scale(d, size) * .86f; var face = (d + new Vector3(R2(-.5f, .5f), R2(-.4f, .5f), R2(-.5f, .5f))).normalized; var r = Vector3.Cross(Mathf.Abs(face.y) > .9f ? Vector3.forward : Vector3.up, face).normalized; r = Quaternion.AngleAxis(R2(0, 360), face) * r; var w = Vector3.Cross(face, r); float z = Mathf.Min(mean * .56f, 1.45f) * R2(.85f, 1.12f); float k = Mathf.Lerp(.8f, 1.12f, y * .5f + .5f) * R2(.92f, 1.08f); var cc = new Color(x.r * k, x.g * k, x.b * k, 1); var nn = (d + Vector3.up * .35f).normalized; Card(on - w * z, r * z, w * z * 2, sprite, cc, nn, nn); }
    }
    /// A ring of fir branches hanging from a height on the trunk.
    public void Boughs(Vector3 foot, float yLow, float yTop, float r, Color x, Color? snow = null)
    {
        var rng = Local(foot + Vector3.up * yLow); int n = Mathf.Clamp((int)(8 + r * 2.2f), 8, 14); float turn = (float)rng.NextDouble() * 6; for (int i = 0; i < n; i++) { float a = turn + i * Mathf.PI * 2 / n, l = r * (1.02f + .2f * (float)rng.NextDouble()); var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var top = foot + Vector3.up * Mathf.Lerp(yLow, yTop, .72f) + o * r * .1f; var tip = foot + Vector3.up * (yLow - r * .08f) + o * l; var side = Vector3.Cross(o, Vector3.up) * l * .5f; float k = .86f + .28f * (float)rng.NextDouble(); var c2 = snow != null && i % 3 != 0 ? Color.Lerp(x, snow.Value, .75f) : new Color(x.r * k, x.g * k, x.b * k, 1); var nn = (o * .6f + Vector3.up).normalized; Card(top, side, tip - top, 1, c2, nn, nn); }
    }
    public Matrix4x4 at = Matrix4x4.identity;
    public static System.Random Rng = new System.Random(7);
    // Things seen from far away are drawn a second time with fewer sides, from the same random numbers so the shape matches.
    public static bool far; public static List<double> rolled; public static int replay;
    public static float R(float a, float b) { double q; if (far) q = rolled[replay++]; else { q = Rng.NextDouble(); if (rolled != null) rolled.Add(q); } return a + (float)q * (b - a); }
    public static Color Hex(string h, bool glow = false) { Color x; ColorUtility.TryParseHtmlString(h, out x); x.a = glow ? 0 : 1; return x; }
    /// Leaves and grass that move in the breeze.
    public static Color Sway(Color x) { x.a = .5f; return x; }
    public static Color Vary(Color x, float by) { float k = 1 + R(-by, by); return new Color(x.r * k, x.g * k, x.b * k, x.a); }

    public struct Ring { public Vector3 p, right, up; public float w, h, square; public Color col; }
    public static Ring Rg(Vector3 p, Vector3 axis, float w, float h, Color col, float square = 1, Vector3? upHint = null)
    {
        axis.Normalize(); Vector3 hint = upHint ?? (Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up); Vector3 right = Vector3.Cross(hint, axis).normalized; return new Ring { p = p, right = right, up = Vector3.Cross(axis, right), w = w, h = h, square = square, col = col };
    }
    bool set; Vector2 ua, ub, ud;
    void Uv(Vector2 a, Vector2 b, Vector2 d) { set = true; ua = a; ub = b; ud = d; }
    public void Tri(Vector3 a, Vector3 b, Vector3 d, Color x)
    {
        if (float.IsNaN(a.x + a.y + a.z + b.x + b.y + b.z + d.x + d.y + d.z)) { Debug.LogWarning("a broken triangle was left out"); return; }
        // flat pieces get their texture laid along the grain, square on to the surface, so slopes don't stretch it
        if (!set) { var n0 = Vector3.Cross(b - a, d - a).normalized; var r0 = Vector3.Cross(Mathf.Abs(Vector3.Dot(n0, grain)) > .97f ? (Mathf.Abs(n0.z) > .7f ? Vector3.up : Vector3.forward) : grain, n0).normalized; var w0 = Vector3.Cross(n0, r0); ua = new Vector2(Vector3.Dot(a, r0), Vector3.Dot(a, w0)); ub = new Vector2(Vector3.Dot(b, r0), Vector3.Dot(b, w0)); ud = new Vector2(Vector3.Dot(d, r0), Vector3.Dot(d, w0)); }
        bool rolled_ = set; float mat = -1; if (x.a > 1.5f) { mat = Mathf.Round(x.a - 100); x.a = 1; } foreach (var q in new[] { ua, ub, ud }) pend.Add(new Vector4(q.x, q.y, mat, 0));
        int before = v.Count; Put(a, b, d, x); if (v.Count > before) { u.AddRange(pend); own.Add(new Bit { atlas = null, index = 0, part = part, unrolled = rolled_ }); } pend.Clear(); set = false; if (!inPiece) part++;
    }
    readonly List<Vector4> pend = new List<Vector4>();
    void Put(Vector3 a, Vector3 b, Vector3 d, Color x) { a = at.MultiplyPoint3x4(a); b = at.MultiplyPoint3x4(b); d = at.MultiplyPoint3x4(d); var wide = Vector3.Cross(b - a, d - a); if (wide.sqrMagnitude < 1e-14f) { set = false; return; } int n = v.Count; v.Add(a); v.Add(b); v.Add(d); c.Add(x); c.Add(x); c.Add(x); t.Add(n); t.Add(n + 1); t.Add(n + 2); }
    static Vector3 On(Ring r, float a) { float cs = Mathf.Cos(a), sn = Mathf.Sin(a), e = 1 / r.square; return r.p + r.right * (Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), e) * r.w) + r.up * (Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), e) * r.h); }
    /// Skin over a row of rings, closed at both ends. square 1 = round, 4 = a box with soft corners.
    public void Loft(IList<Ring> r, int sides)
    {
        if (far) sides = Mathf.Max(3, (sides + 1) / 2);
        float off = Mathf.PI / sides;
        bool outer = inPiece; inPiece = true; float round = 0; foreach (var q in r) round = Mathf.Max(round, Mathf.PI * (q.w + q.h) / sides); float run = 0;
        for (int i = 0; i + 1 < r.Count; i++)
        {
            float len = (r[i + 1].p - r[i].p).magnitude, grow = Mathf.Max(Mathf.Abs(r[i + 1].w - r[i].w), Mathf.Abs(r[i + 1].h - r[i].h)), next = run + Mathf.Sqrt(len * len + grow * grow); for (int s = 0; s < sides; s++) { float a = off + s * Mathf.PI * 2 / sides, b = off + (s + 1) * Mathf.PI * 2 / sides; Vector3 p = On(r[i], a), q = On(r[i], b), p2 = On(r[i + 1], a), q2 = On(r[i + 1], b); Uv(new Vector2(s * round, run), new Vector2((s + 1) * round, run), new Vector2(s * round, next)); Tri(p, q, p2, r[i].col); Uv(new Vector2((s + 1) * round, run), new Vector2((s + 1) * round, next), new Vector2(s * round, next)); Tri(q, q2, p2, r[i].col); } run = next;
        }
        part++;
        for (int e = 0; e < 2; e++) { var k = r[e == 0 ? 0 : r.Count - 1]; for (int s = 0; s < sides; s++) { Vector3 a = On(k, off + s * Mathf.PI * 2 / sides), b = On(k, off + (s + 1) * Mathf.PI * 2 / sides); if (e == 0) Tri(k.p, b, a, k.col); else Tri(k.p, a, b, k.col); } part++; } inPiece = outer; part++;
    }
    public void Rod(Vector3 a, Vector3 b, float ra, float rb, Color col, int sides = 8, float square = 1) { if (!far && Mathf.Max(ra, rb) > .05f && sides > 4) sides = Mathf.Max(sides, Mathf.Max(ra, rb) > .13f ? 14 : 10); Loft(new[] { Rg(a, b - a, ra, ra, col, square), Rg(b, b - a, rb, rb, col, square) }, sides); }
    /// A board with softened edges, lying along z.
    public void Board(Vector3 mid, Vector3 size, Color col) { var a = Vector3.forward; float z = size.z / 2, x = size.x / 2, y = size.y / 2; Loft(new[] { Rg(mid - a * z, a, x * .93f, y * .8f, col, 5), Rg(mid - a * (z - .02f), a, x, y, col, 5), Rg(mid + a * (z - .02f), a, x, y, col, 5), Rg(mid + a * z, a, x * .93f, y * .8f, col, 5) }, 8); }
    public void Lathe(Vector3 foot, float[] ry, Color[] col, int sides) { if (!far && Mathf.Abs(col[0].a - .5f) < .1f) { float big = 0; for (int i = 0; i < ry.Length; i += 2) big = Mathf.Max(big, ry[i]); if (big > .6f) { Boughs(foot, ry[1], ry[ry.Length - 1], big, col[0]); ry = ry.Select((q, i) => i % 2 == 0 ? q * .74f : q).ToArray(); } } var r = new List<Ring>(); for (int i = 0; i * 2 < ry.Length; i++) r.Add(Rg(foot + Vector3.up * ry[i * 2 + 1], Vector3.up, ry[i * 2], ry[i * 2], col[Mathf.Min(i, col.Length - 1)])); Loft(r, sides); }
    public void Blob(Vector3 mid, Vector3 size, Color col, int sides = 9, int rows = 6, float rough = .08f) { if (!far && rough < .05f) { float q = Mathf.Max(size.x, size.y, size.z); int s2 = q > .8f ? 20 : q > .35f ? 16 : q > .16f ? 12 : sides; if (s2 > sides) { rows = Mathf.Max(rows, s2 * 5 / 8); sides = s2; } } if (!far && Mathf.Abs(col.a - .5f) < .1f && Mathf.Max(size.x, size.z) > .5f) { float sh, ss, sb; Color.RGBToHSV(col, out sh, out ss, out sb); if (ss < .36f && sb > .85f) sides *= 2; else { Clump(mid, size, col); size *= .72f; } } var r = new List<Ring>(); for (int i = 0; i <= rows; i++) { float a = Mathf.PI * i / rows; float w = Mathf.Max(.02f, Mathf.Sin(a)) * (1 + R(-rough, rough)); r.Add(Rg(mid + Vector3.up * (-Mathf.Cos(a) * size.y), Vector3.up, size.x * w, size.z * w, Vary(col, .05f))); } if (far) { if (Mathf.Max(size.x, size.y) < .25f) return; r = r.Where((q, i) => i % 2 == 0 || i == rows).ToList(); } Loft(r, sides); }
    /// An open boat hull along z, bow at +z. Narrow bow, square-ish stern, with an inside.
    public void Hull(float length, float beam, float keel, float rim, float bowLift, Color outside, Color inside, Color trim)
    {
        const int N = 12, M = 8; Vector3 P(int i, int j, float inset) { float k = i / (float)N, z = (k - .5f) * length; float w = beam * .5f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Pow(Mathf.Max(0, (k - .35f) / .65f), 2.4f)), .8f) * Mathf.Lerp(.82f, 1, Mathf.Clamp01(k * 3)); w = Mathf.Max(.02f, w - inset); float top = rim + bowLift * k * k, low = Mathf.Lerp(-keel, top - .12f, Mathf.Pow(Mathf.Max(0, (k - .6f) / .4f), 2)) + inset; float a = Mathf.PI * j / M; float cs = Mathf.Cos(a); return new Vector3(-Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), .7f) * w, top - (top - low) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(a)), .7f), z - inset * k); }
        void Q(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color x) { Tri(a, b, d, x); Tri(a, d, e, x); }
        for (int i = 0; i < N; i++) { for (int j = 0; j < M; j++) { Q(P(i, j, 0), P(i, j + 1, 0), P(i + 1, j + 1, 0), P(i + 1, j, 0), Vary(outside, .03f)); Q(P(i, j, .05f), P(i + 1, j, .05f), P(i + 1, j + 1, .05f), P(i, j + 1, .05f), Vary(inside, .04f)); } foreach (int j in new[] { 0, M }) { Vector3 a = P(i, j, .025f), b = P(i + 1, j, .025f); Rod(a, b, .035f, .035f, trim, 6); } }
        for (int j = 0; j < M; j++) { Vector3 mid = new Vector3(0, rim, -length / 2); Tri(mid, P(0, j + 1, 0), P(0, j, 0), outside); Tri(mid + Vector3.forward * .05f, P(0, j, .02f) + Vector3.forward * .05f, P(0, j + 1, .02f) + Vector3.forward * .05f, inside); }
    }
    /// A tube along points, coloured per piece.
    public void Tube(IList<Vector3> pts, Func<int, float> r, Func<int, Color> col, int sides = 7)
    {
        // Each ring carries on from the turn of the one before, so bends don't pinch.
        var rings = new Ring[pts.Count]; Vector3 right = Vector3.zero;
        for (int i = 0; i < pts.Count; i++) { var axis = (pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized; right = i == 0 ? Vector3.Cross(Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up, axis).normalized : Vector3.ProjectOnPlane(right, axis).normalized; rings[i] = new Ring { p = pts[i], right = right, up = Vector3.Cross(axis, right), w = r(i), h = r(i), square = 1 }; }
        for (int i = 0; i + 1 < pts.Count; i++) rings[i].col = col(i); rings[pts.Count - 1].col = rings[Mathf.Max(0, pts.Count - 2)].col; Loft(rings, sides);
    }
    public void Torus(Vector3 mid, Vector3 axis, float big, float small, Func<int, Color> col, int seg = 24, int sides = 8, float squash = 1)
    {
        axis.Normalize(); var u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized; var w = Vector3.Cross(axis, u);
        Vector3 P(int i, int j) { float a = i * Mathf.PI * 2 / seg, b = j * Mathf.PI * 2 / sides; var o = u * Mathf.Cos(a) + w * Mathf.Sin(a); return mid + o * (big + small * Mathf.Cos(b)) + axis * (small * squash * Mathf.Sin(b)); }
        bool outer = inPiece; inPiece = true; float su = Mathf.PI * 2 * small / sides, sv = Mathf.PI * 2 * big / seg; for (int i = 0; i < seg; i++) for (int j = 0; j < sides; j++) { Vector3 a = P(i, j), b = P(i, j + 1), c = P(i + 1, j + 1), d = P(i + 1, j); Vector2 T(int q, int w2) { return new Vector2(w2 * su, q * sv); } Uv(T(i, j), T(i + 1, j + 1), T(i, j + 1)); Tri(a, c, b, col(i)); Uv(T(i, j), T(i + 1, j), T(i + 1, j + 1)); Tri(a, d, c, col(i)); } inPiece = outer; part++;
    }
    /// A pointed crystal growing along dir.
    public void Crystal(Vector3 foot, Vector3 dir, float h, float r, Color col) { dir.Normalize(); Loft(new[] { Rg(foot, dir, r * .8f, r * .8f, col), Rg(foot + dir * h * .72f, dir, r, r, Vary(col, .1f)), Rg(foot + dir * h, dir, r * .06f, r * .06f, col) }, 6); }
    public void Ball(Vector3 mid, float r, Color col, int sides = 9, int rows = 6) { Blob(mid, Vector3.one * r, col, sides, rows, 0); }
    /// Two-sided flat disc facing along n.
    public void Disc(Vector3 mid, Vector3 n, float r, Color col, int sides = 14) { n.Normalize(); var u = Vector3.Cross(n, Mathf.Abs(n.y) > .9f ? Vector3.right : Vector3.up).normalized; var w = Vector3.Cross(n, u); var pts = new Vector3[sides]; for (int i = 0; i < sides; i++) { float a = i * Mathf.PI * 2 / sides; pts[i] = mid + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * r; } Fin(col, pts); }
    /// A thin fin from points in order, seen from both sides.
    public void Fin(Color col, params Vector3[] p) { bool outer = inPiece; inPiece = true; for (int i = 1; i + 1 < p.Length; i++) { Tri(p[0], p[i], p[i + 1], col); Tri(p[0], p[i + 1], p[i], col); } inPiece = outer; part++; }

    /// Rounds off the shading wherever faces meet gently, and keeps real corners crisp.
    static List<Vector3> Soften(List<Vector3> v, List<int> t, float corner = 53)
    {
        var face = new Vector3[v.Count]; for (int i = 0; i < t.Count; i += 3) face[t[i]] = face[t[i + 1]] = face[t[i + 2]] = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
        var meet = new Dictionary<Vector3Int, List<int>>(); for (int i = 0; i < v.Count; i++) { var k = Vector3Int.RoundToInt(v[i] * 2000); List<int> l; if (!meet.TryGetValue(k, out l)) meet[k] = l = new List<int>(6); l.Add(i); }
        float cos = Mathf.Cos(corner * Mathf.Deg2Rad); var n = new List<Vector3>(new Vector3[v.Count]); foreach (var l in meet.Values) foreach (int i in l) { var me = face[i].normalized; var sum = Vector3.zero; for (int j = 0; j < l.Count && j < 80; j++) if (Vector3.Dot(me, face[l[j]].normalized) > cos) sum += face[l[j]]; n[i] = sum.sqrMagnitude > 1e-16f ? sum.normalized : me; }
        return n;
    }
    /// Every model starts the dice again, so changing one doesn't move everything built after it.
    public Mesh Save(string name) { var m = Finish(name); int h = 17; foreach (char c in name) h = unchecked(h * 31 + c); if (rolled == null && !far) Rng = new System.Random(h); return m; }
}
}
