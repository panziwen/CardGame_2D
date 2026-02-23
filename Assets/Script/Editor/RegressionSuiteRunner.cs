#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class RegressionSuiteRunner
{
    [MenuItem("Tools/CardGame/Regression/Run Static Suite (1-Click)")]
    public static void RunStaticSuite()
    {
        RunAll(includeMetricsStrictGate: false);
    }

    [MenuItem("Tools/CardGame/Regression/Run Static Suite + Metrics Strict Gate")]
    public static void RunStaticSuiteWithMetricsGate()
    {
        RunAll(includeMetricsStrictGate: true);
    }

    // Batchmode entry point.
    public static void RunStaticSuiteBatch()
    {
        RunAll(includeMetricsStrictGate: true);
    }

    private static void RunAll(bool includeMetricsStrictGate)
    {
        Debug.Log("[RegressionSuite] Start static suite.");

        UiPrefabBindingGuard.AutoFixCriticalBindings();
        CharacterTablePrefabAutoWire.RebuildCharacterTableBaseBindingsBatch();
        SettlementEdgeCaseValidator.Validate();
        SaveContinueValidationTool.ValidateRules();
        if (includeMetricsStrictGate)
            RunMetricsStrictGateIfAvailable();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[RegressionSuite] Done static suite. Check console for [Error] entries.");
    }

    private static void RunMetricsStrictGateIfAvailable()
    {
        var method = ResolveStaticMethod("BattleRegressionReportTool", "AnalyzeLatestBatch");
        if (method == null)
        {
            Debug.LogWarning("[RegressionSuite] Metrics strict gate skipped: BattleRegressionReportTool.AnalyzeLatestBatch not found.");
            return;
        }

        method.Invoke(null, null);
    }

    private static System.Reflection.MethodInfo ResolveStaticMethod(string typeName, string methodName)
    {
        if (string.IsNullOrWhiteSpace(typeName) || string.IsNullOrWhiteSpace(methodName))
            return null;

        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (var i = 0; i < assemblies.Length; i++)
        {
            var assembly = assemblies[i];
            Type type = null;
            try
            {
                type = assembly.GetType(typeName, throwOnError: false, ignoreCase: false);
            }
            catch
            {
                // Ignore reflection load errors for optional editor-only tools.
            }

            if (type == null) continue;
            var method = type.GetMethod(methodName,
                                        System.Reflection.BindingFlags.Public |
                                        System.Reflection.BindingFlags.NonPublic |
                                        System.Reflection.BindingFlags.Static);
            if (method != null)
                return method;
        }

        return null;
    }
}
#endif
