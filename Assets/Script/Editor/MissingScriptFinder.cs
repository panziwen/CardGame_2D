#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MissingScriptFinder
{
    private const string MenuRoot = "Tools/Project/Find Missing Scripts/";

    private static readonly string[] IgnoredPathPrefixes =
    {
        "Packages/",
        "Assets/Plugins/",
        "Assets/Feel/",
        "Assets/MMFeedbacks/",
        "Assets/ThirdParty/"
    };

    [MenuItem(MenuRoot + "In Selection")]
    public static void FindInSelection()
    {
        var selection = Selection.gameObjects;
        if (selection == null || selection.Length == 0)
        {
            Debug.LogWarning("[MissingScriptFinder] No selection.");
            return;
        }

        var results = new List<string>();
        var total   = 0;
        foreach (var go in selection)
            total += ScanGameObject(go, "Selection", results);

        ReportResults("Selection", total, results);
    }

    [MenuItem(MenuRoot + "In Open Scenes")]
    public static void FindInOpenScenes()
    {
        var results = new List<string>();
        var total   = 0;
        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            var roots = scene.GetRootGameObjects();
            for (var r = 0; r < roots.Length; r++)
                total += ScanGameObject(roots[r], scene.path, results);
        }

        ReportResults("Open Scenes", total, results);
    }

    [MenuItem(MenuRoot + "In Prefabs (Project)")]
    public static void FindInPrefabs()
    {
        var guids   = AssetDatabase.FindAssets("t:Prefab");
        var results = new List<string>();
        var total   = 0;
        var skipped = 0;
        for (var i = 0; i < guids.Length; i++)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (ShouldIgnorePath(path))
            {
                skipped++;
                continue;
            }

            if (EditorUtility.DisplayCancelableProgressBar("Missing Scripts", path, (float)i / guids.Length))
                break;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            total += ScanGameObject(prefab, path, results);
        }

        EditorUtility.ClearProgressBar();
        ReportResults("Project Prefabs", total, results, skipped);
    }

    private static int ScanGameObject(GameObject go, string context, List<string> results)
    {
        if (go == null) return 0;

        var count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        if (count > 0)
        {
            var path = GetTransformPath(go.transform);
            results.Add($"{context}: {path} (missing {count})");
            Debug.LogWarning($"[MissingScriptFinder] {context}: {path} (missing {count})", go);
        }

        var total = count;
        foreach (Transform child in go.transform)
            total += ScanGameObject(child.gameObject, context, results);

        return total;
    }

    private static bool ShouldIgnorePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        for (var i = 0; i < IgnoredPathPrefixes.Length; i++)
        {
            var prefix = IgnoredPathPrefixes[i];
            if (string.IsNullOrWhiteSpace(prefix)) continue;
            if (path.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static string GetTransformPath(Transform t)
    {
        if (t == null) return "<null>";
        var stack = new Stack<string>();
        while (t != null)
        {
            stack.Push(t.name);
            t = t.parent;
        }

        return string.Join("/", stack);
    }

    private static void ReportResults(string label, int total, List<string> results, int skipped = 0)
    {
        if (total == 0)
        {
            Debug.Log($"[MissingScriptFinder] {label}: no missing scripts found.");
            return;
        }

        var skippedInfo = skipped > 0 ? $" (skipped {skipped} plugin/third-party prefabs)" : string.Empty;
        Debug.LogWarning($"[MissingScriptFinder] {label}: found {total} missing scripts on {results.Count} objects.{skippedInfo}");
    }
}
#endif
