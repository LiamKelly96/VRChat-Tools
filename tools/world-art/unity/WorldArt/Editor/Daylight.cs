// World Art > Add daylight to this scene: puts an ArtDaylight object in, so water and spray have their colours in game.
using System.Linq;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WorldArt
{
public static class Daylight
{
    [MenuItem("World Art/Add daylight to this scene", false, 20)]
    static void Add()
    {
        var had = Object.FindObjectOfType<ArtDaylight>(); if (had != null) { Selection.activeObject = had.gameObject; Debug.Log("There's already an ArtDaylight here"); return; }
        // a U# script needs a program asset before it can go on anything
        var script = AssetDatabase.FindAssets("ArtDaylight t:MonoScript").Select(g => AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(g))).First(s => s != null && s.GetClass() == typeof(ArtDaylight));
        bool ready = AssetDatabase.FindAssets("t:UdonSharpProgramAsset").Select(g => AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(AssetDatabase.GUIDToAssetPath(g))).Any(a => a != null && a.sourceCsScript == script);
        if (!ready) { var a = ScriptableObject.CreateInstance<UdonSharpProgramAsset>(); a.sourceCsScript = script; AssetDatabase.CreateAsset(a, AssetDatabase.GetAssetPath(script).Replace(".cs", ".asset")); AssetDatabase.SaveAssets(); UdonSharpProgramAsset.CompileAllCsPrograms(true); Debug.Log("ArtDaylight is ready to use. Run World Art > Add daylight to this scene once more, in a few seconds"); return; }
        var g2 = new GameObject("World Art daylight"); Undo.RegisterCreatedObjectUndo(g2, "Add daylight"); var d = g2.AddUdonSharpComponent<ArtDaylight>(); d.sun = RenderSettings.sun != null ? RenderSettings.sun.transform : null; UdonSharpEditorUtility.CopyProxyToUdon(d); EditorSceneManager.MarkSceneDirty(g2.scene); Selection.activeObject = g2; Kit.Daylight();
        Debug.Log("World Art daylight added" + (d.sun == null ? ". Give it your sun or moon" : ""));
    }
}
}
