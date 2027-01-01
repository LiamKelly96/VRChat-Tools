// Builds the "Nobody Look" toggle: a courtroom performance followed from video, two giant fake hands, one of which flies off mid-point and has to be fetched, lip sync, face, synced audio, menu entry.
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

public static class NobodyLookBuilder
{
    const float RestX = .046f, RestY = .020f, RestZ = .088f; // where a resting wrist sits from the hip joint, as a share of his height
    const string Dir = "Assets/NobodyLook/", Gen = Dir + "Generated/", Param = "NobodyLook", AvatarName = "Chiffon_Animations", PrefabName = "NobodyLook";
    static readonly string[] Others = { "PepeSilvia", "AngoGablogian", "StartedBlasting", "TransporterOfGods", "WrongBasement", "BrainImplosion", "NapoleonDance" };
    [Serializable] class Motion { public float fps, length; public int stride; public float[] data; }
    static SkinnedMeshRenderer Face(GameObject go, VRCAvatarDescriptor src) { return go.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.sharedMesh == src.VisemeSkinnedMesh.sharedMesh && x.name == src.VisemeSkinnedMesh.name); }

    static GameObject FindAvatar()
    {
        var a = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>(true).FirstOrDefault(d => d.name == AvatarName);
        if (!a) throw new Exception("No avatar called " + AvatarName + " in the open scene.");
        return a.gameObject;
    }

    [MenuItem("Tools/Nobody Look/1 Build and add to avatar")]
    public static void Build()
    {
        try
        {
            var avatar = FindAvatar();
            if (!AssetDatabase.IsValidFolder("Assets/NobodyLook/Generated")) AssetDatabase.CreateFolder("Assets/NobodyLook", "Generated");
            var body = BuildBodyClip(avatar);
            BuildFace(avatar); BuildHand(); var track = HandTrack(avatar, AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_Body.anim")); var prefab = BuildPrefab(AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_Body.anim"), track);
            body = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_Body.anim");
            var old = avatar.transform.Find(PrefabName);
            if (old) Undo.DestroyObjectImmediate(old.gameObject);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, avatar.transform);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            Undo.RegisterCreatedObjectUndo(inst, "Add Nobody Look");
            // Unity can keep a stale in-memory prefab when it is overwritten, so set the links on the avatar's copy directly.
            foreach (var ma in inst.GetComponents<ModularAvatarMergeAnimator>())
            {
                string file = Gen + (ma.layerType != VRCAvatarDescriptor.AnimLayerType.FX ? "Look_Action.controller" : ma.pathMode == MergeAnimatorPathMode.Absolute ? "Look_Face.controller" : "Look_FX.controller"); var live = AssetDatabase.LoadAssetAtPath<AnimatorController>(file);
                Log("link " + ma.layerType + ": was " + (ma.animator ? "ok" : "empty") + ", file " + (live ? "ok" : "MISSING " + string.Join(",", AssetDatabase.LoadAllAssetsAtPath(file).Select(o => o ? o.GetType().Name : "null"))));
                ma.animator = live; EditorUtility.SetDirty(ma);
            }
            var mi = inst.GetComponent<ModularAvatarMenuInstaller>(); mi.menuToAppend = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(Gen + "Look_Menu.asset"); var group = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>("Assets/AnimationsMenu/Animations.asset"); if (group) mi.installTargetMenu = group; EditorUtility.SetDirty(mi);
            foreach (var ma in inst.GetComponents<ModularAvatarMergeAnimator>()) if (!(ma.animator is AnimatorController ac) || ac.layers.Length == 0 || ac.layers.Any(l => !l.stateMachine || l.stateMachine.states.Length == 0)) throw new Exception("controller link lost: " + ma.layerType + " null=" + !ma.animator + " type=" + (ma.animator ? ma.animator.GetType().Name + " layers " + ((AnimatorController)ma.animator).layers.Length : "-"));
            EditorSceneManager.MarkSceneDirty(avatar.scene); EditorSceneManager.SaveScene(avatar.scene);
            Log("BUILD OK " + DateTime.Now + "\nclip length " + body.length + " curves " + AnimationUtility.GetCurveBindings(body).Length);
        }
        catch (Exception e) { Log("BUILD FAILED " + e); throw; }
    }

    static void Log(string s) { Directory.CreateDirectory("NobodyLook_Preview"); File.AppendAllText("NobodyLook_Preview/log.txt", s + "\n"); Debug.Log("[Look] " + s); }

    class Bone { public Transform t; public Quaternion rest; public Vector3 pos; }
    static Quaternion Aim(Vector3 dir, Vector3 n) { return Quaternion.LookRotation(dir, n); }
    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    static readonly Dictionary<string, float[]> Relax = new Dictionary<string, float[]> { { "Thumb", new[] { .15f, .3f, .3f, -.1f } }, { "Index", new[] { .45f, .5f, .55f, -.35f } }, { "Middle", new[] { .33f, .38f, .45f, -.3f } }, { "Ring", new[] { .24f, .32f, .4f, -.35f } }, { "Little", new[] { .18f, .28f, .35f, -.4f } } },
        Open = new Dictionary<string, float[]> { { "Thumb", new[] { .45f, .5f, .5f, .2f } }, { "Index", new[] { .75f, .8f, .8f, -.05f } }, { "Middle", new[] { .68f, .75f, .8f, -.1f } }, { "Ring", new[] { .6f, .7f, .75f, -.1f } }, { "Little", new[] { .55f, .68f, .72f, .0f } } },
        Point = new Dictionary<string, float[]> { { "Thumb", new[] { 0f, .1f, .1f, -.1f } }, { "Index", new[] { .7f, .9f, .9f, -.1f } }, { "Middle", new[] { -.5f, -.7f, -.5f, -.3f } }, { "Ring", new[] { -.62f, -.78f, -.6f, -.3f } }, { "Little", new[] { -.66f, -.78f, -.6f, -.3f } } },
        Fist = new Dictionary<string, float[]> { { "Thumb", new[] { -.95f, -.5f, -.8f, -.9f } }, { "Index", new[] { -.65f, -.75f, -.6f, 0 } }, { "Middle", new[] { -.7f, -.8f, -.6f, 0 } }, { "Ring", new[] { -.7f, -.8f, -.6f, 0 } }, { "Little", new[] { -.7f, -.8f, -.6f, 0 } } },
        Round = new Dictionary<string, float[]> { { "Thumb", new[] { -.25f, .25f, .25f, -.55f } }, { "Index", new[] { .62f, .7f, .7f, -.7f } }, { "Middle", new[] { .62f, .7f, .7f, -.6f } }, { "Ring", new[] { .62f, .7f, .7f, -.6f } }, { "Little", new[] { .62f, .7f, .7f, -.7f } } }, // folded flat, to hide inside a giant hand
        Grip = new Dictionary<string, float[]> { { "Thumb", new[] { -.15f, .15f, .10f, .55f } }, { "Index", new[] { -.02f, -.12f, .02f, 0 } }, { "Middle", new[] { -.08f, -.16f, 0f, 0 } }, { "Ring", new[] { -.12f, -.18f, 0f, 0 } }, { "Little", new[] { -.16f, -.2f, -.02f, 0 } } };
    static int Part(string n) { return n.Contains("Spread") ? 3 : n.Contains(" 1 ") ? 0 : n.Contains(" 2 ") ? 1 : 2; }

    static AnimationClip BuildBodyClip(GameObject avatar)
    {
        var m = JsonUtility.FromJson<Motion>(File.ReadAllText(Dir + "look_motion.json"));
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
            const int YAW = 0, HIP = 11, PALMR = 13, PALML = 14, PTR = 16, FISTR = 17, FISTL = 18, BREATH = 19, RH = 20, RPITCH = 21, RYAW = 22, ROLL = 23, RX = 24, RZ = 25, FREE = 27, FOOT = 28, SIT = 34, OUT = 35, TOE = 36, PTL = 37, EXPL = 38, FLATR = 39, FLATL = 40, FR = 41, FL = 44, CROUCH = 47, FACER = 48, FACEL = 49, ELR = 50, ELL = 51, BX = 52, BZ = 53, FYR = 54, FYL = 55, REST = 56, KNEE = 57, DROOPR = 63, DROOPL = 64, HEELR = 65, HEELL = 66, CROLL = 67, SHR = 68, SHL = 69, WRAP = 70, HROLL = 71, HPIT = 72, HANDR = 73, HANDL = 80, HTILT = 87, GLOVER = 12, GLOVEL = 26, GRIPR = 15;
            Func<int, int, float> D = (f, c) => m.data[Mathf.Clamp(f, 0, N - 1) * m.stride + c];
            var footYaw = new float[2, N]; var lift = new float[2, N]; float[] cur = { D(0, HIP), D(0, HIP) }; int steps = 0;
            for (int s = 0; s < 2; s++) for (int f = 0; f < N; f++) { footYaw[s, f] = D(f, s == 0 ? FYL : FYR); lift[s, f] = D(f, (s == 0 ? FL : FR) + 1); }
            var autoY = new float[N];
            string[] tn0 = { "left hand", "right hand" }; var mus = new float[M][]; for (int i = 0; i < M; i++) mus[i] = new float[N];
            var rt = new float[7][]; for (int i = 0; i < 7; i++) rt[i] = new float[N]; Quaternion lastQ = Quaternion.identity;
            var time = new float[N]; var track = new Vector3[4, N]; var fingers = new float[2, 5]; var target = new Vector3[2]; var v = new Vector3[2]; 

            // in a fast spin the planted foot pivots with the body: never let a foot fall further behind the hips than a leg can twist
            for (int s = 0; s < 2; s++)
            {
                var fy = new Vector3[N]; for (int f = 0; f < N; f++) fy[f].x = D(f, HIP) + Mathf.Clamp(footYaw[s, f] - D(f, HIP), -32f, 32f); fy = Blur(fy, 1.6f); for (int f = 0; f < N; f++) footYaw[s, f] = fy[f].x;
            }
            var plan = new Vector3[2][]; plan[0] = new Vector3[N]; plan[1] = new Vector3[N]; var twist = new float[2]; var bend = new[] { new Vector3[N], new Vector3[N] }; var sh = new[] { new Vector3[N], new Vector3[N] }; var headAt = new Vector3[N];
            var wrists = new[] { new Wrist(N), new Wrist(N) }; var calm = new float[2][];
            for (int pass = 0; pass < 3; pass++)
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
                for (int s = 0; s < 2; s++) { target[s] = axisB + qT * plan[s][f]; if (pass == 2) { float q0t = f / m.fps, q0s = s * 2.7f + 1.1f; target[s] += qT * new Vector3(.62f * Mathf.Sin(q0t * 2.1f + q0s) + .38f * Mathf.Sin(q0t * 4.7f + q0s * 2), .75f * Mathf.Sin(q0t * 1.6f + q0s * 3) + .4f * Mathf.Sin(q0t * 3.9f + q0s), .8f * Mathf.Sin(q0t * 1.8f + q0s * 1.7f)) * (.0105f * H * calm[s][f]); } }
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
                    { float re = S(d(REST)); if (re > .001f) aim((Vector3.down + qF * new Vector3(-sg * .03f, 0, .06f)).normalized, qF * new Vector3(-sg * .62f, 0, -.78f).normalized, re, 80); } { int ho = s == 0 ? HANDL : HANDR; float hw = S(d(ho + 6)); if (hw > .01f) { var hd0 = Ri * new Vector3(d(ho), d(ho + 1), d(ho + 2)); var hn = Ri * new Vector3(d(ho + 3), d(ho + 4), d(ho + 5)); hn = Vector3.ProjectOnPlane(hn, hd0.normalized); if (hd0.magnitude > .15f && hn.magnitude > .1f) { hd0.Normalize(); hn.Normalize(); hd.t.rotation = Quaternion.FromToRotation(fd, (fd - vel * (1 - hw)).normalized) * lo.t.rotation * Quaternion.Inverse(lo.rest) * hd.rest; aim(hd0, hn, hw, 180); } } } { float wr0 = S(d(WRAP)); if (wr0 > .01f) aim(qT * new Vector3(-sg * .86f, -.12f, -.50f).normalized, qT * new Vector3(-sg * .45f, 0, -.90f).normalized, wr0, 85); } { float dr = d(s == 0 ? DROOPL : DROOPR); if (Mathf.Abs(dr) > .01f) aim(qT * new Vector3(sg * (dr > 0 ? 1 : -1), dr > 0 ? -.22f : -.35f, .12f).normalized, qT * Vector3.down, S(Mathf.Abs(dr)), 78); } if (fc > .001f) aim(new Vector3(sg * .12f, 1, 0), face, fc, 75); float pt = d(s == 0 ? PTL : PTR);
                    {
                        var wz = wrists[s]; var L0 = lo0 * Quaternion.Inverse(lo.rest);
                        if (pass == 1) { wz.q[f] = Quaternion.Inverse(L0) * hd.t.rotation * Quaternion.Inverse(hd.rest); wz.frame[f] = L0; wz.pos[f] = hd.t.position - axisB; wz.keep[f] = Mathf.Clamp01(1.4f * Mathf.Max(d(s == 0 ? GLOVEL : GLOVER), s == 1 ? d(GRIPR) : 0f)); wz.posed[f] = S(d((s == 0 ? HANDL : HANDR) + 6)); }
                        else { lo.t.rotation = Quaternion.AngleAxis(wz.turn[f], fd) * lo0; hd.t.rotation = lo.t.rotation * Quaternion.Inverse(lo.rest) * wz.bend[f] * hd.rest; }
                    }
                    fingers[s, 0] = Mathf.Max(palm * .9f, S((v[s].magnitude - .78f) / .15f) * S((v[s].y + .3f) / .4f) * .6f); fingers[s, 1] = pt; fingers[s, 0] = Mathf.Max(fingers[s, 0], Mathf.Max(d(s == 0 ? FLATL : FLATR), fc)); fingers[s, 2] = d(s == 0 ? FISTL : FISTR) * (1 - pt); fingers[s, 3] = d(s == 0 ? GLOVEL : GLOVER); if (s == 1) fingers[s, 2] = Mathf.Max(fingers[s, 2], .62f * d(GRIPR)); track[s, f] = hd.t.position; track[2 + s, f] = lo.t.position; if (pass == 1) { float held0 = wrists[s].keep[f]; for (int k = 1; k < fingers.GetLength(1); k++) held0 = Mathf.Max(held0, fingers[s, k]); wrists[s].loose[f] = (1 - Mathf.Clamp01(held0)); wrists[s].open[f] = fingers[s, 0]; }
                }
                hips.t.rotation = Rr * hips.t.rotation; hips.t.position = pw; // now lay it down, sit it up or throw it in the air
                hp.GetHumanPose(ref pose);
                for (int i = 0; i < 55; i++) mus[i][f] = pose.muscles[i];
                for (int i = 55; i < M; i++) { int s = names[i].StartsWith("Left") ? 0 : 1; var fn = names[i].Split(' ')[1]; int k = Part(names[i]); mus[i][f] = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(Relax[fn][k], Open[fn][k], fingers[s, 0]), Round[fn][k], fingers[s, 3]), Point[fn][k], fingers[s, 1]), Fist[fn][k], fingers[s, 2]); }
                var q0 = pose.bodyRotation; if (Quaternion.Dot(q0, lastQ) < 0) q0 = new Quaternion(-q0.x, -q0.y, -q0.z, -q0.w); lastQ = q0;
                rt[0][f] = pose.bodyPosition.x; rt[1][f] = pose.bodyPosition.y; rt[2][f] = pose.bodyPosition.z; rt[3][f] = q0.x; rt[4][f] = q0.y; rt[5][f] = q0.z; rt[6][f] = q0.w;
            }
            }
            LooseFingers(wrists, mus, names, m.fps);
            hp.Dispose();
            for (int i = 0; i < M; i++) for (int f = 0; f < N; f++) if (float.IsNaN(mus[i][f]) || float.IsInfinity(mus[i][f])) throw new Exception("bad value in " + names[i] + " at " + time[f]);
            // report the roughest moments, so jumps can be found without watching the whole thing
            string[] tn = { "left hand", "right hand", "left elbow", "right elbow" };
            for (int k = 0; k < 4; k++) { var acc = Enumerable.Range(1, N - 2).Select(f => (t: time[f], a: (track[k, f + 1] - 2 * track[k, f] + track[k, f - 1]).magnitude * m.fps * m.fps)).ToArray(); Log(tn[k] + " roughness mean " + acc.Average(x => x.a).ToString("F1") + " peaks " + string.Join(" ", acc.OrderByDescending(x => x.a).Take(60).GroupBy(x => Mathf.RoundToInt(x.t * 2)).Take(6).Select(x => x.First().t.ToString("F1") + "s=" + x.First().a.ToString("F0")))); }

            var clip = new AnimationClip { name = "Look_Body", frameRate = 60 }; int keys = 0;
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
            return Save(clip, "Look_Body.anim");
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
        int n = w[0].q.Length; string[] fn = { "Thumb", "Index", "Middle", "Ring", "Little" }; float[] late = { .01f, .0f, .02f, .04f, .06f }, less = { .10f, .13f, .24f, .33f, .36f };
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
        var F = JsonUtility.FromJson<FaceData>(File.ReadAllText(Dir + "look_face.json")); F = WithoutVisemes(F); string path = FacePath(avatar, out var f); var m = f.sharedMesh; var talk = new HashSet<string>(avatar.GetComponent<VRCAvatarDescriptor>().VisemeBlendShapes ?? new string[0]); int n = F.rows; float len = F.length; var time = new float[n]; for (int i = 0; i < n; i++) time[i] = i / F.fps;
        var on = new AnimationClip { name = "Look_FaceOn", frameRate = 60 }; var reset = new AnimationClip { name = "Look_FaceReset", frameRate = 60 }; var used = new HashSet<string>(); int keys = 0;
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
        var st = AnimationUtility.GetAnimationClipSettings(on); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(on, st); on = Save(on, "Look_FaceOn.anim"); reset = Save(reset, "Look_FaceReset.anim"); var none = Save(new AnimationClip { name = "Look_Empty" }, "Look_Empty.anim");
        var c0 = NewController("Look_Face.controller"); var l = c0.layers; l[0].name = "Look Face"; l[0].defaultWeight = 1; c0.layers = l; var sm = c0.layers[0].stateMachine; sm.name = "Look Face";
        // Off writes nothing at all, so the avatar's own expressions work as usual. Reset puts every borrowed slider back first.
        var sOff = sm.AddState("Off"); var sOn = sm.AddState("On"); var sBack = sm.AddState("Reset"); sOff.motion = none; sOn.motion = on; sBack.motion = reset; foreach (var x in new[] { sOff, sOn, sBack }) x.writeDefaultValues = false; sm.defaultState = sOff;
        var wait = sm.AddState("Wait"); wait.motion = Wait(); wait.writeDefaultValues = false; Start(sOff, wait, sOn); Go(sOn, sBack, false, .15f); Other(sOn, sBack, .1f);
        var e = sBack.AddTransition(sOff); e.hasExitTime = true; e.exitTime = 1; e.hasFixedDuration = true; e.duration = .05f;
        EditorUtility.SetDirty(c0); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(Gen + "Look_Face.controller", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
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
    static AnimationClip Wait() { return Save(Active("Look_Wait", 0, ("nothing", new[] { 0f, .6f }, new[] { 0f, 0f })), "Look_Wait.anim"); }
    static void Start(AnimatorState off, AnimatorState wait, AnimatorState on)
    {
        var a = Go(off, on, true, 0); foreach (var o in Others) a.AddCondition(AnimatorConditionMode.IfNot, 0, o); foreach (var o in Others) { var b = Go(off, wait, true, 0); b.AddCondition(AnimatorConditionMode.If, 0, o); }
        Go(wait, off, false, 0); var c = wait.AddTransition(on); c.hasExitTime = true; c.exitTime = 1; c.hasFixedDuration = true; c.duration = 0;
    }
    static void Other(AnimatorState from, AnimatorState to, float dur) { foreach (var o in Others) { var t = from.AddTransition(to); t.hasExitTime = false; t.hasFixedDuration = true; t.duration = dur; t.AddCondition(AnimatorConditionMode.If, 0, o); } }
    static void Switch(AnimatorState s, params string[] names) { var d = s.AddStateMachineBehaviour<VRCAvatarParameterDriver>(); d.localOnly = true; d.parameters = names.Select(n => new VRC_AvatarParameterDriver.Parameter { type = VRC_AvatarParameterDriver.ChangeType.Set, name = n, value = 0 }).ToList(); }

    // ---------------------------------------------------------------- the giant hands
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

    static GameObject BuildPrefab(AnimationClip body, Track3 hands)
    {
        var au = (AudioImporter)AssetImporter.GetAtPath(Dir + "Look_Audio.ogg"); au.loadInBackground = true; au.forceToMono = true; var ss = au.defaultSampleSettings; ss.loadType = AudioClipLoadType.CompressedInMemory; ss.compressionFormat = AudioCompressionFormat.Vorbis; ss.quality = .5f; au.defaultSampleSettings = ss; au.SaveAndReimport();
        float len = body.length;

        var act = NewController("Look_Action.controller"); var ls = act.layers; ls[0].name = "Look Body"; ls[0].defaultWeight = 1; act.layers = ls; var sm = act.layers[0].stateMachine; sm.name = "Look Body"; var empty = Save(new AnimationClip { name = "Look_Empty" }, "Look_Empty.anim");
        var idle = sm.AddState("Idle"); var wait = sm.AddState("Wait"); var play = sm.AddState("Look"); var back = sm.AddState("Restore"); var give = sm.AddState("Give way"); idle.motion = back.motion = give.motion = empty; wait.motion = Wait(); play.motion = body; foreach (var s in new[] { idle, wait, play, back, give }) s.writeDefaultValues = false; sm.defaultState = idle;
        Track(play, true); Track(back, false); Start(idle, wait, play); Go(play, back, false, .3f); var e = back.AddTransition(idle); e.hasExitTime = true; e.exitTime = 0; e.hasFixedDuration = true; e.duration = .1f;
        Other(play, give, .15f); Go(give, idle, false, 0); // another toggle was pressed: let go without resetting anything it has just taken over

        var fx = NewController("Look_FX.controller"); var l0 = fx.layers; l0[0].name = "Look Audio"; l0[0].defaultWeight = 1; fx.layers = l0; fx.AddLayer("Look Only One"); l0 = fx.layers; l0[1].defaultWeight = 1; fx.layers = l0;
        
        // one timeline for everything that has to stay in step: the sound, each can, and the pour
        var tl = new List<(string, float[], float[])> { ("Audio", new[] { 0f, len - .05f, len }, new[] { 1f, 0f, 0f }), ("HandLeft", new[] { 0f, len }, new[] { 1f, 1f }), ("HandRight", new[] { 0f, Release, On1, len }, new[] { 1f, 0f, 1f, 1f }), ("HandFly", new[] { 0f, Release, Pick2, On0, On1, len }, new[] { 0f, 1f, 0f, 1f, 0f, 0f }), ("HandCarry", new[] { 0f, Pick2, On0, len }, new[] { 0f, 1f, 0f, 0f }) };
        var pOn = Active("Look_PropsOn", len, tl.ToArray()); var pOff = Active("Look_PropsOff", 0, tl.Select(x => (x.Item1, new[] { 0f, 1 / 60f }, new[] { 0f, 0f })).ToArray());
        foreach (var (n, f, tol) in new (string, Func<Place, float>, float)[] { ("m_LocalPosition.x", p => p.p.x, .0006f), ("m_LocalPosition.y", p => p.p.y, .0006f), ("m_LocalPosition.z", p => p.p.z, .0006f), ("m_LocalRotation.x", p => p.q.x, .0015f), ("m_LocalRotation.y", p => p.q.y, .0015f), ("m_LocalRotation.z", p => p.q.z, .0015f), ("m_LocalRotation.w", p => p.q.w, .0015f) }) AnimationUtility.SetEditorCurve(pOn, EditorCurveBinding.FloatCurve("HandFly", typeof(Transform), n), Reduce(hands.t, hands.fly.Select(f).ToArray(), tol, len + .001f));
        var st = AnimationUtility.GetAnimationClipSettings(pOn); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(pOn, st);
        var pairs = new[] { (pOff, pOn) };
        for (int i = 0; i < 1; i++)
        {
            var m = fx.layers[i].stateMachine; var off = m.AddState("Off"); var w = m.AddState("Wait"); var on = m.AddState("On"); off.motion = Save(pairs[i].Item1, pairs[i].Item1.name + ".anim"); on.motion = Save(pairs[i].Item2, pairs[i].Item2.name + ".anim"); w.motion = Wait(); foreach (var s in new[] { off, w, on }) s.writeDefaultValues = false; m.defaultState = off; Start(off, w, on); Go(on, off, false, 0); Other(on, off, 0);
        }
        // whichever toggle is pressed last wins: switching this one on switches the others off, and the other way round
        var g = fx.layers[1].stateMachine; var none = g.AddState("None"); var mine = g.AddState("Look on"); var hold = g.AddState("Look playing"); var theirs = g.AddState("Another on"); foreach (var s in new[] { none, mine, hold, theirs }) { s.motion = empty; s.writeDefaultValues = false; } g.defaultState = none; Switch(mine, Others); Switch(theirs, Param);
        Go(none, mine, true, 0); var h = mine.AddTransition(hold); h.hasExitTime = false; h.duration = 0; foreach (var o in Others) h.AddCondition(AnimatorConditionMode.IfNot, 0, o); Go(mine, none, false, 0); Other(hold, theirs, 0); Go(hold, none, false, 0); Go(theirs, none, false, 0);
        EditorUtility.SetDirty(act); EditorUtility.SetDirty(fx);

        var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>(); menu.name = "Look_Menu"; menu.controls = new List<VRCExpressionsMenu.Control> { new VRCExpressionsMenu.Control { name = "Nobody Look", type = VRCExpressionsMenu.Control.ControlType.Toggle, parameter = new VRCExpressionsMenu.Control.Parameter { name = Param }, value = 1 } }; Save(menu, "Look_Menu.asset");
        AssetDatabase.SaveAssets(); foreach (var f in new[] { "Look_FX.controller", "Look_Action.controller", "Look_Menu.asset" }) AssetDatabase.ImportAsset(Gen + f, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var root = new GameObject(PrefabName);
        try
        {
            foreach (var (n, w, mesh, bone) in new[] { ("HandLeft", hands.wornL, "Look_HandLeft.asset", HumanBodyBones.LeftHand), ("HandRight", hands.wornR, "Look_HandRight.asset", HumanBodyBones.RightHand), ("HandCarry", hands.carry, "Look_HandRight.asset", HumanBodyBones.RightHand), ("HandFly", hands.fly[0], "Look_HandRight.asset", HumanBodyBones.LastBone) })
            {
                var ho = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); ho.transform.SetParent(root.transform, false); ho.transform.localPosition = w.p; ho.transform.localRotation = w.q; ho.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Gen + mesh); ho.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Gen + "Look_Hand.mat");
                if (bone != HumanBodyBones.LastBone) { var bp = ho.AddComponent<ModularAvatarBoneProxy>(); bp.boneReference = bone; bp.subPath = ""; bp.attachmentMode = BoneProxyAttachmentMode.AsChildKeepWorldPose; } ho.SetActive(false);
            }
            var ao = new GameObject("Audio", typeof(AudioSource)); ao.transform.SetParent(root.transform, false); ao.transform.localPosition = new Vector3(0, .85f, 0); var src = ao.GetComponent<AudioSource>(); src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + "Look_Audio.ogg"); src.playOnAwake = true; src.loop = false; src.volume = 1; src.spatialBlend = 0; src.priority = 0; src.bypassEffects = src.bypassListenerEffects = src.bypassReverbZones = true; src.dopplerLevel = 0; src.minDistance = 1.5f; src.maxDistance = 12; src.rolloffMode = AudioRolloffMode.Linear;
            ao.SetActive(false); // no VRC Spatial Audio Source on purpose: it made the sound quiet
            var pr = root.AddComponent<ModularAvatarParameters>(); pr.parameters = new List<ParameterConfig> { new ParameterConfig { nameOrPrefix = Param, syncType = ParameterSyncType.Bool, saved = false, defaultValue = 0 } };
            foreach (var (file, layer, mode) in new[] { ("Look_FX.controller", VRCAvatarDescriptor.AnimLayerType.FX, MergeAnimatorPathMode.Relative), ("Look_Action.controller", VRCAvatarDescriptor.AnimLayerType.Action, MergeAnimatorPathMode.Absolute), ("Look_Face.controller", VRCAvatarDescriptor.AnimLayerType.FX, MergeAnimatorPathMode.Absolute) })
            { var a = root.AddComponent<ModularAvatarMergeAnimator>(); a.animator = AssetDatabase.LoadAssetAtPath<AnimatorController>(Gen + file); a.layerType = layer; a.pathMode = mode; a.matchAvatarWriteDefaults = layer == VRCAvatarDescriptor.AnimLayerType.FX; a.deleteAttachedAnimator = false; }
            root.AddComponent<ModularAvatarMenuInstaller>().menuToAppend = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(Gen + "Look_Menu.asset"); return PrefabUtility.SaveAsPrefabAsset(root, Dir + "NobodyLook.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    // ---------------------------------------------------------------- check: run the real avatar build on a copy, flip the toggles, take still pictures
    [MenuItem("Tools/Nobody Look/2 Test build and stills")]
    public static void Preview()
    {
        GameObject go = null, cam = null, lamp = null; var g = default(PlayableGraph);
        try
        {
            var src = FindAvatar(); go = UnityEngine.Object.Instantiate(src); go.name = "Look_PreviewCopy"; go.transform.SetPositionAndRotation(new Vector3(200, 0, 0), Quaternion.identity); go.SetActive(true); nadena.dev.ndmf.AvatarProcessor.ProcessAvatar(go);
            var ds = go.GetComponent<VRCAvatarDescriptor>(); var sb = new StringBuilder("TEST BUILD " + DateTime.Now + "\n"); sb.AppendLine("params: " + string.Join(", ", ds.expressionParameters.parameters.Where(p => p.name == Param || Others.Contains(p.name)).Select(p => p.name)) + "  synced bits " + ds.expressionParameters.CalcTotalCost() + "/256"); sb.AppendLine("menu: " + string.Join(" | ", ds.expressionsMenu.controls.Select(c => c.name + ":" + c.type + (c.name == "Animations" && c.subMenu ? " [" + string.Join(", ", c.subMenu.controls.Select(k => k.name)) + "]" : ""))));
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.forceMatrixRecalculationPerRender = true; r.updateWhenOffscreen = true; }
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null; var merged = ds.baseAnimationLayers.ToDictionary(l => l.type, l => l.animatorController); var all = go.GetComponentsInChildren<Transform>(true); Func<string, Transform> find = n => all.FirstOrDefault(x => x.name == n);
            var tg = PlayableGraph.Create("NlToggle"); tg.SetTimeUpdateMode(DirectorUpdateMode.Manual); var pA = AnimatorControllerPlayable.Create(tg, merged[VRCAvatarDescriptor.AnimLayerType.Action]); var pF = AnimatorControllerPlayable.Create(tg, merged[VRCAvatarDescriptor.AnimLayerType.FX]); var mix = AnimationLayerMixerPlayable.Create(tg, 2); tg.Connect(pA, 0, mix, 0); tg.Connect(pF, 0, mix, 1); mix.SetInputWeight(0, 1); mix.SetInputWeight(1, 1);
            var fxMask = new AvatarMask(); for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) fxMask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false); mix.SetLayerMaskFromAvatarMask(1, fxMask); AnimationPlayableOutput.Create(tg, "o", an).SetSourcePlayable(mix); tg.Play();
            string fp = FacePath(src, out var srcFace); var face = go.transform.Find(fp).GetComponent<SkinnedMeshRenderer>(); var hips = an.GetBoneTransform(HumanBodyBones.Hips); var mine = go.transform.Find(PrefabName); string[] show = { "HandLeft", "HandRight", "HandFly", "HandCarry" };
            Func<string> diff = () => { int c = 0; for (int i = 0; i < srcFace.sharedMesh.blendShapeCount; i++) { int j = face.sharedMesh.GetBlendShapeIndex(srcFace.sharedMesh.GetBlendShapeName(i)); if (j >= 0 && Mathf.Abs(srcFace.GetBlendShapeWeight(i) - face.GetBlendShapeWeight(j)) > .6f) c++; } return c == 0 ? "face as the avatar" : c + " face shapes moved"; };
            Action<float> run = sec => { for (float x = 0; x < sec - .0001f; x += .02f) tg.Evaluate(Mathf.Min(.02f, sec - x)); }; Action<string, bool> set = (n, v) => { pA.SetBool(n, v); pF.SetBool(n, v); }; Func<string, string, bool> isOn = (r, n) => { var x = go.transform.Find(r + "/" + n); return x && x.gameObject.activeSelf; };
            Action<string> say = w => sb.AppendLine("  " + w + ": audio " + isOn(PrefabName, "Audio") + ", showing [" + string.Join(" ", show.Where(n => find(n) && find(n).gameObject.activeSelf)) + "], hips " + (hips.position.y - go.transform.position.y).ToString("F2") + ", " + diff() + ", Pepe board " + isOn("PepeSilvia", "Board") + ", air con " + isOn("AngoGablogian", "AirCon"));
            var clip0 = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_Body.anim"); float at = 0; Action<float> to = q => { run(q - at); at = q; }; run(.5f); say("off"); set(Param, true); foreach (float q in new[] { 1f, 9f, 10.8f, 14f, 19.18f, 21f, 22.9f, 24f }) { to(q); say(q + "s"); } to(clip0.length + 1); say("looped"); set(Param, false); run(1); say("off again");
            foreach (var o in Others) if (go.transform.Find(o)) { set(o, true); run(2); say(o + " on"); set(Param, true); run(.1f); set(o, false); run(1.5f); say("changed over to Look"); set(o, true); run(.1f); set(Param, false); run(1f); say("back to " + o); set(o, false); run(1.2f); say("all off"); } tg.Destroy();

            g = PlayableGraph.Create("NlPreview"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual); var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_Body.anim"); var pl = AnimationClipPlayable.Create(g, clip); pl.SetApplyFootIK(false); AnimationPlayableOutput.Create(g, "o", an).SetSourcePlayable(pl); g.Play();
            var fc = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_FaceOn.anim"); var fcv = AnimationUtility.GetCurveBindings(fc).Select(b => (face.sharedMesh.GetBlendShapeIndex(b.propertyName.Substring(11)), AnimationUtility.GetEditorCurve(fc, b))).Where(x => x.Item1 >= 0).ToArray(); var headT = an.GetBoneTransform(HumanBodyBones.Head); var headRest = Quaternion.Inverse(headT.rotation) * go.transform.rotation;
            var pc = AssetDatabase.LoadAssetAtPath<AnimationClip>(Gen + "Look_PropsOn.anim"); var pcv = AnimationUtility.GetCurveBindings(pc).Where(b => b.path != "Audio").Select(b => (x: find(b.path), b.propertyName, AnimationUtility.GetEditorCurve(pc, b))).ToArray(); sb.AppendLine("prop curves without a target: " + pcv.Count(x => !x.x) + "; hands sit under: " + string.Join(", ", show.Select(n => n + " > " + (find(n) ? find(n).parent.name : "MISSING"))));
            Action<float> props = t => { var ro = new Quaternion(0, 0, 0, 0); Transform fly = null; foreach (var q in pcv) { if (!q.x) continue; float v = q.Item3.Evaluate(t); if (q.propertyName == "m_IsActive") { q.x.gameObject.SetActive(v > .5f); continue; } fly = q.x; int ax = "xyzw".IndexOf(q.propertyName[q.propertyName.Length - 1]); if (q.propertyName.Contains("Pos")) { var p = q.x.localPosition; p[ax] = v; q.x.localPosition = p; } else ro[ax] = v; } if (fly) fly.localRotation = ro.normalized; };
            Action<float> pose = t => { pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); foreach (var x in fcv) face.SetBlendShapeWeight(x.Item1, x.Item2.Evaluate(t)); props(t); };
            foreach (var (t, a, b) in new[] { (Release, "HandRight", "HandFly"), (Pick2, "HandFly", "HandCarry"), (On0, "HandCarry", "HandFly"), (On1, "HandFly", "HandRight") }) { pose(t); sb.AppendLine("  " + a + " to " + b + " at " + t + "s: " + ((find(a).position - find(b).position).magnitude * 1000).ToString("F1") + " mm, turn " + Quaternion.Angle(find(a).rotation, find(b).rotation).ToString("F1")); }
            // does anything go through the floor, or leave it when it should not?
            { var js = new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg }; foreach (var j in js) { float low = 9, at0 = 0, high = 0, far = 0, jump = 0, at1 = 0; Vector3 p0 = default, p1 = default; int k = 0; for (float t = 0; t < clip.length; t += 1 / 30f, k++) { pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); var q = an.GetBoneTransform(j).position - go.transform.position; if (q.y < low) { low = q.y; at0 = t; } high = Mathf.Max(high, q.y); far = Mathf.Max(far, new Vector2(q.x, q.z).magnitude); if (k > 1) { float ac = (q - 2 * p1 + p0).magnitude; if (ac > jump) { jump = ac; at1 = t; } } p0 = p1; p1 = q; } sb.AppendLine("  " + j + ": lowest " + low.ToString("F3") + " at " + at0.ToString("F1") + "s, highest " + high.ToString("F2") + ", reach " + far.ToString("F2") + ", sharpest " + (jump * 1000).ToString("F0") + " mm at " + at1.ToString("F1") + "s"); } }
            // how far a foot creeps while it should be planted, and how high it hovers
            { var mm = JsonUtility.FromJson<Motion>(File.ReadAllText(Dir + "look_motion.json")); int n = mm.data.Length / mm.stride; foreach (var (j, o) in new[] { (HumanBodyBones.RightFoot, 41), (HumanBodyBones.LeftFoot, 44) }) { float worst = 0, wt = 0, hi = 0, ht = 0, lo = 9, sum = 0; int c = 0; Vector3 p0 = default, st0 = default; bool was = false; for (int f = 0; f < n; f++) { float t = f / mm.fps; pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); var q = an.GetBoneTransform(j).position - go.transform.position; Func<int, int, float> dd = (ff, k) => mm.data[ff * mm.stride + k]; bool free = dd(f, 27) > .01f; bool dn = !free && dd(f, o + 1) < .004f && (f == 0 || Mathf.Abs(dd(f, o) - dd(f - 1, o)) + Mathf.Abs(dd(f, o + 2) - dd(f - 1, o + 2)) < .0005f); if (dn) { if (!was) st0 = q; var e = q - st0; e.y = 0; sum += e.magnitude; c++; if (e.magnitude > worst) { worst = e.magnitude; wt = t; } if (q.y > hi) { hi = q.y; ht = t; } lo = Mathf.Min(lo, q.y); } was = dn; p0 = q; } sb.AppendLine("  planted " + j + ": creeps mean " + (sum / c * 1000).ToString("F0") + " mm, worst " + (worst * 1000).ToString("F0") + " mm at " + wt.ToString("F1") + "s, ankle height " + lo.ToString("F3") + " to " + hi.ToString("F3") + " at " + ht.ToString("F1") + "s, down " + (100 * c / n) + "% of the time"); } }
            { Func<HumanBodyBones, Vector3> P = b => an.GetBoneTransform(b).position; int c = 0, tot = 0; float worst = 9, at2 = 0; var when = new List<string>(); for (float t = 0; t < clip.length; t += 1 / 30f) { pl.SetTime(t); pl.SetTime(t); g.Evaluate(0); Vector3 lw = P(HumanBodyBones.LeftHand), rw = P(HumanBodyBones.RightHand), le = P(HumanBodyBones.LeftLowerArm), re = P(HumanBodyBones.RightLowerArm), ls = P(HumanBodyBones.LeftUpperArm), rs = P(HumanBodyBones.RightUpperArm); Vector3 lt = lw + (lw - le).normalized * .06f, rt0 = rw + (rw - re).normalized * .06f; float q = Mathf.Min(Gap(le, lt, re, rt0).magnitude, Mathf.Min(Gap(le, lt, rs, re).magnitude, Gap(ls, le, re, rt0).magnitude)); tot++; if (q < .050f) { c++; string w = t.ToString("F0"); if (when.Count == 0 || when.Last() != w) when.Add(w); } if (q < worst) { worst = q; at2 = t; } } sb.AppendLine("  arms closer than 50 mm in " + c + " of " + tot + " frames, closest " + (worst * 1000).ToString("F0") + " mm at " + at2.ToString("F1") + "s; seconds: " + string.Join(" ", when)); }
            lamp = new GameObject("l"); var li = lamp.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = .45f; lamp.transform.rotation = Quaternion.Euler(35, 200, 0); cam = new GameObject("c"); var c0 = cam.AddComponent<Camera>(); c0.clearFlags = CameraClearFlags.SolidColor; c0.backgroundColor = new Color(.42f, .3f, .27f); c0.nearClipPlane = .02f;
            const int W = 380, H = 380, K = 6; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; c0.targetTexture = rt; var words = File.ReadAllText(Dir + "preview_times.txt").Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries); int rows = (words.Length + K - 1) / K; var tex = new Texture2D(W * K, H * rows, TextureFormat.RGB24, false);
            for (int i = 0; i < words.Length; i++)
            {
                char mode = char.IsLetter(words[i][words[i].Length - 1]) ? words[i][words[i].Length - 1] : ' '; float t = float.Parse(words[i].TrimEnd('f', 'u', 's', 'b', 'l', 'k', 'h', 'c', 'r', 'p', 'w', 'o', 'a', 'q', 'd'), System.Globalization.CultureInfo.InvariantCulture); pose(t); var o = go.transform.position; Action<Vector3, Vector3, float> look = (from, atP, fov) => { cam.transform.position = o + from; cam.transform.LookAt(o + atP); c0.fieldOfView = fov; };
                if (mode == 'c') { var hh = hips.position - o; hh.y = 0; look(hh + new Vector3(0, .95f, 2.0f), hh + new Vector3(0, .85f, 0), 32); } else if (mode == 'b') { var hh = hips.position - o; hh.y = 0; look(hh + new Vector3(1.9f, 1.1f, 1.9f), hh + new Vector3(0, .55f, 0), 34); } else if (mode == 'f') { var hq = headT.rotation * headRest; var hp0 = headT.position + hq * new Vector3(0, .06f, 0); cam.transform.position = hp0 + hq * new Vector3(.03f, -.02f, .8f); cam.transform.LookAt(hp0, Vector3.up); c0.fieldOfView = 18; }
                else if (mode == 'a') look(new Vector3(hips.position.x - o.x, .85f, 2.6f), new Vector3(hips.position.x - o.x, .82f, 0), 22); else if (mode == 'q') look(new Vector3(hips.position.x - o.x - 1.7f, 1.0f, 2.0f), new Vector3(hips.position.x - o.x, .82f, 0), 22); else if (mode == 'd') look(new Vector3(-2.6f, .8f, 0), new Vector3(0, .75f, 0), 22); else if (mode == 'w') look(new Vector3(1.6f, 1.3f, 7.5f), new Vector3(1.6f, .75f, 0), 34); else if (mode == 'o') { var hh = hips.position - o; hh.y = 0; look(hh + new Vector3(0, .85f, 3.4f), hh + new Vector3(0, .62f, 0), 31); } else if (mode == 's') look(new Vector3(-2.8f, .8f, .5f), new Vector3(0, .5f, 0), 30); else look(new Vector3(0, .75f, 3.4f), new Vector3(0, .62f, 0), 31);
                c0.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), i % K * W, (rows - 1 - i / K) * H); RenderTexture.active = null;
            }
            tex.Apply(); File.WriteAllBytes("NobodyLook_Preview/stills.jpg", tex.EncodeToJPG(88)); sb.AppendLine("PREVIEW OK"); Log(sb.ToString());
        }
        catch (Exception e) { Log("TEST FAILED " + e); throw; }
        finally { if (g.IsValid()) g.Destroy(); foreach (var o in new[] { go, cam, lamp }) if (o) UnityEngine.Object.DestroyImmediate(o); nadena.dev.ndmf.AvatarProcessor.CleanTemporaryAssets(); }
    }
}
