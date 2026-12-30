// World Tools > Take photos: pictures of the open scene from any place, without moving the Scene view. For checking work and for world pictures.
// Reads WorldTools_Reports/photos.txt, one picture per line:   name; camera x,y,z; look at x,y,z; field of view
// With no file, it takes four pictures around the spawn point and writes the file for you to change.
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Components;

public static class WorldPhotos
{
    const string List = WorldTools.Reports + "photos.txt";

    [MenuItem("World Tools/Take photos", false, 50)] public static void Menu() { Go(); }
    public static int Go(int width = 1280, int height = 720)
    {
        Directory.CreateDirectory(WorldTools.Reports); var ci = CultureInfo.InvariantCulture;
        if (!File.Exists(List))
        {
            var d = Object.FindObjectOfType<VRCSceneDescriptor>(); Transform sp = d != null && d.spawns != null ? d.spawns.FirstOrDefault(x => x != null) : null; Vector3 p = (sp != null ? sp.position : d != null ? d.transform.position : Vector3.zero) + Vector3.up * 1.6f; Quaternion q = sp != null ? sp.rotation : Quaternion.identity;
            string V(Vector3 v) => string.Format(ci, "{0:0.##},{1:0.##},{2:0.##}", v.x, v.y, v.z);
            File.WriteAllLines(List, new[] { "front", "right", "back", "left" }.Select((n, i) => n + "; " + V(p) + "; " + V(p + q * Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 3) + "; 70"));
        }
        var g = new GameObject("World Tools camera") { hideFlags = HideFlags.HideAndDontSave }; var cam = g.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = .03f; cam.farClipPlane = 2100; int n0 = 0;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var tex = new Texture2D(width, height, TextureFormat.RGB24, false); cam.targetTexture = rt;
        try
        {
            foreach (string l in File.ReadAllLines(List).Where(l => l.Contains(";") && !l.StartsWith("#")))
            {
                var f = l.Split(';').Select(x => x.Trim()).ToArray(); Vector3 V(string t) { var a = t.Split(',').Select(x => float.Parse(x, ci)).ToArray(); return new Vector3(a[0], a[1], a[2]); }
                g.transform.position = V(f[1]); g.transform.LookAt(V(f[2])); cam.fieldOfView = f.Length > 3 ? float.Parse(f[3], ci) : 60; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); tex.Apply(); File.WriteAllBytes(WorldTools.Reports + "photo_" + WorldTools.FileName(f[0]) + ".png", tex.EncodeToPNG()); n0++;
            }
        }
        finally { RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(g); }
        Debug.Log("World Tools: " + n0 + " photos in " + WorldTools.Reports); return n0;
    }
}
