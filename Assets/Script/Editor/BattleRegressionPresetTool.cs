#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class BattleRegressionPresetTool
{
    private const string GameOperationAssetPath = "Assets/Resources/DataSet/GameOperation.asset";

    [MenuItem("Tools/CardGame/Regression/Prepare 100 Rounds")]
    public static void Prepare100() => ApplyPreset(100);

    [MenuItem("Tools/CardGame/Regression/Prepare 300 Rounds")]
    public static void Prepare300() => ApplyPreset(300);

    [MenuItem("Tools/CardGame/Regression/Prepare 1000 Rounds")]
    public static void Prepare1000() => ApplyPreset(1000);

    [MenuItem("Tools/CardGame/Regression/Disable Auto Regression")]
    public static void DisableRegression()
    {
        var op = LoadGameOperation();
        if (op == null) return;

        op.AutoContinueNextRound = false;
        op.EnableAutoPlayForPlayer = false;
        EditorUtility.SetDirty(op);
        AssetDatabase.SaveAssets();
        Debug.Log("[RegressionPreset] Auto regression disabled.");
    }

    private static void ApplyPreset(int rounds)
    {
        var op = LoadGameOperation();
        if (op == null) return;

        var runId = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        op.EnableAutoPlayForPlayer = true;
        op.AutoContinueNextRound = true;
        op.AutoContinueMaxRounds = Mathf.Max(1, rounds);
        op.AutoContinueDelay = 0.05f;
        op.EnableRoundMetricsLog = true;
        op.EnableMetricsCsvExport = true;
        op.MetricsCsvAppend = false;
        op.MetricsCsvDirectoryName = "BattleMetrics";
        op.MetricsCsvFilePrefix = $"regression_{rounds}_{runId}";

        EditorUtility.SetDirty(op);
        AssetDatabase.SaveAssets();
        Debug.Log($"[RegressionPreset] Prepared {rounds} rounds. Start PlayMode to run. CSV prefix={op.MetricsCsvFilePrefix}");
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
