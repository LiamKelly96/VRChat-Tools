// Finds animations that stop an avatar lip syncing, and proves whether it still can. Changes nothing in the scene.
// With Write Defaults on, any shape that a clip touches is put back to rest on every frame, even while its toggle is off. If that shape is one VRChat talks with, the mouth stays shut.
// Tools > Viseme Check builds a temporary copy of every avatar in the scene that has a Modular Avatar merge on it (or the selected avatar), then writes VisemeCheck/log.txt:
//   - every clip in the finished FX layer that touches a talking shape
//   - a test that moves each talking shape the way VRChat does and sees if it stays, before, and after each on/off parameter is switched on and off again, with Write Defaults as built, all on and all off
#if UNITY_EDITOR
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEditor.Animations; using UnityEngine; using UnityEngine.Animations; using UnityEngine.Playables; using VRC.SDK3.Avatars.Components; using VRC.SDK3.Avatars.ScriptableObjects;
public static class VisemeCheck
{
    [MenuItem("Tools/Viseme Check")]
    public static void Run()
    {
        var sel = Selection.activeGameObject ? Selection.activeGameObject.GetComponentInParent<VRCAvatarDescriptor>() : null;
        var all = sel ? new[] { sel } : UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>(true).Where(d => d.GetComponentInChildren<nadena.dev.modular_avatar.core.ModularAvatarMergeAnimator>(true)).ToArray();
        foreach (var d in all) Check(d.gameObject); Note("ALL DONE");
    }
    static void Note(string s) { Directory.CreateDirectory("VisemeCheck"); File.AppendAllText("VisemeCheck/log.txt", s + "\n"); Debug.Log("[Viseme Check] " + s); }
    static IEnumerable<AnimatorState> States(AnimatorStateMachine m) { return m.states.Select(x => x.state).Concat(m.stateMachines.SelectMany(x => States(x.stateMachine))); }
    public static bool Check(GameObject src)
    {
        GameObject go = null; var sb = new StringBuilder(DateTime.Now + " " + src.name + "\n"); bool good = true;
        try
        {
            go = UnityEngine.Object.Instantiate(src); go.name = src.name + "_VisemeCheck"; go.transform.position = new Vector3(300, 0, 0); go.SetActive(true); nadena.dev.ndmf.AvatarProcessor.ProcessAvatar(go);
            var d = go.GetComponent<VRCAvatarDescriptor>(); var face = d.VisemeSkinnedMesh; var talk = (d.VisemeBlendShapes ?? new string[0]).Where(x => !string.IsNullOrEmpty(x) && face.sharedMesh.GetBlendShapeIndex(x) >= 0).Distinct().ToArray(); string path = AnimationUtility.CalculateTransformPath(face.transform, go.transform);
            var fx = (AnimatorController)d.baseAnimationLayers.First(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX).animatorController; var states = fx.layers.Where(l => l.stateMachine).SelectMany(l => States(l.stateMachine)).ToArray();
            sb.AppendLine("  face " + path + ", " + talk.Length + " talking shapes, states with Write Defaults on " + states.Count(s => s.writeDefaultValues) + ", off " + states.Count(s => !s.writeDefaultValues));
            foreach (var c in fx.animationClips.Distinct()) { var hit = AnimationUtility.GetCurveBindings(c).Where(b => b.path == path && b.propertyName.StartsWith("blendShape.") && talk.Contains(b.propertyName.Substring(11))).ToArray(); if (hit.Length > 0) { good = false; sb.AppendLine("  TOUCHES TALKING SHAPES: " + c.name + " (" + hit.Length + ")"); } }
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.runtimeAnimatorController = null; var was = states.ToDictionary(s => s, s => s.writeDefaultValues); var own = new HashSet<string>(fx.parameters.Where(p => p.type == AnimatorControllerParameterType.Bool).Select(p => p.name)); var bools = d.expressionParameters ? d.expressionParameters.parameters.Where(p => p != null && p.valueType == VRCExpressionParameters.ValueType.Bool && own.Contains(p.name)).Select(p => p.name).Distinct().ToArray() : new string[0];
            foreach (var mode in new[] { "as built", "all on", "all off" })
            {
                foreach (var s in states) s.writeDefaultValues = mode == "as built" ? was[s] : mode == "all on";
                var g = PlayableGraph.Create("VisemeCheck"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual); var p = AnimatorControllerPlayable.Create(g, fx); AnimationPlayableOutput.Create(g, "o", an).SetSourcePlayable(p); g.Play();
                try
                {
                    Action<float> run = sec => { for (float x = 0; x < sec; x += .05f) g.Evaluate(.05f); };
                    Func<string> mouth = () => { var stuck = new List<string>(); foreach (var t in talk) { int i = face.sharedMesh.GetBlendShapeIndex(t); float r = face.GetBlendShapeWeight(i); face.SetBlendShapeWeight(i, 60); run(.1f); if (Mathf.Abs(face.GetBlendShapeWeight(i) - 60) > 1) stuck.Add(t); face.SetBlendShapeWeight(i, r); } return stuck.Count == 0 ? null : stuck.Count + " of " + talk.Length + " held still"; };
                    run(.5f); var bad = new List<string>(); var w = mouth(); if (w != null) bad.Add("everything off: " + w); foreach (var b in bools) { p.SetBool(b, true); run(1); p.SetBool(b, false); run(1.5f); w = mouth(); if (w != null) bad.Add("after " + b + ": " + w); }
                    if (bad.Count > 0) good = false; sb.AppendLine("  Write Defaults " + mode + ": " + (bad.Count == 0 ? "lip sync works, before and after all " + bools.Length + " toggles" : "LIP SYNC BROKEN. " + string.Join("; ", bad.Take(3)) + (bad.Count > 3 ? "; and " + (bad.Count - 3) + " more" : "")));
                }
                finally { g.Destroy(); }
            }
            sb.AppendLine(good ? "  PASSED" : "  FAILED"); 
        }
        catch (Exception e) { good = false; sb.AppendLine("  CHECK FAILED TO RUN " + e); }
        finally { if (go) UnityEngine.Object.DestroyImmediate(go); nadena.dev.ndmf.AvatarProcessor.CleanTemporaryAssets(); Note(sb.ToString()); }
        return good;
    }
}
#endif
