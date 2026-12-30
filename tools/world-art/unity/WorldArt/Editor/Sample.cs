// World Art > Make a sample scene: a small bank with a waterfall, a pool, a hut, a tree and some rocks. Read it to see how the parts are used, then copy it for your own.
// It saves to Assets/WorldArt_Made/Sample.unity and leaves your own scenes alone.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WorldArt
{
public static class Sample
{
    // the ground: a flat meadow, a 5 m bank at the back, and a hollow for the pool
    static readonly Vector2 pool = new Vector2(0, 3.6f); const float Top = 5, Water = .1f;
    static float Soft(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    static float Ground(float x, float z) { float h = Top * Soft(5.6f, 7.4f, z + .5f * Mathf.Sin(x * .5f)) + .15f * Mathf.Sin(x * .4f) * Mathf.Cos(z * .5f); float d = (new Vector2(x, z) - pool).magnitude / 3; float bowl = d < .7f ? Water - 1 : Mathf.Lerp(Water - 1, Water + .15f, Soft(.7f, 1.05f, d)); h = Mathf.Lerp(bowl, h, Soft(1, 1.45f, d)); float notch = 1 - Soft(1.2f, 2, Mathf.Abs(x)); return z > 5.5f ? Mathf.Lerp(h, Mathf.Min(h, Top - .3f), notch) : h; }

    [MenuItem("World Art/Back to my scene", false, 1)]
    static void Back() { string p = SessionState.GetString("World Art came from", ""); if (File.Exists(p) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(p); }

    [MenuItem("World Art/Make a sample scene", false, 0)]
    static void Make()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; { string now = EditorSceneManager.GetActiveScene().path; if (now != "" && !now.EndsWith("WorldArt_Made/Sample.unity")) SessionState.SetString("World Art came from", now); } var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.color = Paint.Hex("#FFF1DC"); sun.intensity = 1.1f; sun.transform.rotation = Quaternion.Euler(48, 152, 0); RenderSettings.sun = sun; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = Paint.Hex("#9DBFDD"); RenderSettings.ambientEquatorColor = Paint.Hex("#A9B7A6"); RenderSettings.ambientGroundColor = Paint.Hex("#6E6A5C");
        Kit.Begin(); var root = Kit.Obj("World Art sample", null).transform;

        var p = new Paint(); Color grass = Paint.As("#7FA455", "grass"), rock = Paint.As("#8F8C86", "rock"); p.Piece(); const float S = .5f; for (float x = -14; x < 14; x += S) for (float z = -10; z < 14; z += S)
        {
            Vector3 a = At(x, z), b = At(x, z + S), c = At(x + S, z + S), d = At(x + S, z); float steep = Mathf.Max(a.y, b.y, c.y, d.y) - Mathf.Min(a.y, b.y, c.y, d.y); var col = steep > .55f ? rock : grass; p.Tri(a, b, c, col); p.Tri(a, c, d, col);
        } p.EndPiece(); var land = Kit.Model("Ground", root, Vector3.zero, p.Save("Sample_ground")); land.AddComponent<MeshCollider>().sharedMesh = land.GetComponent<MeshFilter>().sharedMesh;

        // falling water: the line it follows is worked out from the ground, so it clings to the bank
        var lip = new Vector3(0, Top - .2f, 7.4f); var line = new List<Vector2>(); for (float o = -.6f; o < 4; o += .15f) { float t = Mathf.Max(0, o); float y = Mathf.Max(lip.y - 1.6f * t * t, Ground(0, lip.z - o) + .12f); if (line.Count > 0) y = Mathf.Min(y, line[line.Count - 1].y - .01f); line.Add(new Vector2(o, y)); if (y < Water + .02f) break; }
        Kit.FallSheet(root, "Falls", lip, Vector3.back, 2, u => line, "#A8DCEB", "#FFFFFF", 0); var foot = new Vector3(0, Water, lip.z - line.Last().x);
        Kit.Model("Pool", root, new Vector3(pool.x, Water, pool.y), Kit.PoolMesh("Sample_pool", pool, Vector2.one * 3, Water, Ground, new Vector3(foot.x, 2.2f, foot.z)), false, Kit.WaterMat("Sample pool", "#1F6F8C", "#6FD0D8", 0)); Kit.Spray(root, "Spray", foot + Vector3.up * .15f, new Vector3(2, .1f, .7f), "#FFFFFF", 0, 24, .8f, .6f, 1.9f, new Vector2(1, 2.4f), .55f, .5f);

        // rocks, a hut and a tree. As() says what something is made of, which decides how it's painted
        p = new Paint(); for (int k = 0; k < 13; k++) { float a = k * Mathf.PI * 2 / 13 + Paint.R(-.1f, .1f); if (Mathf.Sin(a) > .75f) continue; float r = Paint.R(.25f, .6f); var q = At(pool.x + Mathf.Cos(a) * 3.3f, pool.y + Mathf.Sin(a) * 3.3f); p.Blob(q + Vector3.up * r * .15f, new Vector3(r, r * .7f, r * .9f), Paint.Vary(Paint.As("#8F8C86", "stone"), .06f), 14, 9, .08f); } Kit.Model("Rocks", root, Vector3.zero, p.Save("Sample_rocks"));
        p = new Paint(); Hut(p); var hut = Kit.Model("Hut", root, At(-7, -1), p.Save("Sample_hut")); hut.transform.localRotation = Quaternion.Euler(0, 60, 0); hut.AddComponent<BoxCollider>().center = Vector3.up * 1.3f; hut.GetComponent<BoxCollider>().size = new Vector3(3.2f, 2.6f, 2.6f);
        p = new Paint(); Tree(p); Kit.Model("Tree", root, At(7, -1), p.Save("Sample_tree"));

        // the creature from sculpt/example.py, if you've copied it in
        if (File.Exists("Assets/WorldArt_Made/Sculpts/creature.bytes")) { var g = Kit.Obj("Creature", root, At(-3.4f, 1)); g.transform.localRotation = Quaternion.Euler(0, 150, 0); Transform[] bones; Sculpts.Place("creature", g.transform, out bones); bones.First(q => q.name == "Head").localRotation = Quaternion.Euler(0, 0, 8); }

        string left = Kit.End(); EditorSceneManager.SaveScene(scene, "Assets/WorldArt_Made/Sample.unity"); Directory.CreateDirectory("WorldTools_Reports"); File.WriteAllText("WorldTools_Reports/worldart.txt", left + "\nmade " + System.DateTime.Now); Debug.Log(left + ". Run paint/bake.py on this project, then make the sample again.");
    }
    static Vector3 At(float x, float z) { return new Vector3(x, Ground(x, z), z); }

    static void Hut(Paint p)
    {
        Color wall = Paint.As("#E8D9B8", "plaster"), beam = Paint.As("#6E4D36", "wood"), tile = Paint.As("#B5533C", "roof"), stone = Paint.As("#9A958D", "cobble"), lit = Paint.Hex("#FFD98A", true);
        void Box(Vector3 mid, Vector3 size, Color c) { p.at = Matrix4x4.Translate(mid); p.Board(Vector3.zero, size, c); p.at = Matrix4x4.identity; }
        Box(new Vector3(0, -.3f, 0), new Vector3(3.3f, 1, 2.7f), stone); Box(new Vector3(0, 1.3f, 0), new Vector3(3, 2.3f, 2.4f), wall); foreach (float x in new[] { -1.5f, 1.5f }) foreach (float z in new[] { -1.2f, 1.2f }) Box(new Vector3(x, 1.3f, z), new Vector3(.18f, 2.3f, .18f), beam);
        Box(new Vector3(-.5f, 1.05f, 1.2f), new Vector3(.95f, 1.8f, .12f), beam); Box(new Vector3(-.5f, 1.02f, 1.24f), new Vector3(.78f, 1.66f, .1f), Paint.As("#8A5A3C", "wood")); p.Ball(new Vector3(-.2f, 1, 1.31f), .04f, Paint.As("#C9A24B", "metal"), 10, 7); Box(new Vector3(.75f, 1.45f, 1.2f), new Vector3(.8f, .8f, .1f), beam); Box(new Vector3(.75f, 1.45f, 1.22f), new Vector3(.64f, .64f, .1f), lit);
        // a roof in one piece, and the gables under it
        p.Piece(); Vector3 a = new Vector3(-1.9f, 2.2f, 1.65f), b = new Vector3(1.9f, 2.2f, 1.65f), c0 = new Vector3(-1.9f, 3.8f, 0), d = new Vector3(1.9f, 3.8f, 0), up = Vector3.up * .14f; Vector3 M(Vector3 q) { return new Vector3(q.x, q.y, -q.z); } void Quad(Vector3 q, Vector3 r, Vector3 s, Vector3 t) { p.Tri(q, r, s, tile); p.Tri(q, s, t, tile); }
        Quad(a + up, b + up, d + up, c0 + up); Quad(M(b) + up, M(a) + up, c0 + up, d + up); Quad(b, a, c0, d); Quad(M(a), M(b), d, c0); Quad(a, b, b + up, a + up); Quad(M(b), M(a), M(a) + up, M(b) + up); Quad(a + up, c0 + up, c0, a); Quad(M(a), c0, c0 + up, M(a) + up); Quad(b, d, d + up, b + up); Quad(M(b) + up, d + up, d, M(b)); p.EndPiece();
        foreach (float x in new[] { -1.5f, 1.5f }) p.Fin(wall, new Vector3(x, 2.4f, -1.25f), new Vector3(x, 3.68f, 0), new Vector3(x, 2.4f, 1.25f));
    }
    static void Tree(Paint p)
    {
        Color bark = Paint.As("#7A5A40", "bark"), leaf = Paint.Sway(Paint.Hex("#6FA04B")); p.Tube(new[] { new Vector3(0, -.3f, 0), new Vector3(.1f, 1.2f, 0), new Vector3(0, 2.6f, .15f), new Vector3(.2f, 4, 0) }, k => new[] { .42f, .3f, .24f, .15f }[k], k => bark, 12);
        foreach (var v in new[] { new Vector4(0, 4.4f, 0, 1.5f), new Vector4(1.1f, 3.9f, .3f, 1), new Vector4(-1, 4, -.3f, 1.05f), new Vector4(.1f, 4, 1.1f, .95f), new Vector4(-.1f, 4.1f, -1.1f, .95f) }) p.Blob(v, new Vector3(v.w, v.w * .8f, v.w), leaf, 12, 8, .06f);
    }
}
}
