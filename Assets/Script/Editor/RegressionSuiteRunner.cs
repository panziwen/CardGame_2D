#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class RegressionSuiteRunner
{
    [MenuItem("Tools/CardGame/Regression/Run Static Suite (1-Click)")]
    public static void RunStaticSuite()
    {
        RunAll(false);
    }

    [MenuItem("Tools/CardGame/Regression/Run Static Suite + Metrics Core Gate")]
    public static void RunStaticSuiteWithMetricsCoreGate()
    {
        RunAll(true, "AnalyzeLatestBatch", "core");
    }

    [MenuItem("Tools/CardGame/Regression/Run Static Suite + Metrics Strict Gate")]
    public static void RunStaticSuiteWithMetricsStrictGate()
    {
        RunAll(true, "AnalyzeLatestStrictBatch", "strict");
    }

    // Batchmode entry point.
    public static void RunStaticSuiteBatch()
    {
        RunAll(true, "AnalyzeLatestBatch", "core");
    }

    // Batchmode entry point.
    public static void RunStaticSuiteStrictBatch()
    {
        RunAll(true, "AnalyzeLatestStrictBatch", "strict");
    }

    private static void RunAll(bool includeMetricsGate, string metricsGateMethodName = null, string gateLabel = null)
    {
        Debug.Log("[RegressionSuite] Start static suite.");

        UiPrefabBindingGuard.AutoFixCriticalBindings();
        CharacterTablePrefabAutoWire.RebuildCharacterTableBaseBindingsBatch();
        SettlementEdgeCaseValidator.Validate();
        SaveContinueValidationTool.ValidateRules();
        if (includeMetricsGate)
            RunMetricsGateIfAvailable(metricsGateMethodName, gateLabel);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[RegressionSuite] Done static suite. Check console for [Error] entries.");
    }

    private static void RunMetricsGateIfAvailable(string methodName, string gateLabel)
    {
        var resolvedMethodName = string.IsNullOrWhiteSpace(methodName) ? "AnalyzeLatestBatch" : methodName;
        var resolvedGateLabel  = string.IsNullOrWhiteSpace(gateLabel) ? "core" : gateLabel;
        var method             = ResolveStaticMethod("BattleRegressionReportTool", resolvedMethodName);
        if (method == null)
        {
            Debug.LogWarning(
                             $"[RegressionSuite] Metrics {resolvedGateLabel} gate skipped: BattleRegressionReportTool.{resolvedMethodName} not found.");
            return;
        }

        method.Invoke(null, null);
    }

    private static MethodInfo ResolveStaticMethod(string typeName, string methodName)
    {
        if (string.IsNullOrWhiteSpace(typeName) || string.IsNullOrWhiteSpace(methodName))
            return null;

        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (var i = 0; i < assemblies.Length; i++)
        {
            var  assembly = assemblies[i];
            Type type     = null;
            try
            {
                type = assembly.GetType(typeName, false, false);
            }
            catch
            {
                // Ignore reflection load errors for optional editor-only tools.
            }

            if (type == null) continue;
            var method = type.GetMethod(methodName,
                                        BindingFlags.Public    |
                                        BindingFlags.NonPublic |
                                        BindingFlags.Static);
            if (method != null)
                return method;
        }

        return null;
    }
}
#endif
