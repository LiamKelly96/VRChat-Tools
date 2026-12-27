// Makes the avatars listed below lighter while they are being built or uploaded. The scene, the outfits and the original models are never changed: it all happens on the temporary copy the build makes.
//  - drops meshes that can never be shown, and phys bones that move nothing
//  - clears textures whose lilToon feature is switched off
//  - merges meshes that are always shown together, and slots that share a material
//  - bakes or removes blend shapes nothing uses (animated, viseme, eyelid and dance-world shapes stay)
//  - puts strands with the same phys bone settings on one component; each strand still moves by itself
//  - simplifies the listed metal materials and the props
// Tools > Avatar Optimise > On turns it off and on. Compare before and after builds each avatar both ways and photographs them. Results go to AvatarOptimise/ in the project folder.
#if UNITY_EDITOR
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text;
using nadena.dev.ndmf; using UnityEditor; using UnityEditor.Animations; using UnityEngine; using UnityEngine.Animations; using UnityEngine.Playables; using UnityEngine.Rendering;
using VRC.SDK3.Avatars.Components; using VRC.SDK3.Dynamics.PhysBone.Components; using VRC.SDKBase.Validation.Performance; using VRC.SDKBase.Validation.Performance.Stats;
[assembly: ExportsPlugin(typeof(AvatarOptimisePlugin))]
public class AvatarOptimisePlugin : Plugin<AvatarOptimisePlugin>
{
    public override string QualifiedName => "claude.avatar-optimise"; public override string DisplayName => "Avatar Optimise";
    protected override void Configure() { InPhase(BuildPhase.Optimizing).AfterPlugin("nadena.dev.modular-avatar").Run("Make the avatar lighter", ctx => AvatarOptimise.Run(ctx.AvatarRootObject, o => ctx.AssetSaver.SaveAsset(o))); }
}
public static class AvatarOptimise
{
    // ---- settings ----
    static readonly string[] Avatars = { "avtr_put-your-upload-id-here" }; // upload IDs it works on
    static readonly string[] Metals = { "silver 1", "silver 2" }; const float MetalRatio = .5f, PropRatio = .5f; const float MetalSlack = .2f, PropSlack = .07f; const int PropMin = 600; // share of triangles to aim for, how far a surface may move as a share of its thickness, and the smallest prop worth simplifying
    const float SameTurn = 10.5f; // strands whose limit angles differ by less than this may share a component
    // ------------------
    const string Pref = "AvatarOptimise.Off", Out = "AvatarOptimise/"; public static bool Skip; public static string LastLog = "";
    static bool Off => EditorPrefs.GetBool(Pref, false);
    [MenuItem("Tools/Avatar Optimise/On", false, 1)] static void Switch() { EditorPrefs.SetBool(Pref, !Off); }
    [MenuItem("Tools/Avatar Optimise/On", true)] static bool SwitchTick() { Menu.SetChecked("Tools/Avatar Optimise/On", !Off); return true; }

    // the shapes dance worlds look for by name
    static readonly HashSet<string> Mmd = new HashSet<string>("まばたき 笑い ウィンク ウィンク右 ウィンク２ ｳｨﾝｸ２右 ウィンク2 ウィンク２右 なごみ はぅ びっくり じと目 ｷﾘｯ キリッ はちゅ目 はちゅ目縦潰れ はちゅ目横潰れ 星目 はぁと 瞳小 瞳縦潰れ 光下 恐ろしい子！ ハイライト消 映り込み消 あ い う え お あ２ ん ▲ ∧ □ ワ ω ω□ にやり にやり２ にっこり ぺろっ てへぺろ てへぺろ２ 口角上げ 口角下げ 口横広げ 歯無し上 歯無し下 真面目 困る にこり 怒り 上 下 前 眉頭左 眉頭右 照れ 涙 がーん 青ざめる 髪影消 輪郭 みっぱい メガネ 喜び わぉ!? 悲しむ 敵意 瞳大 喰いしばり".Split(' '));
    static string PathOf(Transform t, Transform root) { return t == root ? "" : AnimationUtility.CalculateTransformPath(t, root); }
    static int Tris(Mesh m) { int n = 0; for (int i = 0; m && i < m.subMeshCount; i++) n += (int)m.GetIndexCount(i) / 3; return n; }

    class Part { public SkinnedMeshRenderer r; public Mesh m; public Material[] mats; public Vector3[] p, n; public Vector4[] t; public List<int> src = new List<int>(); public List<Vector3> nn = new List<Vector3>(); public List<int>[] tri; }

