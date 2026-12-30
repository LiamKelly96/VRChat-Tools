// World Tools > Check > Where the triangles go: adds up every model under each top-level object, heaviest first, so you know what to make lighter.
// Counts the closest version of things with LODs. Hidden objects are counted too, and marked.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WorldTriangles
{
    [MenuItem("World Tools/Check/Where the triangles go", false, 34)]
    static void Count()
    {
        var o = new StringBuilder(); long all = 0; var parts = new List<(long n, string text)>();
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var far = new HashSet<Renderer>(); foreach (var g in root.GetComponentsInChildren<LODGroup>(true)) foreach (var l in g.GetLODs().Skip(1)) foreach (var r in l.renderers) if (r != null) far.Add(r); foreach (var g in root.GetComponentsInChildren<LODGroup>(true)) foreach (var l in g.GetLODs().Take(1)) foreach (var r in l.renderers) far.Remove(r);
            var rows = new Dictionary<string, (long n, int times, int hidden)>(); foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (far.Contains(r)) continue; var f = r.GetComponent<MeshFilter>(); var m = f != null ? f.sharedMesh : r is SkinnedMeshRenderer ? ((SkinnedMeshRenderer)r).sharedMesh : null; if (m == null) continue; long t = 0; for (int k = 0; k < m.subMeshCount; k++) if (m.GetTopology(k) == MeshTopology.Triangles) t += m.GetIndexCount(k) / 3;
                (long n, int times, int hidden) v; rows.TryGetValue(m.name, out v); rows[m.name] = (v.n + t, v.times + 1, v.hidden + (r.enabled && r.gameObject.activeInHierarchy ? 0 : 1));
            }
            long sum = rows.Values.Sum(q => q.n); if (sum == 0) continue; all += sum; var s = new StringBuilder("== " + root.name + ": " + sum.ToString("N0") + "\n"); foreach (var q in rows.OrderByDescending(q => q.Value.n).Take(15)) s.AppendLine("   " + q.Value.n.ToString("N0").PadLeft(12) + "   " + q.Key + (q.Value.times > 1 ? "  x" + q.Value.times : "") + (q.Value.hidden > 0 ? "  (" + q.Value.hidden + " hidden)" : "")); parts.Add((sum, s.ToString()));
        }
        o.AppendLine(all.ToString("N0") + " triangles in all. Shadows draw them again, so what the headset sees can be two or three times this."); foreach (var q in parts.OrderByDescending(q => q.n)) o.Append(q.text); WorldTools.Report("triangles.txt", o.ToString());
    }
}
