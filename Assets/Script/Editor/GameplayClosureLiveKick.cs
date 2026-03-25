#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
///     One-shot validator kick while Unity editor is already open.
///     Create trigger file Temp/gameplay_closure_live.trigger to run.
/// </summary>
public static class GameplayClosureLiveKick
{
    private const string TriggerFilePath = "Temp/gameplay_closure_live.trigger";
    private const string ResultLogDir    = "Logs";

    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        EditorApplication.delayCall -= TryRunOnceFromTrigger;
        EditorApplication.delayCall += TryRunOnceFromTrigger;
    }

    private static void TryRunOnceFromTrigger()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (!File.Exists(TriggerFilePath))
            return;

        try
        {
            File.Delete(TriggerFilePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameplayClosureLive] Unable to delete trigger file: {e.Message}");
        }

        Directory.CreateDirectory(ResultLogDir);
        var stamp      = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var resultPath = Path.Combine(ResultLogDir, $"gameplay_closure_live_{stamp}.log");

        try
        {
            GameplayClosureBatchValidator.RunGameplayClosureBatch();
            var pass = "[GameplayClosureLive] PASS: GameplayClosureBatchValidator passed in live editor session.";
            Debug.Log(pass);
            File.WriteAllText(resultPath, pass + Environment.NewLine);
        }
        catch (Exception e)
        {
            var fail = "[GameplayClosureLive] FAIL: GameplayClosureBatchValidator reported failures.";
            Debug.LogError($"{fail}\n{e.Message}");
            File.WriteAllText(resultPath, fail + Environment.NewLine + e + Environment.NewLine);
        }

        AssetDatabase.Refresh();
    }
}
#endif
