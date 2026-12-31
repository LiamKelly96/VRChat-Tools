// Breaks a merged model into separate pieces that move like any other object. World Tools > Move parts of a model opens a small window:
//   Break apart  splits the selected model into a few chunks (roof, floor, base...). Set how many with the slider. Big ones split into things (a house, a tree) first: break one of those again to go further.
//   Lock together  joins the pieces up again where they are now.
//   Put back     returns the selected model to how it was built.
// It never listens to the mouse, so it can't get in the way of the Scene view. The built models are never changed: pieces go in Assets/WorldTools_Made/Unlocked.
// If your world is built from code, a new build remakes the scene, so changes worth keeping have to go in the code.
#if UNITY_EDITOR
using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.SceneManagement;
public class WorldUnlock : EditorWindow
{
    const string Dir = "Assets/WorldTools_Made/Unlocked", Cut = "cut|", Piece = "piece|"; const int Few = 150; const float Big = 12; static int chunks = 4; static MeshFilter last; static string said = "Click something in the Scene, then Break apart.";

    [MenuItem("World Tools/Move parts of a model/Open the window", false, 54)] static void Open() { var w = GetWindow<WorldUnlock>(true, "Unlock pieces"); w.minSize = new Vector2(320, 240); w.Show(); }
    void OnSelectionChange() { Repaint(); }
    void OnGUI()
    {
        var g = Selection.activeGameObject; var big = new GUIStyle(GUI.skin.button) { fontSize = 14, fixedHeight = 36, alignment = TextAnchor.MiddleCenter };
        GUILayout.Space(6); GUILayout.BeginHorizontal(); GUILayout.Label("How many chunks: " + chunks, GUILayout.Width(135)); chunks = Mathf.RoundToInt(GUILayout.HorizontalSlider(chunks, 2, 40)); GUILayout.EndHorizontal(); // no box to type in: it would swallow the next click
        GUILayout.Label("Selected: " + (g ? g.name : "nothing"), EditorStyles.boldLabel); EditorGUI.BeginDisabledGroup(!g || EditorApplication.isPlaying);
        
        if (Press("Break apart", big)) EditorApplication.delayCall += BreakSelected; EditorGUI.EndDisabledGroup(); EditorGUI.BeginDisabledGroup((!g && !last) || EditorApplication.isPlaying); if (Press("Lock together (keeps your changes)", big)) EditorApplication.delayCall += LockSelected; if (Press("Put back (undoes your changes)", big)) EditorApplication.delayCall += PutBackSelected;
        EditorGUI.EndDisabledGroup(); GUILayout.Label(said, EditorStyles.wordWrappedLabel);
    }
    // Acts as soon as it is pressed. An ordinary button can miss the first click when the window isn't in focus.
    static bool Press(string s, GUIStyle look) { return EditorGUILayout.DropdownButton(new GUIContent(s), FocusType.Passive, look); }
    static void Say(string s) { said = s; foreach (var w in Resources.FindObjectsOfTypeAll<WorldUnlock>()) w.Repaint(); var v = SceneView.lastActiveSceneView; if (v) v.ShowNotification(new GUIContent(s), 3); }
    static bool Made(MeshFilter f) { return f && f.sharedMesh && f.sharedMesh.name.StartsWith(Piece); }
    static bool Broken(Transform t) { return t.Cast<Transform>().Any(c => Made(c.GetComponent<MeshFilter>())); }

