#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RegressionBatchPlayModeRunner
{
    private const string GameOperationAssetPath = "Assets/Resources/DataSet/GameOperation.asset";
    private const string StartScenePath         = "Assets/Scenes/Game_Title.unity";
    private const double MaxRunMinutes          = 35.0;
    private const string SessionKeyPrefix       = "RegressionBatchRunner.";
    private const string SessionKeyRunning      = SessionKeyPrefix + "Running";
    private const string SessionKeyStopRequested = SessionKeyPrefix + "StopRequested";
    private const string SessionKeyStartedTicks  = SessionKeyPrefix + "StartedTicks";
    private const string SessionKeyTargetRounds  = SessionKeyPrefix + "TargetRounds";
    private const string SessionKeyRunPrefix     = SessionKeyPrefix + "RunPrefix";
    private const string SessionKeyRoundCsvPath  = SessionKeyPrefix + "RoundCsvPath";
    private const string SessionKeySessionCsvPath = SessionKeyPrefix + "SessionCsvPath";
    private const string SessionKeyLastProgressBucket = SessionKeyPrefix + "LastProgressBucket";
    private const string SessionKeySnapshotCaptured = SessionKeyPrefix + "SnapshotCaptured";
    private const string SessionKeySnapshotJson = SessionKeyPrefix + "SnapshotJson";
    private const string SessionKeyPrevStartScenePath = SessionKeyPrefix + "PrevStartScenePath";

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
        public string MetricsCsvDirectoryName;
        public string MetricsCsvFilePrefix;
    }

    private static bool                   _running;
    private static bool                   _snapshotCaptured;
    private static bool                   _stopRequested;
    private static DateTime               _startedAtUtc;
    private static double                 _lastPollAt;
    private static int                    _lastProgressBucket;
    private static int                    _targetRounds;
    private static string                 _runPrefix    = string.Empty;
    private static string                 _roundCsvPath = string.Empty;
    private static string                 _sessionCsvPath = string.Empty;
    private static string                 _previousPlayModeStartScenePath = string.Empty;
    private static RegressionFlowSnapshot _snapshot;

    [InitializeOnLoadMethod]
    private static void ResumeRunnerAfterDomainReload()
    {
        if (!SessionState.GetBool(SessionKeyRunning, false))
            return;

        LoadSessionState();
        if (!_running)
            return;

        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Debug.Log("[RegressionBatch] Restored runner state after domain reload.");
    }

    public static void RunRegression300StrictBatch()
    {
        StartRegressionStrictBatch(300);
    }

    public static void RunRegression100StrictBatch()
    {
        StartRegressionStrictBatch(100);
    }

    private static void StartRegressionStrictBatch(int rounds)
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

        _running            = true;
        _stopRequested      = false;
        _startedAtUtc       = DateTime.UtcNow;
        _lastPollAt         = 0d;
        _lastProgressBucket = -1;
        SaveSessionState();

        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;

        Debug.Log(
                  $"[RegressionBatch] Start strict run: rounds={_targetRounds}, prefix={_runPrefix}, roundCsv={_roundCsvPath}");
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        if (!_running) return;

        if ((DateTime.UtcNow - _startedAtUtc).TotalMinutes > MaxRunMinutes)
        {
            FailAndExit($"timeout > {MaxRunMinutes:F0} minutes");
            return;
        }

        if (EditorApplication.isPlaying)
        {
            if (EditorApplication.timeSinceStartup - _lastPollAt < 1.0d) return;
            _lastPollAt = EditorApplication.timeSinceStartup;

            var roundCount   = CountRoundRows(_roundCsvPath);
            var sessionCount = CountSessionRounds(_sessionCsvPath);
            var observedCount = Mathf.Max(roundCount, sessionCount);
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

    private static int CountRoundRows(string roundCsvPath)
    {
        if (string.IsNullOrWhiteSpace(roundCsvPath) || !File.Exists(roundCsvPath))
            return 0;

        var lineCount = 0;
        using (var reader = new StreamReader(roundCsvPath))
            while (reader.ReadLine() != null)
                lineCount++;

        return Mathf.Max(0, lineCount - 1);
    }

    private static int CountSessionRounds(string sessionCsvPath)
    {
        if (string.IsNullOrWhiteSpace(sessionCsvPath) || !File.Exists(sessionCsvPath))
            return 0;

        string lastLine = null;
        using (var reader = new StreamReader(sessionCsvPath))
            while (!reader.EndOfStream)
            {
                var line = reader.ReadLine();
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                lastLine = line;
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
        op.MetricsCsvDirectoryName      = _snapshot.MetricsCsvDirectoryName;
        op.MetricsCsvFilePrefix         = _snapshot.MetricsCsvFilePrefix;
    }

    private static void SaveSessionState()
    {
        SessionState.SetBool(SessionKeyRunning,            _running);
        SessionState.SetBool(SessionKeyStopRequested,      _stopRequested);
        SessionState.SetString(SessionKeyStartedTicks,     _startedAtUtc.Ticks.ToString());
        SessionState.SetInt(SessionKeyTargetRounds,        _targetRounds);
        SessionState.SetString(SessionKeyRunPrefix,        _runPrefix ?? string.Empty);
        SessionState.SetString(SessionKeyRoundCsvPath,     _roundCsvPath ?? string.Empty);
        SessionState.SetString(SessionKeySessionCsvPath,   _sessionCsvPath ?? string.Empty);
        SessionState.SetInt(SessionKeyLastProgressBucket,  _lastProgressBucket);
        SessionState.SetBool(SessionKeySnapshotCaptured,   _snapshotCaptured);
        SessionState.SetString(SessionKeySnapshotJson,
                               _snapshot != null ? JsonUtility.ToJson(_snapshot) : string.Empty);
        SessionState.SetString(SessionKeyPrevStartScenePath, _previousPlayModeStartScenePath ?? string.Empty);
    }

    private static void LoadSessionState()
    {
        _running            = SessionState.GetBool(SessionKeyRunning, false);
        _stopRequested      = SessionState.GetBool(SessionKeyStopRequested, false);
        _targetRounds       = Mathf.Max(1, SessionState.GetInt(SessionKeyTargetRounds, 1));
        _runPrefix          = SessionState.GetString(SessionKeyRunPrefix, string.Empty);
        _roundCsvPath       = SessionState.GetString(SessionKeyRoundCsvPath, string.Empty);
        _sessionCsvPath     = SessionState.GetString(SessionKeySessionCsvPath, string.Empty);
        _lastProgressBucket = SessionState.GetInt(SessionKeyLastProgressBucket, -1);
        _snapshotCaptured   = SessionState.GetBool(SessionKeySnapshotCaptured, false);
        _previousPlayModeStartScenePath = SessionState.GetString(SessionKeyPrevStartScenePath, string.Empty);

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
    }

    private static void FailAndExit(string reason)
    {
        Debug.LogError($"[RegressionBatch] Failed: {reason}");
        CleanupAndExit(2);
    }

    private static void CleanupAndExit(int code)
    {
        EditorApplication.update -= Tick;

        _running       = false;
        _stopRequested = false;
        _lastPollAt    = 0d;
        _runPrefix     = string.Empty;
        _roundCsvPath  = string.Empty;
        _sessionCsvPath = string.Empty;
        _lastProgressBucket = -1;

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

        if (Application.isBatchMode)
            EditorApplication.Exit(code);
    }
}
#endif

