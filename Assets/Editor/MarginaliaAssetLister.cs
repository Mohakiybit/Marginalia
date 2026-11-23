#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Writes a text list of every prefab (with its real size in meters) and every Animator Controller
/// (with its parameters) inside the folder you have selected in the Project window.
/// Menu: Marginalia > Export Asset List.   Output: Marginalia_AssetList.txt next to the Assets folder.
/// Attach or paste that text file in the chat so the level builder can be pointed at the right prefabs.
/// </summary>
public static class MarginaliaAssetLister
{
    [MenuItem("Marginalia/Export Asset List (select the pack folder first)")]
    static void Export()
    {
        string folder = "Assets";
        Object sel = Selection.activeObject;
        if (sel != null)
        {
            string p = AssetDatabase.GetAssetPath(sel);
            if (!string.IsNullOrEmpty(p))
                folder = AssetDatabase.IsValidFolder(p) ? p : Path.GetDirectoryName(p).Replace('\\', '/');
        }

        var sb = new StringBuilder();
        sb.AppendLine("Folder: " + folder);
        sb.AppendLine();
        sb.AppendLine("== PREFABS (path | size x,y,z in meters) ==");

        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
        {
            if (count++ > 3000) { sb.AppendLine("... list cut at 3000"); break; }
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) continue;

            string size = "no mesh";
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                size = b.size.x.ToString("0.00") + ", " + b.size.y.ToString("0.00") + ", " + b.size.z.ToString("0.00");
            }
            sb.AppendLine(path + " | " + size);
        }

        sb.AppendLine();
        sb.AppendLine("== ANIMATOR CONTROLLERS (path | parameters) ==");
        foreach (string guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            string pars = "";
            if (controller != null)
            {
                foreach (AnimatorControllerParameter ap in controller.parameters) pars += ap.name + "(" + ap.type + ") ";
            }
            sb.AppendLine(path + " | " + pars);
        }

        sb.AppendLine();
        sb.AppendLine("== ANIMATION CLIPS ==");
        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith(".anim")) sb.AppendLine(path);
        }

        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Marginalia_AssetList.txt"));
        File.WriteAllText(output, sb.ToString());
        Debug.Log("Marginalia: asset list written to " + output);
        EditorUtility.RevealInFinder(output);
    }
}
#endif
