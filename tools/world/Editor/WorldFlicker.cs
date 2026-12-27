// World Tools > Fix flickering boxes
//
// Finds boxes whose faces sit in exactly the same place, facing the same way (the renderer can't decide which to draw,
// so they flicker), and pulls the smaller face back by 3 mm. Works on the selection, or on the whole scene with nothing
// selected. Only Unity cubes lined up with the world are checked. "Check > Models" finds the rest. Undo works.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class WorldFlicker
{
    const float Same = 0.0015f;  // faces closer than this count as "in the same place"
    const float Nudge = 0.003f;  // how far the smaller face is pulled back

    struct Face
    {
        public Transform t;
        public int axis;       // 0 x, 1 y, 2 z (world)
        public int sign;       // +1 / -1
        public float plane;    // world position of the face along the axis
        public Vector2 min, max; // the face's extent along the other two world axes
        public float area;
    }

    [MenuItem("World Tools/Fix flickering boxes", false, 51)]
    public static void Menu()
    {
        var roots = Selection.gameObjects.Length > 0 ? Selection.gameObjects : UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        Go(roots);
    }
    public static int Go(GameObject[] roots)
    {
        int n, left; string report = Fix(roots, out n, out left);
        if (n > 0) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(roots[0].scene);
        WorldTools.Report("flicker.txt", "fixed " + n + ", couldn't fix " + left + "\n" + report); return n;
    }

    public static string Fix(GameObject[] roots, out int fixedCount, out int left)
    {
        var log = new StringBuilder();
        fixedCount = 0;
        left = 0;
        for (int pass = 0; pass < 12; pass++)
        {
            List<Face> faces = Collect(roots);
            var done = new HashSet<Transform>();
            int found = 0;
            for (int i = 0; i < faces.Count; i++)
            {
                for (int j = i + 1; j < faces.Count; j++)
                {
                    Face a = faces[i], b = faces[j];
                    if (a.t == b.t || a.axis != b.axis || a.sign != b.sign) continue;
                    if (Mathf.Abs(a.plane - b.plane) > Same) continue;
                    float ox = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
                    float oy = Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y);
                    if (ox <= 0.0005f || oy <= 0.0005f) continue;
                    found++;
                    // Pull back the smaller face (its box gets 3 mm thinner on that side).
                    Face small = a.area <= b.area ? a : b;
                    Face big = a.area <= b.area ? b : a;
                    if (done.Contains(small.t)) continue; // one change per box per pass
                    if (Shrink(small, Nudge))
                    {
                        done.Add(small.t);
                        fixedCount++;
                        log.AppendLine("pass " + (pass + 1) + ": " + WorldTools.PathOf(small.t) + " (against " + WorldTools.PathOf(big.t) + ", " + "xyz"[small.axis] + (small.sign > 0 ? "+" : "-") + ")");
                    }
                }
            }
            log.AppendLine("pass " + (pass + 1) + ": " + found + " overlapping face pair(s)");
            if (found == 0) break;
            if (pass == 11) left = found;
        }
        return log.ToString();
    }

    static List<Face> Collect(GameObject[] roots)
    {
        var faces = new List<Face>();
        foreach (MeshFilter mf in roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(false)).Distinct())
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.name.StartsWith("Cube")) continue;
            Renderer r = mf.GetComponent<Renderer>();
            if (r == null || !r.enabled) continue;
            Transform t = mf.transform;
            // World direction of each local axis; skip boxes that aren't lined up with the world.
            Vector3[] dirs = { t.right, t.up, t.forward };
            int[] worldAxis = new int[3];
            bool aligned = true;
            for (int k = 0; k < 3; k++)
            {
                Vector3 d = dirs[k];
                int w = Mathf.Abs(d.x) > 0.999f ? 0 : Mathf.Abs(d.y) > 0.999f ? 1 : Mathf.Abs(d.z) > 0.999f ? 2 : -1;
                if (w < 0) { aligned = false; break; }
                worldAxis[k] = w;
            }
            if (!aligned) continue;
            Bounds b = r.bounds; // exact for axis-aligned boxes
            Vector3 mn = b.min, mx = b.max;
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                Vector2 fmin = new Vector2(mn[u], mn[v]), fmax = new Vector2(mx[u], mx[v]);
                float area = (fmax.x - fmin.x) * (fmax.y - fmin.y);
                faces.Add(new Face { t = t, axis = axis, sign = +1, plane = mx[axis], min = fmin, max = fmax, area = area });
                faces.Add(new Face { t = t, axis = axis, sign = -1, plane = mn[axis], min = fmin, max = fmax, area = area });
            }
        }
        return faces;
    }

    /// Makes the box `nudge` thinner along the face's axis, keeping the opposite face where it is.
    static bool Shrink(Face f, float nudge)
    {
        Transform t = f.t;
        Vector3[] dirs = { t.right, t.up, t.forward };
        int local = -1;
        for (int k = 0; k < 3; k++) if (Mathf.Abs(dirs[k][f.axis]) > 0.999f) local = k;
        if (local < 0) return false;
        float worldSize = Mathf.Abs(t.lossyScale[local]);
        if (worldSize <= nudge * 2f) return false; // too thin to shrink; leave it
        Undo.RecordObject(t, "Fix flickering surfaces");
        Vector3 s = t.localScale;
        s[local] *= (worldSize - nudge) / worldSize;
        t.localScale = s;
        Vector3 n = Vector3.zero;
        n[f.axis] = f.sign;
        t.position -= n * (nudge / 2f);
        if (PrefabUtility.IsPartOfPrefabInstance(t)) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        return true;
    }
}
