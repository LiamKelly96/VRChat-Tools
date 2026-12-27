import re
s=open('/mnt/user-data/outputs/NapoleonDance/Editor/NapoleonBuilder.cs').read()
def r(a,b,n=1):
    global s
    assert s.count(a)==n,(s.count(a),a[:140]);s=s.replace(a,b)
def cut(a,b,new):
    global s
    i=s.index(a);j=s.index(b,i+1);s=s[:i]+new+s[j:]
s='// Builds the "Nobody Look" toggle: a courtroom performance followed from video, two giant fake hands, one of which flies off mid-point and has to be fetched, lip sync, face, synced audio, menu entry.'+s[s.index('\n'):]
i=s.index('    // ---------------------------------------------------------------- film: every frame');s=s[:i].rstrip()+'\n}\n'
r('"WrongBasement", "BrainImplosion" }','"WrongBasement", "BrainImplosion", "@@" }')
for a,b in(('NapoleonDance_Preview','NobodyLook_Preview'),('NapoleonDance','NobodyLook'),('NapoleonBuilder','NobodyLookBuilder'),('napoleon_motion','look_motion'),('napoleon_face','look_face'),('Napoleon Dance','Nobody Look'),('Napoleon','Look'),('"NdToggle"','"NlToggle"'),('"NdPreview"','"NlPreview"'),('@@','NapoleonDance')): s=s.replace(a,b)
r('HTILT = 87;','HTILT = 87, GLOVER = 12, GLOVEL = 26, GRIPR = 15;');r('SHIFT = 12, ','');r('WALK = 15, ','');r('JUMP = 26, ','')
r('fingers[s, 3] = 0;','fingers[s, 3] = d(s == 0 ? GLOVEL : GLOVER); if (s == 1) fingers[s, 2] = Mathf.Max(fingers[s, 2], .62f * d(GRIPR));')
cut('        Round = new Dictionary','        Grip = new','        Round = new Dictionary<string, float[]> { { "Thumb", new[] { -.25f, .25f, .25f, -.55f } }, { "Index", new[] { .62f, .7f, .7f, -.7f } }, { "Middle", new[] { .62f, .7f, .7f, -.6f } }, { "Ring", new[] { .62f, .7f, .7f, -.6f } }, { "Little", new[] { .62f, .7f, .7f, -.7f } } }, // folded flat, to hide inside a giant hand\n')
r('BuildFace(avatar); var prefab = BuildPrefab(AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_Body.anim"));','BuildFace(avatar); BuildHand(); var track = HandTrack(avatar, AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_Body.anim")); var prefab = BuildPrefab(AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_Body.anim"), track);')
r('static GameObject BuildPrefab(AnimationClip body)','''// ---------------------------------------------------------------- the giant hands
    const float Release = 10.615f, Land = 11.45f, Land2 = 11.65f, Settle = 11.80f, Pick = 19.10f, Pick2 = 19.24f, On0 = 22.72f, On1 = 23.0f;
    [Serializable] class HandMesh { public float[] v, n, u; public int[] f; }
    static void BuildHand()
    {
        var q = JsonUtility.FromJson<HandMesh>(File.ReadAllText(Dir + "hand_mesh.json")); int n = q.v.Length / 3;
        for (int s = 0; s < 2; s++)
        {
            float k = s == 0 ? -1 : 1; var m = new Mesh { name = s == 0 ? "Giant hand left" : "Giant hand right" };
            m.vertices = Enumerable.Range(0, n).Select(i => new Vector3(k * q.v[i * 3], q.v[i * 3 + 1], q.v[i * 3 + 2])).ToArray(); m.normals = Enumerable.Range(0, n).Select(i => new Vector3(k * q.n[i * 3], q.n[i * 3 + 1], q.n[i * 3 + 2])).ToArray(); m.uv = Enumerable.Range(0, n).Select(i => new Vector2(q.u[i * 2], q.u[i * 2 + 1])).ToArray();
            m.triangles = s == 1 ? q.f : Enumerable.Range(0, q.f.Length).Select(i => q.f[i / 3 * 3 + (2 - i % 3)]).ToArray(); m.RecalculateBounds(); m.RecalculateTangents(); Save(m, s == 0 ? "Look_HandLeft.asset" : "Look_HandRight.asset");
        }
        AssetDatabase.ImportAsset(Dir + "hand_skin.png", ImportAssetOptions.ForceSynchronousImport); var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + "hand_skin.png"); ti.mipmapEnabled = true; ti.streamingMipmaps = true; ti.maxTextureSize = 1024; ti.anisoLevel = 4; ti.wrapMode = TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
        var mt = new Material(Shader.Find("Standard")) { name = "Look_Hand" }; var tx = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "hand_skin.png"); mt.mainTexture = tx; mt.SetFloat("_Glossiness", .34f); mt.SetFloat("_Metallic", 0); mt.EnableKeyword("_EMISSION"); mt.SetTexture("_EmissionMap", tx); mt.SetColor("_EmissionColor", Color.white * .22f); mt.enableInstancing = true; Save(mt, "Look_Hand.mat"); AssetDatabase.SaveAssets();
    }
    struct Place { public Vector3 p; public Quaternion q; public Place(Vector3 a, Quaternion b) { p = a; q = b; } public Place Of(Place c) { return new Place(p + q * c.p, q * c.q); } public Place Inv() { var i = Quaternion.Inverse(q); return new Place(i * -p, i); } }
    static Place Lerp(Place a, Place b, float w) { return new Place(Vector3.Lerp(a.p, b.p, w), Quaternion.Slerp(a.q, b.q, w)); }
    class Track3 { public Place wornL, wornR, carry; public float[] t; public Place[] fly; } // the first three are where each prop sits while the avatar stands in its rest pose
    static Track3 HandTrack(GameObject avatar, AnimationClip body)
    {
        var go = UnityEngine.Object.Instantiate(avatar); go.hideFlags = HideFlags.HideAndDontSave; var g = default(PlayableGraph); var o = new Track3();
        try
        {
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var an = go.GetComponent<Animator>(); Func<HumanBodyBones, Transform> B = b => an.GetBoneTransform(b); var h = B(HumanBodyBones.RightHand); var hl = B(HumanBodyBones.LeftHand);
            Vector3 dr = (B(HumanBodyBones.RightMiddleProximal).position - h.position).normalized, dl = (B(HumanBodyBones.LeftMiddleProximal).position - hl.position).normalized;
            o.wornR = new Place(h.position + dr * .004f, Quaternion.FromToRotation(Vector3.right, dr)); o.wornL = new Place(hl.position + dl * .004f, Quaternion.FromToRotation(Vector3.left, dl));
            // carried by its stump, in the small real hand: the big fingers stick out past the thumb
            var qd = o.wornR.q; o.carry = new Place(h.position + qd * new Vector3(.052f, -.040f, .030f), qd * Quaternion.LookRotation(Vector3.down, Vector3.left));
            var hr = new Place(h.position, h.rotation).Inv(); Place wl = hr.Of(o.wornR), cl = hr.Of(o.carry);
            an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null; g = PlayableGraph.Create("NlTrack"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual); var pl = AnimationClipPlayable.Create(g, body); pl.SetApplyFootIK(false); AnimationPlayableOutput.Create(g, "o", an).SetSourcePlayable(pl); g.Play();
            Func<float, Place> hand = t => { pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); return new Place(h.position, h.rotation); }; Func<float, Place> worn = t => hand(t).Of(wl), carry = t => hand(t).Of(cl);
            // resting place: just where the small hand will come down for it, palm down, fingers and heel touching the floor
            var c0 = carry(Pick); var fd = c0.q * Vector3.right; fd.y = 0; fd.Normalize(); var flat = Quaternion.LookRotation(Vector3.Cross(fd, Vector3.up), Vector3.up) * Quaternion.Euler(0, 0, 7.5f); var verts = AssetDatabase.LoadAssetAtPath<Mesh>(Gen + "Look_HandRight.asset").vertices; Func<Quaternion, float> low = q => verts.Min(v => (q * v).y);
            var rest = new Place(new Vector3(c0.p.x, .002f - low(flat), c0.p.z), flat); var a0 = worn(Release); var was = worn(Release - 1 / 30f); Log("release at " + a0.p.ToString("F2") + " moving " + ((a0.p - was.p) * 30).ToString("F1") + " m/s, lands at " + rest.p.ToString("F2") + ", hand comes down to " + hand(Pick).p.ToString("F2") + ", carried hand misses the resting one by " + ((c0.p - rest.p).magnitude * 100).ToString("F0") + " cm");
            var away = rest.p - a0.p; away.y = 0; away.Normalize(); var side = Vector3.Cross(Vector3.up, away); var hit = rest.p - away * .30f; var qHit = Quaternion.AngleAxis(-70, Vector3.up) * Quaternion.AngleAxis(-22, side) * flat; hit.y = .002f - low(qHit); float T = Land - Release, G = 13f, vy = (hit.y - a0.p.y + .5f * G * T * T) / T;
            int n = Mathf.RoundToInt(body.length * 60) + 1; o.t = new float[n]; o.fly = new Place[n]; float peak = 0;
            for (int i = 0; i < n; i++)
            {
                float t = o.t[i] = Mathf.Min(i / 60f, body.length); Place w;
                if (t <= Release) w = a0;
                else if (t < Land) { float u = t - Release, k = u / T; w = new Place(Vector3.Lerp(a0.p, hit, k), Quaternion.identity); w.p.y = a0.p.y + vy * u - .5f * G * u * u; peak = Mathf.Max(peak, w.p.y); var dq = qHit * Quaternion.Inverse(a0.q); w.q = Quaternion.AngleAxis(720 * k, side) * Quaternion.Slerp(Quaternion.identity, dq, k) * a0.q; } // two whole tumbles, coming down flat on its palm
                else if (t < Land2) { float k = (t - Land) / (Land2 - Land); w = Lerp(new Place(hit, qHit), rest, k * .62f); w.p.y = Mathf.Lerp(hit.y, rest.p.y, k) + .095f * 4 * k * (1 - k); w.q = Quaternion.AngleAxis(-20 * Mathf.Sin(k * Mathf.PI), side) * w.q; }
                else if (t < Settle) { float k = (t - Land2) / (Settle - Land2), e = 1 - (1 - k) * (1 - k); w = Lerp(new Place(hit, qHit), rest, Mathf.Lerp(.62f, 1, e)); w.p.y = rest.p.y; }
                else if (t < Pick) w = rest; else if (t < Pick2) w = Lerp(rest, carry(t), S((t - Pick) / (Pick2 - Pick))); else if (t < On0) w = carry(t < On0 - .4f ? Pick2 : t); else if (t < On1) w = Lerp(carry(t), worn(t), S((t - On0) / (On1 - On0))); else w = worn(On1);
                if (t < Pick) w.p.y = Mathf.Max(w.p.y, .001f - low(w.q)); o.fly[i] = w;
            }
            for (int i = 1; i < n; i++) if (Quaternion.Dot(o.fly[i].q, o.fly[i - 1].q) < 0) { var q = o.fly[i].q; o.fly[i].q = new Quaternion(-q.x, -q.y, -q.z, -q.w); }
            Log("flight: up at " + vy.ToString("F1") + " m/s, highest " + peak.ToString("F2") + " m, distance " + (new Vector2(rest.p.x - a0.p.x, rest.p.z - a0.p.z)).magnitude.ToString("F2") + " m"); return o;
        }
        finally { if (g.IsValid()) g.Destroy(); UnityEngine.Object.DestroyImmediate(go); }
    }

    static GameObject BuildPrefab(AnimationClip body, Track3 hands)''')