    [MenuItem("World Tools/Move parts of a model/Break apart", false, 55)]
    static void BreakSelected()
    {
        var g = Selection.activeGameObject; if (!g) { Say("Click something first."); return; }
        var f = g.GetComponent<MeshFilter>(); if (!f && g.transform.parent && !g.GetComponent<Renderer>()) f = g.transform.parent.GetComponent<MeshFilter>(); // an invisible wall: use the thing it belongs to
        if (!f || !f.sharedMesh) { Say(g.name + " has no model of its own. Click the thing you can see."); return; }
        if (f.name == "Land" || f.name == "Far" || f.name.StartsWith("Land ")) { Say("That's the ground. It can't be broken up."); return; }
        if (Broken(f.transform)) { Say("Already broken apart. Click one of its pieces."); return; }
        if (AssetDatabase.GetAssetPath(f.sharedMesh) == "" || PrefabUtility.IsPartOfPrefabInstance(f)) { Say("That one can't be broken apart, but it moves by itself."); return; }
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Break apart"); int u = Undo.GetCurrentGroup(); int n = Break(f); last = f; Undo.CollapseUndoOperations(u); Selection.activeGameObject = null;
        Say(n < 2 ? f.name + " is one solid piece. It moves by itself." : "Now " + n + " pieces. Click one and move it.");
    }

    // ---- finding the parts: faces that share corners belong together
    class Parts { public int[] of; public List<Bounds> box = new List<Bounds>(); }
    static Parts Split(Mesh m)
    {
        var at = m.vertices; var up = new int[at.Length]; for (int i = 0; i < up.Length; i++) up[i] = i;
        System.Func<int, int> top = i => { while (up[i] != i) { up[i] = up[up[i]]; i = up[i]; } return i; };
        var seen = new Dictionary<Vector3Int, int>(at.Length);
        for (int i = 0; i < at.Length; i++) { var k = Vector3Int.RoundToInt(at[i] * 2000); int j; if (seen.TryGetValue(k, out j)) up[top(i)] = top(j); else seen[k] = i; }
        for (int s = 0; s < m.subMeshCount; s++) { if (m.GetTopology(s) != MeshTopology.Triangles) continue; var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { up[top(t[i])] = top(t[i + 1]); up[top(t[i + 1])] = top(t[i + 2]); } }
        var p = new Parts { of = new int[at.Length] }; var id = new Dictionary<int, int>();
        for (int i = 0; i < at.Length; i++) { int r = top(i), n; if (!id.TryGetValue(r, out n)) { id[r] = n = p.box.Count; p.box.Add(new Bounds(at[i], Vector3.zero)); } p.of[i] = n; var b = p.box[n]; b.Encapsulate(at[i]); p.box[n] = b; }
        return p;
    }
    // Which parts stay together. A big model comes apart into things that don't touch (houses, trees). Anything else, and any crowd of tiny bits, is gathered up
    // smallest first, each into the closest neighbour of the most similar colour, until only a handful of chunks are left.
    static int[] Group(Parts p, Color[] paint, float size, int chunks, out int n)
    {
        int c = p.box.Count; var up = Enumerable.Range(0, c).ToArray(); System.Func<int, int> top = i => { while (up[i] != i) { up[i] = up[up[i]]; i = up[i]; } return i; }; int limit = chunks;
        if (c > Few)
        {
            float gap = .02f / size, big = Big / size; var b = p.box.Select(q => { q.Expand(gap); return q; }).ToArray(); var order = Enumerable.Range(0, c).Where(i => b[i].size.x < big && b[i].size.z < big).OrderBy(i => b[i].min.x).ToArray();
            for (int i = 0; i < order.Length; i++) for (int j = i + 1; j < order.Length && b[order[j]].min.x <= b[order[i]].max.x; j++) if (b[order[i]].Intersects(b[order[j]])) up[top(order[i])] = top(order[j]);
            if (Enumerable.Range(0, c).Select(top).Distinct().Count() == 1) for (int i = 0; i < c; i++) up[i] = i; else limit = Mathf.Max(chunks, 30);
        }
        var live = new List<int>(); var box = new Bounds[c]; var col = new Vector4[c]; var many = new float[c]; for (int i = 0; i < c; i++) { int r = top(i); var q = p.box[i]; float w = q.size.magnitude; if (many[r] == 0) { box[r] = q; live.Add(r); } else box[r].Encapsulate(q); col[r] += (Vector4)paint[i] * w; many[r] += w + 1e-6f; }
        while (live.Count > limit)
        {
            int s = live[0]; foreach (int i in live) if (box[i].size.sqrMagnitude < box[s].size.sqrMagnitude) s = i; int to = -1; float best = float.MaxValue;
            foreach (int i in live)
            {
                if (i == s) continue; Vector3 d = Vector3.Max(Vector3.zero, Vector3.Max(box[i].min - box[s].max, box[s].min - box[i].max)); var all = box[i]; all.Encapsulate(box[s]);
                float score = d.magnitude * size * 5 + ((Vector3)(col[i] / many[i]) - (Vector3)(col[s] / many[s])).magnitude * 2 + (all.size.magnitude - box[i].size.magnitude) * size * .5f; if (score < best) { best = score; to = i; }
            }
            up[s] = to; box[to].Encapsulate(box[s]); col[to] += col[s]; many[to] += many[s]; live.Remove(s);
        }
        var id = new Dictionary<int, int>(); var of = new int[c]; for (int i = 0; i < c; i++) { int r = top(i), k; if (!id.TryGetValue(r, out k)) id[r] = k = id.Count; of[i] = k; } n = id.Count; return of;
    }

