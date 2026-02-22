#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class RegressionSuiteRunner
{
    [MenuItem("Tools/CardGame/Regression/Run Static Suite (1-Click)")]
    public static void RunStaticSuite()
    {
        RunAll();
    }

    // Batchmode entry point.
    public static void RunStaticSuiteBatch()
    {
        RunAll();
    }

    private static void RunAll()
    {
        Debug.Log("[RegressionSuite] Start static suite.");

        UiPrefabBindingGuard.AutoFixCriticalBindings();
        CharacterTablePrefabAutoWire.RebuildCharacterTableBaseBindingsBatch();
        SettlementEdgeCaseValidator.Validate();
        SaveContinueValidationTool.ValidateRules();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[RegressionSuite] Done static suite. Check console for [Error] entries.");
    }
}
#endif
