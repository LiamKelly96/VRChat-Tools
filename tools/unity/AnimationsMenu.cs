// Puts every animation toggle on the avatar into one "Animations" submenu of the radial menu. It only changes where each toggle's button goes; the toggles themselves are not touched.
#if UNITY_EDITOR
using System.Collections.Generic; using System.IO; using System.Linq; using nadena.dev.modular_avatar.core; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using VRC.SDK3.Avatars.Components; using VRC.SDK3.Avatars.ScriptableObjects;
public static class AnimationsMenu
{
    static readonly string[] Toggles = { "PepeSilvia", "AngoGablogian", "StartedBlasting", "TransporterOfGods", "WrongBasement", "BrainImplosion", "NapoleonDance" };
    const string Dir = "Assets/AnimationsMenu/";
    static VRCExpressionsMenu Asset(string file) { var m = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(Dir + file); if (!m) { m = ScriptableObject.CreateInstance<VRCExpressionsMenu>(); m.controls = new List<VRCExpressionsMenu.Control>(); AssetDatabase.CreateAsset(m, Dir + file); } return m; }
    [MenuItem("Tools/Animations Menu/Put toggles in the Animations submenu")]
    public static void Group()
    {
        var av = Object.FindObjectsOfType<VRCAvatarDescriptor>(true).First(a => a.gameObject.scene.isLoaded && Toggles.Any(t => a.transform.Find(t))); var log = "avatar " + av.name + "\n";
        var sub = Asset("Animations.asset"); var entry = Asset("Animations_Entry.asset");
        entry.controls = new List<VRCExpressionsMenu.Control> { new VRCExpressionsMenu.Control { name = "Animations", type = VRCExpressionsMenu.Control.ControlType.SubMenu, subMenu = sub, parameter = new VRCExpressionsMenu.Control.Parameter { name = "" } } }; EditorUtility.SetDirty(entry); AssetDatabase.SaveAssets();
        var tr = av.transform.Find("Animations Menu"); var go = tr ? tr.gameObject : new GameObject("Animations Menu"); if (!tr) { go.transform.SetParent(av.transform, false); Undo.RegisterCreatedObjectUndo(go, "Animations menu"); }
        var gi = go.GetComponent<ModularAvatarMenuInstaller>(); if (!gi) gi = go.AddComponent<ModularAvatarMenuInstaller>(); gi.menuToAppend = entry; gi.installTargetMenu = null; EditorUtility.SetDirty(gi);
        foreach (var t in Toggles) { var x = av.transform.Find(t); var mi = x ? x.GetComponent<ModularAvatarMenuInstaller>() : null; if (!mi) { log += t + ": NOT FOUND\n"; continue; } Undo.RecordObject(mi, "Animations menu"); mi.installTargetMenu = sub; EditorUtility.SetDirty(mi); PrefabUtility.RecordPrefabInstancePropertyModifications(mi); log += t + ": moved\n"; }
        EditorSceneManager.MarkSceneDirty(av.gameObject.scene); EditorSceneManager.SaveScene(av.gameObject.scene); File.WriteAllText("NapoleonDance_Preview/menu_log.txt", log + "MENU OK\n"); Debug.Log(log);
    }
}
#endif