    static int Break(MeshFilter f)
    {
        var m = f.sharedMesh; var tr = f.transform; var p = Split(m); int n; var paint = new Color[p.box.Count]; if (m.HasVertexAttribute(VertexAttribute.Color)) { var all0 = m.colors; for (int i = 0; i < all0.Length; i++) paint[p.of[i]] = all0[i]; } var group = Group(p, paint, Mathf.Max(.0001f, Mathf.Abs(tr.lossyScale.x)), chunks, out n); if (n < 2) return n;
        var box = new Bounds[n]; var had = new bool[n]; for (int i = 0; i < p.box.Count; i++) { int k = group[i]; if (had[k]) box[k].Encapsulate(p.box[i]); else { box[k] = p.box[i]; had[k] = true; } }
        // every corner is copied once into the piece it belongs to
        var v = m.vertices; var nm = m.normals; var tg = m.tangents; var cl = m.HasVertexAttribute(VertexAttribute.Color) ? m.colors : null; var uv = new List<Vector4>[8]; var dim = new int[8];
        for (int c = 0; c < 8; c++) { var at = (VertexAttribute)((int)VertexAttribute.TexCoord0 + c); if (!m.HasVertexAttribute(at)) continue; uv[c] = new List<Vector4>(); m.GetUVs(c, uv[c]); dim[c] = m.GetVertexAttributeDimension(at); }
        var from = new List<int>[n]; var map = new int[v.Length]; for (int k = 0; k < n; k++) from[k] = new List<int>(); for (int i = 0; i < v.Length; i++) { var l = from[group[p.of[i]]]; map[i] = l.Count; l.Add(i); }
        var subs = new List<KeyValuePair<int, List<int>>>[n]; for (int k = 0; k < n; k++) subs[k] = new List<KeyValuePair<int, List<int>>>();
        for (int s = 0; s < m.subMeshCount; s++)
        { if (m.GetTopology(s) != MeshTopology.Triangles) continue; var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var l = subs[group[p.of[t[i]]]]; if (l.Count == 0 || l[l.Count - 1].Key != s) l.Add(new KeyValuePair<int, List<int>>(s, new List<int>())); var o = l[l.Count - 1].Value; o.Add(map[t[i]]); o.Add(map[t[i + 1]]); o.Add(map[t[i + 2]]); } }