    public static void Run(GameObject go, Action<UnityEngine.Object> save)
    {
        var pm = go.GetComponent<VRC.Core.PipelineManager>(); if (Skip || Off || !pm || !Avatars.Contains(pm.blueprintId)) return;
        var log = new StringBuilder(go.name + "\n"); var root = go.transform; var d = go.GetComponent<VRCAvatarDescriptor>();
        // ---- what the animations touch
        var bind = new Dictionary<string, HashSet<string>>(); void Clips(RuntimeAnimatorController c, string at) { if (c) foreach (var clip in c.animationClips.Distinct()) foreach (var b in AnimationUtility.GetCurveBindings(clip).Concat(AnimationUtility.GetObjectReferenceCurveBindings(clip))) { if (b.type == typeof(Animator)) continue; string p = at == "" ? b.path : b.path == "" ? at : at + "/" + b.path; if (!bind.TryGetValue(p, out var h)) bind[p] = h = new HashSet<string>(); h.Add(b.propertyName); } }
        foreach (var l in d.baseAnimationLayers.Concat(d.specialAnimationLayers)) Clips(l.animatorController, ""); foreach (var a in go.GetComponentsInChildren<Animator>(true)) Clips(a.runtimeAnimatorController, PathOf(a.transform, root));
        HashSet<string> none = new HashSet<string>(); HashSet<string> On(Transform t) { return bind.TryGetValue(PathOf(t, root), out var h) ? h : none; } bool Switched(Transform t) { return On(t).Contains("m_IsActive"); }
        bool Never(Transform t) { for (var x = t; x && x != root; x = x.parent) if (!x.gameObject.activeSelf && !Switched(x)) return true; return false; }
        string Chain(Transform t) { var s = new StringBuilder(); for (var x = t; x && x != root; x = x.parent) if (Switched(x) || !x.gameObject.activeSelf) s.Append(PathOf(x, root)).Append(x.gameObject.activeSelf).Append('|'); return s.ToString(); }
        // ---- meshes that can never be shown
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (Never(r.transform) || (!r.enabled && !On(r.transform).Contains("m_Enabled"))) { log.AppendLine("never shown, removed: " + PathOf(r.transform, root)); var f = r.GetComponent<MeshFilter>(); UnityEngine.Object.DestroyImmediate(r); if (f) UnityEngine.Object.DestroyImmediate(f); }
        // ---- textures whose feature is off
        var gate = new Dictionary<string, string> { { "_BumpMap", "_UseBumpMap" }, { "_Bump2ndMap", "_UseBump2ndMap" }, { "_Main2ndTex", "_UseMain2ndTex" }, { "_Main3rdTex", "_UseMain3rdTex" }, { "_MatCapTex", "_UseMatCap" }, { "_MatCapBlendMask", "_UseMatCap" }, { "_MatCap2ndTex", "_UseMatCap2nd" }, { "_MatCap2ndBlendMask", "_UseMatCap2nd" }, { "_EmissionMap", "_UseEmission" }, { "_Emission2ndMap", "_UseEmission2nd" }, { "_RimColorTex", "_UseRim" }, { "_BacklightColorTex", "_UseBacklight" }, { "_ShadowStrengthMask", "_UseShadow" } };
        bool matAnim = bind.Values.Any(h => h.Any(x => x.StartsWith("material._Use") || x.StartsWith("m_Materials"))); var swap = new Dictionary<Material, Material>(); if (matAnim) log.AppendLine("animations change materials, so textures were left alone");
        if (!matAnim) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; bool ch = false; for (int i = 0; i < ms.Length; i++) { var m = ms[i]; if (!m || !m.shader.name.ToLower().Contains("liltoon")) continue; if (!swap.TryGetValue(m, out var c)) { c = m; var drop = m.GetTexturePropertyNames().Where(n => m.GetTexture(n) && (gate.TryGetValue(n, out var g) ? m.HasProperty(g) && m.GetFloat(g) < .5f : n == "_OutlineTex" && !m.shader.name.Contains("Outline") && !m.shader.name.Contains("Multi"))).ToArray(); if (drop.Length > 0) { c = new Material(m) { name = m.name }; foreach (var n in drop) c.SetTexture(n, null); save(c); log.AppendLine("unused textures off " + m.name + ": " + string.Join(", ", drop.Select(n => n + " " + m.GetTexture(n).name))); } swap[m] = c; } if (c != m) { ms[i] = c; ch = true; } } if (ch) r.sharedMaterials = ms; }
        // ---- meshes
        var face = d.VisemeSkinnedMesh; bool clamp = PlayerSettings.legacyClampBlendShapeWeights; var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).ToArray(); int slots0 = go.GetComponentsInChildren<Renderer>(true).Sum(r => r.sharedMaterials.Length), smr0 = smrs.Length;
        HashSet<string> Shapes(SkinnedMeshRenderer r) { return new HashSet<string>(On(r.transform).Where(x => x.StartsWith("blendShape.")).Select(x => x.Substring(11))); }
        bool Plain(SkinnedMeshRenderer r) { return r != face && r != d.customEyeLookSettings.eyelidsSkinnedMesh && !r.GetComponent<Cloth>() && On(r.transform).All(x => x == "m_IsActive" || x.StartsWith("blendShape.")) && r.sharedMaterials.Length > 0 && r.sharedMaterials.All(m => m); }
        foreach (var grp in smrs.Where(Plain).GroupBy(r => Chain(r.transform) + (int)r.shadowCastingMode + r.receiveShadows).ToArray())
        {
            var keepers = grp.Where(r => Shapes(r).Count > 0).ToArray(); var list = grp.OrderByDescending(r => Shapes(r).Count).Where((r, i) => i == 0 || !keepers.Contains(r)).ToList(); foreach (var k in keepers.Where(k => !list.Contains(k))) log.AppendLine("left alone, has its own animated shapes: " + PathOf(k.transform, root));
            var target = list[0]; var keep = Shapes(target); if (keepers.Length == 0) { var b = list.FirstOrDefault(r => r.name == "Body_base"); if (b) { list.Remove(b); list.Insert(0, b); target = b; } }
            int before = list.Sum(r => Tris(r.sharedMesh)); var parts = list.Select(r => Gather(r, r == target ? keep : none, clamp, log)).ToList(); var mesh = Join(parts, target, keep, out var bones, out var mats); if (!mesh) { log.AppendLine("could not merge " + target.name); continue; }
            var rb = target.rootBone ? target.rootBone : target.transform; Bounds? all = null; foreach (var r in list) { var from = r.rootBone ? r.rootBone : r.transform; var lb = r.localBounds; for (int i = 0; i < 8; i++) { var c = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)); c = rb.InverseTransformPoint(from.TransformPoint(c)); if (all == null) all = new Bounds(c, Vector3.zero); else { var q = all.Value; q.Encapsulate(c); all = q; } } }
            var was = keep.Where(k => target.sharedMesh.GetBlendShapeIndex(k) >= 0).ToDictionary(k => k, k => target.GetBlendShapeWeight(target.sharedMesh.GetBlendShapeIndex(k)));
            save(mesh); target.sharedMesh = mesh; target.bones = bones; target.rootBone = rb; target.sharedMaterials = mats; target.localBounds = all.Value; for (int i = 0; i < mesh.blendShapeCount; i++) target.SetBlendShapeWeight(i, was.TryGetValue(mesh.GetBlendShapeName(i), out var w) ? w : 0);
            log.AppendLine("merged into " + PathOf(target.transform, root) + ": " + string.Join(", ", list.Select(r => r.name)) + " | triangles " + before + " to " + Tris(mesh) + ", slots " + list.Sum(r => r == target ? 0 : r.sharedMaterials.Length) + "+ to " + mats.Length + ", shapes kept " + mesh.blendShapeCount);
            foreach (var r in list.Skip(1)) { var g = r.gameObject; UnityEngine.Object.DestroyImmediate(r); if (g.transform.childCount == 0 && g.GetComponents<Component>().Length == 1) UnityEngine.Object.DestroyImmediate(g); }
        }
        if (face && face.sharedMesh) Face(d, face, Shapes(face), save, log);
        // ---- props
        var small = new Dictionary<Mesh, Mesh>(); int pa = 0, pb0 = 0; foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) { var m = f.sharedMesh; if (!m) continue; int n0 = Tris(m); pb0 += n0; if (n0 < PropMin) { pa += n0; continue; } if (!small.TryGetValue(m, out var s)) { var ls = f.transform.lossyScale; s = Prop(m, PropRatio, Mathf.Max(Mathf.Abs(ls.x), Mathf.Max(Mathf.Abs(ls.y), Mathf.Abs(ls.z)))); save(s); small[m] = s; log.AppendLine("prop " + f.name + " (" + m.name + "): " + n0 + " to " + Tris(s)); } f.sharedMesh = s; pa += Tris(s); } if (pb0 > 0) log.AppendLine("props: " + pb0 + " to " + pa + " triangles");
        PhysBones(go, bind, Chain, t => On(t).Count > 0, log);
        log.AppendLine("skinned meshes " + smr0 + " to " + go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length + ", material slots " + slots0 + " to " + go.GetComponentsInChildren<Renderer>(true).Sum(r => r.sharedMaterials.Length)); LastLog = log.ToString(); Directory.CreateDirectory(Out); File.WriteAllText(Out + "last_build_" + pm.blueprintId.Substring(5, 8) + ".txt", DateTime.Now + "\n" + log);
    }

    static Part Gather(SkinnedMeshRenderer r, HashSet<string> keep, bool clamp, StringBuilder log)
    {
        var m = r.sharedMesh; var o = new Part { r = r, m = m, mats = r.sharedMaterials, p = m.vertices, n = m.normals, t = m.tangents }; int V = o.p.Length; if (o.n.Length != V) { var c = UnityEngine.Object.Instantiate(m); c.RecalculateNormals(); o.n = c.normals; UnityEngine.Object.DestroyImmediate(c); }
        // shapes that sit at a fixed value become part of the mesh
        for (int s = 0; s < m.blendShapeCount; s++) { float w = r.GetBlendShapeWeight(s); if (keep.Contains(m.GetBlendShapeName(s))) continue; int fr = m.GetBlendShapeFrameCount(s); float top = m.GetBlendShapeFrameWeight(s, fr - 1); if (clamp) w = Mathf.Clamp(w, 0, top); if (Mathf.Abs(w) < .001f) continue; var dp = new Vector3[V]; var dn = new Vector3[V]; var dt = new Vector3[V]; int hi = 0; while (hi < fr - 1 && m.GetBlendShapeFrameWeight(s, hi) < w) hi++; float w1 = m.GetBlendShapeFrameWeight(s, hi), w0 = hi > 0 ? m.GetBlendShapeFrameWeight(s, hi - 1) : 0, k = Mathf.Approximately(w1, w0) ? 1 : (w - w0) / (w1 - w0); m.GetBlendShapeFrameVertices(s, hi, dp, dn, dt); for (int i = 0; i < V; i++) { o.p[i] += dp[i] * k; o.n[i] += dn[i] * k; if (o.t.Length == V) o.t[i] += (Vector4)(dt[i] * k); } if (hi > 0) { m.GetBlendShapeFrameVertices(s, hi - 1, dp, dn, dt); for (int i = 0; i < V; i++) { o.p[i] += dp[i] * (1 - k); o.n[i] += dn[i] * (1 - k); if (o.t.Length == V) o.t[i] += (Vector4)(dt[i] * (1 - k)); } } log.AppendLine("  baked " + r.name + "." + m.GetBlendShapeName(s) + " at " + w.ToString("F1")); }
        int S = Mathf.Max(m.subMeshCount, o.mats.Length); o.tri = new List<int>[S]; var ix = Enumerable.Range(0, S).Select(i => i < m.subMeshCount || i < o.mats.Length ? m.GetTriangles(Mathf.Min(i, m.subMeshCount - 1)) : new int[0]).ToArray(); var metal = Enumerable.Range(0, Mathf.Min(S, o.mats.Length)).Where(i => Metals.Contains(o.mats[i].name)).ToArray(); var plain = Enumerable.Range(0, S).Except(metal).ToArray();
        var id = new int[V]; for (int i = 0; i < V; i++) id[i] = -1; foreach (int s in plain) { o.tri[s] = new List<int>(ix[s].Length); foreach (int v in ix[s]) { if (id[v] < 0) { id[v] = o.src.Count; o.src.Add(v); o.nn.Add(o.n[v].normalized); } o.tri[s].Add(id[v]); } }
        if (metal.Length > 0)
        {
            var edge = new HashSet<Vector3>(plain.SelectMany(s => ix[s]).Select(v => o.p[v])); var bw = Weights(m); var look = new float[V * 4]; for (int v = 0; v < V; v++) foreach (var w in bw[v]) look[v * 4 + w.boneIndex % 4] += w.weight * .02f; var b0 = r.bones; var q0 = m.bindposes; float scale = b0.Length > 0 && b0[0] && q0.Length > 0 ? (b0[0].localToWorldMatrix * q0[0]).lossyScale.x : 1;
            Pieces(o.p, o.n, m.uv, null, metal.Select(s => ix[s]).ToArray(), MetalRatio, Mathf.Abs(scale), MetalSlack, look, edge, out var ms, out var mn, out var mt); int off = o.src.Count; o.src.AddRange(ms); o.nn.AddRange(mn); for (int i = 0; i < metal.Length; i++) o.tri[metal[i]] = mt[i].Select(v => v + off).ToList(); log.AppendLine("  metal on " + r.name + ": " + metal.Sum(s => ix[s].Length) / 3 + " to " + mt.Sum(x => x.Count) / 3);
        }
        return o;
    }
    static BoneWeight1[][] Weights(Mesh m) { var all = m.GetAllBoneWeights(); var per = m.GetBonesPerVertex(); var o = new BoneWeight1[m.vertexCount][]; int at = 0; for (int v = 0; v < o.Length; v++) { int n = v < per.Length ? per[v] : 0; o[v] = new BoneWeight1[n]; for (int i = 0; i < n; i++) o[v][i] = all[at++]; } return o; }

    static Mesh Join(List<Part> parts, SkinnedMeshRenderer target, HashSet<string> keep, out Transform[] bones, out Material[] mats)
    {
        var bl = new List<Transform>(); var bp = new List<Matrix4x4>(); var bi = new Dictionary<(Transform, string), int>(); var ml = new List<Material>(); var tl = new List<List<int>>(); var P = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var C = new List<Color>(); bool col = parts.Any(p => p.m.HasVertexAttribute(VertexAttribute.Color)); var uvs = new List<Vector4>[8]; for (int c = 0; c < 8; c++) if (parts.Any(p => p.m.HasVertexAttribute(VertexAttribute.TexCoord0 + c))) uvs[c] = new List<Vector4>(); var per = new List<byte>(); var W = new List<BoneWeight1>(); var starts = new List<int>();
        foreach (var o in parts)
        {
            int off = P.Count; starts.Add(off); int V = o.p.Length; var b0 = o.r.bones; var bind = o.m.bindposes; var map = new int[Mathf.Max(b0.Length, 1)]; for (int i = 0; i < map.Length; i++) map[i] = -1; int Bone(int i) { var t = i < b0.Length && b0[i] ? b0[i] : o.r.rootBone ? o.r.rootBone : o.r.transform; if (i < map.Length && map[i] >= 0) return map[i]; var q = i < bind.Length ? bind[i] : Matrix4x4.identity; var k = (t, q.ToString("F5")); if (!bi.TryGetValue(k, out int n)) { bi[k] = n = bl.Count; bl.Add(t); bp.Add(q); } if (i < map.Length) map[i] = n; return n; }
            var bw = Weights(o.m); var c0 = o.m.colors; var u0 = new List<Vector4>[8]; for (int c = 0; c < 8; c++) if (uvs[c] != null) { u0[c] = new List<Vector4>(); o.m.GetUVs(c, u0[c]); }
            // a mesh with no weights follows its own object
            int self = -1; if (bind.Length == 0) { self = bl.Count; bl.Add(o.r.transform); bp.Add(Matrix4x4.identity); }
            for (int i = 0; i < o.src.Count; i++)
            {
                int v = o.src[i]; P.Add(o.p[v]); N.Add(o.nn[i]); if (o.t.Length == V) { var t = o.t[v]; var x = ((Vector3)t).normalized; T.Add(new Vector4(x.x, x.y, x.z, t.w)); } else { var x = Vector3.Cross(o.nn[i], Mathf.Abs(o.nn[i].y) < .9f ? Vector3.up : Vector3.right).normalized; T.Add(new Vector4(x.x, x.y, x.z, 1)); } if (col) C.Add(c0.Length == V ? c0[v] : Color.white); for (int c = 0; c < 8; c++) if (uvs[c] != null) uvs[c].Add(u0[c].Count == V ? u0[c][v] : Vector4.zero);
                if (self >= 0 || bw[v].Length == 0) { per.Add(1); W.Add(new BoneWeight1 { boneIndex = self >= 0 ? self : Bone(0), weight = 1 }); } else { per.Add((byte)bw[v].Length); foreach (var w in bw[v]) W.Add(new BoneWeight1 { boneIndex = Bone(w.boneIndex), weight = w.weight }); }
            }
            for (int s = 0; s < o.tri.Length && s < o.mats.Length; s++) { int k = ml.IndexOf(o.mats[s]); if (k < 0 || (s > 0 && s >= o.m.subMeshCount)) { k = ml.Count; ml.Add(o.mats[s]); tl.Add(new List<int>()); } tl[k].AddRange(o.tri[s].Select(v => v + off)); }
        }
        var mesh = new Mesh { name = target.name + " merged", indexFormat = P.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(P); mesh.SetNormals(N); mesh.SetTangents(T); if (col) mesh.SetColors(C);
        for (int c = 0; c < 8; c++) if (uvs[c] != null) { int dim = parts.Where(p => p.m.HasVertexAttribute(VertexAttribute.TexCoord0 + c)).Max(p => p.m.GetVertexAttributeDimension(VertexAttribute.TexCoord0 + c)); if (dim <= 2) mesh.SetUVs(c, uvs[c].Select(x => (Vector2)x).ToList()); else if (dim == 3) mesh.SetUVs(c, uvs[c].Select(x => (Vector3)x).ToList()); else mesh.SetUVs(c, uvs[c]); }
        using (var a = new Unity.Collections.NativeArray<byte>(per.ToArray(), Unity.Collections.Allocator.Temp)) using (var b = new Unity.Collections.NativeArray<BoneWeight1>(W.ToArray(), Unity.Collections.Allocator.Temp)) mesh.SetBoneWeights(a, b); mesh.bindposes = bp.ToArray();
        mesh.subMeshCount = ml.Count; for (int i = 0; i < ml.Count; i++) mesh.SetTriangles(tl[i], i, false);
        var tp = parts[0]; int TV = tp.p.Length, all = P.Count; for (int s = 0; s < tp.m.blendShapeCount; s++) { var name = tp.m.GetBlendShapeName(s); if (!keep.Contains(name)) continue; for (int f = 0; f < tp.m.GetBlendShapeFrameCount(s); f++) { var a = new Vector3[TV]; var b = new Vector3[TV]; var c = new Vector3[TV]; tp.m.GetBlendShapeFrameVertices(s, f, a, b, c); var x = new Vector3[all]; var y = new Vector3[all]; var z = new Vector3[all]; for (int i = 0; i < tp.src.Count; i++) { int v = tp.src[i]; x[i] = a[v]; y[i] = b[v]; z[i] = c[v]; } mesh.AddBlendShapeFrame(name, tp.m.GetBlendShapeFrameWeight(s, f), x, y, z); } }
        mesh.RecalculateBounds(); mesh.UploadMeshData(false); bones = bl.ToArray(); mats = ml.ToArray(); return mesh;
    }

    static void Face(VRCAvatarDescriptor d, SkinnedMeshRenderer r, HashSet<string> animated, Action<UnityEngine.Object> save, StringBuilder log)
    {
        var m = r.sharedMesh; var eye = d.customEyeLookSettings; var lids = eye.eyelidsSkinnedMesh == r && eye.eyelidsBlendshapes != null ? eye.eyelidsBlendshapes : new int[0]; var lidNames = lids.Select(i => i >= 0 && i < m.blendShapeCount ? m.GetBlendShapeName(i) : null).ToArray(); var vis = new HashSet<string>(d.VisemeBlendShapes ?? new string[0]); if (!string.IsNullOrEmpty(d.MouthOpenBlendShapeName)) vis.Add(d.MouthOpenBlendShapeName);
        var keep = Enumerable.Range(0, m.blendShapeCount).Where(i => { var n = m.GetBlendShapeName(i); return animated.Contains(n) || vis.Contains(n) || lidNames.Contains(n) || Mmd.Contains(n) || Mathf.Abs(r.GetBlendShapeWeight(i)) > .001f; }).ToArray(); if (keep.Length == m.blendShapeCount) return;
        var o = UnityEngine.Object.Instantiate(m); o.name = m.name + " trimmed"; o.ClearBlendShapes(); int V = m.vertexCount; var w = keep.Select(i => r.GetBlendShapeWeight(i)).ToArray(); foreach (int s in keep) for (int f = 0; f < m.GetBlendShapeFrameCount(s); f++) { var a = new Vector3[V]; var b = new Vector3[V]; var c = new Vector3[V]; m.GetBlendShapeFrameVertices(s, f, a, b, c); o.AddBlendShapeFrame(m.GetBlendShapeName(s), m.GetBlendShapeFrameWeight(s, f), a, b, c); }
        save(o); var lb = r.localBounds; r.sharedMesh = o; r.localBounds = lb; for (int i = 0; i < w.Length; i++) r.SetBlendShapeWeight(i, w[i]); if (lids.Length > 0) { eye.eyelidsBlendshapes = lidNames.Select(n => n == null ? -1 : o.GetBlendShapeIndex(n)).ToArray(); d.customEyeLookSettings = eye; } log.AppendLine("face shapes " + m.blendShapeCount + " to " + o.blendShapeCount + " (" + keep.Count(i => animated.Contains(m.GetBlendShapeName(i))) + " animated, " + keep.Count(i => Mmd.Contains(m.GetBlendShapeName(i))) + " for dance worlds)");
    }

    // Each separate piece of a prop is simplified by itself, as far as it can go without its surface moving more than a small share of its own thickness.
    static readonly Dictionary<(int, float), Mesh> done = new Dictionary<(int, float), Mesh>();
    static Mesh Prop(Mesh m, float ratio, float scale)
    {
        if (done.TryGetValue((m.GetInstanceID(), scale), out var had) && had) { var c = UnityEngine.Object.Instantiate(had); c.name = had.name; return c; }
        var p = m.vertices; var nn = m.normals; if (nn.Length != p.Length) { var c = UnityEngine.Object.Instantiate(m); c.RecalculateNormals(); nn = c.normals; UnityEngine.Object.DestroyImmediate(c); } var uv = m.uv; var col = m.colors32; int V = p.Length, S = m.subMeshCount; bool u = uv.Length == V, k = col.Length == V;
        Pieces(p, nn, u ? uv : new Vector2[0], k ? col : null, Enumerable.Range(0, S).Select(i => m.GetTriangles(i)).ToArray(), ratio, scale, PropSlack, null, null, out var src, out var nrm, out var o3);
        var o = new Mesh { name = m.name + " light", indexFormat = src.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; o.vertices = src.Select(i => p[i]).ToArray(); o.normals = nrm.ToArray(); if (k) o.colors32 = src.Select(i => col[i]).ToArray(); if (u) o.uv = src.Select(i => uv[i]).ToArray(); o.subMeshCount = S; for (int i = 0; i < S; i++) o.SetTriangles(o3[i], i); o.RecalculateBounds(); if (u) o.RecalculateTangents(); var copy = UnityEngine.Object.Instantiate(o); copy.name = o.name; copy.hideFlags = HideFlags.HideAndDontSave; done[(m.GetInstanceID(), scale)] = copy; return o;
    }
    static void Pieces(Vector3[] p, Vector3[] nn, Vector2[] uv, Color32[] col, int[][] tri, float ratio, float scale, float slack, float[] look, HashSet<Vector3> edge, out List<int> src, out List<Vector3> nrm, out List<int>[] o3)
    {
        int V = p.Length, S = tri.Length; bool u = uv.Length == V; var at = new Dictionary<Vector3, int>(); var par = new List<int>(); var id = new int[V]; for (int v = 0; v < V; v++) { if (!at.TryGetValue(p[v], out id[v])) { at[p[v]] = id[v] = par.Count; par.Add(par.Count); } } int F(int x) { while (par[x] != x) x = par[x] = par[par[x]]; return x; } foreach (var t in tri) for (int i = 0; i < t.Length; i += 3) { par[F(id[t[i]])] = F(id[t[i + 1]]); par[F(id[t[i + 1]])] = F(id[t[i + 2]]); }
        var piece = new Dictionary<int, List<int>[]>(); for (int s = 0; s < S; s++) for (int i = 0; i < tri[s].Length; i += 3) { int f = F(id[tri[s][i]]); if (!piece.TryGetValue(f, out var l)) piece[f] = l = Enumerable.Range(0, S).Select(_ => new List<int>()).ToArray(); l[s].Add(tri[s][i]); l[s].Add(tri[s][i + 1]); l[s].Add(tri[s][i + 2]); }
        src = new List<int>(); nrm = new List<Vector3>(); o3 = Enumerable.Range(0, S).Select(_ => new List<int>()).ToArray();
        foreach (var l in piece.Values)
        {
            var map = new Dictionary<int, int>(); var back = new List<int>(); var loc = l.Select(x => x.Select(v => { if (!map.TryGetValue(v, out int w)) { map[v] = w = back.Count; back.Add(v); } return w; }).ToArray()).ToArray(); int n = loc.Sum(x => x.Length) / 3; AvatarMeshSimplify.Res best = null; if (n >= 24)
            {
                var lp = back.Select(v => p[v]).ToArray(); var ln = back.Select(v => nn[v]).ToArray(); var lu = u ? back.Select(v => uv[v]).ToArray() : null; float ns = look == null ? 8 : 3; long N(int v) => ((long)Mathf.RoundToInt(ln[v].x * ns) + 8) * 1024 + ((long)Mathf.RoundToInt(ln[v].y * ns) + 8) * 32 + Mathf.RoundToInt(ln[v].z * ns) + 8;
                var flat = loc.SelectMany(x => x).ToArray(); double vol = 0, area = 0; var c0 = lp[0]; for (int i = 0; i < flat.Length; i += 3) { var a = lp[flat[i]] - c0; var b = lp[flat[i + 1]] - c0; var c = lp[flat[i + 2]] - c0; vol += Vector3.Dot(a, Vector3.Cross(b, c)) / 6; area += Vector3.Cross(b - a, c - a).magnitude / 2; } float thick = area > 0 ? (float)(4 * Math.Abs(vol) / area) : 0, tol = Mathf.Clamp(thick * scale * slack, look == null ? .0002f : .00015f, .0015f) / Mathf.Max(scale, 1e-6f);
                var lk = look == null ? null : back.SelectMany(v => new[] { look[v * 4], look[v * 4 + 1], look[v * 4 + 2], look[v * 4 + 3] }).ToArray(); var ld = edge == null ? null : lp.Select(x => edge.Contains(x)).ToArray();
                foreach (float q in new[] { ratio, .6f, .7f, .8f, .9f }) { if (q < ratio) continue; var res = AvatarMeshSimplify.Run(new AvatarMeshSimplify.In { p = lp, n = ln, ratio = q, tri = loc, look = lk, lookN = 4, locked = ld, maps = u ? new[] { lu } : null, tol = new[] { look == null ? .02f : .05f }, seam = v => (u ? ((long)Mathf.RoundToInt(lu[v].x * 8192) << 24) ^ (uint)(Mathf.RoundToInt(lu[v].y * 8192) & 0xffffff) : 0, N(v) << 32 ^ (col != null ? (long)(col[back[v]].r << 16 | col[back[v]].g << 8 | col[back[v]].b) : 0)) }); if (res.to >= n) break; var now = res.tri.SelectMany(x => x).Select(x => res.src[x]).ToArray(); if (now.Length > 0 && Close(lp, flat, now, tol) && Close(lp, now, flat, tol)) { best = res; break; } }
            }
            int off = src.Count; if (best != null) { src.AddRange(best.src.Select(x => back[x])); nrm.AddRange(best.n); for (int s = 0; s < S; s++) o3[s].AddRange(best.tri[s].Select(x => x + off)); } else { src.AddRange(back); nrm.AddRange(back.Select(v => nn[v].normalized)); for (int s = 0; s < S; s++) o3[s].AddRange(loc[s].Select(x => x + off)); }
        }
    }
    // is every corner, edge middle and centre of the first set of triangles within tol of the second?
    static bool Close(Vector3[] p, int[] from, int[] to, float tol)
    {
        int n = to.Length / 3; float t2 = tol * tol; var lo = new Vector3[n]; var hi = new Vector3[n]; for (int i = 0; i < n; i++) { var a = p[to[i * 3]]; var b = p[to[i * 3 + 1]]; var c = p[to[i * 3 + 2]]; lo[i] = Vector3.Min(a, Vector3.Min(b, c)) - Vector3.one * tol; hi[i] = Vector3.Max(a, Vector3.Max(b, c)) + Vector3.one * tol; } var seen = new HashSet<Vector3>();
        bool Near(Vector3 q) { if (!seen.Add(q)) return true; for (int i = 0; i < n; i++) { if (q.x < lo[i].x || q.y < lo[i].y || q.z < lo[i].z || q.x > hi[i].x || q.y > hi[i].y || q.z > hi[i].z) continue; if ((q - Nearest(q, p[to[i * 3]], p[to[i * 3 + 1]], p[to[i * 3 + 2]])).sqrMagnitude <= t2) return true; } return false; }
        for (int i = 0; i < from.Length; i += 3) { var a = p[from[i]]; var b = p[from[i + 1]]; var c = p[from[i + 2]]; if (!Near(a) || !Near(b) || !Near(c) || !Near((a + b + c) / 3) || !Near((a + b) / 2) || !Near((b + c) / 2) || !Near((a + c) / 2)) return false; } return true;
    }
    static Vector3 Nearest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var ab = b - a; var ac = c - a; var ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a; var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b; float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / Mathf.Max(1e-20f, d1 - d3));
        var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c; float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / Mathf.Max(1e-20f, d2 - d6)); float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / Mathf.Max(1e-20f, d4 - d3 + (d5 - d6))); float den = 1 / Mathf.Max(1e-20f, va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
    }

    static readonly HashSet<string> LimitFields = new HashSet<string> { "maxAngleX", "maxAngleXCurve", "maxAngleZ", "maxAngleZCurve", "limitRotation", "limitRotationXCurve", "limitRotationYCurve", "limitRotationZCurve" };
    static readonly HashSet<string> Loose = new HashSet<string> { "rootTransform", "showGizmos", "boneOpacity", "limitOpacity", "allowGrabbing", "allowPosing", "grabFilter", "poseFilter", "snapToHand", "version", "configHasUpdated" };
    static string Say(object v) { if (v == null) return ""; if (v is AnimationCurve c) return string.Join(",", c.keys.Select(k => k.time + ":" + k.value)); if (v is UnityEngine.Object o) return o ? o.GetInstanceID().ToString() : ""; if (v is string s) return s; if (v is IEnumerable e) return string.Join(",", e.Cast<object>().Select(Say)); if (v.GetType().IsValueType && !v.GetType().IsPrimitive && !v.GetType().IsEnum && !(v is Vector3)) return JsonUtility.ToJson(v); return v.ToString(); }
    static void PhysBones(GameObject go, Dictionary<string, HashSet<string>> bind, Func<Transform, string> chain, Func<Transform, bool> animated, StringBuilder log)
    {
        var moved = new HashSet<Transform>(); foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh) { var b = r.bones; foreach (int i in new HashSet<int>(r.sharedMesh.GetAllBoneWeights().ToArray().Where(w => w.weight > .0005f).Select(w => w.boneIndex))) if (i < b.Length && b[i]) moved.Add(b[i]); } foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (!(r is SkinnedMeshRenderer)) moved.Add(r.transform);
        var all = go.GetComponentsInChildren<VRCPhysBone>(true).ToList(); int n0 = all.Count; Transform Root(VRCPhysBone p) => p.rootTransform ? p.rootTransform : p.transform;
        foreach (var p in all.ToArray()) if (string.IsNullOrEmpty(p.parameter) && !Root(p).GetComponentsInChildren<Transform>(true).Any(t => moved.Contains(t) || t.GetComponents<Component>().Any(c => c && (c is Renderer || c is AudioSource || c is Light || c is ParticleSystem || c.GetType().Name.Contains("Contact") || c.GetType().Name.Contains("Constraint"))))) { log.AppendLine("phys bone moves nothing, removed: " + p.name); all.Remove(p); UnityEngine.Object.DestroyImmediate(p); }
        var fields = typeof(VRCPhysBone).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => !f.IsNotSerialized && !Loose.Contains(f.Name) && !f.Name.StartsWith("foldout")).ToArray(); var clusters = new List<List<VRCPhysBone>>(); var keys = new List<string>(); int limitNone = 0;
        foreach (var p in all)
        {
            var rt = Root(p); if (!string.IsNullOrEmpty(p.parameter) || (p.ignoreTransforms != null && p.ignoreTransforms.Any(x => x)) || animated(p.transform) || rt.GetComponentsInChildren<Transform>(true).Any(animated) || !p.enabled || rt.childCount != 1) continue;
            bool lim = (int)p.limitType != limitNone; string k = rt.parent.GetInstanceID() + "|" + chain(p.transform) + "|" + string.Join(";", fields.Where(f => !LimitFields.Contains(f.Name)).Select(f => f.Name + "=" + Say(f.GetValue(p)))) + (lim ? "|" + p.maxAngleX + "|" + p.maxAngleZ + "|" + string.Join(";", fields.Where(f => LimitFields.Contains(f.Name) && f.Name.EndsWith("Curve")).Select(f => Say(f.GetValue(p)))) : "");
            int hit = -1; for (int i = 0; i < clusters.Count && hit < 0; i++) { if (keys[i] != k) continue; var a = clusters[i][0].limitRotation; var b = p.limitRotation; if (!lim || (Mathf.Abs(a.x - b.x) < SameTurn && Mathf.Abs(a.y - b.y) < SameTurn && Mathf.Abs(a.z - b.z) < SameTurn)) hit = i; } if (hit < 0) { clusters.Add(new List<VRCPhysBone> { p }); keys.Add(k); } else clusters[hit].Add(p);
        }
        int made = 0; foreach (var c in clusters.Where(c => c.Count > 1)) { var first = c[0]; var par = Root(first).parent; var g = new GameObject("PhysBones " + ++made + " " + Root(first).name); g.transform.SetParent(par, false); log.AppendLine("one phys bone for: " + string.Join(", ", c.Select(p => Root(p).name))); var roots = c.Select(Root).ToArray(); foreach (var t in roots) t.SetParent(g.transform, true); first.rootTransform = g.transform; first.multiChildType = VRC.Dynamics.VRCPhysBoneBase.MultiChildType.Ignore; foreach (var p in c.Skip(1)) UnityEngine.Object.DestroyImmediate(p); }
        log.AppendLine("phys bones " + n0 + " to " + go.GetComponentsInChildren<VRCPhysBone>(true).Length);
    }

    // ---------------------------------------------------------------- build each avatar both ways, play the same thing on both, and compare the pictures
    static string Stats(GameObject go) { var st = new AvatarPerformanceStats(false); AvatarPerformance.CalculatePerformanceStats(go.name, go, st, false); string R(AvatarPerformanceCategory c) => " (" + st.GetPerformanceRatingForCategory(c) + ")"; return "triangles " + st.polyCount + R(AvatarPerformanceCategory.PolyCount) + ", skinned meshes " + st.skinnedMeshCount + R(AvatarPerformanceCategory.SkinnedMeshCount) + ", other meshes " + st.meshCount + R(AvatarPerformanceCategory.MeshCount) + ", slots " + st.materialCount + R(AvatarPerformanceCategory.MaterialCount) + ", phys bones " + st.physBone.Value.componentCount + R(AvatarPerformanceCategory.PhysBoneComponentCount) + " moving " + st.physBone.Value.transformCount + R(AvatarPerformanceCategory.PhysBoneTransformCount) + ", bones " + st.boneCount + R(AvatarPerformanceCategory.BoneCount) + ", textures " + st.textureMegabytes + " MB" + R(AvatarPerformanceCategory.TextureMegabytes) + ", overall" + R(AvatarPerformanceCategory.Overall); }
    [MenuItem("Tools/Avatar Optimise/Compare before and after", false, 20)]
    public static void Compare()
    {
        Directory.CreateDirectory(Out); var sb = new StringBuilder(DateTime.Now + "\n"); var trash = new List<UnityEngine.Object>(); bool off = Off; EditorPrefs.SetBool(Pref, false);
        try
        {
            foreach (var src in UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>().Where(a => !a.transform.parent && a.GetComponent<VRC.Core.PipelineManager>() && Avatars.Contains(a.GetComponent<VRC.Core.PipelineManager>().blueprintId)).ToArray())
            {
                sb.AppendLine("\n######## " + src.name); var pair = new GameObject[2]; for (int i = 0; i < 2; i++) { Skip = i == 0; LastLog = ""; var go = UnityEngine.Object.Instantiate(src.gameObject); trash.Add(go); go.name = src.name + (i == 0 ? " before" : " after"); go.transform.SetPositionAndRotation(new Vector3(200 + i * 40, 0, 0), Quaternion.identity); go.SetActive(true); var w = System.Diagnostics.Stopwatch.StartNew(); nadena.dev.ndmf.AvatarProcessor.ProcessAvatar(go); pair[i] = go; sb.AppendLine((i == 0 ? "before: " : "after:  ") + Stats(go) + " | built in " + w.Elapsed.TotalSeconds.ToString("F0") + "s"); if (i == 1) sb.AppendLine(LastLog); foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.forceMatrixRecalculationPerRender = true; } Skip = false;
                var lamp = new GameObject("l"); trash.Add(lamp); var li = lamp.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = .6f; lamp.transform.rotation = Quaternion.Euler(35, 200, 0); var cam = new GameObject("c"); trash.Add(cam); var c0 = cam.AddComponent<Camera>(); c0.clearFlags = CameraClearFlags.SolidColor; c0.backgroundColor = new Color(.35f, .4f, .45f); c0.nearClipPlane = .02f; c0.farClipPlane = 25; const int W = 560, H = 720; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; c0.targetTexture = rt;
                var gs = new PlayableGraph[2]; var act = new AnimatorControllerPlayable[2]; var fx = new AnimatorControllerPlayable[2]; var an = pair.Select(g => g.GetComponent<Animator>()).ToArray(); var fxMask = new AvatarMask(); for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) fxMask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
                for (int i = 0; i < 2; i++) { an[i].applyRootMotion = false; an[i].cullingMode = AnimatorCullingMode.AlwaysAnimate; an[i].runtimeAnimatorController = null; var ctl = pair[i].GetComponent<VRCAvatarDescriptor>().baseAnimationLayers.Where(l => l.animatorController).ToDictionary(l => l.type, l => l.animatorController); gs[i] = PlayableGraph.Create("Opt" + i); gs[i].SetTimeUpdateMode(DirectorUpdateMode.Manual); fx[i] = AnimatorControllerPlayable.Create(gs[i], ctl[VRCAvatarDescriptor.AnimLayerType.FX]); bool hasAct = ctl.TryGetValue(VRCAvatarDescriptor.AnimLayerType.Action, out var ac); var mix = AnimationLayerMixerPlayable.Create(gs[i], 2); if (hasAct) { act[i] = AnimatorControllerPlayable.Create(gs[i], ac); gs[i].Connect(act[i], 0, mix, 0); mix.SetInputWeight(0, 1); } gs[i].Connect(fx[i], 0, mix, 1); mix.SetInputWeight(1, 1); mix.SetLayerMaskFromAvatarMask(1, fxMask); AnimationPlayableOutput.Create(gs[i], "o", an[i]).SetSourcePlayable(mix); gs[i].Play(); }
                var names = src.GetComponent<VRCAvatarDescriptor>(); var pars = pair[0].GetComponent<VRCAvatarDescriptor>().expressionParameters.parameters.Where(p => p.valueType == VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.ValueType.Bool && !p.name.Contains("Initialize")).ToArray(); var ready = pair[0].GetComponent<VRCAvatarDescriptor>().expressionParameters.parameters.Where(p => p.name.Contains("Initialize")).Select(p => p.name).ToArray(); var sheet = new List<Texture2D>(); try
                {
                    void SetAll(string on) { for (int i = 0; i < 2; i++) foreach (var n in ready) fx[i].SetBool(n, true); for (int i = 0; i < 2; i++) foreach (var p in pars) { bool v = p.name == on || (on == "" && p.defaultValue > .5f); fx[i].SetBool(p.name, v); if (act[i].IsValid()) act[i].SetBool(p.name, v); } }
                    void Step(float s) { for (int i = 0; i < 2; i++) for (float x = 0; x < s; x += .02f) gs[i].Evaluate(.02f); }
                    void Snap(string what, Vector3 from, float up, float fov) { var t2 = new Texture2D[2]; for (int i = 0; i < 2; i++) { var q = an[i].GetBoneTransform(HumanBodyBones.Hips).position; q.y = up; cam.transform.position = q + from; cam.transform.LookAt(q); c0.fieldOfView = fov; c0.Render(); RenderTexture.active = rt; t2[i] = new Texture2D(W, H, TextureFormat.RGB24, false); t2[i].ReadPixels(new Rect(0, 0, W, H), 0, 0); t2[i].Apply(); RenderTexture.active = null; } var a = t2[0].GetPixels32(); var b = t2[1].GetPixels32(); var dif = new Texture2D(W, H, TextureFormat.RGB24, false); var o = new Color32[a.Length]; long sum = 0; int big = 0; for (int i = 0; i < a.Length; i++) { int m = Mathf.Max(Mathf.Abs(a[i].r - b[i].r), Mathf.Max(Mathf.Abs(a[i].g - b[i].g), Mathf.Abs(a[i].b - b[i].b))); sum += m; if (m > 40) big++; byte z = (byte)Mathf.Min(255, m * 3); o[i] = new Color32(z, z, z, 255); } dif.SetPixels32(o); dif.Apply(); sb.AppendLine("  " + what + ": average change " + (sum / (float)a.Length).ToString("F2") + " of 255, clearly different " + (100f * big / a.Length).ToString("F2") + "%"); sheet.Add(t2[0]); sheet.Add(t2[1]); sheet.Add(dif); }
                    SetAll(""); Step(1); Snap("start, front", new Vector3(0, .1f, 3.4f), .72f, 26); Snap("start, back", new Vector3(0, .1f, -3.4f), .72f, 26); Snap("start, close", new Vector3(.3f, 0, 1.5f), 1.05f, 26); Snap("chains at the neck", new Vector3(.1f, .05f, .62f), .93f, 22); Snap("chains on the trousers", new Vector3(.75f, 0, .55f), .5f, 26);
                    foreach (var p in pars.Where(p => !p.name.StartsWith("Option_"))) { SetAll(p.name); Step(p.name.StartsWith("RISV4") ? 1 : 7); if (p.name.StartsWith("RISV4")) { Snap(p.name + ", front", new Vector3(0, .1f, 3.4f), .72f, 26); Snap(p.name + ", side", new Vector3(2.4f, .1f, 2.4f), .72f, 26); Snap(p.name + ", close", new Vector3(.2f, 0, 1.4f), .55f, 28); } else { Snap(p.name, new Vector3(.4f, .25f, 3.6f), .8f, 34); Snap(p.name + ", close", new Vector3(.2f, .1f, 1.7f), .95f, 34); } SetAll("none"); Step(1.2f); }
                    foreach (var p in pars.Where(p => p.name.StartsWith("Option_"))) { SetAll(p.name); for (int i = 0; i < 2; i++) foreach (var q in pars.Where(q => q.name.StartsWith("RISV4") && q.defaultValue > .5f)) fx[i].SetBool(q.name, true); Step(1); Snap(p.name, new Vector3(0, .15f, .9f), 1.04f, 24); }
                }
                finally { foreach (var g in gs) if (g.IsValid()) g.Destroy(); }
                const int K = 4; int rows = (sheet.Count / 3 + K - 1) / K; var tex = new Texture2D(W / 2 * 3 * K, H / 2 * rows, TextureFormat.RGB24, false); for (int i = 0; i < sheet.Count; i++) { var s = sheet[i].GetPixels32(); var h = new Color32[W / 2 * (H / 2)]; for (int y = 0; y < H / 2; y++) for (int x = 0; x < W / 2; x++) h[y * (W / 2) + x] = s[y * 2 * W + x * 2]; tex.SetPixels32((i / 3 % K * 3 + i % 3) * (W / 2), (rows - 1 - i / 3 / K) * (H / 2), W / 2, H / 2, h); } File.WriteAllBytes(Out + src.name + ".jpg", tex.EncodeToJPG(90));
                for (int i = 0; i < sheet.Count; i += 3) { var two = new Texture2D(W * 2, H, TextureFormat.RGB24, false); two.SetPixels32(0, 0, W, H, sheet[i].GetPixels32()); two.SetPixels32(W, 0, W, H, sheet[i + 1].GetPixels32()); File.WriteAllBytes(Out + src.name + "_" + (i / 3).ToString("00") + ".jpg", two.EncodeToJPG(93)); }
                c0.targetTexture = null; foreach (var t in trash) if (t) UnityEngine.Object.DestroyImmediate(t); trash.Clear();
            }
            sb.AppendLine("COMPARE DONE");
        }
        catch (Exception e) { sb.AppendLine("FAILED " + e); throw; }
        finally { Skip = false; EditorPrefs.SetBool(Pref, off); foreach (var t in trash) if (t) UnityEngine.Object.DestroyImmediate(t); nadena.dev.ndmf.AvatarProcessor.CleanTemporaryAssets(); File.WriteAllText(Out + "compare.txt", sb.ToString()); }
    }

    // ---------------------------------------------------------------- hair: play mode twice, with and without the optimiser, moving the avatars the same way and measuring how far each strand swings
    static int phase; static float t0; static Dictionary<string, float>[] swing; static StringBuilder hair; static float frame;
    [MenuItem("Tools/Avatar Optimise/Test that the hair still moves", false, 21)]
    public static void HairTest() { if (EditorApplication.isPlayingOrWillChangePlaymode) return; Directory.CreateDirectory(Out); File.Delete(Out + "hair.txt"); hair = new StringBuilder(DateTime.Now + "\n"); swing = new[] { new Dictionary<string, float>(), new Dictionary<string, float>() }; phase = 0; Skip = true; EditorApplication.update -= HairTick; EditorApplication.update += HairTick; EditorApplication.isPlaying = true; frame = -1; }
    static Dictionary<Transform, Quaternion> rest; static Dictionary<Transform, Vector3> home;
    static void HairTick()
    {
        try
        {
            if (!EditorApplication.isPlaying) { if (frame < 0 || EditorApplication.isPlayingOrWillChangePlaymode) return; frame = -1; phase++; if (phase == 1) { Skip = false; EditorApplication.isPlaying = true; } else HairEnd(null); return; }
            Application.runInBackground = true; EditorApplication.QueuePlayerLoopUpdate(); if (frame < 0) { frame = 0; Time.captureDeltaTime = 1 / 60f; rest = new Dictionary<Transform, Quaternion>(); home = new Dictionary<Transform, Vector3>(); lastCount = Time.frameCount; }
            if (Time.frameCount == lastCount) return; lastCount = Time.frameCount; frame++; var avs = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>().Where(a => a.GetComponent<VRC.Core.PipelineManager>() && Avatars.Contains(a.GetComponent<VRC.Core.PipelineManager>().blueprintId)).ToArray();
            if (frame == 90) foreach (var a in avs) { home[a.transform] = a.transform.position; foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (var b in r.bones) if (b) foreach (var x in new[] { b }) if (x.GetComponentsInParent<Transform>().Any(q => q.name == "Head") && x.name != "Head") rest[x] = x.localRotation; }
            if (frame > 90 && frame < 330) foreach (var a in avs) { if (!home.TryGetValue(a.transform, out var h)) continue; float t = (frame - 90) / 60f; a.transform.position = h + new Vector3(Mathf.Sin(t * 7) * .25f, 0, Mathf.Sin(t * 5) * .15f); a.transform.rotation = Quaternion.Euler(0, Mathf.Sin(t * 4) * 35, 0); }
            if (frame > 90 && frame < 330) foreach (var kv in rest) if (kv.Key) { var a = kv.Key.GetComponentInParent<VRCAvatarDescriptor>(); string n = (a ? a.name : "?").Replace("(Clone)", "") + "/" + kv.Key.name; float g = Quaternion.Angle(kv.Key.localRotation, kv.Value); if (!swing[phase].TryGetValue(n, out var m) || g > m) swing[phase][n] = g; }
            if (frame == 335) { hair.AppendLine((phase == 0 ? "before" : "after") + ": avatars " + avs.Length + ", phys bones " + string.Join(" and ", avs.Select(a => a.name + " " + a.GetComponentsInChildren<VRCPhysBone>(true).Length + " (meshes " + a.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length + ", id " + a.GetComponent<VRC.Core.PipelineManager>().blueprintId + ")")) + ", bones watched " + rest.Count); Time.captureDeltaTime = 0; EditorApplication.isPlaying = false; }
        }
        catch (Exception e) { HairEnd(e); }
    }
    static int lastCount;
    static void HairEnd(Exception e)
    {
        EditorApplication.update -= HairTick; Skip = false; Time.captureDeltaTime = 0; if (EditorApplication.isPlaying) EditorApplication.isPlaying = false; var rows = swing[0].Where(k => k.Value > .5f || (swing[1].TryGetValue(k.Key, out var w) && w > .5f)).Select(k => (k.Key, k.Value, swing[1].TryGetValue(k.Key, out var w) ? w : -1)).ToArray();
        hair.AppendLine("strands that swing before: " + rows.Count(r => r.Item2 > .5f) + ", of those still swinging after: " + rows.Count(r => r.Item2 > .5f && r.Item3 > .5f)); foreach (var r in rows.OrderByDescending(r => Mathf.Abs(r.Item2 - r.Item3)).Take(40)) hair.AppendLine("  " + r.Item1 + ": " + r.Item2.ToString("F1") + " to " + r.Item3.ToString("F1") + " degrees"); hair.AppendLine("play mode " + EditorApplication.isPlaying); hair.AppendLine(e == null ? "HAIR DONE" : "FAILED " + e); File.WriteAllText(Out + "hair.txt", hair.ToString());
    }
}
#endif
// The SDK panel can hold on to a test avatar after this has run. If its avatar list stops working, reload scripts or restart Unity.