r('("Audio", new[] { 0f, len - .05f, len }, new[] { 1f, 0f, 0f }) };','''("Audio", new[] { 0f, len - .05f, len }, new[] { 1f, 0f, 0f }), ("HandLeft", new[] { 0f, len }, new[] { 1f, 1f }), ("HandRight", new[] { 0f, Release, On1, len }, new[] { 1f, 0f, 1f, 1f }), ("HandFly", new[] { 0f, Release, Pick2, On0, On1, len }, new[] { 0f, 1f, 0f, 1f, 0f, 0f }), ("HandCarry", new[] { 0f, Pick2, On0, len }, new[] { 0f, 1f, 0f, 0f }) };''')
r('var st = AnimationUtility.GetAnimationClipSettings(pOn);','''foreach (var (n, f, tol) in new (string, Func<Place, float>, float)[] { ("m_LocalPosition.x", p => p.p.x, .0006f), ("m_LocalPosition.y", p => p.p.y, .0006f), ("m_LocalPosition.z", p => p.p.z, .0006f), ("m_LocalRotation.x", p => p.q.x, .0015f), ("m_LocalRotation.y", p => p.q.y, .0015f), ("m_LocalRotation.z", p => p.q.z, .0015f), ("m_LocalRotation.w", p => p.q.w, .0015f) }) AnimationUtility.SetEditorCurve(pOn, EditorCurveBinding.FloatCurve("HandFly", typeof(Transform), n), Reduce(hands.t, hands.fly.Select(f).ToArray(), tol, len + .001f));
        var st = AnimationUtility.GetAnimationClipSettings(pOn);''')