        if (!AssetDatabase.IsValidFolder("Assets/WorldTools_Made")) AssetDatabase.CreateFolder("Assets", "WorldTools_Made"); if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/WorldTools_Made", "Unlocked"); string label = tr.name; foreach (char c in Path.GetInvalidFileNameChars()) label = label.Replace(c, '_'); string file = AssetDatabase.GenerateUniqueAssetPath(Dir + "/" + label + " pieces.asset"); bool first = true;
        var ren = f.GetComponent<MeshRenderer>(); var looks = ren ? ren.sharedMaterials : new Material[0]; var walls = f.GetComponents<MeshCollider>().Where(c => c.sharedMesh == m).ToArray(); var flags = GameObjectUtility.GetStaticEditorFlags(tr.gameObject); var made = new List<GameObject>(); string stem = tr.name.EndsWith(" piece") ? tr.name.Substring(0, tr.name.Length - 6) : tr.name;
        for (int k = 0; k < n; k++)
        {
            if (subs[k].Count == 0) continue; var mid = new Vector3(box[k].center.x, box[k].min.y, box[k].center.z); var l = from[k];
            var q = new Mesh { name = Piece + string.Join(",", new[] { mid.x, mid.y, mid.z }.Select(x => x.ToString("R", CultureInfo.InvariantCulture))), indexFormat = l.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            q.vertices = l.Select(i => v[i] - mid).ToArray(); if (nm.Length > 0) q.normals = l.Select(i => nm[i]).ToArray(); if (tg.Length > 0) q.tangents = l.Select(i => tg[i]).ToArray(); if (cl != null) q.colors = l.Select(i => cl[i]).ToArray();
            for (int c = 0; c < 8; c++) { if (uv[c] == null) continue; if (dim[c] == 2) q.SetUVs(c, l.Select(i => (Vector2)uv[c][i]).ToList()); else if (dim[c] == 3) q.SetUVs(c, l.Select(i => (Vector3)uv[c][i]).ToList()); else q.SetUVs(c, l.Select(i => uv[c][i]).ToList()); }
            q.subMeshCount = subs[k].Count; for (int s = 0; s < subs[k].Count; s++) q.SetTriangles(subs[k][s].Value, s); q.RecalculateBounds();
            if (first) AssetDatabase.CreateAsset(q, file); else AssetDatabase.AddObjectToAsset(q, file); first = false;
            var g = new GameObject(stem + " piece"); Undo.RegisterCreatedObjectUndo(g, "Break apart"); if (g.scene != tr.gameObject.scene) SceneManager.MoveGameObjectToScene(g, tr.gameObject.scene);
            g.transform.SetParent(tr, false); g.transform.localPosition = mid; g.layer = tr.gameObject.layer; g.AddComponent<MeshFilter>().sharedMesh = q; var r = g.AddComponent<MeshRenderer>();
            if (ren) { EditorUtility.CopySerialized(ren, r); r.enabled = true; r.sharedMaterials = subs[k].Select(s => looks.Length == 0 ? null : looks[Mathf.Min(s.Key, looks.Length - 1)]).ToArray(); } if (walls.Length > 0) g.AddComponent<MeshCollider>().sharedMesh = q;
            GameObjectUtility.SetStaticEditorFlags(g, flags); made.Add(g);
        }
        AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(file)); // Unity names the first mesh in a file after the file, so it is named again
        var one = made[0].GetComponent<MeshFilter>().sharedMesh; if (!one.name.StartsWith(Piece)) { var a = made[0].transform.localPosition; one.name = Piece + string.Join(",", new[] { a.x, a.y, a.z }.Select(x => x.ToString("R", CultureInfo.InvariantCulture))); EditorUtility.SetDirty(one); }
        if (ren) { Undo.RecordObject(ren, "Break apart"); ren.enabled = false; } foreach (var c in walls) { Undo.RecordObject(c, "Break apart"); c.enabled = false; }

