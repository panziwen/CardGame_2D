#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class RegressionBatchPlayModeRunner
{
    private const string GameOperationAssetPath            = "Assets/Resources/DataSet/GameOperation.asset";
    private const string StartScenePath                    = "Assets/Scenes/Game_Title.unity";
    private const double MaxRunMinutes                     = 35.0;
    private const double MaxRunMinutesLong                 = 75.0;
    private const string SessionKeyPrefix                  = "RegressionBatchRunner.";
    private const string SessionKeyRunning                 = SessionKeyPrefix + "Running";
    private const string SessionKeyStopRequested           = SessionKeyPrefix + "StopRequested";
    private const string SessionKeyStartedTicks            = SessionKeyPrefix + "StartedTicks";
    private const string SessionKeyTargetRounds            = SessionKeyPrefix + "TargetRounds";
    private const string SessionKeyRunPrefix               = SessionKeyPrefix + "RunPrefix";
    private const string SessionKeyRoundCsvPath            = SessionKeyPrefix + "RoundCsvPath";
    private const string SessionKeySessionCsvPath          = SessionKeyPrefix + "SessionCsvPath";
    private const string SessionKeyLastProgressBucket      = SessionKeyPrefix + "LastProgressBucket";
    private const string SessionKeySnapshotCaptured        = SessionKeyPrefix + "SnapshotCaptured";
    private const string SessionKeySnapshotJson            = SessionKeyPrefix + "SnapshotJson";
    private const string SessionKeyPrevStartScenePath      = SessionKeyPrefix + "PrevStartScenePath";
    private const string SessionKeyWarmStartChapter        = SessionKeyPrefix + "WarmStartChapter";
    private const string SessionKeyWarmStartBossPointRatio = SessionKeyPrefix + "WarmStartBossPointRatio";
    private const string SessionKeyWarmStartApplied        = SessionKeyPrefix + "WarmStartApplied";
    private const string SessionKeyWarmStartMinPlayerChips = SessionKeyPrefix + "WarmStartMinPlayerChips";

    private static bool                   _running;
    private static bool                   _snapshotCaptured;
    private static bool                   _stopRequested;
    private static DateTime               _startedAtUtc;
    private static double                 _lastPollAt;
    private static int                    _lastProgressBucket;
    private static int                    _targetRounds;
    private static string                 _runPrefix                      = string.Empty;
    private static string                 _roundCsvPath                   = string.Empty;
    private static string                 _sessionCsvPath                 = string.Empty;
    private static string                 _previousPlayModeStartScenePath = string.Empty;
    private static int                    _warmStartChapter               = 1;
    private static float                  _warmStartBossPointRatio;
    private static int                    _warmStartMinPlayerChips;
    private static bool                   _warmStartApplied;
    private static RegressionFlowSnapshot _snapshot;

    [InitializeOnLoadMethod]
    private static void ResumeRunnerAfterDomainReload()
    {
        if (!SessionState.GetBool(SessionKeyRunning, false))
            return;

        BatchPlayModeTeardownNoiseGuard.ApplyForBatchMode();

        LoadSessionState();
        if (!_running)
            return;

        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Debug.Log("[RegressionBatch] Restored runner state after domain reload.");
    }

    public static void RunRegression300StrictBatch()
    {
        StartRegressionStrictBatch(300, 1, 0f);
    }

    public static void RunRegression100StrictBatch()
    {
        StartRegressionStrictBatch(100, 1, 0f);
    }

    public static void RunRegression100StrictBatchFromChapter2()
    {
        StartRegressionStrictBatch(100, 2, 0.8f, 2500);
    }

    public static void RunRegression100StrictBatchFromChapter3()
    {
        StartRegressionStrictBatch(100, 3, 0.8f, 4000);
    }

    public static void RunRegression300StrictBatchFromChapter2()
    {
        StartRegressionStrictBatch(300, 2, 0.8f, 2500);
    }

    public static void RunRegression1000StrictBatchFromChapter2()
    {
        StartRegressionStrictBatch(1000, 2, 0.8f, 2500);
    }

    public static void RunRegression100StrictBatchFromChapter2BossReady()
    {
        StartRegressionStrictBatch(100, 2, 1f, 10000);
    }

    public static void RunRegression300StrictBatchFromChapter2BossReady()
    {
        StartRegressionStrictBatch(300, 2, 1f, 10000);
    }

    private static void StartRegressionStrictBatch(int rounds, int warmStartChapter, float warmStartBossPointRatio,
                                                   int warmStartMinPlayerChips = 0)
    {
        if (_running)
        {
            Debug.LogWarning("[RegressionBatch] Runner already active.");
            return;
        }

        var op = AssetDatabase.LoadAssetAtPath<GameOperation>(GameOperationAssetPath);
        if (op == null)
            throw new Exception($"[RegressionBatch] Missing GameOperation asset: {GameOperationAssetPath}");

        var startScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(StartScenePath);
        if (startScene == null)
            throw new Exception($"[RegressionBatch] Missing start scene asset: {StartScenePath}");

        ClearSessionState();
        CaptureSnapshot(op);

        _targetRounds = Mathf.Max(1, rounds);
        _runPrefix    = $"regression_{_targetRounds}_{DateTime.Now:yyyyMMdd_HHmmss}";
        op.ApplyRegressionFlowMode(_targetRounds, _runPrefix);
        if (_targetRounds >= 1000)
            op.BatchTimeScale = Mathf.Max(op.BatchTimeScale, 12f);
        EditorUtility.SetDirty(op);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var metricsDirectory = string.IsNullOrWhiteSpace(op.MetricsCsvDirectoryName)
                                   ? "BattleMetrics"
                                   : op.MetricsCsvDirectoryName.Trim();
        _roundCsvPath   = Path.Combine(Application.persistentDataPath, metricsDirectory, $"{_runPrefix}_round.csv");
        _sessionCsvPath = Path.Combine(Application.persistentDataPath, metricsDirectory, $"{_runPrefix}_session.csv");

        var previousPlayModeStartScene = EditorSceneManager.playModeStartScene;
        _previousPlayModeStartScenePath = previousPlayModeStartScene != null
                                              ? AssetDatabase.GetAssetPath(previousPlayModeStartScene)
                                              : string.Empty;
        EditorSceneManager.playModeStartScene = startScene;

        _running                 = true;
        _stopRequested           = false;
        _startedAtUtc            = DateTime.UtcNow;
        _lastPollAt              = 0d;
        _lastProgressBucket      = -1;
        _warmStartChapter        = Mathf.Max(1, warmStartChapter);
        _warmStartBossPointRatio = Mathf.Clamp01(warmStartBossPointRatio);
        _warmStartMinPlayerChips = Mathf.Max(0, warmStartMinPlayerChips);
        _warmStartApplied        = _warmStartChapter <= 1;
        SaveSessionState();

        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;

        BatchPlayModeTeardownNoiseGuard.ApplyForBatchMode();

        Debug.Log(
                  $"[RegressionBatch] Start strict run: rounds={_targetRounds}, prefix={_runPrefix}, chapterWarmStart={_warmStartChapter}, bossPointRatio={_warmStartBossPointRatio:F2}, minPlayerChips={_warmStartMinPlayerChips}, roundCsv={_roundCsvPath}");
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        if (!_running) return;

        var maxRunMinutes = _targetRounds >= 1000 ? MaxRunMinutesLong : MaxRunMinutes;
        if ((DateTime.UtcNow - _startedAtUtc).TotalMinutes > maxRunMinutes)
        {
            FailAndExit($"timeout > {maxRunMinutes:F0} minutes");
            return;
        }

        if (EditorApplication.isPlaying)
        {
            TryApplyWarmStart();

            if (EditorApplication.timeSinceStartup - _lastPollAt < 1.0d) return;
            _lastPollAt = EditorApplication.timeSinceStartup;

            var roundCount     = CountRoundRows(_roundCsvPath);
            var sessionCount   = CountSessionRounds(_sessionCsvPath);
            var observedCount  = Mathf.Max(roundCount, sessionCount);
            var progressBucket = observedCount / 50;
            if (progressBucket > 0 && progressBucket != _lastProgressBucket)
            {
                _lastProgressBucket = progressBucket;
                Debug.Log(
                          $"[RegressionBatch] Progress: observed={observedCount}/{_targetRounds} (roundCsv={roundCount}, sessionCsv={sessionCount})");
            }

            if (observedCount >= _targetRounds && !_stopRequested)
            {
                _stopRequested = true;
                SaveSessionState();
                Debug.Log(
                          $"[RegressionBatch] Target rounds reached ({observedCount}), exiting PlayMode. roundCsv={roundCount}, sessionCsv={sessionCount}");
                BatchPlayModeTeardownNoiseGuard.ApplyForBatchMode();
                EditorApplication.isPlaying = false;
            }

            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!_stopRequested) return;

        try
        {
            BattleRegressionReportTool.AnalyzeLatestStrictBatch();
            Debug.Log("[RegressionBatch] Strict gate passed.");
            CleanupAndExit(0);
        }
        catch (Exception e)
        {
            Debug.LogError($"[RegressionBatch] Strict gate failed: {e.Message}");
            CleanupAndExit(1);
        }
    }

    private static void TryApplyWarmStart()
    {
        if (_warmStartChapter <= 1)
            return;

        var ds = DataStream.I;
        if (ds == null)
            return;

        ds.WorldProgress ??= new SaveSystemClass.WorldProgressSaveData();
        var world = ds.WorldProgress;
        if (world.HasActiveChallenge)
            return;

        var chapter         = Mathf.Max(2,   _warmStartChapter);
        var threshold       = Mathf.Max(100, 100 + (chapter - 1) * 20);
        var targetBossPoint = Mathf.RoundToInt(threshold * Mathf.Clamp01(_warmStartBossPointRatio));

        var playerAttChips  = ds.PlayerAtt      != null ? ds.PlayerAtt.Chips : 0;
        var playerSaveChips = ds.PlayerSaveData != null ? ds.PlayerSaveData.Chips : 0;
        var shouldTopUpPlayerChips = _warmStartMinPlayerChips > 0 &&
                                     (playerAttChips  < _warmStartMinPlayerChips ||
                                      playerSaveChips < _warmStartMinPlayerChips);

        var shouldApplyWorldWarmStart = !_warmStartApplied                    ||
                                        world.Chapter            < chapter    ||
                                        world.BossPointThreshold != threshold ||
                                        world.BossPoint          < targetBossPoint;
        if (!shouldApplyWorldWarmStart && !shouldTopUpPlayerChips)
            return;

        if (shouldApplyWorldWarmStart)
        {
            world.Chapter                     = chapter;
            world.BossPointThreshold          = threshold;
            world.BossPoint                   = Mathf.Clamp(Mathf.Max(world.BossPoint, targetBossPoint), 0, threshold);
            world.BossUnlockPauseMatches      = 0;
            world.LowSecurityPenaltyMatches   = 0;
            world.LowSecurityUsedThisChapter  = false;
            world.ChapterTerminalReached      = false;
            world.ChapterTerminalAt           = 0;
            world.ChapterTerminalPendingPopup = false;
            world.LastChapterFrom             = chapter;
            world.LastChapterTo               = chapter;
        }

        if (_warmStartMinPlayerChips > 0)
        {
            if (ds.PlayerAtt != null)
                ds.PlayerAtt.Chips = Mathf.Max(ds.PlayerAtt.Chips, _warmStartMinPlayerChips);
            if (ds.PlayerSaveData != null)
                ds.PlayerSaveData.Chips = Mathf.Max(ds.PlayerSaveData.Chips, _warmStartMinPlayerChips);
        }

        DataStream.MarkSaveDirty();
        SaveSystemSever.I?.Save(true);

        var firstApply = !_warmStartApplied;
        _warmStartApplied = true;
        SaveSessionState();
        Debug.Log(firstApply
                      ? $"[RegressionBatch] Warm-start applied: chapter={chapter}, bossPoint={world.BossPoint}/{world.BossPointThreshold}."
                      : $"[RegressionBatch] Warm-start re-applied: chapter={world.Chapter}, bossPoint={world.BossPoint}/{world.BossPointThreshold}.");
    }

    private static int CountRoundRows(string roundCsvPath)
    {
        if (string.IsNullOrWhiteSpace(roundCsvPath) || !File.Exists(roundCsvPath))
            return 0;

        var lineCount = 0;
        using (var reader = new StreamReader(roundCsvPath))
        {
            while (reader.ReadLine() != null)
                lineCount++;
        }

        return Mathf.Max(0, lineCount - 1);
    }

    private static int CountSessionRounds(string sessionCsvPath)
    {
        if (string.IsNullOrWhiteSpace(sessionCsvPath) || !File.Exists(sessionCsvPath))
            return 0;

        string lastLine = null;
        using (var reader = new StreamReader(sessionCsvPath))
        {
            while (!reader.EndOfStream)
            {
                var line = reader.ReadLine();
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                lastLine = line;
            }
        }

        if (string.IsNullOrWhiteSpace(lastLine) || lastLine.StartsWith("time,", StringComparison.OrdinalIgnoreCase))
            return 0;

        var columns = lastLine.Split(',');
        if (columns.Length < 3)
            return 0;

        return int.TryParse(columns[2], out var rounds) ? Mathf.Max(0, rounds) : 0;
    }

    private static void CaptureSnapshot(GameOperation op)
    {
        if (op == null) return;
        _snapshot = new RegressionFlowSnapshot
        {
            EnableAutoPlayForPlayer      = op.EnableAutoPlayForPlayer,
            AutoContinueNextRound        = op.AutoContinueNextRound,
            AutoContinueMaxRounds        = op.AutoContinueMaxRounds,
            AutoContinueDelay            = op.AutoContinueDelay,
            EnableRoundMetricsLog        = op.EnableRoundMetricsLog,
            EnableMetricsCsvExport       = op.EnableMetricsCsvExport,
            EnableTurnTimeoutAutoAction  = op.EnableTurnTimeoutAutoAction,
            TurnTimeoutControlPlayerByAI = op.TurnTimeoutControlPlayerByAI,
            MetricsCsvAppend             = op.MetricsCsvAppend,
            BatchTimeScale               = op.BatchTimeScale,
            MetricsCsvDirectoryName      = op.MetricsCsvDirectoryName,
            MetricsCsvFilePrefix         = op.MetricsCsvFilePrefix
        };
        _snapshotCaptured = true;
    }

    private static void RestoreSnapshot(GameOperation op)
    {
        if (op == null || !_snapshotCaptured || _snapshot == null) return;

        op.EnableAutoPlayForPlayer      = _snapshot.EnableAutoPlayForPlayer;
        op.AutoContinueNextRound        = _snapshot.AutoContinueNextRound;
        op.AutoContinueMaxRounds        = _snapshot.AutoContinueMaxRounds;
        op.AutoContinueDelay            = _snapshot.AutoContinueDelay;
        op.EnableRoundMetricsLog        = _snapshot.EnableRoundMetricsLog;
        op.EnableMetricsCsvExport       = _snapshot.EnableMetricsCsvExport;
        op.EnableTurnTimeoutAutoAction  = _snapshot.EnableTurnTimeoutAutoAction;
        op.TurnTimeoutControlPlayerByAI = _snapshot.TurnTimeoutControlPlayerByAI;
        op.MetricsCsvAppend             = _snapshot.MetricsCsvAppend;
        op.BatchTimeScale               = _snapshot.BatchTimeScale;
        op.MetricsCsvDirectoryName      = _snapshot.MetricsCsvDirectoryName;
        op.MetricsCsvFilePrefix         = _snapshot.MetricsCsvFilePrefix;
    }

    private static void SaveSessionState()
    {
        SessionState.SetBool(SessionKeyRunning,       _running);
        SessionState.SetBool(SessionKeyStopRequested, _stopRequested);
        SessionState.SetString(SessionKeyStartedTicks, _startedAtUtc.Ticks.ToString());
        SessionState.SetInt(SessionKeyTargetRounds, _targetRounds);
        SessionState.SetString(SessionKeyRunPrefix,      _runPrefix      ?? string.Empty);
        SessionState.SetString(SessionKeyRoundCsvPath,   _roundCsvPath   ?? string.Empty);
        SessionState.SetString(SessionKeySessionCsvPath, _sessionCsvPath ?? string.Empty);
        SessionState.SetInt(SessionKeyLastProgressBucket, _lastProgressBucket);
        SessionState.SetBool(SessionKeySnapshotCaptured, _snapshotCaptured);
        SessionState.SetString(SessionKeySnapshotJson,
                               _snapshot != null ? JsonUtility.ToJson(_snapshot) : string.Empty);
        SessionState.SetString(SessionKeyPrevStartScenePath, _previousPlayModeStartScenePath ?? string.Empty);
        SessionState.SetInt(SessionKeyWarmStartChapter, _warmStartChapter);
        SessionState.SetFloat(SessionKeyWarmStartBossPointRatio, _warmStartBossPointRatio);
        SessionState.SetInt(SessionKeyWarmStartMinPlayerChips, _warmStartMinPlayerChips);
        SessionState.SetBool(SessionKeyWarmStartApplied, _warmStartApplied);
    }

    private static void LoadSessionState()
    {
        _running                        = SessionState.GetBool(SessionKeyRunning,       false);
        _stopRequested                  = SessionState.GetBool(SessionKeyStopRequested, false);
        _targetRounds                   = Mathf.Max(1, SessionState.GetInt(SessionKeyTargetRounds, 1));
        _runPrefix                      = SessionState.GetString(SessionKeyRunPrefix,      string.Empty);
        _roundCsvPath                   = SessionState.GetString(SessionKeyRoundCsvPath,   string.Empty);
        _sessionCsvPath                 = SessionState.GetString(SessionKeySessionCsvPath, string.Empty);
        _lastProgressBucket             = SessionState.GetInt(SessionKeyLastProgressBucket, -1);
        _snapshotCaptured               = SessionState.GetBool(SessionKeySnapshotCaptured, false);
        _previousPlayModeStartScenePath = SessionState.GetString(SessionKeyPrevStartScenePath, string.Empty);
        _warmStartChapter               = Mathf.Max(1, SessionState.GetInt(SessionKeyWarmStartChapter, 1));
        _warmStartBossPointRatio        = Mathf.Clamp01(SessionState.GetFloat(SessionKeyWarmStartBossPointRatio, 0f));
        _warmStartMinPlayerChips        = Mathf.Max(0, SessionState.GetInt(SessionKeyWarmStartMinPlayerChips, 0));
        _warmStartApplied               = SessionState.GetBool(SessionKeyWarmStartApplied, _warmStartChapter <= 1);

        var startedTicksText = SessionState.GetString(SessionKeyStartedTicks, "0");
        if (long.TryParse(startedTicksText, out var ticks) && ticks > 0)
            _startedAtUtc = new DateTime(ticks, DateTimeKind.Utc);
        else
            _startedAtUtc = DateTime.UtcNow;

        var snapshotJson = SessionState.GetString(SessionKeySnapshotJson, string.Empty);
        if (_snapshotCaptured && !string.IsNullOrWhiteSpace(snapshotJson))
            _snapshot = JsonUtility.FromJson<RegressionFlowSnapshot>(snapshotJson);
        else
            _snapshot = null;

        _lastPollAt = 0d;
    }

    private static void ClearSessionState()
    {
        SessionState.EraseBool(SessionKeyRunning);
        SessionState.EraseBool(SessionKeyStopRequested);
        SessionState.EraseString(SessionKeyStartedTicks);
        SessionState.EraseInt(SessionKeyTargetRounds);
        SessionState.EraseString(SessionKeyRunPrefix);
        SessionState.EraseString(SessionKeyRoundCsvPath);
        SessionState.EraseString(SessionKeySessionCsvPath);
        SessionState.EraseInt(SessionKeyLastProgressBucket);
        SessionState.EraseBool(SessionKeySnapshotCaptured);
        SessionState.EraseString(SessionKeySnapshotJson);
        SessionState.EraseString(SessionKeyPrevStartScenePath);
        SessionState.EraseInt(SessionKeyWarmStartChapter);
        SessionState.EraseFloat(SessionKeyWarmStartBossPointRatio);
        SessionState.EraseInt(SessionKeyWarmStartMinPlayerChips);
        SessionState.EraseBool(SessionKeyWarmStartApplied);
    }

    private static void FailAndExit(string reason)
    {
        Debug.LogError($"[RegressionBatch] Failed: {reason}");
        CleanupAndExit(2);
    }

    private static void CleanupAndExit(int code)
    {
        EditorApplication.update -= Tick;

        _running                 = false;
        _stopRequested           = false;
        _lastPollAt              = 0d;
        _runPrefix               = string.Empty;
        _roundCsvPath            = string.Empty;
        _sessionCsvPath          = string.Empty;
        _lastProgressBucket      = -1;
        _warmStartChapter        = 1;
        _warmStartBossPointRatio = 0f;
        _warmStartMinPlayerChips = 0;
        _warmStartApplied        = false;

        SceneAsset previousPlayModeStartScene = null;
        if (!string.IsNullOrWhiteSpace(_previousPlayModeStartScenePath))
            previousPlayModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(_previousPlayModeStartScenePath);
        EditorSceneManager.playModeStartScene = previousPlayModeStartScene;
        _previousPlayModeStartScenePath       = string.Empty;

        var op = AssetDatabase.LoadAssetAtPath<GameOperation>(GameOperationAssetPath);
        if (op != null && _snapshotCaptured)
        {
            RestoreSnapshot(op);
            EditorUtility.SetDirty(op);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        _snapshotCaptured = false;
        _snapshot         = null;
        ClearSessionState();
        BatchPlayModeTeardownNoiseGuard.RestoreAfterBatchMode();

        if (Application.isBatchMode)
            EditorApplication.Exit(code);
    }

    [Serializable]
    private sealed class RegressionFlowSnapshot
    {
        public bool   EnableAutoPlayForPlayer;
        public bool   AutoContinueNextRound;
        public int    AutoContinueMaxRounds;
        public float  AutoContinueDelay;
        public bool   EnableRoundMetricsLog;
        public bool   EnableMetricsCsvExport;
        public bool   EnableTurnTimeoutAutoAction;
        public bool   TurnTimeoutControlPlayerByAI;
        public bool   MetricsCsvAppend;
        public float  BatchTimeScale;
        public string MetricsCsvDirectoryName;
        public string MetricsCsvFilePrefix;
    }
}

internal static class BatchPlayModeTeardownNoiseGuard
{
    private static bool      _applied;
    private static bool      _mmFeedbackStateCaptured;
    private static bool      _mmFeedbackPreviousValue = true;
    private static FieldInfo _mmFeedbackGlobalSwitchField;

    internal static void ApplyForBatchMode()
    {
        if (_applied) return;
        _applied = true;

        if (!Application.isBatchMode) return;

        try
        {
            var candidates       = FindSaveDuringPlayTypes();
            var removedCallbacks = 0;
            var disabledSwitches = 0;

            for (var i = 0; i < candidates.Count; i++)
            {
                var type = candidates[i];
                if (type == null) continue;
                removedCallbacks += UnsubscribePlayModeCallbacks(type);
                disabledSwitches += DisableBooleanSwitches(type);
            }

            if (removedCallbacks > 0 || disabledSwitches > 0)
                Debug.Log(
                          $"[BatchNoiseGuard] SaveDuringPlay hook suppression applied: removedCallbacks={removedCallbacks}, disabledSwitches={disabledSwitches}.");
            else
                Debug.Log("[BatchNoiseGuard] SaveDuringPlay hook not detected in this session.");

            ApplyMmFeedbackGlobalMute();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[BatchNoiseGuard] Failed to apply suppression: {e.Message}");
        }
    }

    internal static void RestoreAfterBatchMode()
    {
        if (!_applied) return;

        try
        {
            RestoreMmFeedbackGlobalMute();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[BatchNoiseGuard] Failed to restore batch overrides: {e.Message}");
        }

        _applied = false;
    }

    private static List<Type> FindSaveDuringPlayTypes()
    {
        var result     = new List<Type>(2);
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (var i = 0; i < assemblies.Length; i++)
        {
            Type[] types;
            try
            {
                types = assemblies[i].GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types;
            }

            if (types == null) continue;
            for (var j = 0; j < types.Length; j++)
            {
                var type = types[j];
                if (type == null) continue;
                var fullName = type.FullName ?? string.Empty;
                if (!fullName.Contains("SaveDuringPlay", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!result.Contains(type))
                    result.Add(type);
            }
        }

        return result;
    }

    private static int UnsubscribePlayModeCallbacks(Type type)
    {
        var count = 0;
        var methods = type.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public |
                                      BindingFlags.NonPublic);
        for (var i = 0; i < methods.Length; i++)
        {
            var method = methods[i];
            if (!LooksLikePlayModeStateHandler(method))
                continue;

            if (method.IsStatic)
            {
                var del = Delegate.CreateDelegate(typeof(Action<PlayModeStateChange>), method, false) as
                              Action<PlayModeStateChange>;
                if (del == null) continue;
                EditorApplication.playModeStateChanged -= del;
                count++;
                continue;
            }

            if (!typeof(Object).IsAssignableFrom(type))
                continue;

            var instances = Resources.FindObjectsOfTypeAll(type);
            for (var j = 0; j < instances.Length; j++)
            {
                var instance = instances[j];
                if (instance == null) continue;
                var del = Delegate.CreateDelegate(typeof(Action<PlayModeStateChange>), instance, method, false) as
                              Action<PlayModeStateChange>;
                if (del == null) continue;
                EditorApplication.playModeStateChanged -= del;
                count++;
            }
        }

        return count;
    }

    private static int DisableBooleanSwitches(Type type)
    {
        var count = 0;
        var fields = type.GetFields(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public |
                                    BindingFlags.NonPublic);
        for (var i = 0; i < fields.Length; i++)
        {
            var field = fields[i];
            if (field.FieldType != typeof(bool)) continue;
            if (!LooksLikeToggleName(field.Name)) continue;

            if (field.IsStatic)
            {
                field.SetValue(null, false);
                count++;
                continue;
            }

            if (!typeof(Object).IsAssignableFrom(type))
                continue;

            var instances = Resources.FindObjectsOfTypeAll(type);
            for (var j = 0; j < instances.Length; j++)
            {
                var instance = instances[j];
                if (instance == null) continue;
                field.SetValue(instance, false);
                count++;
            }
        }

        var properties = type.GetProperties(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public |
                                            BindingFlags.NonPublic);
        for (var i = 0; i < properties.Length; i++)
        {
            var property = properties[i];
            if (property.PropertyType != typeof(bool) || !property.CanWrite) continue;
            if (!LooksLikeToggleName(property.Name)) continue;

            if (property.GetSetMethod(true) == null) continue;

            if (property.GetGetMethod(true)?.IsStatic == true)
            {
                property.SetValue(null, false);
                count++;
                continue;
            }

            if (!typeof(Object).IsAssignableFrom(type))
                continue;

            var instances = Resources.FindObjectsOfTypeAll(type);
            for (var j = 0; j < instances.Length; j++)
            {
                var instance = instances[j];
                if (instance == null) continue;
                property.SetValue(instance, false);
                count++;
            }
        }

        return count;
    }

    private static bool LooksLikePlayModeStateHandler(MethodInfo method)
    {
        if (method            == null) return false;
        if (method.ReturnType != typeof(void)) return false;

        var parameters = method.GetParameters();
        if (parameters.Length           != 1) return false;
        if (parameters[0].ParameterType != typeof(PlayModeStateChange)) return false;

        var methodName = method.Name ?? string.Empty;
        return methodName.Contains("Play",  StringComparison.OrdinalIgnoreCase) &&
               methodName.Contains("State", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeToggleName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        return name.Contains("enable",  StringComparison.OrdinalIgnoreCase) ||
               name.Contains("enabled", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("active",  StringComparison.OrdinalIgnoreCase) ||
               name.Contains("disable", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("save",    StringComparison.OrdinalIgnoreCase);
    }

    private static void ApplyMmFeedbackGlobalMute()
    {
        var field = ResolveMmFeedbackGlobalSwitchField();
        if (field == null) return;

        var currentValue = field.GetValue(null) is bool flag && flag;
        if (!_mmFeedbackStateCaptured)
        {
            _mmFeedbackStateCaptured = true;
            _mmFeedbackPreviousValue = currentValue;
        }

        if (currentValue)
        {
            field.SetValue(null, false);
            Debug.Log("[BatchNoiseGuard] MMFeedbacks global switch forced OFF for batch run.");
        }
    }

    private static void RestoreMmFeedbackGlobalMute()
    {
        if (!_mmFeedbackStateCaptured) return;

        var field = ResolveMmFeedbackGlobalSwitchField();
        if (field == null) return;

        field.SetValue(null, _mmFeedbackPreviousValue);
        _mmFeedbackStateCaptured = false;
        Debug.Log($"[BatchNoiseGuard] MMFeedbacks global switch restored to {_mmFeedbackPreviousValue}.");
    }

    private static FieldInfo ResolveMmFeedbackGlobalSwitchField()
    {
        if (_mmFeedbackGlobalSwitchField != null)
            return _mmFeedbackGlobalSwitchField;

        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (var i = 0; i < assemblies.Length; i++)
        {
            Type[] types;
            try
            {
                types = assemblies[i].GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types;
            }

            if (types == null) continue;
            for (var j = 0; j < types.Length; j++)
            {
                var type = types[j];
                if (type == null) continue;
                if (!string.Equals(type.FullName, "MoreMountains.Feedbacks.MMFeedbacks",
                                   StringComparison.Ordinal))
                    continue;

                var field = type.GetField("GlobalMMFeedbacksActive",
                                          BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (field == null || field.FieldType != typeof(bool))
                    return null;

                _mmFeedbackGlobalSwitchField = field;
                return _mmFeedbackGlobalSwitchField;
            }
        }

        return null;
    }
}
#endif
