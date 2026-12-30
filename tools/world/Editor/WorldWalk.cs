// World Tools > Check > Walk the routes: slides an invisible person along the paths you list and says where they'd get stuck, fall through or find it too steep.
// Routes go in WorldTools_Reports/walk_routes.txt, one per line:   name | x,z x,z x,z | height to start from (optional) | object the numbers are measured from (optional)
//   Dock to shop | 0,2 0,-8 6,-14
//   Tower stairs | 3,1 5,1 5,4 | 12 | Tower
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class WorldWalk
{
    const string File_ = "WorldTools_Reports/walk_routes.txt"; const float Steep = 42, Step = .3f;
    [MenuItem("World Tools/Check/Walk the routes", false, 33)]
    static void Walk()
    {
        Directory.CreateDirectory("WorldTools_Reports"); if (!File.Exists(File_)) { File.WriteAllText(File_, "# name | x,z x,z x,z | start height (optional) | object to measure from (optional)\n"); WorldTools.Report("walk.txt", "Wrote an empty walk_routes.txt. Add your routes to it, then run this again."); return; }
        Physics.SyncTransforms(); var log = new StringBuilder(); float N(string t) { return float.Parse(t, CultureInfo.InvariantCulture); }
        foreach (var line in File.ReadAllLines(File_))
        {
            if (line.Trim() == "" || line.StartsWith("#")) continue; var part = line.Split('|'); if (part.Length < 2) { log.AppendLine("can't read: " + line); continue; } string name = part[0].Trim(); var root = Matrix4x4.identity;
            if (part.Length > 3 && part[3].Trim() != "") { var g = GameObject.Find(part[3].Trim()); if (g == null) { log.AppendLine("LOOK " + name + ": there's no " + part[3].Trim()); continue; } root = g.transform.localToWorldMatrix; }
            float from = part.Length > 2 && part[2].Trim() != "" ? N(part[2]) : 200, y = 0, steep = 0, tall = 0, back = 0, sum = 0; string where = ""; var bad = new StringBuilder(); bool first = true; int trouble = 0;
            var pts = part[1].Trim().Split(' '); Vector3 P(string t) { var q = t.Split(','); return root.MultiplyPoint3x4(new Vector3(N(q[0]), 0, N(q[1]))); } string At(Vector3 p) { p = root.inverse.MultiplyPoint3x4(p); return "(" + p.x.ToString("0.0") + ", " + p.z.ToString("0.0") + ")"; }
            for (int i = 0; i + 1 < pts.Length && trouble < 5; i++)
            {
                Vector3 a = P(pts[i]), b = P(pts[i + 1]); int n = Mathf.Max(1, Mathf.CeilToInt(new Vector2(b.x - a.x, b.z - a.z).magnitude / .1f));
                for (int k = 0; k <= n && trouble < 5; k++)
                {
                    var p = Vector3.Lerp(a, b, k / (float)n); RaycastHit hit; float top = first ? root.m13 + from : y + 1.1f;
                    if (!Physics.Raycast(new Vector3(p.x, top, p.z), Vector3.down, out hit, first ? 400 : 3.5f, ~0, QueryTriggerInteraction.Ignore)) { bad.Append(" | no floor at " + At(p)); y -= .5f; trouble++; continue; }
                    if (first) back = hit.point.y; else { tall = Mathf.Max(tall, hit.point.y - y); sum += .1f; if (sum >= .6f) { float s = Mathf.Atan2(Mathf.Abs(hit.point.y - back), sum) * Mathf.Rad2Deg; if (s > steep) { steep = s; where = At(p) + " on " + hit.collider.name; } back = hit.point.y; sum = 0; } }
                    y = hit.point.y; first = false; var hits = Physics.OverlapCapsule(new Vector3(p.x, y + .75f, p.z), new Vector3(p.x, y + 1.45f, p.z), .2f, ~0, QueryTriggerInteraction.Ignore); if (hits.Length > 0) { bad.Append(" | blocked by " + hits[0].name + " at " + At(p)); trouble++; }
                }
            }
            log.AppendLine((bad.Length == 0 && steep < Steep && tall < Step ? "ok   " : "LOOK ") + name + ": steepest " + steep.ToString("0") + " degrees" + (where == "" ? "" : " at " + where) + ", tallest step " + tall.ToString("0.00") + " m" + bad);
        }
        WorldTools.Report("walk.txt", log.Length == 0 ? "walk_routes.txt has no routes in it yet" : log.ToString());
    }
}