        // invisible walls go with the smallest piece they fit
        var area = made.Select(g => { var b = g.GetComponent<MeshRenderer>().bounds; b.Expand(.3f); return b; }).ToArray(); var all = area[0]; foreach (var b in area) all.Encapsulate(b);
        foreach (var root in tr.gameObject.scene.GetRootGameObjects()) foreach (var c in root.GetComponentsInChildren<Collider>())
        {
            if (c.isTrigger || c is MeshCollider || c.transform.childCount > 0 || c.GetComponents<Component>().Length != 2 || !all.Contains(c.bounds.center) || PrefabUtility.IsPartOfPrefabInstance(c)) continue; var cb = c.bounds; int best = -1; float small = float.MaxValue;
            for (int k = 0; k < area.Length; k++) { var w = area[k]; float z = w.size.x * w.size.y * w.size.z; if (z < small && w.Contains(cb.center) && cb.size.x < w.size.x * 1.2f && cb.size.y < w.size.y * 1.6f && cb.size.z < w.size.z * 1.2f) { small = z; best = k; } }
            if (best >= 0) Undo.SetTransformParent(c.transform, made[best].transform, "Break apart");
        }
        return made.Count;
    }

    // ---- joining the pieces up where they are now
    [MenuItem("World Tools/Move parts of a model/Lock together", false, 56)]
    static void LockSelected()
    {
        var t = Selection.gameObjects.Select(g => g.transform).Select(x => { MeshFilter top = null; for (; x; x = x.parent) if (Broken(x)) top = x.GetComponent<MeshFilter>(); return top; }).Where(f => f).Distinct().ToList(); if (t.Count == 0 && !Selection.activeGameObject && last && Broken(last.transform)) t.Add(last);
        if (t.Count == 0) { Say("Click something you broke apart first."); return; }
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Lock together"); int u = Undo.GetCurrentGroup(); foreach (var f in t) Lock(f); Undo.CollapseUndoOperations(u); Selection.objects = t.Select(f => (Object)f.gameObject).ToArray(); Say("Locked together.");
    }
    static void Lock(MeshFilter f)
    {
        var tr = f.transform; var old = f.sharedMesh; var ren = f.GetComponent<MeshRenderer>(); var looks = ren.sharedMaterials.ToList(); var bits = f.GetComponentsInChildren<MeshFilter>().Where(k => k != f && Made(k)).ToArray(); var show = bits.Where(k => { var q = k.GetComponent<MeshRenderer>(); return q && q.enabled; }).ToArray();
        foreach (var k in show) foreach (var m in k.GetComponent<MeshRenderer>().sharedMaterials) if (!looks.Contains(m)) looks.Add(m);
        var parts = new List<CombineInstance>(); var temp = new List<Mesh>();
        foreach (var m in looks)
        {
            var c = new List<CombineInstance>(); if (looks.IndexOf(m) == temp.Count) foreach (var k in show) { var ms = k.GetComponent<MeshRenderer>().sharedMaterials; for (int s = 0; s < k.sharedMesh.subMeshCount && s < ms.Length; s++) if (ms[s] == m) c.Add(new CombineInstance { mesh = k.sharedMesh, subMeshIndex = s, transform = tr.worldToLocalMatrix * k.transform.localToWorldMatrix }); }
            var one = new Mesh { indexFormat = IndexFormat.UInt32 }; if (c.Count > 0) one.CombineMeshes(c.ToArray(), true, true); temp.Add(one); parts.Add(new CombineInstance { mesh = one, transform = Matrix4x4.identity });
        }
        // the name remembers which model it was built from, so Put back still works afterwards
        string home = old.name.StartsWith(Cut) ? old.name : old.name.StartsWith(Piece) ? null : Cut + AssetDatabase.GetAssetPath(old) + "|" + old.name;
        var all = new Mesh { name = home ?? old.name, indexFormat = IndexFormat.UInt32 }; all.CombineMeshes(parts.ToArray(), false, false); all.RecalculateBounds(); foreach (var q in temp) Object.DestroyImmediate(q);
        string label = tr.name; foreach (char c in Path.GetInvalidFileNameChars()) label = label.Replace(c, '_'); string name = all.name; AssetDatabase.CreateAsset(all, AssetDatabase.GenerateUniqueAssetPath(Dir + "/" + label + " locked.asset")); all.name = name; EditorUtility.SetDirty(all); AssetDatabase.SaveAssetIfDirty(all);
        foreach (var k in bits) foreach (var c in k.transform.Cast<Transform>().Where(x => !Made(x.GetComponent<MeshFilter>())).ToArray()) Undo.SetTransformParent(c, tr, "Lock together");
        foreach (var k in bits.Reverse()) Undo.DestroyObjectImmediate(k.gameObject);
        foreach (var c in f.GetComponents<MeshCollider>()) { Undo.RecordObject(c, "Lock together"); if (c.sharedMesh == old) c.sharedMesh = all; c.enabled = true; } Undo.RecordObject(f, "Lock together"); f.sharedMesh = all; Undo.RecordObject(ren, "Lock together"); ren.sharedMaterials = looks.ToArray(); ren.enabled = true;
    }

    // ---- putting it back
    [MenuItem("World Tools/Move parts of a model/Put back", false, 57)]
    static void PutBackSelected()
    {
        var all = Selection.gameObjects.Select(g => Broken(g.transform) ? g.transform : g.transform.parent && Broken(g.transform.parent) ? g.transform.parent : null).Where(t => t).Distinct().Select(t => t.GetComponent<MeshFilter>()).Where(f => f).ToList();
        all.AddRange(Selection.gameObjects.Select(g => g.GetComponent<MeshFilter>()).Where(f => f && f.sharedMesh && f.sharedMesh.name.StartsWith(Cut) && !all.Contains(f)));
        if (Selection.activeGameObject == null && last && Broken(last.transform)) all.Add(last);
        if (all.Count == 0) { Say("Click something you broke apart first."); return; }
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Put back"); int u = Undo.GetCurrentGroup(); int n = all.Count(PutBack); Undo.CollapseUndoOperations(u); Selection.objects = all.Where(f => f).Select(f => (Object)f.gameObject).ToArray(); if (n > 0) Say("Put back how it was.");
    }
    static bool PutBack(MeshFilter f)
    {
        var r = f.GetComponent<MeshRenderer>(); var looks = new List<Material>(r ? r.sharedMaterials : new Material[0]); Mesh was = null, now = f.sharedMesh;
        if (now.name.StartsWith(Cut)) { var home = now.name.Substring(Cut.Length).Split(new[] { '|' }, 2); was = AssetDatabase.LoadAllAssetsAtPath(home[0]).OfType<Mesh>().FirstOrDefault(m => m.name == home[1]) ?? AssetDatabase.LoadAssetAtPath<Mesh>(home[0]); if (!was) { Say("The built model has gone. Use Ctrl + Z."); return false; } }
        foreach (var t in f.transform.Cast<Transform>().ToArray())
        {
            var pf = t.GetComponent<MeshFilter>(); if (!Made(pf)) continue; if (Broken(t)) PutBack(pf); var q = pf.sharedMesh.name.Substring(Piece.Length).Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
            Undo.RecordObject(t, "Put back"); t.localPosition = new Vector3(q[0], q[1], q[2]); t.localRotation = Quaternion.identity; t.localScale = Vector3.one; foreach (var c in t.Cast<Transform>().ToArray()) Undo.SetTransformParent(c, f.transform, "Put back");
            foreach (var m in t.GetComponent<MeshRenderer>().sharedMaterials) if (!looks.Contains(m)) looks.Add(m); Undo.DestroyObjectImmediate(t.gameObject);
        }
        foreach (var c in f.GetComponents<MeshCollider>()) { Undo.RecordObject(c, "Put back"); c.enabled = true; if (was && c.sharedMesh == now) c.sharedMesh = was; }
        if (was) { Undo.RecordObject(f, "Put back"); f.sharedMesh = was; } if (r) { Undo.RecordObject(r, "Put back"); r.enabled = true; if (was && was.subMeshCount == looks.Count) r.sharedMaterials = looks.ToArray(); } return true;
    }
}
#endif