r("var ao = new GameObject(\"Audio\", typeof(AudioSource));",'''foreach (var (n, w, mesh, bone) in new[] { ("HandLeft", hands.wornL, "Look_HandLeft.asset", HumanBodyBones.LeftHand), ("HandRight", hands.wornR, "Look_HandRight.asset", HumanBodyBones.RightHand), ("HandCarry", hands.carry, "Look_HandRight.asset", HumanBodyBones.RightHand), ("HandFly", hands.fly[0], "Look_HandRight.asset", HumanBodyBones.LastBone) })
            {
                var ho = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); ho.transform.SetParent(root.transform, false); ho.transform.localPosition = w.p; ho.transform.localRotation = w.q; ho.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Gen + mesh); ho.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Gen + "Look_Hand.mat");
                if (bone != HumanBodyBones.LastBone) { var bp = ho.AddComponent<ModularAvatarBoneProxy>(); bp.boneReference = bone; bp.subPath = ""; bp.attachmentMode = BoneProxyAttachmentMode.AsChildKeepWorldPose; } ho.SetActive(false);
            }
            var ao = new GameObject("Audio", typeof(AudioSource));''')
# checks
r('string[] show = { "Audio" };','string[] show = { "HandLeft", "HandRight", "HandFly", "HandCarry" };')
r('new[] { 1f, 27f, 62.5f, 109.5f, 127f }','new[] { 1f, 9f, 10.8f, 14f, 19.18f, 21f, 22.9f, 24f }')
r('Action<float> pose = t => { pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); foreach (var x in fcv) face.SetBlendShapeWeight(x.Item1, x.Item2.Evaluate(t)); };','''var pc = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_PropsOn.anim"); var pcv = AnimationUtility.GetCurveBindings(pc).Where(b => b.path != "Audio").Select(b => (x: find(b.path), b.propertyName, AnimationUtility.GetEditorCurve(pc, b))).ToArray(); sb.AppendLine("prop curves without a target: " + pcv.Count(x => !x.x) + "; hands sit under: " + string.Join(", ", show.Select(n => n + " > " + (find(n) ? find(n).parent.name : "MISSING"))));
            Action<float> props = t => { var ro = new Quaternion(0, 0, 0, 0); Transform fly = null; foreach (var q in pcv) { if (!q.x) continue; float v = q.Item3.Evaluate(t); if (q.propertyName == "m_IsActive") { q.x.gameObject.SetActive(v > .5f); continue; } fly = q.x; int ax = "xyzw".IndexOf(q.propertyName[q.propertyName.Length - 1]); if (q.propertyName.Contains("Pos")) { var p = q.x.localPosition; p[ax] = v; q.x.localPosition = p; } else ro[ax] = v; } if (fly) fly.localRotation = ro.normalized; };
            Action<float> pose = t => { pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); foreach (var x in fcv) face.SetBlendShapeWeight(x.Item1, x.Item2.Evaluate(t)); props(t); };
            foreach (var (t, a, b) in new[] { (Release, "HandRight", "HandFly"), (Pick2, "HandFly", "HandCarry"), (On0, "HandCarry", "HandFly"), (On1, "HandFly", "HandRight") }) { pose(t); sb.AppendLine("  " + a + " to " + b + " at " + t + "s: " + ((find(a).position - find(b).position).magnitude * 1000).ToString("F1") + " mm, turn " + Quaternion.Angle(find(a).rotation, find(b).rotation).ToString("F1")); }''')
r('const int W = 300, H = 300, K = 10;','const int W = 380, H = 380, K = 6;')
r("look(new Vector3(2.2f, 1.6f, 9.5f), new Vector3(2.2f, .5f, -.6f), 36)","look(new Vector3(1.6f, 1.3f, 7.5f), new Vector3(1.6f, .75f, 0), 34)")
r("if (mode == 'f') {","if (mode == 'c') { var hh = hips.position - o; hh.y = 0; look(hh + new Vector3(0, .95f, 2.0f), hh + new Vector3(0, .85f, 0), 32); } else if (mode == 'b') { var hh = hips.position - o; hh.y = 0; look(hh + new Vector3(1.9f, 1.1f, 1.9f), hh + new Vector3(0, .55f, 0), 34); } else if (mode == 'f') {")
r("look(hh + new Vector3(0, .75f, 3.4f), hh + new Vector3(0, .55f, 0), 31)","look(hh + new Vector3(0, .85f, 3.4f), hh + new Vector3(0, .62f, 0), 31)")
open('/mnt/user-data/outputs/NobodyLook/Editor/NobodyLookBuilder.cs','w').write(s);print(len(s),sorted(set(re.findall(r'"[^"]*[Nn]apoleon[^"]*"',s))))
