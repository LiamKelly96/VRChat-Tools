// Builds the "The Liquor" toggle: a performance followed from video, a breathalyzer that is blown into and passed from hand to hand, a glass of whiskey and cola picked up off a table, lip sync, face, synced audio, menu entry.
// Non-destructive: everything lives in one prefab that Modular Avatar merges at upload time. Independent of the other toggles, except that only one of them can play at a time.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDKBase;

public static class LiquorBuilder
{
    const float RestX = .046f, RestY = .020f, RestZ = .088f; // where a resting wrist sits from the hip joint, as a share of his height
    const string Dir = "Assets/TheLiquor/", Gen = Dir + "Generated/", Param = "TheLiquor", AvatarName = "Chiffon_Animations", PrefabName = "TheLiquor";
    static readonly string[] Others = { "PepeSilvia", "AngoGablogian", "StartedBlasting", "TransporterOfGods", "WrongBasement", "BrainImplosion", "NapoleonDance", "NobodyLook" };
    [Serializable] class Motion { public float fps, length; public int stride; public float[] data; }
    static SkinnedMeshRenderer Face(GameObject go, VRCAvatarDescriptor src) { return go.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.sharedMesh == src.VisemeSkinnedMesh.sharedMesh && x.name == src.VisemeSkinnedMesh.name); }

    static GameObject FindAvatar()
    {
        var a = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>(true).FirstOrDefault(d => d.name == AvatarName);
        if (!a) throw new Exception("No avatar called " + AvatarName + " in the open scene.");
        return a.gameObject;
    }

    [MenuItem("Tools/The Liquor/1 Build and add to avatar")]
    public static void Build()
    {
        try
        {
            var avatar = FindAvatar();
            if (!AssetDatabase.IsValidFolder("Assets/TheLiquor/Generated")) AssetDatabase.CreateFolder("Assets/TheLiquor", "Generated");
            var body = BuildBodyClip(avatar);
            BuildFace(avatar); var prefab = BuildPrefab(AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Liquor_Body.anim"));
            body = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Liquor_Body.anim");
            var old = avatar.transform.Find(PrefabName);
            if (old) Undo.DestroyObjectImmediate(old.gameObject);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, avatar.transform);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            Undo.RegisterCreatedObjectUndo(inst, "Add The Liquor");
            // Unity can keep a stale in-memory prefab when it is overwritten, so set the links on the avatar's copy directly.
            foreach (var ma in inst.GetComponents<ModularAvatarMergeAnimator>())
            {
                string file = Gen + (ma.layerType != VRCAvatarDescriptor.AnimLayerType.FX ? "Liquor_Action.controller" : ma.pathMode == MergeAnimatorPathMode.Absolute ? "Liquor_Face.controller" : "Liquor_FX.controller"); var live = AssetDatabase.LoadAssetAtPath<AnimatorController>(file);
                Log("link " + ma.layerType + ": was " + (ma.animator ? "ok" : "empty") + ", file " + (live ? "ok" : "MISSING " + string.Join(",", AssetDatabase.LoadAllAssetsAtPath(file).Select(o => o ? o.GetType().Name : "null"))));
                ma.animator = live; EditorUtility.SetDirty(ma);
            }
            var mi = inst.GetComponent<ModularAvatarMenuInstaller>(); mi.menuToAppend = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(Gen + "Liquor_Menu.asset"); var group = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>("Assets/AnimationsMenu/Animations.asset"); if (group) mi.installTargetMenu = group; EditorUtility.SetDirty(mi);
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true)) mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Gen + "Liquor_" + mf.name + ".asset"); foreach (var sk in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sk.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Gen + "Liquor_" + sk.name + ".asset");
            foreach (var ma in inst.GetComponents<ModularAvatarMergeAnimator>()) if (!(ma.animator is AnimatorController ac) || ac.layers.Length == 0 || ac.layers.Any(l => !l.stateMachine || l.stateMachine.states.Length == 0)) throw new Exception("controller link lost: " + ma.layerType + " null=" + !ma.animator + " type=" + (ma.animator ? ma.animator.GetType().Name + " layers " + ((AnimatorController)ma.animator).layers.Length : "-"));
            EditorSceneManager.MarkSceneDirty(avatar.scene); EditorSceneManager.SaveScene(avatar.scene);
            Log("BUILD OK " + DateTime.Now + "\nclip length " + body.length + " curves " + AnimationUtility.GetCurveBindings(body).Length);
        }
        catch (Exception e) { Log("BUILD FAILED " + e); throw; }
    }

    static void Log(string s) { Directory.CreateDirectory("TheLiquor_Preview"); File.AppendAllText("TheLiquor_Preview/log.txt", s + "\n"); Debug.Log("[Liquor] " + s); }

    class Bone { public Transform t; public Quaternion rest; public Vector3 pos; }
    static Quaternion Aim(Vector3 dir, Vector3 n) { return Quaternion.LookRotation(dir, n); }
    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    static readonly Dictionary<string, float[]> Relax = new Dictionary<string, float[]> { { "Thumb", new[] { .15f, .3f, .3f, -.1f } }, { "Index", new[] { .45f, .5f, .55f, -.35f } }, { "Middle", new[] { .33f, .38f, .45f, -.3f } }, { "Ring", new[] { .24f, .32f, .4f, -.35f } }, { "Little", new[] { .18f, .28f, .35f, -.4f } } },
        Open = new Dictionary<string, float[]> { { "Thumb", new[] { .45f, .5f, .5f, .2f } }, { "Index", new[] { .75f, .8f, .8f, -.05f } }, { "Middle", new[] { .68f, .75f, .8f, -.1f } }, { "Ring", new[] { .6f, .7f, .75f, -.1f } }, { "Little", new[] { .55f, .68f, .72f, .0f } } },
        Point = new Dictionary<string, float[]> { { "Thumb", new[] { 0f, .1f, .1f, -.1f } }, { "Index", new[] { .7f, .9f, .9f, -.1f } }, { "Middle", new[] { -.5f, -.7f, -.5f, -.3f } }, { "Ring", new[] { -.62f, -.78f, -.6f, -.3f } }, { "Little", new[] { -.66f, -.78f, -.6f, -.3f } } },
        Fist = new Dictionary<string, float[]> { { "Thumb", new[] { -.95f, -.5f, -.8f, -.9f } }, { "Index", new[] { -.65f, -.75f, -.6f, 0 } }, { "Middle", new[] { -.7f, -.8f, -.6f, 0 } }, { "Ring", new[] { -.7f, -.8f, -.6f, 0 } }, { "Little", new[] { -.7f, -.8f, -.6f, 0 } } },
        Round = new Dictionary<string, float[]> { { "Thumb", new[] { -.25f, .25f, .25f, -.55f } }, { "Index", new[] { .62f, .7f, .7f, -.7f } }, { "Middle", new[] { .62f, .7f, .7f, -.6f } }, { "Ring", new[] { .62f, .7f, .7f, -.6f } }, { "Little", new[] { .62f, .7f, .7f, -.7f } } }, // folded flat, to hide inside a giant hand
        Grip = new Dictionary<string, float[]> { { "Thumb", new[] { -.15f, .15f, .10f, .55f } }, { "Index", new[] { -.02f, -.12f, .02f, 0 } }, { "Middle", new[] { -.08f, -.16f, 0f, 0 } }, { "Ring", new[] { -.12f, -.18f, 0f, 0 } }, { "Little", new[] { -.16f, -.2f, -.02f, 0 } } };
    static readonly Dictionary<string, float[]> Glass = new Dictionary<string, float[]> { { "Thumb", new[] { -.15f, .15f, .10f, .55f } }, { "Index", new[] { -.02f, -.12f, .02f, 0 } }, { "Middle", new[] { -.08f, -.16f, 0f, 0 } }, { "Ring", new[] { -.12f, -.18f, 0f, 0 } }, { "Little", new[] { -.16f, -.2f, -.02f, 0 } } },
        Dev = new Dictionary<string, float[]> { { "Thumb", new[] { -1f, .12f, .08f, -.9f } }, { "Index", new[] { .52f, .52f, .50f, 0 } }, { "Middle", new[] { .47f, .46f, .40f, 0 } }, { "Ring", new[] { .40f, .30f, .20f, 0 } }, { "Little", new[] { .20f, -.10f, -.10f, 0 } } }, // thumb over the front corner, fingers behind
        Pinch = new Dictionary<string, float[]> { { "Thumb", new[] { -.30f, .20f, .15f, .30f } }, { "Index", new[] { .02f, -.30f, .10f, -.1f } }, { "Middle", new[] { .0f, -.22f, .05f, -.1f } }, { "Ring", new[] { -.10f, -.25f, -.1f, -.1f } }, { "Little", new[] { -.12f, -.25f, -.15f, 0 } } },
        Vee = new Dictionary<string, float[]> { { "Thumb", new[] { -.8f, -.3f, -.4f, -.7f } }, { "Index", new[] { .75f, .85f, .85f, .75f } }, { "Middle", new[] { .72f, .85f, .85f, .75f } }, { "Ring", new[] { -.6f, -.75f, -.6f, 0 } }, { "Little", new[] { -.6f, -.75f, -.6f, 0 } } };
    static int Part(string n) { return n.Contains("Spread") ? 3 : n.Contains(" 1 ") ? 0 : n.Contains(" 2 ") ? 1 : 2; }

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

    static AnimationClip BuildBodyClip(GameObject avatar)
    {
        var m = JsonUtility.FromJson<Motion>(File.ReadAllText(Dir + "liquor_motion.json"));
        int N = m.data.Length / m.stride;
        var go = UnityEngine.Object.Instantiate(avatar); go.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var an = go.GetComponent<Animator>(); var B = new Dictionary<HumanBodyBones, Bone>();
            foreach (HumanBodyBones b in Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (b == HumanBodyBones.LastBone) continue;
                var t = an.GetBoneTransform(b); if (t) B[b] = new Bone { t = t, rest = t.rotation, pos = t.position };
            }
            var hp = new HumanPoseHandler(an.avatar, go.transform); var pose = new HumanPose(); string[] names = HumanTrait.MuscleName; int M = names.Length;
            Bone hips = B[HumanBodyBones.Hips], head = B[HumanBodyBones.Head]; Action reset = () => { hips.t.position = hips.pos; foreach (var b in B.Values) b.t.rotation = b.rest; };
            float H = head.pos.y; // everything scales from floor-to-head-bone height
            var desc = avatar.GetComponent<VRCAvatarDescriptor>(); float viewY = desc.ViewPosition.y;
            float headR = Mathf.Max(.105f * H, (viewY - H) * 1.15f), ankle = B[HumanBodyBones.LeftFoot].pos.y;
            var torso = new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest }.Where(B.ContainsKey).Select(k => B[k]).ToArray();
            HumanBodyBones[] UA = { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm }, LA = { HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm }, HD = { HumanBodyBones.LeftHand, HumanBodyBones.RightHand }, CL = { HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder };

            // ---- foot placement: feet stay planted and step round only when the hips have really turned
            const int YAW = 0, HIP = 11, PALMR = 13, PALML = 14, PTR = 16, FISTR = 17, FISTL = 18, BREATH = 19, RH = 20, RPITCH = 21, RYAW = 22, ROLL = 23, RX = 24, RZ = 25, FREE = 27, FOOT = 28, SIT = 34, OUT = 35, TOE = 36, PTL = 37, EXPL = 38, FLATR = 39, FLATL = 40, FR = 41, FL = 44, CROUCH = 47, FACER = 48, FACEL = 49, ELR = 50, ELL = 51, BX = 52, BZ = 53, FYR = 54, FYL = 55, REST = 56, KNEE = 57, DROOPR = 63, DROOPL = 64, HEELR = 65, HEELL = 66, CROLL = 67, SHR = 68, SHL = 69, WRAP = 70, HROLL = 71, HPIT = 72, HANDR = 73, HANDL = 80, HTILT = 87, GDR = 88, GDL = 89, GGR = 90, PASS = 91, TABLE = 92, BLOW = 93, DRINK = 94, GTILT = 95, POCKET = 96, PINR = 97, PINL = 98, VEER = 99, VEEL = 100;
            Func<int, int, float> D = (f, c) => m.data[Mathf.Clamp(f, 0, N - 1) * m.stride + c];
            var footYaw = new float[2, N]; var lift = new float[2, N]; float[] cur = { D(0, HIP), D(0, HIP) }; int steps = 0;
            for (int s = 0; s < 2; s++) for (int f = 0; f < N; f++) { footYaw[s, f] = D(f, s == 0 ? FYL : FYR); lift[s, f] = D(f, (s == 0 ? FL : FR) + 1); }
            var autoY = new float[N];
            string[] tn0 = { "left hand", "right hand" }; var mus = new float[M][]; for (int i = 0; i < M; i++) mus[i] = new float[N];
            var rt = new float[7][]; for (int i = 0; i < 7; i++) rt[i] = new float[N]; Quaternion lastQ = Quaternion.identity;
            var time = new float[N]; var track = new Vector3[4, N]; var fingers = new float[2, 8]; var target = new Vector3[2]; var v = new Vector3[2]; 

            // in a fast spin the planted foot pivots with the body: never let a foot fall further behind the hips than a leg can twist
            for (int s = 0; s < 2; s++)
            {
                var fy = new Vector3[N]; for (int f = 0; f < N; f++) fy[f].x = D(f, HIP) + Mathf.Clamp(footYaw[s, f] - D(f, HIP), -32f, 32f); fy = Blur(fy, 1.6f); for (int f = 0; f < N; f++) footYaw[s, f] = fy[f].x;
            }
            var plan = new Vector3[2][]; plan[0] = new Vector3[N]; plan[1] = new Vector3[N]; var twist = new float[2]; var bend = new[] { new Vector3[N], new Vector3[N] }; var sh = new[] { new Vector3[N], new Vector3[N] }; var headAt = new Vector3[N];
            var wrists = new[] { new Wrist(N), new Wrist(N) }; var calm = new float[2][];
            // where each prop sits in a closed hand, measured on the resting (T) pose. Device: y towards its mouthpiece, z out of its screen. Glass: y up, towards the thumb
            for (int s = 0; s < 2; s++) { var ax0 = new Vector3(s == 0 ? -1 : 1, 0, 0); HoldD[s] = new Pose(B[HD[s]].pos + ax0 * .060f + Vector3.down * .0155f + Vector3.forward * .020f, Quaternion.AngleAxis(s == 0 ? 30 : -30, Vector3.up) * Quaternion.LookRotation(s == 0 ? Vector3.down : Vector3.up, ax0)); }
            { var kn = (B[HumanBodyBones.RightMiddleProximal].pos + B[HumanBodyBones.RightIndexProximal].pos) * .5f; HoldG = new Pose(Vector3.Lerp(B[HD[1]].pos, kn, .95f) + Vector3.down * (GR + .008f), Quaternion.LookRotation(Vector3.down, Vector3.forward)); }
            var heldD = new[] { new Pose[N], new Pose[N] }; var heldG = new Pose[N]; var lipsAt = new Vector3[N]; var faceTo = new Vector3[N];
            var miss = new Vector3[N]; // how far the right hand still is from what it has to meet, put right in a last pass
            for (int pass = 0; pass < 4; pass++)
            {
            if (pass == 2) for (int s = 0; s < 2; s++) { calm[s] = Soft(wrists[s].keep.Select(x => 1 - x).ToArray(), 5f * m.fps / 30); int e = (int)(.4f * m.fps); for (int f = 0; f < N; f++) calm[s][f] *= S(Mathf.Min(f, N - 1 - f) / (float)e); }
            if (pass == 2) for (int s = 0; s < 2; s++) PlanWrists(wrists[s], s == 0 ? -1 : 1, m.fps, 1.3f + 2.4f * s);
            if (pass == 1) { for (int s = 0; s < 2; s++) plan[s] = Unsnap(plan[s], m.fps, tn0[s]); var ys = Blur(autoY.Select(y => new Vector3(y, 0, 0)).ToArray(), 2f); for (int f = 0; f < N; f++) autoY[f] = ys[f].x; for (int s = 0; s < 2; s++) { var pv = plan[s]; var lag = new Vector3[N]; for (int f = 0; f < N; f++) lag[f] = bend[s][f] - Vector3.ClampMagnitude((pv[Mathf.Min(N - 1, f + 1)] - pv[Mathf.Max(0, f - 4)]) * (m.fps / 5f) / H * .16f, .45f); bend[s] = Blur(lag, 3f); } /* elbows trail the hands a little */ float la = (B[LA[0]].pos - B[UA[0]].pos).magnitude, lb = (B[HD[0]].pos - B[LA[0]].pos).magnitude; KeepApart(plan, sh, bend, headAt, Enumerable.Range(0, N).Select(f => 1 - S(D(f, REST))).ToArray(), la, lb, H, headR, m.fps); }
            for (int f = 0; f < N; f++)
            {
                Func<int, float> d = i => m.data[f * m.stride + i];
                time[f] = f / m.fps;
                float yaw = d(YAW), lean = d(1) * Mathf.Deg2Rad, fwd = d(2) * Mathf.Deg2Rad;
                var qy = Quaternion.AngleAxis(-yaw, Vector3.up); var face = qy * Vector3.forward;
                var tilt = Quaternion.FromToRotation(Vector3.up, new Vector3(-Mathf.Sin(lean), Mathf.Cos(lean), 0)) * Quaternion.FromToRotation(Vector3.up, Vector3.up * Mathf.Cos(fwd) + face * Mathf.Sin(fwd));
                var qT = tilt * qy; var qF = Quaternion.AngleAxis(-d(HIP), Vector3.up); var qHip = Quaternion.Slerp(Quaternion.identity, tilt, .4f) * qF;
                foreach (var b in B.Values) b.t.rotation = b.rest;
                float turn = 0, side = 0;
                qHip = Quaternion.AngleAxis(d(HROLL), Vector3.forward) * Quaternion.AngleAxis(d(HPIT), qF * Vector3.right) * qHip; hips.t.rotation = qHip * hips.rest;
                var pb = hips.t.position = new Vector3(0, hips.pos.y * .985f, 0) + new Vector3(Mathf.Sin(lean) * .10f * H, 0, 0) - face * Mathf.Sin(fwd) * .07f * H + qF * new Vector3(hips.pos.x + side * H, 0, hips.pos.z);
                for (int i = 0; i < torso.Length; i++) torso[i].t.rotation = Quaternion.Slerp(qHip, qT, (i + 1f) / torso.Length) * torso[i].rest;
                var qS = Quaternion.AngleAxis(d(CROLL), Vector3.forward) * qT; for (int i = 1; i < torso.Length; i++) torso[i].t.rotation = Quaternion.Slerp(qHip, Quaternion.Slerp(qT, qS, (float)i / (torso.Length - 1)), (i + 1f) / torso.Length) * torso[i].rest;
                var qH = Quaternion.AngleAxis(d(HTILT), Vector3.forward) * Quaternion.AngleAxis(-d(3), Vector3.up) * Quaternion.AngleAxis(d(4), Vector3.right);
                if (B.ContainsKey(HumanBodyBones.Neck)) { var nk = B[HumanBodyBones.Neck]; nk.t.rotation = Quaternion.Slerp(Quaternion.Slerp(qT, qS, .6f), qH, .45f) * nk.rest; }
                head.t.rotation = Quaternion.Slerp(qH, tilt * qH, .35f) * head.rest;

                var Ry = Quaternion.AngleAxis(-d(RYAW), Vector3.up); var Rr = Ry * Quaternion.AngleAxis(d(RPITCH), Vector3.right) * Quaternion.AngleAxis(d(ROLL), Vector3.forward); var Ri = Quaternion.Inverse(Rr); // how high the hips can be with both feet where they are: straight legs reach furthest, bent knees bring him down from there
                float LL = (B[HumanBodyBones.LeftLowerLeg].pos - B[HumanBodyBones.LeftUpperLeg].pos).magnitude + (B[HumanBodyBones.LeftFoot].pos - B[HumanBodyBones.LeftLowerLeg].pos).magnitude; Func<int, Vector3> spot = s => { int q = s == 0 ? FL : FR; return new Vector3(-d(q) * LL, ankle + d(q + 1) * LL, d(q + 2) * LL + B[HumanBodyBones.LeftFoot].pos.z + d(RZ)); };
                if (pass == 0) { float top = pb.y; for (int s = 0; s < 2; s++) { var jo = B[s == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg].t.position - pb; var sp = spot(s); float dx = sp.x - (pb.x - d(RX) - d(BX) * LL + jo.x), dz = sp.z - (pb.z + d(RZ) + d(BZ) * LL + jo.z); top = Mathf.Min(top, sp.y + Mathf.Sqrt(Mathf.Max(.09f * LL * LL, .975f * LL * LL - dx * dx - dz * dz)) - jo.y + 2.5f * d((s == 0 ? FL : FR) + 1) * LL); } autoY[f] = ankle + (top - ankle) * (1 - d(CROUCH)); }
                var pw = new Vector3(pb.x - d(RX) - d(BX) * LL, Mathf.Lerp(autoY[f], pb.y * d(RH), S(d(EXPL))), pb.z + d(RZ) + d(BZ) * LL); Func<Vector3, Vector3> W2B = p => pb + Ri * (p - pw);
                // legs
                for (int s = 0; s < 2; s++)
                {
                    var up = B[s == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg]; var lo = B[s == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg]; var ft = B[s == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot]; float ll = (lo.pos - up.pos).magnitude + (ft.pos - lo.pos).magnitude;
                    float sg = s == 0 ? -1 : 1, fr = S(d(FREE)), st = d(SIT); var fq = Ry * Quaternion.AngleAxis(-footYaw[s, f] + sg * 11f * (1 - st), Vector3.up); var c = Ry * Quaternion.AngleAxis(-footYaw[s, f], Vector3.up);
var tg = W2B(spot(s));
                    int o = FOOT + s * 3; float outw = d(OUT); tg = Vector3.Lerp(tg, up.t.position + qHip * new Vector3(d(o), d(o + 1), d(o + 2)) * ll, fr);
                    var pole = Vector3.Slerp(Ri * ((fq * Vector3.forward + Ry * qF * Vector3.forward).normalized * (1 - .8f * st) + Vector3.up * st * .8f + Ry * new Vector3(sg, 0, 0) * outw * .9f + Ry * qF * new Vector3(sg * .22f * Mathf.Abs(d(FR) - d(FL)), 0, 0)), qHip * new Vector3(d(KNEE + s * 3), d(KNEE + s * 3 + 1), d(KNEE + s * 3 + 2)).normalized, fr);
                    TwoBone(up, lo, ft, tg, pole, Vector3.right); ft.t.rotation = Quaternion.Slerp(Ri * fq * Quaternion.AngleAxis(Mathf.Max(d(s == 0 ? HEELL : HEELR), Mathf.Min(48, lift[s, f] * 130f) * (1 - S(d(s == 0 ? HEELL : HEELR) / 20f))), Vector3.right) * ft.rest, lo.t.rotation * Quaternion.Inverse(lo.rest) * Quaternion.AngleAxis(d(TOE), Vector3.right) * ft.rest, fr);
                }

                // arms: where each wrist wants to be
                var axisA = hips.t.position; var headD = head.t.rotation * Quaternion.Inverse(head.rest);
                for (int s = 0; s < 2; s++)
                {
                    int o = s == 0 ? 8 : 5; float sg = s == 0 ? -1 : 1; v[s] = Ri * new Vector3(-d(o), d(o + 1), d(o + 2));
                    if (B.ContainsKey(CL[s])) { var cl = B[CL[s]]; var lv = Quaternion.Inverse(qT) * v[s]; float outw0 = lv.x * sg;
                        // the shoulder goes up with a raised arm, forward with a reach across, back with an arm behind
                        float el = -5f + 30f * S((lv.y + .40f) / 1.15f) + 7f * S(outw0) + d(s == 0 ? SHL : SHR), pr = 16f * S(lv.z / .8f) + 22f * S(-outw0 / .75f) - 16f * S(-lv.z / .4f) + 6f * S((lv.y - .1f) / .8f); el = Mathf.Lerp(el, 0, .5f * S(d(REST)));
                        cl.t.rotation = qS * Quaternion.AngleAxis(-sg * pr, Vector3.up) * Quaternion.AngleAxis(sg * (el + 1.2f * d(BREATH)), Vector3.forward) * cl.rest; }
                }
                var axisB = (B[UA[0]].t.position + B[UA[1]].t.position) * .5f;
                for (int s = 0; s < 2; s++)
                {
                    float L = (B[LA[s]].pos - B[UA[s]].pos).magnitude + (B[HD[s]].pos - B[LA[s]].pos).magnitude; var tg = B[UA[s]].t.position + v[s] * L;
                    // stay outside this avatar's own (rounder) body and head, easing out so nothing snaps
                    float k = Mathf.Clamp01(Vector3.Dot(tg - axisA, axisB - axisA) / (axisB - axisA).sqrMagnitude); var ax = tg.y < axisA.y ? new Vector3(axisA.x, tg.y, axisA.z) : Vector3.Lerp(axisA, axisB, k);
                    var off = tg - ax; float rr = .098f * H, ln = off.magnitude, push = S((rr * 1.2f - ln) / (rr * .6f)) * S((axisB.y + .06f * H - tg.y) / (.06f * H)); if (push > 0) { var dirOut = (off / Mathf.Max(ln, .02f) + face * .8f).normalized; tg = Vector3.Lerp(tg, ax + dirOut * Mathf.Max(rr, ln), push); }
                    var hc = head.t.position + headD * new Vector3(0, headR * .75f, 0); off = tg - hc; float rh = headR * 1.12f; ln = off.magnitude; if (ln < rh) { var away = Vector3.Lerp(face * .25f, headD * new Vector3((s == 0 ? -1 : 1) * .75f, .8f, .1f), S((v[s].y - .02f) / .22f)); tg = Vector3.Lerp(tg, hc + (off / Mathf.Max(ln, .02f) + away).normalized * rh, S((rh - ln) / (rh * .3f))); }
                    float re = S(d(REST)); if (re > .001f) { var hj = B[s == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg].t.position; tg = Vector3.Lerp(tg, hj + qF * new Vector3((s == 0 ? -1 : 1) * RestX * H, RestY * H, RestZ * H), re); }
                    target[s] = tg;
                }
                if (pass == 0) for (int s = 0; s < 2; s++)
                {
                    // which way each elbow points, planned ahead so that it swings round smoothly instead of flicking
                    float sg = s == 0 ? -1 : 1, lat = Vector3.Dot(v[s], qT * new Vector3(sg, 0, 0)), hi = S((v[s].y + .25f) / .8f); hi *= Mathf.Lerp(.12f, 1f, Mathf.Max(S((-.06f - lat) / .24f), S((v[s].magnitude - .75f) / .2f)));
                    bend[s][f] = Vector3.Slerp(Vector3.Lerp(new Vector3(sg * .40f, -.78f, -.35f), new Vector3(sg * 1f, -.35f, -.05f), hi).normalized, new Vector3(sg, .10f, -.30f).normalized, S(d(s == 0 ? ELL : ELR)));
                    bend[s][f] = Vector3.Slerp(bend[s][f], new Vector3(sg * .55f, -.25f, -.80f).normalized, S(d(REST))); sh[s][f] = Quaternion.Inverse(qT) * (B[UA[s]].t.position - axisB); headAt[f] = Quaternion.Inverse(qT) * (head.t.position + headD * new Vector3(0, headR * .75f, 0) - axisB);
                }
                if (pass == 0) { plan[0][f] = Quaternion.Inverse(qT) * (target[0] - axisB); plan[1][f] = Quaternion.Inverse(qT) * (target[1] - axisB); continue; }
                for (int s = 0; s < 2; s++) { target[s] = axisB + qT * plan[s][f]; if (pass >= 2) { float q0t = f / m.fps, q0s = s * 2.7f + 1.1f; target[s] += qT * new Vector3(.62f * Mathf.Sin(q0t * 2.1f + q0s) + .38f * Mathf.Sin(q0t * 4.7f + q0s * 2), .75f * Mathf.Sin(q0t * 1.6f + q0s * 3) + .4f * Mathf.Sin(q0t * 3.9f + q0s), .8f * Mathf.Sin(q0t * 1.8f + q0s * 1.7f)) * (.0105f * H * calm[s][f]); } }
                // hands that have to meet something: work back from where the prop must be to where the wrist goes
                var wq = new Quaternion[2]; var ww = new float[2]; Action<int, Pose, Vector3, Vector3, Vector3, float> reach = (s, hold, at, F, P, w) => { if (w <= .001f) return; F.Normalize(); P = Vector3.ProjectOnPlane(P, F).normalized; var q = Aim(F, P) * Quaternion.Inverse(Aim(new Vector3(s == 0 ? -1 : 1, 0, 0), Vector3.down)); target[s] = Vector3.Lerp(target[s], at - q * (hold.position - B[HD[s]].pos), w); wq[s] = q; ww[s] = w; };
                Action<int, Vector3, Vector3, Vector3, float> show = (s, at, U, screen, w) => { if (w <= .001f) return; var q = Aim(Vector3.ProjectOnPlane(screen, U), U) * Quaternion.Inverse(HoldD[s].rotation); target[s] = Vector3.Lerp(target[s], at - q * (HoldD[s].position - B[HD[s]].pos), w); wq[s] = q; ww[s] = w; };
                { float pa = S(d(PASS)); if (pa > .001f) { var F = qT * new Vector3(-.02f, .92f, .40f); var P = qT * new Vector3(-.80f, -.15f, .45f); var at = axisB + qT * (time[f] < 17 ? new Vector3(.062f, -.055f, .225f) : new Vector3(.040f, -.040f, .220f)); show(0, at, F, -P, pa); show(1, at, F, -P, pa); } }
                var lips = head.t.position + headD * Lips; var into = Vector3.ProjectOnPlane(headD * Vector3.back, Vector3.up).normalized;
                { float bl = S(d(BLOW)); var U = (into + Vector3.up * .45f + qT * new Vector3(-.22f, 0, 0)).normalized; show(1, lips - U * (DH + DM), U, new Vector3(.2f, .5f, -.8f), bl); }
                { float dk = S(d(DRINK)), a = d(GTILT) * Mathf.Deg2Rad; var U = Vector3.up * Mathf.Cos(a) + into * Mathf.Sin(a); var side0 = into * Mathf.Cos(a) - Vector3.up * Mathf.Sin(a); var F = Vector3.ProjectOnPlane(qT * new Vector3(-.80f, .10f, .42f), U); reach(1, HoldG, lips - U * (GH / 2 - .003f) - side0 * GR, F, Vector3.Cross(F, U), dk); }
                { float ta = S(d(TABLE)); var F = new Vector3(-.30f, 0, .95f); reach(1, HoldG, W2B(GlassSpot + Vector3.up * GH / 2), F, Vector3.Cross(F, Vector3.up), ta); }
                { float po = S(d(POCKET)); if (po > .001f) target[0] = Vector3.Lerp(target[0], hips.t.position + qF * new Vector3(-.122f, .005f, -.062f), po); }
                if (pass == 3) target[1] += miss[f];
                for (int s = 0; s < 2; s++)
                {
                    var up = B[UA[s]]; var lo = B[LA[s]]; var hd = B[HD[s]]; float sg = s == 0 ? -1 : 1;
                    var pole = qT * bend[s][f];
                    TwoBone(up, lo, hd, target[s], pole, new Vector3(0, -sg, 0)); var fd = (hd.t.position - lo.t.position).normalized; var lo0 = lo.t.rotation;
                    // turn the forearm so the palm faces up, always rotating the way a real forearm can
                    float palm = d(s == 0 ? PALML : PALMR), fc = S(d(s == 0 ? FACEL : FACER)); palm *= 1 - fc;
                    if (fc > .001f) { var pd = lo.t.rotation * Quaternion.Inverse(lo.rest) * Vector3.down; float ang = Vector3.SignedAngle(Vector3.ProjectOnPlane(pd, fd), Vector3.ProjectOnPlane(face, fd), fd); lo.t.rotation = Quaternion.AngleAxis(Mathf.Clamp(ang, -125, 125) * fc, fd) * lo.t.rotation; }
                    if (palm > 0)
                    {
                        var pd = lo.t.rotation * Quaternion.Inverse(lo.rest) * Vector3.down; var want = Vector3.up + face * .45f; float ang = Vector3.SignedAngle(Vector3.ProjectOnPlane(pd, fd), Vector3.ProjectOnPlane(want, fd), fd);
                        if (s == 0 && ang < -60) ang += 360; if (s == 1 && ang > 60) ang -= 360; lo.t.rotation = Quaternion.AngleAxis(Mathf.Clamp(ang, -115, 115) * palm, fd) * lo.t.rotation;
                    }
                    // the hand trails the arm: it bends back as the wrist speeds up and catches up as it stops
                    int o2 = s == 0 ? 8 : 5; Func<int, Vector3> P = q => new Vector3(-D(q, o2), D(q, o2 + 1), D(q, o2 + 2)); var vel = (P(f + 1) - P(f - 4)) * (m.fps / 5f); vel = Vector3.ProjectOnPlane(vel, fd) * .12f; vel = Vector3.ClampMagnitude(vel, .62f);
                    hd.t.rotation = Quaternion.FromToRotation(fd, (fd - vel).normalized) * lo.t.rotation * Quaternion.Inverse(lo.rest) * hd.rest;
                    Action<Vector3, Vector3, float, float> aim = (dir, palmN, wt, most) => { var want = Aim(dir, palmN) * Quaternion.Inverse(Aim(new Vector3(sg, 0, 0), Vector3.down)) * hd.rest; hd.t.rotation = Quaternion.Slerp(hd.t.rotation, want, wt * Mathf.Min(1, most / Mathf.Max(1f, Quaternion.Angle(hd.t.rotation, want)))); };
                    { float re = S(d(REST)); if (re > .001f) aim((Vector3.down + qF * new Vector3(-sg * .03f, 0, .06f)).normalized, qF * new Vector3(-sg * .62f, 0, -.78f).normalized, re, 80); } { int ho = s == 0 ? HANDL : HANDR; float hw = S(d(ho + 6)); if (hw > .01f) { var hd0 = Ri * new Vector3(d(ho), d(ho + 1), d(ho + 2)); var hn = Ri * new Vector3(d(ho + 3), d(ho + 4), d(ho + 5)); hn = Vector3.ProjectOnPlane(hn, hd0.normalized); if (hd0.magnitude > .15f && hn.magnitude > .1f) { hd0.Normalize(); hn.Normalize(); hd.t.rotation = Quaternion.FromToRotation(fd, (fd - vel * (1 - hw)).normalized) * lo.t.rotation * Quaternion.Inverse(lo.rest) * hd.rest; aim(hd0, hn, hw, 180); } } } { float wr0 = S(d(WRAP)); if (wr0 > .01f) aim(qT * new Vector3(-sg * .86f, -.12f, -.50f).normalized, qT * new Vector3(-sg * .45f, 0, -.90f).normalized, wr0, 85); } { float dr = d(s == 0 ? DROOPL : DROOPR); if (Mathf.Abs(dr) > .01f) aim(qT * new Vector3(sg * (dr > 0 ? 1 : -1), dr > 0 ? -.22f : -.35f, .12f).normalized, qT * Vector3.down, S(Mathf.Abs(dr)), 78); } if (fc > .001f) aim(new Vector3(sg * .12f, 1, 0), face, fc, 75); if (ww[s] > .001f) aim(wq[s] * new Vector3(sg, 0, 0), wq[s] * Vector3.down, ww[s], 180); float pt = d(s == 0 ? PTL : PTR);
                    {
                        var wz = wrists[s]; var L0 = lo0 * Quaternion.Inverse(lo.rest);
                        if (pass == 1) { wz.q[f] = Quaternion.Inverse(L0) * hd.t.rotation * Quaternion.Inverse(hd.rest); wz.frame[f] = L0; wz.pos[f] = hd.t.position - axisB; wz.keep[f] = Mathf.Clamp01(s == 0 ? Mathf.Max(ww[0], d(POCKET)) : Mathf.Max(ww[1], .7f * d(GGR))); wz.posed[f] = S(d((s == 0 ? HANDL : HANDR) + 6)); }
                        else { lo.t.rotation = Quaternion.AngleAxis(wz.turn[f], fd) * lo0; hd.t.rotation = lo.t.rotation * Quaternion.Inverse(lo.rest) * wz.bend[f] * hd.rest; }
                    }
                    fingers[s, 0] = Mathf.Max(palm * .9f, S((v[s].magnitude - .78f) / .15f) * S((v[s].y + .3f) / .4f) * .6f); fingers[s, 1] = pt; fingers[s, 0] = Mathf.Max(fingers[s, 0], Mathf.Max(d(s == 0 ? FLATL : FLATR), fc)); fingers[s, 2] = d(s == 0 ? FISTL : FISTR) * (1 - pt); fingers[s, 3] = 0; fingers[s, 4] = s == 1 ? d(GGR) : 0; fingers[s, 5] = d(s == 0 ? GDL : GDR); fingers[s, 6] = d(s == 0 ? PINL : PINR); fingers[s, 7] = d(s == 0 ? VEEL : VEER); track[s, f] = hd.t.position; track[2 + s, f] = lo.t.position; if (pass == 1) { float held0 = wrists[s].keep[f]; for (int k = 1; k < fingers.GetLength(1); k++) held0 = Mathf.Max(held0, fingers[s, k]); wrists[s].loose[f] = (1 - Mathf.Clamp01(held0)); wrists[s].open[f] = fingers[s, 0]; }
                }
                hips.t.rotation = Rr * hips.t.rotation; hips.t.position = pw; // now lay it down, sit it up or throw it in the air
                hp.GetHumanPose(ref pose);
                for (int i = 0; i < 55; i++) mus[i][f] = pose.muscles[i];
                for (int i = 55; i < M; i++) { int s = names[i].StartsWith("Left") ? 0 : 1; var fn = names[i].Split(' ')[1]; int k = Part(names[i]); float q = Mathf.Lerp(Mathf.Lerp(Relax[fn][k], Open[fn][k], fingers[s, 0]), Fist[fn][k], fingers[s, 2]); q = Mathf.Lerp(Mathf.Lerp(q, Pinch[fn][k], fingers[s, 6]), Vee[fn][k], fingers[s, 7]); q = Mathf.Lerp(Mathf.Lerp(q, Glass[fn][k], fingers[s, 4]), Dev[fn][k], fingers[s, 5]);
                    bool also = fingers[s, 5] > .5f && fn != "Index"; mus[i][f] = also ? q : Mathf.Lerp(q, Point[fn][k], fingers[s, 1]); } // pointing with the device still in his hand only frees the first finger
                // read the hands back from the pose Unity will really play, so the props line up with them exactly
                if (pass >= 2) { hp.SetHumanPose(ref pose); for (int s = 0; s < 2; s++) { var hb = B[HD[s]]; var dq = hb.t.rotation * Quaternion.Inverse(hb.rest); heldD[s][f] = new Pose(hb.t.position + dq * (HoldD[s].position - hb.pos), dq * HoldD[s].rotation); if (s == 1) heldG[f] = new Pose(hb.t.position + dq * (HoldG.position - hb.pos), dq * HoldG.rotation); } var hq = head.t.rotation * Quaternion.Inverse(head.rest); lipsAt[f] = head.t.position + hq * Lips; faceTo[f] = hq * Vector3.forward;
                    if (pass == 2) { float bl = S(d(BLOW)), dk = S(d(DRINK)), ta = S(d(TABLE)); if (bl > 0) miss[f] = (lipsAt[f] - heldD[1][f].position - heldD[1][f].rotation * Vector3.up * (DH + DM)) * bl; if (dk > 0) { var U = heldG[f].rotation * Vector3.up; miss[f] += (lipsAt[f] - (heldG[f].position + U * (GH / 2 - .003f) + Vector3.ProjectOnPlane(-faceTo[f], U).normalized * GR)) * dk; } if (ta > 0) miss[f] += (GlassSpot + Vector3.up * GH / 2 - heldG[f].position) * ta; miss[f] = Vector3.ClampMagnitude(miss[f], .08f); } }
                var q0 = pose.bodyRotation; if (Quaternion.Dot(q0, lastQ) < 0) q0 = new Quaternion(-q0.x, -q0.y, -q0.z, -q0.w); lastQ = q0;
                rt[0][f] = pose.bodyPosition.x; rt[1][f] = pose.bodyPosition.y; rt[2][f] = pose.bodyPosition.z; rt[3][f] = q0.x; rt[4][f] = q0.y; rt[5][f] = q0.z; rt[6][f] = q0.w;
            }
            }
            LooseFingers(wrists, mus, names, m.fps);
            hp.Dispose(); PlanProps(m, N, heldD, heldG, lipsAt, faceTo, GTILT, BLOW, DRINK);
            for (int i = 0; i < M; i++) for (int f = 0; f < N; f++) if (float.IsNaN(mus[i][f]) || float.IsInfinity(mus[i][f])) throw new Exception("bad value in " + names[i] + " at " + time[f]);
            // report the roughest moments, so jumps can be found without watching the whole thing
            string[] tn = { "left hand", "right hand", "left elbow", "right elbow" };
            for (int k = 0; k < 4; k++) { var acc = Enumerable.Range(1, N - 2).Select(f => (t: time[f], a: (track[k, f + 1] - 2 * track[k, f] + track[k, f - 1]).magnitude * m.fps * m.fps)).ToArray(); Log(tn[k] + " roughness mean " + acc.Average(x => x.a).ToString("F1") + " peaks " + string.Join(" ", acc.OrderByDescending(x => x.a).Take(60).GroupBy(x => Mathf.RoundToInt(x.t * 2)).Take(6).Select(x => x.First().t.ToString("F1") + "s=" + x.First().a.ToString("F0")))); }

            var clip = new AnimationClip { name = "Liquor_Body", frameRate = 60 }; int keys = 0;
            Action<string, float[], float, float> put = (n, q, tol, end) => { var c = Reduce(time, q, tol, m.length); if (end < 0) { var kl = c[c.length - 1]; kl.value = -kl.value; kl.inTangent = -kl.inTangent; kl.outTangent = -kl.outTangent; c.MoveKey(c.length - 1, kl); } keys += c.length; AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), n), c); };
            for (int i = 0; i < M; i++)
            {
                if (i >= 55) put(Finger(names[i]), mus[i], .02f, 1);
                else if (names[i].Contains("Eye") || names[i].Contains("Jaw")) continue;
                else put(names[i], mus[i], names[i].Contains("Leg") || names[i].Contains("Foot") ? .0025f : .005f, 1); // legs are kept exact so that a planted foot does not creep
            }
            string[] rn = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
            float same = rt[3][0] * rt[3][N - 1] + rt[4][0] * rt[4][N - 1] + rt[5][0] * rt[5][N - 1] + rt[6][0] * rt[6][N - 1] < 0 ? -1 : 1; Log("loop joins " + (same > 0 ? "directly" : "with the opposite sign"));
            for (int i = 0; i < 7; i++) put(rn[i], rt[i], .0008f, i > 2 ? same : 1);
            var cs = AnimationUtility.GetAnimationClipSettings(clip);
            cs.loopTime = true; cs.loopBlendOrientation = cs.loopBlendPositionY = cs.loopBlendPositionXZ = true; cs.keepOriginalOrientation = cs.keepOriginalPositionY = cs.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, cs);
            Log("body keys " + keys + " steps " + steps);
            return Save(clip, "Liquor_Body.anim");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    // ---- wrists: how far each forearm turns is planned over the whole clip, inside what a real arm can do, so it never flips round; the wrist bends softly and settles; fingers trail one another
    class Wrist { public Quaternion[] q, frame; public Vector3[] pos; public float[] keep, posed, loose, open, turn; public Quaternion[] bend; public Wrist(int n) { q = new Quaternion[n]; frame = new Quaternion[n]; bend = new Quaternion[n]; pos = new Vector3[n]; keep = new float[n]; posed = new float[n]; loose = new float[n]; open = new float[n]; turn = new float[n]; } }
    static float SoftTo(float a, float m) { return m * (float)Math.Tanh(a / m); }
    static void Split(Quaternion r, float sg, out float flex, out float dev, out float roll)
    {
        var ax = new Vector3(sg, 0, 0); var h = r * ax; float an = Vector3.Angle(ax, h), l = Mathf.Sqrt(h.y * h.y + h.z * h.z); flex = l < 1e-5f ? 0 : an * h.y / l; dev = l < 1e-5f ? 0 : an * h.z / l;
        var t = Quaternion.Inverse(Quaternion.FromToRotation(ax, h)) * r; roll = Mathf.DeltaAngle(0, 2 * Mathf.Rad2Deg * Mathf.Atan2(t.x * sg, t.w));
    }
    static Quaternion Bend(float flex, float dev, float sg) { float a = Mathf.Sqrt(flex * flex + dev * dev); if (a < 1e-4f) return Quaternion.identity; var d = new Vector3(0, flex / a, dev / a); return Quaternion.AngleAxis(a, Vector3.Cross(new Vector3(sg, 0, 0), d)); }
    static float[] Soft(float[] a, float k) { return Blur(a.Select(x => new Vector3(x, 0, 0)).ToArray(), k).Select(x => x.x).ToArray(); }
    static void PlanWrists(Wrist w, float sg, float fps, float seed)
    {
        int n = w.q.Length; const int K = 35; float r30 = fps / 30f; Func<int, float> deg = k => (k - (K - 1) / 2) * 5f; var ax = new Vector3(sg, 0, 0);
        var best = new float[n, K]; var from = new int[n, K];
        for (int f = 0; f < n; f++) for (int k = 0; k < K; k++)
        {
            float x = deg(k), a, b, c; Split(Quaternion.AngleAxis(-x, ax) * w.q[f], sg, out a, out b, out c); float over = Mathf.Max(0, Mathf.Abs(a) - 45) / 25, side = Mathf.Max(0, Mathf.Abs(b) - 14) / 16;
            float e = (2.2f + 2.5f * w.keep[f]) * (1 - Mathf.Cos(c * Mathf.Deg2Rad)) + .5f * over * over + .35f * Mathf.Min(6, side * side) + .5f * Mathf.Pow(x / 85f, 4); e /= r30;
            if (f == 0) { best[f, k] = e; continue; }
            float m = float.MaxValue; int mi = k; for (int j = Mathf.Max(0, k - 5); j <= Mathf.Min(K - 1, k + 5); j++) { float s = Mathf.Abs(k - j) * 5f, v = best[f - 1, j] + .0042f * s * s * r30 + .020f * s; if (v < m) { m = v; mi = j; } } best[f, k] = m + e; from[f, k] = mi;
        }
        int q = 0; for (int k = 1; k < K; k++) if (best[n - 1, k] < best[n - 1, q]) q = k; var turn = new float[n]; for (int f = n - 1; f >= 0; f--) { turn[f] = deg(q); if (f > 0) q = from[f, q]; }
        turn = Soft(turn, 2.6f * r30); var fl = new float[n]; var dv = new float[n]; var vel = new Vector3[n]; for (int f = 0; f < n; f++) vel[f] = (w.pos[Mathf.Min(n - 1, f + 1)] - w.pos[Mathf.Max(0, f - 1)]) * fps * .5f; vel = Blur(vel, 1.6f * r30);
        for (int f = 0; f < n; f++)
        {
            float a, b, c, kp = w.keep[f], t = f / fps; Split(Quaternion.AngleAxis(-turn[f], ax) * w.q[f], sg, out a, out b, out c);
            var dr = Quaternion.Inverse(w.frame[f] * Quaternion.AngleAxis(turn[f], ax)) * vel[f]; float dg = 15f * w.posed[f] * (1 - kp);
            fl[f] = Mathf.Lerp(SoftTo(a * .85f, 58) - Mathf.Clamp(dr.y * dg, -26, 26) + 2.6f * Mathf.Sin(t * 1.9f + seed) + 1.6f * Mathf.Sin(t * 4.3f + seed * 2), Mathf.Clamp(a, -78, 78), kp);
            dv[f] = Mathf.Lerp(SoftTo(b * .8f, 24) - Mathf.Clamp(dr.z * dg * .6f, -12, 12) + 1.4f * Mathf.Sin(t * 2.7f + seed), Mathf.Clamp(b, -38, 38), kp); turn[f] += (1 - kp) * 3f * Mathf.Sin(t * 1.3f + seed * 3);
        }
        fl = Soft(fl, 1.5f * r30); dv = Soft(dv, 1.5f * r30);
        float[][] all = { fl, dv, turn }; float[] fr = { 3.7f, 3.9f, 3.0f }, zt = { .52f, .58f, .72f };
        for (int i = 0; i < 3; i++)
        {
            var a = all[i]; float p = a[0], v = 0, om = 2 * Mathf.PI * fr[i], dt = 1 / fps / 6; var o = new float[n]; for (int f = 0; f < n; f++) { o[f] = Mathf.Lerp(p, a[f], w.keep[f]); for (int k = 0; k < 6; k++) { float u = Mathf.Lerp(a[f], a[Mathf.Min(n - 1, f + 1)], k / 6f); v += (om * om * (u - p) - 2 * zt[i] * om * v) * dt; p += v * dt; } }
            for (int f = 0; f < n; f++) { float u = Mathf.Clamp01((f - (n - 1 - .35f * fps)) / (.35f * fps)); a[f] = Mathf.Lerp(o[f], o[0], u * u * (3 - 2 * u)); }
        }
        float fast = 0; for (int f = 0; f < n; f++) { w.turn[f] = Mathf.Clamp(turn[f], -88, 88); w.bend[f] = Bend(fl[f], dv[f], sg); if (f > 0) fast = Mathf.Max(fast, Mathf.Abs(w.turn[f] - w.turn[f - 1]) * fps); }
        Log((sg < 0 ? "left" : "right") + " forearm turns " + w.turn.Min().ToString("F0") + " to " + w.turn.Max().ToString("F0") + " deg, fastest " + fast.ToString("F0") + " deg/s; wrist bend up to " + fl.Max(x => Mathf.Abs(x)).ToString("F0") + ", sideways " + dv.Max(x => Mathf.Abs(x)).ToString("F0"));
    }
    static void LooseFingers(Wrist[] w, float[][] mus, string[] names, float fps)
    {
        int n = w[0].q.Length; string[] fn = { "Thumb", "Index", "Middle", "Ring", "Little" }; float[] late = { .01f, .0f, .02f, .04f, .06f }, less = { .06f, .05f, .08f, .12f, .15f };
        for (int s = 0; s < 2; s++)
        {
            var sp = new float[n]; for (int f = 0; f < n; f++) sp[f] = Mathf.Clamp01(((w[s].pos[Mathf.Min(n - 1, f + 1)] - w[s].pos[Mathf.Max(0, f - 1)]).magnitude * fps * .5f - .25f) / 1.6f); sp = Soft(sp, 2.5f * fps / 30);
            for (int i = 55; i < names.Length; i++)
            {
                if (names[i].StartsWith("Left") != (s == 0)) continue; int g = Array.IndexOf(fn, names[i].Split(' ')[1]), k = Part(names[i]); var a = (float[])mus[i].Clone(); Func<float[], float, float> at = (z, x) => { x = Mathf.Clamp(x, 0, n - 1); int j = Mathf.Min(n - 2, (int)x); return Mathf.Lerp(z[j], z[j + 1], x - j); };
                for (int f = 0; f < n; f++)
                {
                    float x = f - late[g] * fps, u = w[s].loose[f], t = f / fps, v = at(a, x); if (k < 3) v -= u * (at(w[s].open, x) * less[g] * (1.1f - .15f * k) + (g == 0 ? .08f : .26f) * at(sp, x - 1.5f) + .05f * Mathf.Sin(t * (1.1f + g * .23f) + g * 1.7f + s * 2.1f + k * .3f)); mus[i][f] = Mathf.Lerp(a[f], v, u);
                }
                float z0 = mus[i][0]; for (int f = 0; f < n; f++) { float u = Mathf.Clamp01((f - (n - 1 - .35f * fps)) / (.35f * fps)); mus[i][f] = Mathf.Lerp(mus[i][f], z0, u * u * (3 - 2 * u)); }
            }
        }
    }

    static Vector3[] Blur(Vector3[] x, float sig) { int n = x.Length, R = Mathf.CeilToInt(sig * 3); var y = new Vector3[n]; for (int i = 0; i < n; i++) { Vector3 a = Vector3.zero; float w = 0; for (int k = -R; k <= R; k++) { float g = Mathf.Exp(-.5f * k * k / (sig * sig)); a += x[Mathf.Clamp(i + k, 0, n - 1)] * g; w += g; } y[i] = a / w; } return y; }
    static Vector3[] Unsnap(Vector3[] x, float fps, string name)
    {
        int n = x.Length, hits = 0;
        for (int it = 0; it < 8; it++)
        {
            var mask = new Vector3[n]; int c = 0; for (int i = 1; i < n - 1; i++) { float a = (x[i + 1] - 2 * x[i] + x[i - 1]).magnitude * fps * fps; if (a > 32) { c++; for (int k = -5; k <= 5; k++) mask[Mathf.Clamp(i + k, 0, n - 1)].x = 1; } }
            if (it == 0) hits = c; if (c == 0) break; mask = Blur(mask, 3); var y = Blur(x, 3); for (int i = 0; i < n; i++) x[i] = Vector3.Lerp(x[i], y[i], mask[i].x);
        }
        Log(name + ": rounded off " + hits + " sharp frames"); return Blur(x, 1);
    }
    static Vector3 ElbowAt(Vector3 p, Vector3 w, Vector3 pole, float a, float b, out Vector3 wrist)
    {
        var d = w - p; float c = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + .01f * a, (a + b) * .995f); var dir = d.normalized; var side = (pole - dir * Vector3.Dot(pole, dir)).normalized; float ca = (a * a + c * c - b * b) / (2 * a * c); wrist = p + dir * c; return p + dir * (a * ca) + side * (a * Mathf.Sqrt(Mathf.Max(0, 1 - ca * ca)));
    }
    static Vector3 Gap(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2) // shortest way from the first segment to the second
    {
        Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2; float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r), c = Vector3.Dot(d1, r), b = Vector3.Dot(d1, d2), den = a * e - b * b, s = den > 1e-9f ? Mathf.Clamp01((b * f - c * e) / den) : 0, t = (b * s + f) / e;
        if (t < 0) { t = 0; s = Mathf.Clamp01(-c / a); } else if (t > 1) { t = 1; s = Mathf.Clamp01((b - c) / a); } return p2 + d2 * t - (p1 + d1 * s);
    }
    // the two arms may not pass through each other, the chest or the head: where they would, one goes in front of the other for that whole move, easing in and out
    static void KeepApart(Vector3[][] w, Vector3[][] sh, Vector3[][] bend, Vector3[] headAt, float[] on, float a, float b, float H, float headR, float fps)
    {
        int n = w[0].Length; float D = .070f * H, tip = .075f * H; string note = "";
        for (int it = 0; it < 26; it++)
        {
            var need = new float[n]; var way = new Vector3[n]; var body = new[] { new float[n], new float[n] }; int hits = 0, bodyHits = 0;
            for (int f = 0; f < n; f++)
            {
                var el = new Vector3[2]; var wr = new Vector3[2]; var en = new Vector3[2]; for (int s = 0; s < 2; s++) { el[s] = ElbowAt(sh[s][f], w[s][f], bend[s][f], a, b, out wr[s]); en[s] = wr[s] + (wr[s] - el[s]).normalized * tip; }
                foreach (var g in new[] { Gap(el[0], en[0], el[1], en[1]), Gap(el[0], en[0], sh[1][f], el[1]), Gap(sh[0][f], el[0], el[1], en[1]) }) { float x = D - g.magnitude; if (x > need[f]) { need[f] = x; way[f] = g; } }
                need[f] *= on[f]; if (need[f] > .004f * H) hits++;
                for (int s = 0; s < 2; s++) for (int k = 1; k <= 4; k++) { var p = Vector3.Lerp(el[s], en[s], k / 4f); if (p.y < -.36f * H || p.y > .02f * H) continue; float q = Mathf.Sqrt(p.x * p.x / (.098f * .098f) + p.z * p.z / (.082f * .082f)) / H; if (q < 1) body[s][f] = Mathf.Max(body[s][f], (1 - q) * .085f * H * on[f]); }
                if (body[0][f] > .006f * H || body[1][f] > .006f * H) bodyHits++;
            }
            if (it == 0 || it == 25) note += (it == 0 ? "arms touching in " : " -> ") + hits + " frames, chest " + bodyHits; if (hits + bodyHits == 0) break;
            var mv = new[] { new Vector3[n], new Vector3[n] };
            for (int f = 0; f < n;)
            {
                if (need[f] <= .001f) { f++; continue; }
                int e = f, quiet = 0; var sum = Vector3.zero; float fr = 0; for (int k = f; k < n && quiet < 5; k++) { if (need[k] > .001f) { e = k; quiet = 0; sum += way[k].normalized * need[k]; fr += w[1][k].z - w[0][k].z; } else quiet++; }
                float tot = 0; for (int k = f; k <= e; k++) tot += need[k]; var dir = sum / tot; dir.z *= .8f; dir.y *= 1.35f; if (dir.magnitude < .45f) dir = new Vector3(dir.x, dir.y, fr >= 0 ? 1 : -1); dir.Normalize();
                float back = Mathf.Clamp01(Mathf.Abs(dir.z)) * .38f; float wr1 = dir.z >= 0 ? .5f + back : .5f - back; // whichever arm is in front does most of the moving, so nothing is pushed into the chest
                for (int k = f; k <= e; k++) { mv[1][k] = dir * need[k] * wr1; mv[0][k] = -dir * need[k] * (1 - wr1); } f = e + 1;
            }
            for (int s = 0; s < 2; s++)
            {
                for (int f = 0; f < n; f++) mv[s][f] += new Vector3((s == 0 ? -1 : 1) * .25f, 0, 1).normalized * body[s][f] * .8f;
                var wide = new Vector3[n]; for (int f = 0; f < n; f++) { var best = mv[s][f]; for (int k = -3; k <= 3; k++) { var q = mv[s][Mathf.Clamp(f + k, 0, n - 1)] * (1 - Mathf.Abs(k) * .2f); if (q.sqrMagnitude > best.sqrMagnitude) best = q; } wide[f] = best; }
                wide = Blur(wide, 2.6f); for (int f = 0; f < n; f++) { w[s][f] += wide[f] * 1.05f; var hd = w[s][f] - headAt[f]; float rh = headR * 1.1f; if (hd.magnitude < rh) w[s][f] = Vector3.Lerp(w[s][f], headAt[f] + hd.normalized * rh, .5f); }
            }
        }
        for (int s = 0; s < 2; s++) w[s] = Blur(w[s], 1f);
        // the elbow keeps to one side: where the arm passes in line with the way it points, carry on the way it was going instead of flicking over
        for (int s = 0; s < 2; s++)
        {
            Func<int, Vector3, Vector3> perp = (f, p) => { var dr = (w[s][f] - sh[s][f]).normalized; return p - dr * Vector3.Dot(p, dr); };
            var fw = new Vector3[n]; var bw = new Vector3[n]; var pv = perp(0, bend[s][0]).normalized; for (int f = 0; f < n; f++) { var q = perp(f, bend[s][f].normalized); float k = .45f + .5f * (1 - S(q.magnitude / .7f)); pv = perp(f, Vector3.Lerp(q.normalized, pv, k)).normalized; fw[f] = pv; }
            pv = fw[n - 1]; for (int f = n - 1; f >= 0; f--) { var q = perp(f, bend[s][f].normalized); float k = .45f + .5f * (1 - S(q.magnitude / .7f)); pv = perp(f, Vector3.Lerp(q.normalized, pv, k)).normalized; bw[f] = pv; }
            for (int f = 0; f < n; f++) bend[s][f] = (fw[f] + bw[f]).magnitude > .2f ? (fw[f] + bw[f]).normalized : fw[f];
            for (int it = 0; it < 14; it++)
            {
                var el = new Vector3[n]; for (int f = 0; f < n; f++) el[f] = ElbowAt(sh[s][f], w[s][f], bend[s][f], a, b, out _); var mask = new Vector3[n]; int c = 0;
                for (int f = 1; f < n - 1; f++) if ((el[f + 1] - 2 * el[f] + el[f - 1]).magnitude * fps * fps > 30) { c++; for (int k = -5; k <= 5; k++) mask[Mathf.Clamp(f + k, 0, n - 1)].x = 1; }
                if (it == 0) note += ", elbow " + s + " eased at " + c; if (c == 0) break; mask = Blur(mask, 2.5f); var bb = Blur(bend[s], 3.5f); var wb = Blur(w[s], 1.8f); for (int f = 0; f < n; f++) { bend[s][f] = Vector3.Lerp(bend[s][f], bb[f], mask[f].x); w[s][f] = Vector3.Lerp(w[s][f], wb[f], mask[f].x * .5f); }
            }
        }
        Log(note);
    }
    static void TwoBone(Bone up, Bone lo, Bone end, Vector3 target, Vector3 pole, Vector3 restN)
    {
        float a = (lo.pos - up.pos).magnitude, b = (end.pos - lo.pos).magnitude; var p = up.t.position; var d = target - p; float c = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + .01f * a, (a + b) * .995f);
        var dir = d.normalized; var side = (pole - dir * Vector3.Dot(pole, dir)).normalized; float ca = (a * a + c * c - b * b) / (2 * a * c);
        var mid = p + dir * (a * ca) + side * (a * Mathf.Sqrt(Mathf.Max(0, 1 - ca * ca))); var tip = p + dir * c;
        var n = Vector3.Cross(mid - p, tip - mid).normalized;
        up.t.rotation = Aim(mid - p, n) * Quaternion.Inverse(Aim(lo.pos - up.pos, restN)) * up.rest;
        lo.t.rotation = Aim(tip - mid, n) * Quaternion.Inverse(Aim(end.pos - lo.pos, restN)) * lo.rest;
    }
    static string Finger(string n) // "Left Index 1 Stretched" -> "LeftHand.Index.1 Stretched"
    {
        var p = n.Split(' '); return p[0] + "Hand." + p[1] + "." + string.Join(" ", p.Skip(2));
    }
    static AnimationCurve Reduce(float[] t, float[] v, float tol, float length)
    {
        int n = t.Length; var sl = new float[n]; for (int i = 0; i < n; i++) { int a = Mathf.Max(0, i - 1), b = Mathf.Min(n - 1, i + 1); sl[i] = (v[b] - v[a]) / (t[b] - t[a]); }
        var keep = new bool[n]; keep[0] = keep[n - 1] = true; var st = new Stack<(int, int)>(); st.Push((0, n - 1));
        while (st.Count > 0)
        {
            var (a, b) = st.Pop(); int w = -1; float e = tol, h = t[b] - t[a];
            for (int i = a + 1; i < b; i++) { float u = (t[i] - t[a]) / h, u2 = u * u, u3 = u2 * u; float y = (2 * u3 - 3 * u2 + 1) * v[a] + (u3 - 2 * u2 + u) * h * sl[a] + (-2 * u3 + 3 * u2) * v[b] + (u3 - u2) * h * sl[b]; float x = Mathf.Abs(v[i] - y); if (x > e) { e = x; w = i; } }
            if (w > 0) { keep[w] = true; st.Push((a, w)); st.Push((w, b)); }
        }
        var ks = new List<Keyframe>(); for (int i = 0; i < n; i++) if (keep[i]) ks.Add(new Keyframe(t[i], v[i], sl[i], sl[i])); ks.Add(new Keyframe(length, v[0], sl[0], sl[0])); return new AnimationCurve(ks.ToArray());
    }
    static T Save<T>(T o, string file) where T : UnityEngine.Object
    {
        string p = Gen + file; var ex = AssetDatabase.LoadAssetAtPath<T>(p);
        if (ex) { EditorUtility.CopySerialized(o, ex); EditorUtility.SetDirty(ex); AssetDatabase.SaveAssets(); return ex; }
        AssetDatabase.CreateAsset(o, p); return o;
    }

    [Serializable] class FaceData { public float fps, length; public int rows; public string[] names; public float[] data; }
    public static string FacePath(GameObject avatar, out SkinnedMeshRenderer f) { f = Face(avatar, avatar.GetComponent<VRCAvatarDescriptor>()); return AnimationUtility.CalculateTransformPath(f.transform, avatar.transform); }

    // VRChat's own talking shapes must never be in an animation. With Write Defaults on, a shape that any clip touches is put back to rest on every frame, even while the toggle is off, and the avatar stops lip syncing.
    // So each one is played with the ordinary mouth shapes it is made of. On Chiffon's face these mixes are exact.
    static readonly Dictionary<string, (string shape, float share)[]> Mouths = new Dictionary<string, (string, float)[]> { { "vrc.v_aa", new[] { ("mouth_A_1", .8f) } }, { "vrc.v_ih", new[] { ("mouth_A_1", .55f) } }, { "vrc.v_e", new[] { ("mouth_A_1", .2f), ("mouth_E", .42f) } }, { "vrc.v_ff", new[] { ("mouth_E", .6f) } }, { "vrc.v_oh", new[] { ("mouth_O_1", .85f) } }, { "vrc.v_ou", new[] { ("mouth_U", .6f), ("mouth_O_1", .4f) } } };
    static FaceData WithoutVisemes(FaceData F)
    {
        int n = F.rows; var names = new List<string>(); var rows = new List<float[]>();
        Action<string, float, int> add = (name, share, k) => { int at = names.IndexOf(name); if (at < 0) { at = names.Count; names.Add(name); rows.Add(new float[n]); } for (int i = 0; i < n; i++) rows[at][i] += share * F.data[k * n + i]; };
        for (int k = 0; k < F.names.Length; k++) if (Mouths.TryGetValue(F.names[k], out var mix)) foreach (var x in mix) add(x.shape, x.share, k); else add(F.names[k], 1, k);
        F.names = names.ToArray(); F.data = rows.SelectMany(r => r).ToArray(); return F;
    }
    // true if the avatar's own FX layer already animates this shape
    static bool OwnFx(GameObject avatar, string path, string shape) { return avatar.GetComponent<VRCAvatarDescriptor>().baseAnimationLayers.Where(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX && !l.isDefault && l.animatorController).SelectMany(l => l.animatorController.animationClips).Where(c => c).Distinct().Any(c => AnimationUtility.GetCurveBindings(c).Any(b => b.path == path && b.propertyName == "blendShape." + shape)); }

    static void BuildFace(GameObject avatar)
    {
        var F = JsonUtility.FromJson<FaceData>(File.ReadAllText(Dir + "liquor_face.json")); F = WithoutVisemes(F); string path = FacePath(avatar, out var f); var m = f.sharedMesh; var talk = new HashSet<string>(avatar.GetComponent<VRCAvatarDescriptor>().VisemeBlendShapes ?? new string[0]); int n = F.rows; float len = F.length; var time = new float[n]; for (int i = 0; i < n; i++) time[i] = i / F.fps;
        var on = new AnimationClip { name = "Liquor_FaceOn", frameRate = 60 }; var reset = new AnimationClip { name = "Liquor_FaceReset", frameRate = 60 }; var used = new HashSet<string>(); int keys = 0;
        Action<AnimationClip, string, AnimationCurve> put = (c, shape, cv) => AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(path, typeof(SkinnedMeshRenderer), "blendShape." + shape), cv);
        for (int k = 0; k < F.names.Length; k++)
        {
            // Everything is measured from the face as it is set up now. A leading * scales the current setting instead of adding to it.
            bool scale = F.names[k][0] == '*'; string name = F.names[k].TrimStart('*'); int id = m.GetBlendShapeIndex(name); if (id < 0) { Log("no face shape " + name); continue; }
            if (talk.Contains(name)) { Log("left out, it is one of the avatar's talking shapes: " + name); continue; } float rest = f.GetBlendShapeWeight(id); var v = new float[n]; for (int i = 0; i < n; i++) { float d = F.data[k * n + i]; v[i] = scale ? rest * d / 100 : d <= 0 ? rest : Mathf.Max(rest, Mathf.Min(100, rest + d)); }
            var cv = Reduce(time, v, 1.2f, len); keys += cv.length; put(on, name, cv); put(reset, name, AnimationCurve.Constant(0, 1 / 60f, rest)); used.Add(name);
        }
        // hand-gesture expressions stay out of the way while it plays. VRChat's own lip sync and blink are stopped by the tracking control on the body layer, not here
        var hold = new HashSet<string>(); if (OwnFx(avatar, path, "vrc.blink")) hold.Add("vrc.blink");
        foreach (var g in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/Amatousagi/Chiffon/Animation/Facial" })) foreach (var b in AnimationUtility.GetCurveBindings(AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g)))) if (b.propertyName.StartsWith("blendShape.")) hold.Add(b.propertyName.Substring(11));
        int held = 0; foreach (var x in hold) { int id = m.GetBlendShapeIndex(x); if (id < 0 || used.Contains(x) || talk.Contains(x) || x.StartsWith("vrc.v_") || x.StartsWith("Option_")) continue; float r = f.GetBlendShapeWeight(id); put(on, x, AnimationCurve.Constant(0, len, r)); put(reset, x, AnimationCurve.Constant(0, 1 / 60f, r)); held++; }
        var st = AnimationUtility.GetAnimationClipSettings(on); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(on, st); on = Save(on, "Liquor_FaceOn.anim"); reset = Save(reset, "Liquor_FaceReset.anim"); var none = Save(new AnimationClip { name = "Liquor_Empty" }, "Liquor_Empty.anim");
        var c0 = NewController("Liquor_Face.controller"); var l = c0.layers; l[0].name = "Liquor Face"; l[0].defaultWeight = 1; c0.layers = l; var sm = c0.layers[0].stateMachine; sm.name = "Liquor Face";
        // Off writes nothing at all, so the avatar's own expressions work as usual. Reset puts every borrowed slider back first.
        var sOff = sm.AddState("Off"); var sOn = sm.AddState("On"); var sBack = sm.AddState("Reset"); sOff.motion = none; sOn.motion = on; sBack.motion = reset; foreach (var x in new[] { sOff, sOn, sBack }) x.writeDefaultValues = false; sm.defaultState = sOff;
        var wait = sm.AddState("Wait"); wait.motion = Wait(); wait.writeDefaultValues = false; Start(sOff, wait, sOn); Go(sOn, sBack, false, .15f); Other(sOn, sBack, .1f);
        var e = sBack.AddTransition(sOff); e.hasExitTime = true; e.exitTime = 1; e.hasFixedDuration = true; e.duration = .05f;
        EditorUtility.SetDirty(c0); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(Gen + "Liquor_Face.controller", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        Log("face: " + path + ", " + used.Count + " moving shapes, " + held + " held, " + keys + " keys");
    }

    static AnimationClip Active(string name, float len, params (string path, float[] t, float[] v)[] cs)
    {
        var c = new AnimationClip { name = name, frameRate = 60 };
        foreach (var k in cs)
        {
            var ks = k.t.Select((t, i) => new Keyframe(t, k.v[i])).ToArray(); var cv = new AnimationCurve(ks);
            for (int i = 0; i < ks.Length; i++) { AnimationUtility.SetKeyLeftTangentMode(cv, i, AnimationUtility.TangentMode.Constant); AnimationUtility.SetKeyRightTangentMode(cv, i, AnimationUtility.TangentMode.Constant); }
            AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(k.path, typeof(GameObject), "m_IsActive"), cv);
        }
        return c;
    }
    static AnimatorStateTransition Go(AnimatorState a, AnimatorState b, bool on, float dur)
    {
        var t = a.AddTransition(b); t.hasExitTime = false; t.hasFixedDuration = true; t.duration = dur; t.AddCondition(on ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, Param); return t;
    }
    static AnimatorController NewController(string file)
    {
        // Reuse the existing file on a rebuild: deleting it would leave the avatar pointing at a controller that no longer exists.
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(Gen + file);
        if (!c) c = AnimatorController.CreateAnimatorControllerAtPath(Gen + file);
        else
        {
            c.layers = new AnimatorControllerLayer[0]; c.parameters = new AnimatorControllerParameter[0];
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Gen + file)) if (o && o != c) UnityEngine.Object.DestroyImmediate(o, true);
            c.AddLayer("Base Layer");
        }
        c.AddParameter(Param, AnimatorControllerParameterType.Bool); foreach (var o in Others) c.AddParameter(o, AnimatorControllerParameterType.Bool); return c;
    }
    static void Track(AnimatorState s, bool animate)
    {
        var k = animate ? VRC_AnimatorTrackingControl.TrackingType.Animation : VRC_AnimatorTrackingControl.TrackingType.Tracking; var t = s.AddStateMachineBehaviour<VRCAnimatorTrackingControl>();
        t.trackingHead = t.trackingLeftHand = t.trackingRightHand = t.trackingHip = t.trackingLeftFoot = t.trackingRightFoot = t.trackingLeftFingers = t.trackingRightFingers = t.trackingEyes = t.trackingMouth = k;
        var w = s.AddStateMachineBehaviour<VRCPlayableLayerControl>(); w.layer = VRC_PlayableLayerControl.BlendableLayer.Action; w.goalWeight = animate ? 1 : 0; w.blendDuration = .3f;
        var l = s.AddStateMachineBehaviour<VRCAnimatorLocomotionControl>(); l.disableLocomotion = animate;
    }

    // ---------------------------------------------------------------- shared start / stop rules
    // Starting while another toggle is playing waits a moment, so that its clean-up is finished before this one takes over the body.
    static AnimationClip Wait() { return Save(Active("Liquor_Wait", 0, ("nothing", new[] { 0f, .6f }, new[] { 0f, 0f })), "Liquor_Wait.anim"); }
    static void Start(AnimatorState off, AnimatorState wait, AnimatorState on)
    {
        var a = Go(off, on, true, 0); foreach (var o in Others) a.AddCondition(AnimatorConditionMode.IfNot, 0, o); foreach (var o in Others) { var b = Go(off, wait, true, 0); b.AddCondition(AnimatorConditionMode.If, 0, o); }
        Go(wait, off, false, 0); var c = wait.AddTransition(on); c.hasExitTime = true; c.exitTime = 1; c.hasFixedDuration = true; c.duration = 0;
    }
    static void Other(AnimatorState from, AnimatorState to, float dur) { foreach (var o in Others) { var t = from.AddTransition(to); t.hasExitTime = false; t.hasFixedDuration = true; t.duration = dur; t.AddCondition(AnimatorConditionMode.If, 0, o); } }
    static void Switch(AnimatorState s, params string[] names) { var d = s.AddStateMachineBehaviour<VRCAvatarParameterDriver>(); d.localOnly = true; d.parameters = names.Select(n => new VRC_AvatarParameterDriver.Parameter { type = VRC_AvatarParameterDriver.ChangeType.Set, name = n, value = 0 }).ToList(); }

    // ---------------------------------------------------------------- props, all modelled here
    enum Col { White, Shade, Black, Lcd, Digit, Cola, Ice, Wood, WoodDark, Mint, Steel }
    static readonly Color[] Cols = { new Color(.90f, .91f, .94f), new Color(.66f, .68f, .73f), new Color(.025f, .025f, .03f), new Color(.52f, .58f, .50f), new Color(.05f, .07f, .06f), new Color(.43f, .155f, .055f), new Color(.80f, .74f, .68f), new Color(.70f, .47f, .27f), new Color(.52f, .32f, .17f), new Color(.42f, .74f, .60f), new Color(.62f, .64f, .66f) };
    class Mb
    {
        public List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public List<Vector2> U = new List<Vector2>(); public List<int> T = new List<int>();
        static Vector2 uv(Col c) { return new Vector2(((int)c + .5f) / 16f, .5f); }
        public void Poly(Col k, Vector3 n, params Vector3[] p) { int i = V.Count; foreach (var x in p) { V.Add(x); N.Add(n); U.Add(uv(k)); } for (int q = 1; q < p.Length - 1; q++) Tri(i, i + q, i + q + 1); }
        public void Tri(int a, int b, int c) { if (Vector3.Dot(Vector3.Cross(V[b] - V[a], V[c] - V[a]), N[a] + N[b] + N[c]) < 0) { int q = b; b = c; c = q; } T.Add(a); T.Add(b); T.Add(c); }
        // a box with cut corners, running along its own z
        public void Bar(Vector3 c, Vector3 h, float cut, Col k, Quaternion q = default)
        {
            if (q.x == 0 && q.y == 0 && q.z == 0 && q.w == 0) q = Quaternion.identity; var o = new[] { new Vector2(h.x, -h.y + cut), new Vector2(h.x, h.y - cut), new Vector2(h.x - cut, h.y), new Vector2(-h.x + cut, h.y), new Vector2(-h.x, h.y - cut), new Vector2(-h.x, -h.y + cut), new Vector2(-h.x + cut, -h.y), new Vector2(h.x - cut, -h.y) };
            for (int i = 0; i < 8; i++) { var a = o[i]; var b = o[(i + 1) % 8]; if ((a - b).sqrMagnitude < 1e-10f) continue; var n = new Vector3(b.y - a.y, a.x - b.x, 0).normalized; Poly(k, q * n, c + q * new Vector3(a.x, a.y, -h.z), c + q * new Vector3(b.x, b.y, -h.z), c + q * new Vector3(b.x, b.y, h.z), c + q * new Vector3(a.x, a.y, h.z)); }
            foreach (float z in new[] { -h.z, h.z }) Poly(k, q * new Vector3(0, 0, Mathf.Sign(z)), o.Select(a => c + q * new Vector3(a.x, a.y, z)).ToArray());
        }
        // a turned shape: radius along z, optionally flattened, smooth sides
        public void Turn(Vector3 c, Quaternion q, Col k, int seg, float flat, params (float z, float r)[] p)
        {
            for (int r = 0; r < p.Length - 1; r++)
            {
                int b0 = V.Count; float dz = p[r + 1].z - p[r].z, dr = p[r + 1].r - p[r].r; for (int e = 0; e < 2; e++) for (int i = 0; i <= seg; i++) { float g = i * Mathf.PI * 2 / seg; var d = new Vector3(Mathf.Cos(g), Mathf.Sin(g) * flat, 0); V.Add(c + q * (d * p[r + e].r + Vector3.forward * p[r + e].z)); N.Add(q * (new Vector3(Mathf.Cos(g) * flat, Mathf.Sin(g), 0) * dz - Vector3.forward * dr).normalized); U.Add(uv(k)); }
                for (int i = 0; i < seg; i++) { int a = b0 + i, m = a + seg + 1; if (p[r].r > 1e-5f) Tri(a, a + 1, m); if (p[r + 1].r > 1e-5f) Tri(a + 1, m + 1, m); }
            }
        }
        // one smooth handle: rounded outlines joined along a line that leans back. Each: height, back/forward, half width, half depth, lean
        public void Handle(Col k, float square, params (float y, float z, float w, float d, float lean)[] p)
        {
            int seg = 20, b0 = V.Count; Func<float, float> sq = a => Mathf.Sign(a) * Mathf.Pow(Mathf.Abs(a), square);
            for (int r = 0; r < p.Length; r++) { var q = Quaternion.Euler(p[r].lean, 0, 0); float grow = (p[Mathf.Min(r + 1, p.Length - 1)].w - p[Mathf.Max(r - 1, 0)].w) / Mathf.Max(.001f, p[Mathf.Max(r - 1, 0)].y - p[Mathf.Min(r + 1, p.Length - 1)].y); for (int i = 0; i <= seg; i++) { float g = i * Mathf.PI * 2 / seg, x = sq(Mathf.Cos(g)), z = sq(Mathf.Sin(g)); V.Add(new Vector3(0, p[r].y, p[r].z) + q * new Vector3(x * p[r].w, 0, z * p[r].d)); N.Add(q * (new Vector3(Mathf.Cos(g) / p[r].w, 0, Mathf.Sin(g) / p[r].d).normalized + Vector3.up * Mathf.Clamp(grow, -1.5f, 1.5f)).normalized); U.Add(uv(k)); } }
            for (int r = 0; r < p.Length - 1; r++) for (int i = 0; i < seg; i++) { int a = b0 + r * (seg + 1) + i, m = a + seg + 1; Tri(a, a + 1, m); Tri(a + 1, m + 1, m); }
            foreach (int r in new[] { 0, p.Length - 1 }) Poly(k, Quaternion.Euler(p[r].lean, 0, 0) * (r == 0 ? Vector3.up : Vector3.down), Enumerable.Range(0, seg).Select(i => V[b0 + r * (seg + 1) + i]).ToArray());
        }
        public void Shift(Vector3 d) { for (int i = 0; i < V.Count; i++) V[i] += d; }
        // a flat outline (seen from above) with thickness
        public void Slab(Vector2[] o, float y0, float y1, Col top, Col side) { int n = o.Length; Poly(top, Vector3.up, o.Select(a => new Vector3(a.x, y1, a.y)).ToArray()); Poly(top, Vector3.down, o.Select(a => new Vector3(a.x, y0, a.y)).ToArray()); for (int i = 0; i < n; i++) { var a = o[i]; var b = o[(i + 1) % n]; var nn = new Vector3(b.y - a.y, 0, a.x - b.x).normalized; Poly(side, nn, new Vector3(a.x, y0, a.y), new Vector3(b.x, y0, b.y), new Vector3(b.x, y1, b.y), new Vector3(a.x, y1, a.y)); } }
        public void SaveTo(string file) { string mp = Gen + file; var m = AssetDatabase.LoadAssetAtPath<Mesh>(mp); bool fresh = !m; if (fresh) m = new Mesh { name = Path.GetFileNameWithoutExtension(file) }; else m.Clear(); m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateTangents(); m.RecalculateBounds(); m.UploadMeshData(false); if (fresh) AssetDatabase.CreateAsset(m, mp); else EditorUtility.SetDirty(m); Tris += T.Count / 3; }
        // a panel between four corners, and pieces laid on top of it (u and v run 0 to 1 across the panel)
        public void Panel(Col k, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float u0 = 0, float v0 = 0, float u1 = 1, float v1 = 1, float lift = 0)
        {
            Func<float, float, Vector3> p = (u, v) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, c, u), v); var nn = Vector3.Cross(b - a, d - a).normalized; if (Vector3.Dot(nn, outward) < 0) nn = -nn; Poly(k, nn, p(u0, v0) + nn * lift, p(u1, v0) + nn * lift, p(u1, v1) + nn * lift, p(u0, v1) + nn * lift);
        }
        // boxy shell running along z, corners cut. Each station: z, half width, bottom, top, corner size
        public void Shell(Col k, params (float z, float w, float y0, float y1, float c)[] s)
        {
            Func<int, Vector3[]> ring = i => { var q = s[i]; return new[] { new Vector3(q.w, q.y0 + q.c, q.z), new Vector3(q.w, q.y1 - q.c, q.z), new Vector3(q.w - q.c * 1.3f, q.y1, q.z), new Vector3(-q.w + q.c * 1.3f, q.y1, q.z), new Vector3(-q.w, q.y1 - q.c, q.z), new Vector3(-q.w, q.y0 + q.c, q.z), new Vector3(-q.w + q.c, q.y0, q.z), new Vector3(q.w - q.c, q.y0, q.z) }; };
            for (int i = 0; i < s.Length - 1; i++) { var a = ring(i); var b = ring(i + 1); for (int j = 0; j < 8; j++) { int m = (j + 1) % 8; var mid = (a[j] + a[m] + b[j] + b[m]) * .25f; var o = new Vector3(mid.x, mid.y - (s[i].y0 + s[i].y1) * .5f, 0); var nn = Vector3.Cross(a[m] - a[j], b[j] - a[j]).normalized; if (Vector3.Dot(nn, o) < 0) nn = -nn; Poly(k, nn, a[j], a[m], b[m], b[j]); } }
            Poly(k, s[0].z < s[s.Length - 1].z ? Vector3.back : Vector3.forward, ring(0)); Poly(k, s[0].z < s[s.Length - 1].z ? Vector3.forward : Vector3.back, ring(s.Length - 1));
        }
        // place it in the world and throw away everything well below the water line
        public void Sink(Vector3 move, Quaternion turn, float scale, float cut)
        {
            for (int i = 0; i < V.Count; i++) { V[i] = turn * (V[i] * scale) + move; N[i] = turn * N[i]; } var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < T.Count; i += 3)
            {
                var p = new List<(Vector3 v, Vector3 n)>(); for (int j = 0; j < 3; j++) { int a = T[i + j], b = T[i + (j + 1) % 3]; float ya = V[a].y - cut, yb = V[b].y - cut; if (ya >= 0) p.Add((V[a], N[a])); if (ya >= 0 != yb >= 0) { float k = ya / (ya - yb); p.Add((Vector3.Lerp(V[a], V[b], k), Vector3.Lerp(N[a], N[b], k).normalized)); } } if (p.Count < 3) continue;
                int b0 = v.Count; foreach (var q in p) { v.Add(q.v); n.Add(q.n); u.Add(U[T[i]]); } for (int j = 1; j < p.Count - 1; j++) { t.Add(b0); t.Add(b0 + j); t.Add(b0 + j + 1); }
            }
            V = v; N = n; U = u; T = t;
        }
        // part of a barrel round the y axis: angles from the front, each station height, radius; flat squashes front to back
        public void Arc(Col k, Vector3 c, float flat, float a0, float a1, int seg, bool inside, params (float y, float r)[] p)
        {
            for (int r = 0; r < p.Length - 1; r++)
            {
                int b0 = V.Count; float dy = p[r + 1].y - p[r].y, dr = p[r + 1].r - p[r].r, up = dy >= 0 ? 1 : -1; for (int e = 0; e < 2; e++) for (int i = 0; i <= seg; i++) { float g = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad, sn = Mathf.Sin(g), cs = Mathf.Cos(g); V.Add(c + new Vector3(sn * p[r + e].r, p[r + e].y, cs * p[r + e].r * flat)); var nn = new Vector3(sn * flat * Mathf.Abs(dy), -dr * up, cs * Mathf.Abs(dy)).normalized; N.Add(inside ? -nn : nn); U.Add(uv(k)); }
                for (int i = 0; i < seg; i++) { int a = b0 + i, m = a + seg + 1; if (p[r].r > 1e-5f) Tri(a, a + 1, m); if (p[r + 1].r > 1e-5f) Tri(a + 1, m + 1, m); }
            }
        }
        public void Ball(Col k, Vector3 c, float r, float tall = 1, float flat = 1, int seg = 14) { var p = new (float, float)[8]; for (int i = 0; i < 8; i++) { float g = Mathf.PI * (i / 7f - .5f); p[i] = (Mathf.Sin(g) * r * tall, i == 0 || i == 7 ? 0 : Mathf.Cos(g) * r); } Arc(k, c, flat, 0, 360, seg, false, p); }
        public void Limb(Col k, Vector3 a, Vector3 b, float ra, float rb, int seg = 12) { float l = (b - a).magnitude; Turn(a, Quaternion.LookRotation(b - a, Mathf.Abs((b - a).normalized.y) > .95f ? Vector3.forward : Vector3.up), k, seg, 1, (0, 0), (0, ra * .8f), (ra * .18f, ra), (l - rb * .18f, rb), (l, rb * .8f), (l, 0)); }
        public void Wire(Col k, Vector3[] p, float r) { for (int i = 0; i < p.Length - 1; i++) Turn(p[i], Quaternion.LookRotation(p[i + 1] - p[i], Vector3.right), k, 7, 1, (-r * .3f, r), ((p[i + 1] - p[i]).magnitude + r * .3f, r)); }
        public static int Tris;
    }

    const float RI = .0238f, Base = .0085f, Wall = GH - Base - .0025f; // the inside of the glass
    static void BuildMeshes()
    {
        Paint("Liquor_Colours.png", 16, (u, v) => Cols[Mathf.Min(Cols.Length - 1, (int)(u * 16))], false); Mat("Liquor_Table", .30f, 0, .10f); Mat("Liquor_Plastic", .62f, 0, .30f); { var dm = Mat("Liquor_Drink", .45f, 0, .22f); dm.SetFloat("_GlossyReflections", 0); dm.EnableKeyword("_GLOSSYREFLECTIONS_OFF"); }
        var gm = new Material(Shader.Find("Standard")) { name = "Liquor_Glass" }; gm.SetFloat("_Mode", 3); gm.SetInt("_SrcBlend", 1); gm.SetInt("_DstBlend", 10); gm.SetInt("_ZWrite", 0); gm.DisableKeyword("_ALPHATEST_ON"); gm.DisableKeyword("_ALPHABLEND_ON"); gm.EnableKeyword("_ALPHAPREMULTIPLY_ON"); gm.SetOverrideTag("RenderType", "Transparent"); gm.renderQueue = 3000; gm.color = new Color(.92f, .96f, .98f, .06f); gm.SetFloat("_Glossiness", .86f); gm.SetFloat("_GlossyReflections", 0); gm.EnableKeyword("_GLOSSYREFLECTIONS_OFF"); gm.SetFloat("_Metallic", 0); gm.EnableKeyword("_EMISSION"); gm.SetColor("_EmissionColor", new Color(.012f, .013f, .014f)); Save(gm, "Liquor_Glass.mat");
        Mb.Tris = 0; var id = Quaternion.identity; var o = Vector3.zero; float h = GH / 2;
        // breathalyzer: white box with cut corners, black mouthpiece on top, dark window with a reading on the front
        var b = new Mb(); b.Bar(o, new Vector3(DW, DH, DD - .0012f), .0045f, Col.White); b.Bar(o, new Vector3(DW - .0014f, DH - .0014f, DD), .0045f, Col.White); b.Bar(o, new Vector3(DW + .0002f, DH + .0002f, .0005f), .0046f, Col.Shade);
        b.Bar(new Vector3(0, DH + .0022f, 0), new Vector3(.0062f, .0030f, .0050f), .0014f, Col.Black); b.Bar(new Vector3(0, DH + DM * .5f + .002f, 0), new Vector3(.0042f, DM * .5f - .002f, .0032f), .0012f, Col.Black); b.Bar(new Vector3(DW, .0085f, 0), new Vector3(.0012f, .0050f, .0036f), .0006f, Col.Black);
        b.Bar(new Vector3(0, .0058f, DD), new Vector3(.0160f, .0088f, .0004f), .0012f, Col.Black); b.Bar(new Vector3(0, .0058f, DD + .0003f), new Vector3(.0122f, .0062f, .0004f), .0004f, Col.Lcd); b.Bar(new Vector3(.006f, -.0125f, DD), new Vector3(.0070f, .0007f, .0003f), .0001f, Col.Shade); b.Bar(new Vector3(.002f, -.0150f, DD), new Vector3(.0030f, .0005f, .0003f), .0001f, Col.Shade);
        for (int k = 0; k < 3; k++) { float x = new[] { .0078f, -.0006f, -.0078f }[k]; foreach (float sx in new[] { -1f, 1f }) foreach (float sy in new[] { -1f, 1f }) b.Bar(new Vector3(x + sx * .0022f, .0058f + sy * .0021f, DD + .0007f), new Vector3(.00055f, .0018f, .0002f), .0001f, Col.Digit); foreach (float sy in new[] { -1f, 1f }) b.Bar(new Vector3(x, .0058f + sy * .0043f, DD + .0007f), new Vector3(.0018f, .00055f, .0002f), .0001f, Col.Digit); } b.Bar(new Vector3(.0037f, .0016f, DD + .0007f), new Vector3(.0006f, .0006f, .0002f), .0001f, Col.Digit); b.SaveTo("Liquor_Breathalyzer.asset");
        // tumbler: short, straight and heavy at the bottom
        var g = new Mb(); g.Arc(Col.White, o, 1, 0, 360, 36, false, (-h, GR * .86f), (-h + .0022f, GR * .93f), (h - .0012f, GR), (h, GR - .0008f)); g.Arc(Col.White, o, 1, 0, 360, 36, true, (-h + Base, GR * .87f), (h, GR - .0014f)); g.Poly(Col.White, Vector3.down, Enumerable.Range(0, 36).Select(i => new Vector3(Mathf.Sin(i * Mathf.PI / 18) * GR * .86f, -h, Mathf.Cos(i * Mathf.PI / 18) * GR * .86f)).ToArray()); g.Arc(Col.White, o, 1, 0, 360, 36, false, (h, GR - .0014f), (h + .0003f, GR - .0010f), (h, GR - .0006f)); for (int i = 0; i < 12; i++) { var q = Quaternion.Euler(0, i * 30, 0); g.Bar(q * new Vector3(0, -h + .0085f, GR * .955f), new Vector3(.0030f, .0060f, .0009f), .0006f, Col.White, q); } g.SaveTo("Liquor_Tumbler.asset");
        // folding camp table: slatted wooden top on crossed mint-green legs
        var t = new Mb(); var along = Quaternion.Euler(0, 90, 0); for (int i = 0; i < 5; i++) t.Bar(new Vector3(0, TableY - .007f, (i - 2) * TD * .4f), new Vector3(TD * .2f - .0022f, .007f, TW), .0022f, i % 2 == 0 ? Col.Wood : Col.WoodDark, along); foreach (float sx in new[] { -1f, 1f }) { t.Bar(new Vector3(sx * TW * .80f, TableY - .021f, 0), new Vector3(.009f, .007f, TD * .94f), .002f, Col.Mint); foreach (float sz in new[] { -1f, 1f }) t.Limb(Col.Mint, new Vector3(sx * (TW * .80f + sz * .007f), TableY - .024f, sz * TD * .80f), new Vector3(sx * (TW * .80f + sz * .007f), .006f, -sz * TD * .95f), .0065f, .0065f, 10); }
        foreach (float sz in new[] { -1f, 1f }) t.Limb(Col.Mint, new Vector3(-TW * .86f, .012f, sz * TD * .93f), new Vector3(TW * .86f, .012f, sz * TD * .93f), .0055f, .0055f, 10); t.Limb(Col.Steel, new Vector3(-TW * .86f, TableY * .505f, 0), new Vector3(TW * .86f, TableY * .505f, 0), .0040f, .0040f, 10); t.SaveTo("Liquor_CampTable.asset");
        BuildDrink(); AssetDatabase.SaveAssets(); Log("prop triangles " + Mb.Tris);
    }
    // the drink and its ice, with one shape per moment of the drinking so the surface is right at every tilt
    static void BuildDrink()
    {
        const int R = 5, G = 28; float y0 = -GH / 2 + Base + .0004f; var ring = new List<Vector2> { Vector2.zero }; for (int r = 1; r <= R; r++) for (int i = 0; i < G; i++) { float a = i * Mathf.PI * 2 / G; ring.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (RI * r / R)); }
        var test = new List<Vector2>(); for (int x = -9; x <= 9; x++) for (int z = -9; z <= 9; z++) if (x * x + z * z <= 81) test.Add(new Vector2(x, z) * (RI / 9.2f));
        var ice = new[] { (new Vector2(.0085f, .004f), Quaternion.Euler(12, 25, 8), .0078f), (new Vector2(-.0075f, .0065f), Quaternion.Euler(-10, 58, 14), .0072f), (new Vector2(-.001f, -.0105f), Quaternion.Euler(8, 10, -16), .0070f) }; var cube = new Mb(); cube.Bar(Vector3.zero, Vector3.one, .25f, Col.Ice);
        Func<Vector3, float, (List<Vector3> v, List<Vector3> n)> at = (nn, fill) =>
        {
            var g = new Vector2(-nn.x / nn.y, -nn.z / nn.y); Func<float, Vector2, float> hh = (c, p) => Mathf.Clamp(c + Vector2.Dot(g, p), 0, Wall); float lo = -2 * Wall, hi = 3 * Wall; for (int k = 0; k < 30; k++) { float c = (lo + hi) / 2, vol = test.Average(p => hh(c, p)); if (vol < fill * Wall) lo = c; else hi = c; } float lev = (lo + hi) / 2;
            var v = new List<Vector3>(); var n = new List<Vector3>(); foreach (var p in ring) { v.Add(new Vector3(p.x, y0 + hh(lev, p), p.y)); n.Add(nn); }
            for (int e = 0; e < 2; e++) for (int i = 0; i < G; i++) { var p = ring[1 + (R - 1) * G + i]; v.Add(new Vector3(p.x, e == 0 ? y0 + hh(lev, p) : y0, p.y)); n.Add(new Vector3(p.x, 0, p.y).normalized); }
            v.Add(new Vector3(0, y0, 0)); n.Add(Vector3.down); for (int i = 0; i < G; i++) { var p = ring[1 + (R - 1) * G + i]; v.Add(new Vector3(p.x, y0, p.y)); n.Add(Vector3.down); }
            var lean = Quaternion.FromToRotation(Vector3.up, nn); float slide = Mathf.Clamp01(1 - nn.y); var down = g.sqrMagnitude > 1e-6f ? g.normalized : Vector2.zero; foreach (var (p0, q, sz) in ice) { var p = Vector2.ClampMagnitude(p0 + down * slide * .014f, RI - .0095f); float y = Mathf.Clamp(hh(lev, p) - .0010f, sz, Wall - sz * .4f); for (int i = 0; i < cube.V.Count; i++) { v.Add(new Vector3(p.x, y0 + y, p.y) + lean * (q * (cube.V[i] * sz))); n.Add(lean * (q * cube.N[i])); } }
            return (v, n);
        };
        var b = at(Vector3.up, Full); int NV = b.v.Count, S0 = ring.Count, B0 = S0 + 2 * G, I0 = B0 + 1 + G; var mb = new Mb(); mb.V = b.v; mb.N = b.n; for (int i = 0; i < NV; i++) mb.U.Add(new Vector2(((int)(i < I0 ? Col.Cola : Col.Ice) + .5f) / 16f, .5f));
        for (int i = 0; i < G; i++) { int j = (i + 1) % G; mb.Tri(0, 1 + i, 1 + j); for (int r = 1; r < R; r++) { int a = 1 + (r - 1) * G; mb.Tri(a + i, a + j, a + G + i); mb.Tri(a + j, a + G + j, a + G + i); } mb.Tri(S0 + i, S0 + j, S0 + G + i); mb.Tri(S0 + j, S0 + G + j, S0 + G + i); mb.Tri(B0, B0 + 1 + i, B0 + 1 + j); } for (int c = 0; c < ice.Length; c++) foreach (int k in cube.T) mb.T.Add(I0 + c * cube.V.Count + k);
        string mp = Gen + "Liquor_Drink.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(mp); bool fresh = !m; if (fresh) m = new Mesh { name = "Liquor_Drink" }; else { m.ClearBlendShapes(); m.Clear(); } m.SetVertices(mb.V); m.SetNormals(mb.N); m.SetUVs(0, mb.U); m.SetTriangles(mb.T, 0); m.RecalculateTangents(); m.boneWeights = Enumerable.Repeat(new BoneWeight { boneIndex0 = 0, weight0 = 1 }, NV).ToArray(); m.bindposes = new[] { Matrix4x4.identity };
        Action<string, float, (List<Vector3> v, List<Vector3> n)> shape = (name, w, q) => m.AddBlendShapeFrame(name, w, q.v.Select((x, i) => x - b.v[i]).ToArray(), q.n.Select((x, i) => x - b.n[i]).ToArray(), null);
        for (int k = 0; k < Slosh.Count; k++) shape("Sip", 100f * (k + 1) / Slosh.Count, at(Slosh[k].n, Slosh[k].fill)); shape("Low", 100, at(Vector3.up, Left)); m.bounds = new Bounds(Vector3.zero, Vector3.one * .07f); if (fresh) AssetDatabase.CreateAsset(m, mp); else EditorUtility.SetDirty(m); Mb.Tris += mb.T.Count / 3;
    }
    static Texture2D Paint(string file, int size, Func<float, float, Color> f, bool alpha)
    {
        var px = new Texture2D(size, size, TextureFormat.RGBA32, false); for (int x = 0; x < size; x++) for (int y = 0; y < size; y++) px.SetPixel(x, y, f((x + .5f) / size, (y + .5f) / size)); px.Apply(); File.WriteAllBytes(Gen + file, px.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(px); AssetDatabase.ImportAsset(Gen + file, ImportAssetOptions.ForceSynchronousImport);
        var ti = (TextureImporter)AssetImporter.GetAtPath(Gen + file); ti.alphaIsTransparency = alpha; ti.wrapMode = TextureWrapMode.Clamp; ti.filterMode = alpha ? FilterMode.Bilinear : FilterMode.Point; ti.mipmapEnabled = alpha; ti.streamingMipmaps = alpha; ti.textureCompression = alpha ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed; ti.maxTextureSize = 256; ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + file);
    }
    static Material Mat(string name, float gloss, float metal, float glow) { var tx = AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "Liquor_Colours.png"); var m = new Material(Shader.Find("Standard")) { name = name }; m.mainTexture = tx; m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metal); m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", tx); m.SetColor("_EmissionColor", Color.white * glow); return Save(m, name + ".mat"); }


    static GameObject BuildPrefab(AnimationClip body)
    {
        var au = (AudioImporter)AssetImporter.GetAtPath(Dir + "Liquor_Audio.ogg"); au.loadInBackground = true; au.forceToMono = true; var ss = au.defaultSampleSettings; ss.loadType = AudioClipLoadType.CompressedInMemory; ss.compressionFormat = AudioCompressionFormat.Vorbis; ss.quality = .5f; au.defaultSampleSettings = ss; au.SaveAndReimport();
        float len = body.length; BuildMeshes();

        var act = NewController("Liquor_Action.controller"); var ls = act.layers; ls[0].name = "Liquor Body"; ls[0].defaultWeight = 1; act.layers = ls; var sm = act.layers[0].stateMachine; sm.name = "Liquor Body"; var empty = Save(new AnimationClip { name = "Liquor_Empty" }, "Liquor_Empty.anim");
        var idle = sm.AddState("Idle"); var wait = sm.AddState("Wait"); var play = sm.AddState("Liquor"); var back = sm.AddState("Restore"); var give = sm.AddState("Give way"); idle.motion = back.motion = give.motion = empty; wait.motion = Wait(); play.motion = body; foreach (var s in new[] { idle, wait, play, back, give }) s.writeDefaultValues = false; sm.defaultState = idle;
        Track(play, true); Track(back, false); Start(idle, wait, play); Go(play, back, false, .3f); var e = back.AddTransition(idle); e.hasExitTime = true; e.exitTime = 0; e.hasFixedDuration = true; e.duration = .1f;
        Other(play, give, .15f); Go(give, idle, false, 0); // another toggle was pressed: let go without resetting anything it has just taken over

        var fx = NewController("Liquor_FX.controller"); var l0 = fx.layers; l0[0].name = "Liquor Audio"; l0[0].defaultWeight = 1; fx.layers = l0; fx.AddLayer("Liquor Only One"); l0 = fx.layers; l0[1].defaultWeight = 1; fx.layers = l0;
        
        // one timeline for everything that has to stay in step: the sound, each can, and the pour
        var tl = new List<(string, float[], float[])> { ("Audio", new[] { 0f, len - .05f, len }, new[] { 1f, 0f, 0f }), ("Table", new[] { 0f, len }, new[] { 1f, 1f }), ("GlassTable", new[] { 0f, Take, Put, len }, new[] { 1f, 0f, 1f, 1f }), ("GlassHand", new[] { 0f, Take, Put, len }, new[] { 0f, 1f, 0f, 0f }), ("DeviceLeft", new[] { 0f, Out, Pass1, Pass2, In, len }, new[] { 0f, 1f, 0f, 1f, 0f, 0f }), ("DeviceRight", new[] { 0f, Pass1, Pass2, len }, new[] { 0f, 1f, 0f, 0f }) };
        var pOn = Active("Liquor_PropsOn", len, tl.ToArray()); var pOff = Active("Liquor_PropsOff", 0, tl.Select(x => (x.Item1, new[] { 0f, 1 / 60f }, new[] { 0f, 0f })).ToArray()); int pk = 0;
        foreach (var q in Motions) { var cv = Reduce(q.t, q.v, q.prop.Contains("Pos") ? .0005f : .004f, len); pk += cv.length; AnimationUtility.SetEditorCurve(pOn, EditorCurveBinding.FloatCurve(q.path, typeof(Transform), q.prop), cv); AnimationUtility.SetEditorCurve(pOff, EditorCurveBinding.FloatCurve(q.path, typeof(Transform), q.prop), AnimationCurve.Constant(0, 1 / 60f, q.prop.EndsWith("Rotation.w") || q.prop.Contains("Scale") ? 1 : 0)); }
        Func<(float, float)[], AnimationCurve> line = k => { var c = new AnimationCurve(k.Select(x => new Keyframe(x.Item1, x.Item2)).ToArray()); for (int i = 0; i < c.length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Linear); } return c; };
        AnimationUtility.SetEditorCurve(pOn, EditorCurveBinding.FloatCurve("GlassHand/Model/Drink", typeof(SkinnedMeshRenderer), "blendShape.Sip"), line(new[] { (0f, 0f), (Take, 0f), (Put, 100f), (len, 100f) })); AnimationUtility.SetEditorCurve(pOff, EditorCurveBinding.FloatCurve("GlassHand/Model/Drink", typeof(SkinnedMeshRenderer), "blendShape.Sip"), AnimationCurve.Constant(0, 1 / 60f, 0));
        AnimationUtility.SetEditorCurve(pOn, EditorCurveBinding.FloatCurve("GlassTable/Drink", typeof(SkinnedMeshRenderer), "blendShape.Low"), line(new[] { (0f, 0f), (Take, 0f), (Take + .1f, 100f), (Put + .35f, 100f), (len - .3f, 0f), (len, 0f) })); AnimationUtility.SetEditorCurve(pOff, EditorCurveBinding.FloatCurve("GlassTable/Drink", typeof(SkinnedMeshRenderer), "blendShape.Low"), AnimationCurve.Constant(0, 1 / 60f, 0)); Log("prop keys " + pk);
        var st = AnimationUtility.GetAnimationClipSettings(pOn); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(pOn, st);
        var pairs = new[] { (pOff, pOn) };
        for (int i = 0; i < 1; i++)
        {
            var m = fx.layers[i].stateMachine; var off = m.AddState("Off"); var w = m.AddState("Wait"); var on = m.AddState("On"); off.motion = Save(pairs[i].Item1, pairs[i].Item1.name + ".anim"); on.motion = Save(pairs[i].Item2, pairs[i].Item2.name + ".anim"); w.motion = Wait(); foreach (var s in new[] { off, w, on }) s.writeDefaultValues = false; m.defaultState = off; Start(off, w, on); Go(on, off, false, 0); Other(on, off, 0);
        }
        // whichever toggle is pressed last wins: switching this one on switches the others off, and the other way round
        var g = fx.layers[1].stateMachine; var none = g.AddState("None"); var mine = g.AddState("Liquor on"); var hold = g.AddState("Liquor playing"); var theirs = g.AddState("Another on"); foreach (var s in new[] { none, mine, hold, theirs }) { s.motion = empty; s.writeDefaultValues = false; } g.defaultState = none; Switch(mine, Others); Switch(theirs, Param);
        Go(none, mine, true, 0); var h = mine.AddTransition(hold); h.hasExitTime = false; h.duration = 0; foreach (var o in Others) h.AddCondition(AnimatorConditionMode.IfNot, 0, o); Go(mine, none, false, 0); Other(hold, theirs, 0); Go(hold, none, false, 0); Go(theirs, none, false, 0);
        EditorUtility.SetDirty(act); EditorUtility.SetDirty(fx);

        var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>(); menu.name = "Liquor_Menu"; menu.controls = new List<VRCExpressionsMenu.Control> { new VRCExpressionsMenu.Control { name = "The Liquor", type = VRCExpressionsMenu.Control.ControlType.Toggle, parameter = new VRCExpressionsMenu.Control.Parameter { name = Param }, value = 1 } }; Save(menu, "Liquor_Menu.asset");
        AssetDatabase.SaveAssets(); foreach (var f in new[] { "Liquor_FX.controller", "Liquor_Action.controller", "Liquor_Menu.asset" }) AssetDatabase.ImportAsset(Gen + f, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var root = new GameObject(PrefabName);
        try
        {
            Func<string, Transform, Vector3, Quaternion, string, GameObject> prop = (n, parent, p, q, mat) => { var o = mat == null ? new GameObject(n) : new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); o.transform.SetParent(parent, false); o.transform.localPosition = p; o.transform.localRotation = q; if (mat != null) { o.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Gen + "Liquor_" + n + ".asset"); o.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Gen + mat + ".mat"); } return o; };
            var id = Quaternion.identity; Action<Transform> glass = p => { var tu = prop("Tumbler", p, Vector3.zero, id, "Liquor_Glass"); tu.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var dr = prop("Drink", p, Vector3.zero, id, null); var sk = dr.AddComponent<SkinnedMeshRenderer>(); sk.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Gen + "Liquor_Drink.asset"); sk.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Gen + "Liquor_Drink.mat"); sk.bones = new[] { dr.transform }; sk.rootBone = dr.transform; sk.localBounds = new Bounds(Vector3.zero, Vector3.one * .09f); };
            Action<GameObject, HumanBodyBones> hang = (o, b) => { var bp = o.AddComponent<ModularAvatarBoneProxy>(); bp.boneReference = b; bp.subPath = ""; bp.attachmentMode = BoneProxyAttachmentMode.AsChildKeepWorldPose; o.SetActive(false); };
            var ta = prop("Table", root.transform, Vector3.zero, id, null); prop("CampTable", ta.transform, TableAt, id, "Liquor_Table"); ta.SetActive(false);
            var gt = prop("GlassTable", root.transform, GlassSpot + Vector3.up * GH / 2, id, null); glass(gt.transform); gt.SetActive(false);
            var gh = prop("GlassHand", root.transform, HoldG.position, HoldG.rotation, null); glass(prop("Model", gh.transform, Vector3.zero, id, null).transform); hang(gh, HumanBodyBones.RightHand);
            for (int s = 0; s < 2; s++) { var o = prop(s == 0 ? "DeviceLeft" : "DeviceRight", root.transform, HoldD[s].position, HoldD[s].rotation, null); prop("Breathalyzer", prop("Model", o.transform, Vector3.zero, id, null).transform, Vector3.zero, id, "Liquor_Plastic"); hang(o, s == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); }
            var ao = new GameObject("Audio", typeof(AudioSource)); ao.transform.SetParent(root.transform, false); ao.transform.localPosition = new Vector3(0, .85f, 0); var src = ao.GetComponent<AudioSource>(); src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + "Liquor_Audio.ogg"); src.playOnAwake = true; src.loop = false; src.volume = 1; src.spatialBlend = 0; src.priority = 0; src.bypassEffects = src.bypassListenerEffects = src.bypassReverbZones = true; src.dopplerLevel = 0; src.minDistance = 1.5f; src.maxDistance = 12; src.rolloffMode = AudioRolloffMode.Linear;
            ao.SetActive(false); // no VRC Spatial Audio Source on purpose: it made the sound quiet
            var pr = root.AddComponent<ModularAvatarParameters>(); pr.parameters = new List<ParameterConfig> { new ParameterConfig { nameOrPrefix = Param, syncType = ParameterSyncType.Bool, saved = false, defaultValue = 0 } };
            foreach (var (file, layer, mode) in new[] { ("Liquor_FX.controller", VRCAvatarDescriptor.AnimLayerType.FX, MergeAnimatorPathMode.Relative), ("Liquor_Action.controller", VRCAvatarDescriptor.AnimLayerType.Action, MergeAnimatorPathMode.Absolute), ("Liquor_Face.controller", VRCAvatarDescriptor.AnimLayerType.FX, MergeAnimatorPathMode.Absolute) })
            { var a = root.AddComponent<ModularAvatarMergeAnimator>(); a.animator = AssetDatabase.LoadAssetAtPath<AnimatorController>(Gen + file); a.layerType = layer; a.pathMode = mode; a.matchAvatarWriteDefaults = layer == VRCAvatarDescriptor.AnimLayerType.FX; a.deleteAttachedAnimator = false; }
            root.AddComponent<ModularAvatarMenuInstaller>().menuToAppend = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(Gen + "Liquor_Menu.asset"); return PrefabUtility.SaveAsPrefabAsset(root, Dir + "TheLiquor.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    // ---------------------------------------------------------------- check: run the real avatar build on a copy, flip the toggles, take still pictures
    [MenuItem("Tools/The Liquor/2 Test build and stills")]
    public static void Preview()
    {
        GameObject go = null, cam = null, lamp = null; var g = default(PlayableGraph);
        try
        {
            var src = FindAvatar(); go = UnityEngine.Object.Instantiate(src); go.name = "Liquor_PreviewCopy"; go.transform.SetPositionAndRotation(new Vector3(200, 0, 0), Quaternion.identity); go.SetActive(true); nadena.dev.ndmf.AvatarProcessor.ProcessAvatar(go);
            var ds = go.GetComponent<VRCAvatarDescriptor>(); var sb = new StringBuilder("TEST BUILD " + DateTime.Now + "\n"); sb.AppendLine("params: " + string.Join(", ", ds.expressionParameters.parameters.Where(p => p.name == Param || Others.Contains(p.name)).Select(p => p.name)) + "  synced bits " + ds.expressionParameters.CalcTotalCost() + "/256"); sb.AppendLine("menu: " + string.Join(" | ", ds.expressionsMenu.controls.Select(c => c.name + ":" + c.type + (c.name == "Animations" && c.subMenu ? " [" + string.Join(", ", c.subMenu.controls.Select(k => k.name)) + "]" : ""))));
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.forceMatrixRecalculationPerRender = true; r.updateWhenOffscreen = true; }
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null; var merged = ds.baseAnimationLayers.ToDictionary(l => l.type, l => l.animatorController); var all = go.GetComponentsInChildren<Transform>(true); Func<string, Transform> find = n => all.FirstOrDefault(x => x.name == n);
            var tg = PlayableGraph.Create("LqToggle"); tg.SetTimeUpdateMode(DirectorUpdateMode.Manual); var pA = AnimatorControllerPlayable.Create(tg, merged[VRCAvatarDescriptor.AnimLayerType.Action]); var pF = AnimatorControllerPlayable.Create(tg, merged[VRCAvatarDescriptor.AnimLayerType.FX]); var mix = AnimationLayerMixerPlayable.Create(tg, 2); tg.Connect(pA, 0, mix, 0); tg.Connect(pF, 0, mix, 1); mix.SetInputWeight(0, 1); mix.SetInputWeight(1, 1);
            var fxMask = new AvatarMask(); for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) fxMask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false); mix.SetLayerMaskFromAvatarMask(1, fxMask); AnimationPlayableOutput.Create(tg, "o", an).SetSourcePlayable(mix); tg.Play();
            string fp = FacePath(src, out var srcFace); var face = go.transform.Find(fp).GetComponent<SkinnedMeshRenderer>(); var hips = an.GetBoneTransform(HumanBodyBones.Hips); var mine = go.transform.Find(PrefabName); string[] show = { "Table", "GlassTable", "GlassHand", "DeviceLeft", "DeviceRight" };
            Func<string> diff = () => { int c = 0; for (int i = 0; i < srcFace.sharedMesh.blendShapeCount; i++) { int j = face.sharedMesh.GetBlendShapeIndex(srcFace.sharedMesh.GetBlendShapeName(i)); if (j >= 0 && Mathf.Abs(srcFace.GetBlendShapeWeight(i) - face.GetBlendShapeWeight(j)) > .6f) c++; } return c == 0 ? "face as the avatar" : c + " face shapes moved"; };
            Action<float> run = sec => { for (float x = 0; x < sec - .0001f; x += .02f) tg.Evaluate(Mathf.Min(.02f, sec - x)); }; Action<string, bool> set = (n, v) => { pA.SetBool(n, v); pF.SetBool(n, v); }; Func<string, string, bool> isOn = (r, n) => { var x = go.transform.Find(r + "/" + n); return x && x.gameObject.activeSelf; };
            Action<string> say = w => sb.AppendLine("  " + w + ": audio " + isOn(PrefabName, "Audio") + ", showing [" + string.Join(" ", show.Where(n => find(n) && find(n).gameObject.activeSelf)) + "], hips " + (hips.position.y - go.transform.position.y).ToString("F2") + ", " + diff() + ", Pepe board " + isOn("PepeSilvia", "Board") + ", air con " + isOn("AngoGablogian", "AirCon"));
            var clip0 = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Liquor_Body.anim"); float at = 0; Action<float> to = q => { run(q - at); at = q; }; run(.5f); say("off"); set(Param, true); foreach (float q in new[] { 1f, 12.8f, 15.5f, 22f, 46f, 50f, 55f, 58.2f, 59f }) { to(q); say(q + "s"); } to(clip0.length + 1); say("looped"); set(Param, false); run(1); say("off again");
            foreach (var o in Others) if (go.transform.Find(o)) { set(o, true); run(2); say(o + " on"); set(Param, true); run(.1f); set(o, false); run(1.5f); say("changed over to Liquor"); set(o, true); run(.1f); set(Param, false); run(1f); say("back to " + o); set(o, false); run(1.2f); say("all off"); } tg.Destroy();

            g = PlayableGraph.Create("LqPreview"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual); var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Liquor_Body.anim"); var pl = AnimationClipPlayable.Create(g, clip); pl.SetApplyFootIK(false); AnimationPlayableOutput.Create(g, "o", an).SetSourcePlayable(pl); g.Play();
            var fc = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Liquor_FaceOn.anim"); var fcv = AnimationUtility.GetCurveBindings(fc).Select(b => (face.sharedMesh.GetBlendShapeIndex(b.propertyName.Substring(11)), AnimationUtility.GetEditorCurve(fc, b))).Where(x => x.Item1 >= 0).ToArray(); var headT = an.GetBoneTransform(HumanBodyBones.Head); var headRest = Quaternion.Inverse(headT.rotation) * go.transform.rotation;
            var pc = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Liquor_PropsOn.anim"); var pcv = AnimationUtility.GetCurveBindings(pc).Where(b => b.path != "Audio").Select(b => { var parts = b.path.Split('/'); var x = find(parts[0]); for (int i = 1; i < parts.Length && x; i++) x = x.Find(parts[i]); return (x, b.propertyName, AnimationUtility.GetEditorCurve(pc, b)); }).ToArray(); sb.AppendLine("prop curves without a target: " + pcv.Count(x => !x.x) + "; props sit under: " + string.Join(", ", show.Select(n => n + " > " + (find(n) ? find(n).parent.name : "MISSING"))));
            var rots = new Dictionary<Transform, Quaternion>(); Action<float> props = t => { rots.Clear(); foreach (var q in pcv) { if (!q.x) continue; float v = q.Item3.Evaluate(t); if (q.propertyName == "m_IsActive") { q.x.gameObject.SetActive(v > .5f); continue; } if (q.propertyName.StartsWith("blendShape.")) { var sk = q.x.GetComponent<SkinnedMeshRenderer>(); int bi = sk.sharedMesh.GetBlendShapeIndex(q.propertyName.Substring(11)); if (bi < 0) sb.AppendLine("no drink shape " + q.propertyName); else sk.SetBlendShapeWeight(bi, v); continue; } var p = q.x.localPosition; var r = rots.TryGetValue(q.x, out var r0) ? r0 : new Quaternion(0, 0, 0, 0); int ax = "xyzw".IndexOf(q.propertyName[q.propertyName.Length - 1]); if (q.propertyName.Contains("Pos")) { p[ax] = v; q.x.localPosition = p; } else if (q.propertyName.Contains("Scale")) { var z = q.x.localScale; z[ax] = v; q.x.localScale = z; } else { r[ax] = v; rots[q.x] = r; } } foreach (var k in rots) k.Key.localRotation = k.Value.normalized; };
            Action<float> pose = t => { pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); foreach (var x in fcv) face.SetBlendShapeWeight(x.Item1, x.Item2.Evaluate(t)); props(t); };
            Func<string, Transform> mo = n => n == "GlassTable" ? find(n) : find(n).Find("Model"); foreach (var (t, a, b) in new[] { (Pass1, "DeviceLeft", "DeviceRight"), (Pass2, "DeviceRight", "DeviceLeft"), (Take, "GlassTable", "GlassHand"), (Put, "GlassHand", "GlassTable") }) { pose(t); sb.AppendLine("  " + a + " to " + b + " at " + t + "s: " + ((mo(a).position - mo(b).position).magnitude * 1000).ToString("F1") + " mm, tilt " + Vector3.Angle(mo(a).up, mo(b).up).ToString("F1") + ", turn " + Vector3.Angle(mo(a).forward, mo(b).forward).ToString("F1")); }
            { float low = 9, lt0 = 0, lo2 = 9, lt2 = 0; foreach (var hb in new[] { HumanBodyBones.RightHand, HumanBodyBones.LeftHand, HumanBodyBones.RightMiddleDistal, HumanBodyBones.LeftMiddleDistal }) for (float t = 0; t < clip.length; t += 1 / 30f) { pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); var q = an.GetBoneTransform(hb).position - go.transform.position - TableAt; if (Mathf.Abs(q.x) < TW + .02f && Mathf.Abs(q.z) < TD + .02f && q.y - TableY < low) { low = q.y - TableY; lt0 = t; } if ((t < Take - .5f || t > Put + .5f)) { var e = q + TableAt - GlassSpot; e.y = Mathf.Max(0, e.y - GH); if (e.magnitude < lo2) { lo2 = e.magnitude; lt2 = t; } } } sb.AppendLine("  lowest hand over the table: " + (low * 1000).ToString("F0") + " mm at " + lt0.ToString("F1") + "s; nearest to the waiting glass " + (lo2 * 1000).ToString("F0") + " mm at " + lt2.ToString("F1") + "s"); }
            // does anything go through the floor, or leave it when it should not?
            { var js = new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg }; foreach (var j in js) { float low = 9, at0 = 0, high = 0, far = 0, jump = 0, at1 = 0; Vector3 p0 = default, p1 = default; int k = 0; for (float t = 0; t < clip.length; t += 1 / 30f, k++) { pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); var q = an.GetBoneTransform(j).position - go.transform.position; if (q.y < low) { low = q.y; at0 = t; } high = Mathf.Max(high, q.y); far = Mathf.Max(far, new Vector2(q.x, q.z).magnitude); if (k > 1) { float ac = (q - 2 * p1 + p0).magnitude; if (ac > jump) { jump = ac; at1 = t; } } p0 = p1; p1 = q; } sb.AppendLine("  " + j + ": lowest " + low.ToString("F3") + " at " + at0.ToString("F1") + "s, highest " + high.ToString("F2") + ", reach " + far.ToString("F2") + ", sharpest " + (jump * 1000).ToString("F0") + " mm at " + at1.ToString("F1") + "s"); } }
            // how far a foot creeps while it should be planted, and how high it hovers
            { var mm = JsonUtility.FromJson<Motion>(File.ReadAllText(Dir + "liquor_motion.json")); int n = mm.data.Length / mm.stride; foreach (var (j, o) in new[] { (HumanBodyBones.RightFoot, 41), (HumanBodyBones.LeftFoot, 44) }) { float worst = 0, wt = 0, hi = 0, ht = 0, lo = 9, sum = 0; int c = 0; Vector3 p0 = default, st0 = default; bool was = false; for (int f = 0; f < n; f++) { float t = f / mm.fps; pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); var q = an.GetBoneTransform(j).position - go.transform.position; Func<int, int, float> dd = (ff, k) => mm.data[ff * mm.stride + k]; bool free = dd(f, 27) > .01f; bool dn = !free && dd(f, o + 1) < .004f && (f == 0 || Mathf.Abs(dd(f, o) - dd(f - 1, o)) + Mathf.Abs(dd(f, o + 2) - dd(f - 1, o + 2)) < .0005f); if (dn) { if (!was) st0 = q; var e = q - st0; e.y = 0; sum += e.magnitude; c++; if (e.magnitude > worst) { worst = e.magnitude; wt = t; } if (q.y > hi) { hi = q.y; ht = t; } lo = Mathf.Min(lo, q.y); } was = dn; p0 = q; } sb.AppendLine("  planted " + j + ": creeps mean " + (sum / c * 1000).ToString("F0") + " mm, worst " + (worst * 1000).ToString("F0") + " mm at " + wt.ToString("F1") + "s, ankle height " + lo.ToString("F3") + " to " + hi.ToString("F3") + " at " + ht.ToString("F1") + "s, down " + (100 * c / n) + "% of the time"); } }
            { Func<HumanBodyBones, Vector3> P = b => an.GetBoneTransform(b).position; int c = 0, tot = 0; float worst = 9, at2 = 0; var when = new List<string>(); for (float t = 0; t < clip.length; t += 1 / 30f) { pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); Vector3 lw = P(HumanBodyBones.LeftHand), rw = P(HumanBodyBones.RightHand), le = P(HumanBodyBones.LeftLowerArm), re = P(HumanBodyBones.RightLowerArm), ls = P(HumanBodyBones.LeftUpperArm), rs = P(HumanBodyBones.RightUpperArm); Vector3 lt = lw + (lw - le).normalized * .06f, rt0 = rw + (rw - re).normalized * .06f; float q = Mathf.Min(Gap(le, lt, re, rt0).magnitude, Mathf.Min(Gap(le, lt, rs, re).magnitude, Gap(ls, le, re, rt0).magnitude)); tot++; if (q < .050f) { c++; string w = t.ToString("F0"); if (when.Count == 0 || when.Last() != w) when.Add(w); } if (q < worst) { worst = q; at2 = t; } } sb.AppendLine("  arms closer than 50 mm in " + c + " of " + tot + " frames, closest " + (worst * 1000).ToString("F0") + " mm at " + at2.ToString("F1") + "s; seconds: " + string.Join(" ", when)); }
            lamp = new GameObject("l"); var li = lamp.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = .45f; lamp.transform.rotation = Quaternion.Euler(35, 200, 0); cam = new GameObject("c"); var c0 = cam.AddComponent<Camera>(); c0.clearFlags = CameraClearFlags.SolidColor; c0.backgroundColor = new Color(.42f, .3f, .27f); c0.nearClipPlane = .02f;
            const int W = 380, H = 380, K = 6; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; c0.targetTexture = rt; var words = File.ReadAllText(Dir + "preview_times.txt").Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries); int rows = (words.Length + K - 1) / K; var tex = new Texture2D(W * K, H * rows, TextureFormat.RGB24, false);
            for (int i = 0; i < words.Length; i++)
            {
                char mode = char.IsLetter(words[i][words[i].Length - 1]) ? words[i][words[i].Length - 1] : ' '; float t = float.Parse(words[i].TrimEnd('f', 'u', 's', 'b', 'l', 'k', 'h', 'c', 'r', 'p', 'w', 'o', 'a', 'q', 'd', 'g', 'e', 'x', 'i', 'j'), System.Globalization.CultureInfo.InvariantCulture); pose(t); var o = go.transform.position; Action<Vector3, Vector3, float> look = (from, atP, fov) => { cam.transform.position = o + from; cam.transform.LookAt(o + atP); c0.fieldOfView = fov; };
                if (mode == 'i' || mode == 'j') { var gp = an.GetBoneTransform(mode == 'i' ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position - o; look(gp + new Vector3(.02f, .06f, .62f), gp + Vector3.up * .03f, 28); } else if (mode == 'g') { var gp = find(t >= Take && t < Put ? "GlassHand" : "GlassTable").Find(t >= Take && t < Put ? "Model" : "Drink").position - o; look(gp + new Vector3(.10f, .10f, .42f), gp, 28); } else if (mode == 'e') { var gp = find(t >= Pass1 && t < Pass2 ? "DeviceRight" : "DeviceLeft").Find("Model").position - o; look(gp + new Vector3(.02f, .04f, .42f), gp, 28); } else if (mode == 'x') look(new Vector3(.85f, 1.0f, .75f), new Vector3(.06f, .95f, .05f), 30); else if (mode == 'c') { var hh = hips.position - o; hh.y = 0; look(hh + new Vector3(0, .95f, 2.0f), hh + new Vector3(0, .85f, 0), 32); } else if (mode == 'b') { var hh = hips.position - o; hh.y = 0; look(hh + new Vector3(1.9f, 1.1f, 1.9f), hh + new Vector3(0, .55f, 0), 34); } else if (mode == 'f') { var hq = headT.rotation * headRest; var hp0 = headT.position + hq * new Vector3(0, .06f, 0); cam.transform.position = hp0 + hq * new Vector3(.03f, -.02f, .8f); cam.transform.LookAt(hp0, Vector3.up); c0.fieldOfView = 18; }
                else if (mode == 'a') look(new Vector3(hips.position.x - o.x, .85f, 2.6f), new Vector3(hips.position.x - o.x, .82f, 0), 22); else if (mode == 'q') look(new Vector3(hips.position.x - o.x - 1.7f, 1.0f, 2.0f), new Vector3(hips.position.x - o.x, .82f, 0), 22); else if (mode == 'd') look(new Vector3(-2.6f, .8f, 0), new Vector3(0, .75f, 0), 22); else if (mode == 'w') look(new Vector3(1.6f, 1.3f, 7.5f), new Vector3(1.6f, .75f, 0), 34); else if (mode == 'o') { var hh = hips.position - o; hh.y = 0; look(hh + new Vector3(0, .85f, 3.4f), hh + new Vector3(0, .62f, 0), 31); } else if (mode == 's') look(new Vector3(-2.8f, .8f, .5f), new Vector3(0, .5f, 0), 30); else look(new Vector3(0, .75f, 3.4f), new Vector3(0, .62f, 0), 31);
                c0.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), i % K * W, (rows - 1 - i / K) * H); RenderTexture.active = null;
            }
            tex.Apply(); File.WriteAllBytes("TheLiquor_Preview/stills.jpg", tex.EncodeToJPG(88)); sb.AppendLine("PREVIEW OK"); Log(sb.ToString());
        }
        catch (Exception e) { Log("TEST FAILED " + e); throw; }
        finally { if (g.IsValid()) g.Destroy(); foreach (var o in new[] { go, cam, lamp }) if (o) UnityEngine.Object.DestroyImmediate(o); nadena.dev.ndmf.AvatarProcessor.CleanTemporaryAssets(); }
    }
}
