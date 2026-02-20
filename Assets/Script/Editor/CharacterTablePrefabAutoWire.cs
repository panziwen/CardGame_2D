#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CharacterTablePrefabAutoWire
{
    private const string PrefabPath = "Assets/Resources/Prefab/OBJ/CharacterTable/CharacterTableBase.prefab";
    private const string SessionKey = "CharacterTablePrefabAutoWire.Ran";

    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        EditorApplication.delayCall += EnsurePrefabWiredOncePerSession;
    }

    private static void EnsurePrefabWiredOncePerSession()
    {
        if (SessionState.GetBool(SessionKey, false)) return;
        SessionState.SetBool(SessionKey, true);
        EnsurePrefabWired(logWhenDone: false);
    }

    [MenuItem("Tools/UI/CharacterTable/Rebuild CharacterTableBase Bindings")]
    private static void RebuildNow()
    {
        EnsurePrefabWired(logWhenDone: true);
    }

    // Batchmode entry point.
    public static void RebuildCharacterTableBaseBindingsBatch()
    {
        EnsurePrefabWired(logWhenDone: true);
    }

    private static void EnsurePrefabWired(bool logWhenDone)
    {
        if (!File.Exists(PrefabPath))
        {
            if (logWhenDone)
                Debug.LogWarning($"[CharacterTable] Prefab not found: {PrefabPath}");
            return;
        }

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var table = root.GetComponentInChildren<CharacterTable>(true);
            if (table == null)
            {
                if (logWhenDone)
                    Debug.LogWarning($"[CharacterTable] Component missing in prefab: {PrefabPath}");
                return;
            }

            table.EditorEnsureUiWired();
            EditorUtility.SetDirty(table);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);

            if (logWhenDone)
                Debug.Log("[CharacterTable] CharacterTableBase bindings rebuilt.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
#endif
