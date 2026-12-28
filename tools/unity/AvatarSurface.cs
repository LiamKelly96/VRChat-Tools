// Writes the avatar's visible surface to a file, so props can be fitted to it. Changes nothing in the scene. Read it with tools/scripts/render.py.
// It holds the shape of a paid avatar, so keep surface.bin off GitHub.
#if UNITY_EDITOR
using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using VRC.SDK3.Avatars.Components;
public static class AvatarSurface
{
    const string AvatarName = "Chiffon_Animations"; // the avatar to measure
    [MenuItem("Tools/Avatar Surface/Write surface")]
    public static void Go()
    {
        Directory.CreateDirectory("AvatarSurface"); var av = Object.FindObjectsOfType<VRCAvatarDescriptor>(true).First(d => d.name == AvatarName); var I = av.transform.worldToLocalMatrix;
        using (var w = new BinaryWriter(File.Create("AvatarSurface/surface.bin")))
            foreach (var r in av.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue; bool on = true; for (var t = r.transform; t && t != av.transform; t = t.parent) on &= t.gameObject.activeSelf; if (!on) continue;
                Mesh m; var M = I * r.transform.localToWorldMatrix; if (r is SkinnedMeshRenderer s) { if (!s.sharedMesh) continue; m = new Mesh(); s.BakeMesh(m, true); } else { var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; m = f.sharedMesh; }
                var v = m.vertices; var ti = m.triangles; w.Write(r.name); w.Write(v.Length); w.Write(ti.Length); foreach (var p in v) { var q = M.MultiplyPoint3x4(p); w.Write(q.x); w.Write(q.y); w.Write(q.z); } foreach (var i in ti) w.Write(i);
            }
        Debug.Log("avatar surface written");
    }
}
#endif
