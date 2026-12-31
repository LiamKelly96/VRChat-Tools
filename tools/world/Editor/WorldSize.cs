// World Tools > Check > What takes up space: reads the last build and lists what filled it, biggest first. WorldTools_Reports/size.txt. Changes nothing.
#if UNITY_EDITOR
using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEditor.Build.Reporting; using UnityEngine; using UnityEngine.Rendering;
public static class WorldSize
{
    static string MB(double b) { return (b / 1048576).ToString("0.0").PadLeft(8) + " MB"; }
    static string Dir(string p) { int i = string.IsNullOrEmpty(p) ? -1 : p.LastIndexOf('/'); return i < 0 ? "(built in)" : p.Substring(0, i); }
    [MenuItem("World Tools/Check/What takes up space", false, 35)]
    static void Report()
    {
        var o = new StringBuilder(); var r = AssetDatabase.LoadAssetAtPath<BuildReport>("Assets/_LastBuild/LastBuild.buildreport"); if (r == null) r = AssetDatabase.LoadAllAssetsAtPath("Assets/_LastBuild/LastBuild.buildreport").OfType<BuildReport>().FirstOrDefault(); if (r == null) r = UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget("Library/LastBuild.buildreport").OfType<BuildReport>().FirstOrDefault();
        if (r != null)
        {
            var all = r.packedAssets.SelectMany(p => p.contents).ToList(); o.AppendLine("Last build " + r.summary.buildStartedAt + "  total " + MB(r.summary.totalSize) + "  packed " + MB(all.Sum(c => (double)c.packedSize)) + "  " + r.summary.outputPath); foreach (var f in r.GetFiles().OrderByDescending(f => f.size).Take(6)) o.AppendLine("  file " + MB(f.size) + " " + f.path);
            o.AppendLine("== by kind"); foreach (var g in all.GroupBy(c => c.type.Name).OrderByDescending(g => g.Sum(c => (double)c.packedSize)).Take(12)) o.AppendLine(MB(g.Sum(c => (double)c.packedSize)) + "  " + g.Count() + " " + g.Key);
            o.AppendLine("== by folder"); foreach (var g in all.GroupBy(c => c.type.Name + " " + Dir(c.sourceAssetPath)).OrderByDescending(g => g.Sum(c => (double)c.packedSize)).Take(16)) o.AppendLine(MB(g.Sum(c => (double)c.packedSize)) + "  " + g.Count() + " " + g.Key);
            o.AppendLine("== biggest"); foreach (var c in all.OrderByDescending(c => c.packedSize).Take(40)) o.AppendLine(MB(c.packedSize) + "  " + c.type.Name + " " + c.sourceAssetPath);
        }
        else o.AppendLine("no build report");
        var ms = Object.FindObjectsOfType<MeshFilter>(true).Select(f => f.sharedMesh).Concat(Object.FindObjectsOfType<SkinnedMeshRenderer>(true).Select(s => s.sharedMesh)).Concat(Object.FindObjectsOfType<MeshCollider>(true).Select(s => s.sharedMesh)).Where(m => m).Distinct().ToList();
        double v = ms.Sum(m => (double)m.vertexCount); o.AppendLine("== meshes in the scene now " + ms.Count + ", corners " + v.ToString("n0") + ", readable " + ms.Count(m => m.isReadable) + ", 32 bit " + ms.Count(m => m.indexFormat == IndexFormat.UInt32));
        foreach (var g in ms.GroupBy(m => string.Join(" ", m.GetVertexAttributes().Select(a => a.attribute + ":" + a.format + "x" + a.dimension)) + " | compression " + MeshUtility.GetMeshCompression(m)).OrderByDescending(g => g.Sum(m => (double)m.vertexCount)).Take(8)) o.AppendLine("  " + g.Count() + " meshes, " + g.Sum(m => (double)m.vertexCount).ToString("n0") + " corners, " + Enumerable.Range(0, g.First().vertexBufferCount).Sum(s => g.First().GetVertexBufferStride(s)) + " bytes each: " + g.Key);
        var ts = EditorUtility.CollectDependencies(Object.FindObjectsOfType<Renderer>(true)).OfType<Texture>().Distinct().ToList(); o.AppendLine("== textures in the scene now " + ts.Count + ", graphics memory " + MB(ts.Sum(t => (double)UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t))));
        foreach (var g in ts.OfType<Texture2D>().GroupBy(t => t.width + " " + t.format + " " + Dir(AssetDatabase.GetAssetPath(t))).OrderByDescending(g => g.Count()).Take(16)) o.AppendLine("  " + g.Count() + " x " + g.Key);
        Directory.CreateDirectory("WorldTools_Reports"); File.WriteAllText("WorldTools_Reports/size.txt", o.ToString());
    }
}
#endif

