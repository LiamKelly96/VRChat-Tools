    // ---- props: a breathalyzer that comes out of a back pocket and changes hands, and a glass that waits on a table
    const float GR = .0270f, GH = .062f, DW = .0205f, DH = .0215f, DD = .0072f, DM = .0125f; // glass radius and height; device half width, half height, half depth, and how far its mouthpiece sticks out
    const float TableY = .600f, TW = .165f, TD = .120f; static readonly Vector3 TableAt = new Vector3(.335f, 0, .290f), GlassSpot = new Vector3(.215f, TableY, .205f), Lips = new Vector3(0, -.005f, .0745f);
    const float Out = 12.28f, Pass1 = 13.92f, Pass2 = 20.42f, Take = 46.27f, Put = 57.94f, In = 58.50f;
    static readonly Pose[] HoldD = new Pose[2]; static Pose HoldG; static readonly List<(string path, string prop, float[] t, float[] v)> Motions = new List<(string, string, float[], float[])>();
    static readonly List<(Vector3 n, float fill)> Slosh = new List<(Vector3, float)>(); const float Full = .60f, Left = .24f; // how full the glass is before and after the drink
    static void Add(string path, float[] tm, Vector3[] p, Quaternion[] q, float[] sc = null)
    {
        for (int i = 1; i < q.Length; i++) if (Quaternion.Dot(q[i], q[i - 1]) < 0) q[i] = new Quaternion(-q[i].x, -q[i].y, -q[i].z, -q[i].w);
        for (int k = 0; k < 3; k++) Motions.Add((path, "m_LocalPosition." + "xyz"[k], tm, p.Select(x => x[k]).ToArray())); for (int k = 0; k < 4; k++) Motions.Add((path, "m_LocalRotation." + "xyzw"[k], tm, q.Select(x => x[k]).ToArray())); for (int k = 0; k < 3 && sc != null; k++) Motions.Add((path, "m_LocalScale." + "xyz"[k], tm, sc));
    }
    static Pose Mix(Pose a, Pose b, float w) { return new Pose(Vector3.Lerp(a.position, b.position, w), Quaternion.Slerp(a.rotation, b.rotation, w)); }
    static Pose MixRound(Pose a, Pose b, float w) // a glass only has to tip over to match; it then turns the short way
    {
        var tip = Quaternion.FromToRotation(b.rotation * Vector3.up, a.rotation * Vector3.up) * b.rotation; float turn = Vector3.SignedAngle(a.rotation * Vector3.forward, tip * Vector3.forward, a.rotation * Vector3.up);
        return new Pose(Vector3.Lerp(a.position, b.position, w), Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(a.rotation * Vector3.up, b.rotation * Vector3.up), w) * Quaternion.AngleAxis(turn * w, a.rotation * Vector3.up) * a.rotation);
    }
    static void PlanProps(Motion m, int N, Pose[][] hd, Pose[] hg, Vector3[] lips, Vector3[] faceTo, int GTILT, int BLOW, int DRINK)
    {
        Motions.Clear(); Slosh.Clear(); float dt = 1 / m.fps; var tm = Enumerable.Range(0, N).Select(f => f * dt).ToArray(); Func<float, float, float, float> near = (t, e, r) => 1 - S((Mathf.Abs(t - e) - .035f) / r); Func<int, int, float> D = (f, c) => m.data[f * m.stride + c];
        var P = new[] { new Vector3[N], new Vector3[N], new Vector3[N] }; var Q = new[] { new Quaternion[N], new Quaternion[N], new Quaternion[N] }; var Z = new float[N]; var world = new Pose[N]; var stand = new Pose(GlassSpot + Vector3.up * GH / 2, Quaternion.identity); float mb = 0, md = 0, tilt = 0;
        for (int f = 0; f < N; f++)
        {
            float t = tm[f]; Z[f] = t < 30 ? Mathf.Max(.001f, S((t - Out) / .10f)) : Mathf.Max(.001f, 1 - S((t - In + .12f) / .10f));
            for (int s = 0; s < 2; s++)
            {
                var own = hd[s][f]; var p = own; float pa = Mathf.Max(near(t, Pass1, .16f), near(t, Pass2, .16f)); if (pa > 0) p = Mix(p, Mix(hd[0][f], hd[1][f], .5f), pa);
                if (s == 1) { float w = S(D(f, BLOW)); if (w > 0) { var tip = p.position + p.rotation * Vector3.up * (DH + DM); var e = lips[f] - tip; if (w > .99f) mb = Mathf.Max(mb, e.magnitude); p.position += Vector3.ClampMagnitude(e, .03f) * w; } }
                var inv = Quaternion.Inverse(own.rotation); P[s][f] = inv * (p.position - own.position); Q[s][f] = inv * p.rotation;
            }
            {
                var own = hg[f]; var p = own; float w = S(D(f, DRINK));
                if (w > 0) { float a = D(f, GTILT) * Mathf.Deg2Rad; var into = Vector3.ProjectOnPlane(-faceTo[f], Vector3.up).normalized; var U = Vector3.up * Mathf.Cos(a) + into * Mathf.Sin(a); var want = Quaternion.FromToRotation(p.rotation * Vector3.up, U) * p.rotation; if (w > .99f) tilt = Mathf.Max(tilt, Quaternion.Angle(want, p.rotation)); p.rotation = Quaternion.Slerp(p.rotation, want, w); U = p.rotation * Vector3.up; var sd = Vector3.ProjectOnPlane(into, U).normalized; var e = lips[f] - (p.position + U * (GH / 2 - .003f) + sd * GR); if (w > .99f) md = Mathf.Max(md, e.magnitude); p.position += Vector3.ClampMagnitude(e, .04f) * w; }
                p = MixRound(p, stand, Mathf.Max(near(t, Take, .14f), near(t, Put, .14f))); world[f] = p; var inv = Quaternion.Inverse(own.rotation); P[2][f] = inv * (p.position - own.position); Q[2][f] = inv * p.rotation;
            }
        }
        int F(float t) { return Mathf.Clamp(Mathf.RoundToInt(t / dt), 0, N - 1); }
        Log("hands bring the device within " + (mb * 1000).ToString("F0") + " mm of the lips, the glass within " + (md * 1000).ToString("F0") + " mm and " + tilt.ToString("F0") + " deg; hands apart at the passes " + ((hd[0][F(Pass1)].position - hd[1][F(Pass1)].position).magnitude * 1000).ToString("F0") + " and " + ((hd[0][F(Pass2)].position - hd[1][F(Pass2)].position).magnitude * 1000).ToString("F0") + " mm; hand to the glass on the table " + ((hg[F(Take)].position - stand.position) * 1000).ToString("F0") + " and " + ((hg[F(Put)].position - stand.position) * 1000).ToString("F0") + " mm");
        Add("DeviceLeft/Model", tm, P[0], Q[0], Z); Add("DeviceRight/Model", tm, P[1], Q[1]); Add("GlassHand/Model", tm, P[2], Q[2]);
        // the drink: its surface stays level with the world, leans as the glass speeds up, and rocks a little before it settles
        var pos = Blur(world.Select(x => x.position).ToArray(), 2f); var sl = new Vector2[N]; Vector2 q0 = Vector2.zero, v0 = Vector2.zero;
        for (int f = 0; f < N; f++)
        {
            var acc = (pos[Mathf.Min(N - 1, f + 1)] - 2 * pos[f] + pos[Mathf.Max(0, f - 1)]) / (dt * dt); var n = Quaternion.Inverse(world[f].rotation) * (Vector3.up * 9.8f + Vector3.ClampMagnitude(acc, 6) * .6f).normalized; n.y = Mathf.Max(n.y, .16f); var want = new Vector2(-n.x / n.y, -n.z / n.y); if (tm[f] < Take + .02f) { q0 = Vector2.zero; v0 = Vector2.zero; }
            for (int k = 0; k < 6; k++) { float om = 2 * Mathf.PI * 3.6f; v0 += (om * om * (want - q0) - 2 * .32f * om * v0) * dt / 6; q0 += v0 * dt / 6; } sl[f] = Vector2.Lerp(q0, Vector2.zero, S((tm[f] - Put + .1f) / .1f));
        }
        for (int k = 1; k <= SipN; k++) { float t = Mathf.Lerp(Take, Put, k / (float)SipN); int f = F(t); Slosh.Add((new Vector3(-sl[f].x, 1, -sl[f].y).normalized, Mathf.Lerp(Full, Left, S((t - 53.4f) / 2.9f)))); }
    }
    const int SipN = 88;
