#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class BattleRegressionPresetTool
{
    private const string GameOperationAssetPath = "Assets/Resources/DataSet/GameOperation.asset";

    [MenuItem("Tools/CardGame/Regression/Prepare 100 Rounds")]
    public static void Prepare100()
    {
        ApplyPreset(100);
    }

    [MenuItem("Tools/CardGame/Regression/Prepare 300 Rounds")]
    public static void Prepare300()
    {
        ApplyPreset(300);
    }

    [MenuItem("Tools/CardGame/Regression/Prepare 1000 Rounds")]
    public static void Prepare1000()
    {
        ApplyPreset(1000);
    }

    [MenuItem("Tools/CardGame/Regression/Disable Auto Regression")]
    public static void DisableRegression()
    {
        var op = LoadGameOperation();
        if (op == null) return;

        op.ApplyManualFlowMode();
        EditorUtility.SetDirty(op);
        AssetDatabase.SaveAssets();
        Debug.Log("[RegressionPreset] Manual flow mode enabled (auto regression + auto timeout takeover disabled).");
    }

    private static void ApplyPreset(int rounds)
    {
        var op = LoadGameOperation();
        if (op == null) return;

        var expectedPrefixHead = $"regression_{rounds}_";
        var reuseExistingPrefix = !string.IsNullOrWhiteSpace(op.MetricsCsvFilePrefix) &&
                                  op.MetricsCsvFilePrefix.StartsWith(expectedPrefixHead,
                                                                     StringComparison.OrdinalIgnoreCase);
        var runId = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var prefix = reuseExistingPrefix
                         ? op.MetricsCsvFilePrefix
                         : $"regression_{rounds}_{runId}";

        op.ApplyRegressionFlowMode(rounds, prefix);

        EditorUtility.SetDirty(op);
        AssetDatabase.SaveAssets();
        Debug.Log(
                  $"[RegressionPreset] Prepared {rounds} rounds. Start PlayMode to run. CSV prefix={op.MetricsCsvFilePrefix}{(reuseExistingPrefix ? " (resume append)" : string.Empty)}");
    }

    private static GameOperation LoadGameOperation()
    {
        var op = AssetDatabase.LoadAssetAtPath<GameOperation>(GameOperationAssetPath);
        if (op != null) return op;

        Debug.LogError($"[RegressionPreset] Missing GameOperation asset at: {GameOperationAssetPath}");
        return null;
    }
}
#endif
