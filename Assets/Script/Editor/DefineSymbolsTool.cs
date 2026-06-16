using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Editor tool to toggle the DEMO_BUILD scripting define symbol.
/// Run via Tools > Toggle DEMO_BUILD Define.
/// </summary>
public static class DefineSymbolsTool
{
    private const string Symbol = "DEMO_BUILD";

    [MenuItem("Tools/Toggle DEMO_BUILD Define")]
    private static void ToggleDemoBuildDefine()
    {
        var symbols = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone);
        var hasSymbol = symbols.Contains(Symbol);

        if (hasSymbol)
        {
            // Remove DEMO_BUILD
            var updated = symbols.Replace(Symbol, "").Replace(";;", ";").Trim(';');
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Standalone, updated);
            EditorUtility.DisplayDialog("DefineSymbolsTool", "DEMO_BUILD removed. Recompiling...", "OK");
        }
        else
        {
            // Add DEMO_BUILD
            var updated = string.IsNullOrWhiteSpace(symbols) ? Symbol : $"{symbols};{Symbol}";
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Standalone, updated);
            EditorUtility.DisplayDialog("DefineSymbolsTool", "DEMO_BUILD added. Recompiling...", "OK");
        }
    }
}
