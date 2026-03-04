#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class BattleRegressionReportTool
{
    private const string GameOperationAssetPath         = "Assets/Resources/DataSet/GameOperation.asset";
    private const string DefaultMetricsDirectoryName    = "BattleMetrics";
    private const string MatrixReportDirectory          = "Docs/Regression";
    private const string MatrixPattern100               = "regression_100_*_round.csv";
    private const string MatrixPattern300               = "regression_300_*_round.csv";
    private const int    MinRoundsForStrictGate         = 100;
    private const float  MinAvgLinkageCount             = 3f;
    private const float  MaxLongRoundRatePercent        = 10f;
    private const float  MaxLinkageDominanceRatePercent = 70f;

    [MenuItem("Tools/CardGame/Regression/Analyze Latest CSV")]
    public static void AnalyzeLatest()
    {
        AnalyzeLatestInternal(RegressionGateMode.None);
    }

    [MenuItem("Tools/CardGame/Regression/Analyze Latest CSV (Core Gate)")]
    public static void AnalyzeLatestCore()
    {
        AnalyzeLatestInternal(RegressionGateMode.Core);
    }

    [MenuItem("Tools/CardGame/Regression/Analyze Latest CSV (Strict Gate)")]
    public static void AnalyzeLatestStrict()
    {
        AnalyzeLatestInternal(RegressionGateMode.Strict);
    }

    // Batchmode entry point.
    public static void AnalyzeLatestBatch()
    {
        if (!AnalyzeLatestInternal(RegressionGateMode.Core))
            throw new Exception("[RegressionReport] Core gate failed.");
    }

    // Batchmode entry point.
    public static void AnalyzeLatestStrictBatch()
    {
        if (!AnalyzeLatestInternal(RegressionGateMode.Strict))
            throw new Exception("[RegressionReport] Strict gate failed.");
    }

    [MenuItem("Tools/CardGame/Regression/Analyze Matrix 100+300")]
    public static void AnalyzeMatrix()
    {
        AnalyzeMatrixInternal(RegressionGateMode.None);
    }

    [MenuItem("Tools/CardGame/Regression/Analyze Matrix 100+300 (Core Gate)")]
    public static void AnalyzeMatrixCore()
    {
        AnalyzeMatrixInternal(RegressionGateMode.Core);
    }

    [MenuItem("Tools/CardGame/Regression/Analyze Matrix 100+300 (Strict Gate)")]
    public static void AnalyzeMatrixStrict()
    {
        AnalyzeMatrixInternal(RegressionGateMode.Strict);
    }

    [MenuItem("Tools/CardGame/Regression/Apply First-Pass AI Tuning (Dry Run)")]
    public static void ApplyFirstPassAiTuningDryRun()
    {
        ApplyFirstPassAiTuning(false);
    }

    [MenuItem("Tools/CardGame/Regression/Apply First-Pass AI Tuning")]
    public static void ApplyFirstPassAiTuningMenu()
    {
        ApplyFirstPassAiTuning(true);
    }

    // Batchmode entry point.
    public static void AnalyzeMatrixBatch()
    {
        if (!AnalyzeMatrixInternal(RegressionGateMode.Core))
            throw new Exception("[RegressionReport] Matrix core gate failed.");
    }

    // Batchmode entry point.
    public static void AnalyzeMatrixStrictBatch()
    {
        if (!AnalyzeMatrixInternal(RegressionGateMode.Strict))
            throw new Exception("[RegressionReport] Matrix strict gate failed.");
    }

    // Batchmode entry point.
    public static void ApplyFirstPassAiTuningBatch()
    {
        if (!ApplyFirstPassAiTuning(true))
            throw new Exception("[RegressionReport] Apply first-pass AI tuning failed.");
    }

    private static bool AnalyzeLatestInternal(RegressionGateMode gateMode)
    {
        var minRoundsRequired = gateMode == RegressionGateMode.None ? 0 : MinRoundsForStrictGate;
        if (!TryFindLatestRoundCsv(out var roundCsvPath, out var sessionCsvPath, minRoundsRequired))
        {
            if (minRoundsRequired > 0)
            {
                Debug.LogError(
                               $"[RegressionReport] No *_round.csv with at least {minRoundsRequired} rounds found under persistent metrics folder.");
            }
            else
            {
                Debug.LogError("[RegressionReport] No *_round.csv found under persistent metrics folder.");
            }

            return false;
        }

        if (!TryBuildSummary(roundCsvPath, sessionCsvPath, out var summary))
            return false;
        LogSummary(summary);

        if (gateMode == RegressionGateMode.None) return true;
        var gateLabel = GetGateDisplayName(gateMode);

        if (EvaluateGate(summary, gateMode, out var failReasons))
        {
            Debug.Log($"[RegressionReport] {gateLabel} gate passed.");
            return true;
        }

        Debug.LogError($"[RegressionReport] {gateLabel} gate failed:\n- " + string.Join("\n- ", failReasons));
        return false;
    }

    private static bool AnalyzeMatrixInternal(RegressionGateMode gateMode)
    {
        var metricsDirectory = ResolveMetricsDirectory();
        if (!Directory.Exists(metricsDirectory))
        {
            Debug.LogError($"[RegressionReport] Metrics directory not found: {metricsDirectory}");
            return false;
        }

        var entries = new List<RegressionMatrixEntry>();
        if (TryFindLatestRoundCsvByPattern(metricsDirectory, MatrixPattern100, out var round100, out var session100) &&
            TryBuildSummary(round100, session100, out var summary100))
            entries.Add(BuildMatrixEntry("R100", summary100, gateMode));

        if (TryFindLatestRoundCsvByPattern(metricsDirectory, MatrixPattern300, out var round300, out var session300) &&
            TryBuildSummary(round300, session300, out var summary300))
            entries.Add(BuildMatrixEntry("R300", summary300, gateMode));

        if (entries.Count == 0)
        {
            Debug.LogError(
                           $"[RegressionReport] Matrix analyze failed: no '{MatrixPattern100}' or '{MatrixPattern300}' found in {metricsDirectory}");
            return false;
        }

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            LogSummary(entry.Summary);
            if (gateMode == RegressionGateMode.None) continue;

            var gateLabel = GetGateDisplayName(gateMode);
            if (entry.GatePassed)
                Debug.Log($"[RegressionReport] {entry.Label} {gateLabel} gate passed.");
            else
                Debug.LogWarning($"[RegressionReport] {entry.Label} {gateLabel} gate failed: {string.Join("; ", entry.FailReasons)}");
        }

        var reportPath = WriteMatrixReport(metricsDirectory, entries, gateMode);
        if (!string.IsNullOrWhiteSpace(reportPath))
            Debug.Log($"[RegressionReport] Matrix report written: {reportPath}");

        if (gateMode == RegressionGateMode.None) return true;

        var failed = entries.Where(e => !e.GatePassed).ToList();
        if (failed.Count <= 0) return true;

        var reasons  = failed.Select(e => $"{e.Label}: {string.Join(" | ", e.FailReasons)}");
        var gateName = GetGateDisplayName(gateMode);
        Debug.LogError($"[RegressionReport] Matrix {gateName} gate failed:\n- " + string.Join("\n- ", reasons));
        return false;
    }

    private static bool ApplyFirstPassAiTuning(bool applyChanges)
    {
        if (!TryCollectMatrixSummaries(out var summaries, out var metricsDirectory))
            return false;

        var avgLinkage       = summaries.Average(s => s.AvgLinkageCount);
        var avgLongRoundRate = summaries.Average(s => s.LongRoundRatePercent);
        var avgDominanceRate = summaries.Average(s => s.DominantLinkageRatePercent);

        var magicDelta          = 0f;
        var diceDelta           = 0f;
        var aggressionDelta     = 0f;
        var allInThresholdDelta = 0f;
        var jitterDelta         = 0f;

        if (avgLinkage < MinAvgLinkageCount)
        {
            var deficit = MinAvgLinkageCount - avgLinkage;
            magicDelta = Mathf.Clamp(0.02f + deficit * 0.03f, 0f, 0.08f);
            diceDelta  = Mathf.Clamp(0.02f + deficit * 0.02f, 0f, 0.06f);
        }

        if (avgLongRoundRate > MaxLongRoundRatePercent)
        {
            var overflow = avgLongRoundRate - MaxLongRoundRatePercent;
            aggressionDelta     = Mathf.Clamp(0.02f + overflow * 0.002f, 0f, 0.10f);
            allInThresholdDelta = -Mathf.Clamp(0.02f + overflow * 0.002f, 0f, 0.10f);
        }

        if (avgDominanceRate > MaxLinkageDominanceRatePercent)
        {
            var overflow = avgDominanceRate - MaxLinkageDominanceRatePercent;
            jitterDelta = Mathf.Clamp(0.01f + overflow * 0.002f, 0f, 0.08f);
        }

        if (Mathf.Abs(magicDelta)          <= Mathf.Epsilon &&
            Mathf.Abs(diceDelta)           <= Mathf.Epsilon &&
            Mathf.Abs(aggressionDelta)     <= Mathf.Epsilon &&
            Mathf.Abs(allInThresholdDelta) <= Mathf.Epsilon &&
            Mathf.Abs(jitterDelta)         <= Mathf.Epsilon)
        {
            Debug.Log("[RegressionReport] First-pass AI tuning: no update required by current matrix stats.");
            return true;
        }

        var op = AssetDatabase.LoadAssetAtPath<GameOperation>(GameOperationAssetPath);
        if (op == null)
        {
            Debug.LogError($"[RegressionReport] Missing GameOperation asset: {GameOperationAssetPath}");
            return false;
        }

        var plan = new[]
        {
            new AiTuningTarget("Junior",       op.JuniorAI,       0.75f),
            new AiTuningTarget("Intermediate", op.IntermediateAI, 0.90f),
            new AiTuningTarget("Senior",       op.SeniorAI,       1.0f),
            new AiTuningTarget("Boss",         op.BossAI,         1.0f)
        };

        var sb = new StringBuilder(512);
        sb.Append("[RegressionReport] First-pass AI tuning")
          .Append(applyChanges ? " [APPLY]" : " [DRY-RUN]")
          .Append(" metricsDir=").Append(metricsDirectory)
          .Append(", avgLinkage=").Append(avgLinkage.ToString("F2"))
          .Append(", avgLongRoundRate=").Append(avgLongRoundRate.ToString("F2")).Append("%")
          .Append(", avgDominanceRate=").Append(avgDominanceRate.ToString("F2")).Append("%");

        for (var i = 0; i < plan.Length; i++)
        {
            var target = plan[i];
            if (target.Profile == null) continue;

            var scale                = target.Scale;
            var localMagicDelta      = magicDelta          * scale;
            var localDiceDelta       = diceDelta           * scale;
            var localAggressionDelta = aggressionDelta     * scale;
            var localAllInDelta      = allInThresholdDelta * scale;
            var localJitterDelta     = jitterDelta         * scale;

            sb.Append($"\n- {target.Label}: ")
              .Append($"MagicUseBaseChance {target.Profile.MagicUseBaseChance:F3}->{Mathf.Clamp01(target.Profile.MagicUseBaseChance + localMagicDelta):F3}, ")
              .Append($"DiceUseBase {target.Profile.DiceUseBase:F3}->{Mathf.Clamp01(target.Profile.DiceUseBase + localDiceDelta):F3}, ")
              .Append($"Aggression {target.Profile.Aggression:F3}->{Mathf.Clamp01(target.Profile.Aggression + localAggressionDelta):F3}, ")
              .Append($"AllInThreshold {target.Profile.AllInThreshold:F3}->{Mathf.Clamp01(target.Profile.AllInThreshold + localAllInDelta):F3}, ")
              .Append($"RandomJitter {target.Profile.RandomJitter:F3}->{Mathf.Clamp(target.Profile.RandomJitter + localJitterDelta, 0f, 0.5f):F3}");

            if (!applyChanges) continue;

            target.Profile.MagicUseBaseChance = Mathf.Clamp01(target.Profile.MagicUseBaseChance + localMagicDelta);
            target.Profile.DiceUseBase        = Mathf.Clamp01(target.Profile.DiceUseBase + localDiceDelta);
            target.Profile.Aggression         = Mathf.Clamp01(target.Profile.Aggression + localAggressionDelta);
            target.Profile.AllInThreshold     = Mathf.Clamp01(target.Profile.AllInThreshold + localAllInDelta);
            target.Profile.RandomJitter       = Mathf.Clamp(target.Profile.RandomJitter + localJitterDelta, 0f, 0.5f);
        }

        if (applyChanges)
        {
            EditorUtility.SetDirty(op);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log(sb.ToString());
        return true;
    }

    private static bool TryCollectMatrixSummaries(out List<RegressionSummary> summaries, out string metricsDirectory)
    {
        summaries        = new List<RegressionSummary>();
        metricsDirectory = ResolveMetricsDirectory();
        if (!Directory.Exists(metricsDirectory))
        {
            Debug.LogError($"[RegressionReport] Metrics directory not found: {metricsDirectory}");
            return false;
        }

        if (TryFindLatestRoundCsvByPattern(metricsDirectory, MatrixPattern100, out var round100, out var session100) &&
            TryBuildSummary(round100, session100, out var summary100))
            summaries.Add(summary100);

        if (TryFindLatestRoundCsvByPattern(metricsDirectory, MatrixPattern300, out var round300, out var session300) &&
            TryBuildSummary(round300, session300, out var summary300))
            summaries.Add(summary300);

        if (summaries.Count > 0)
            return true;

        if (TryFindLatestRoundCsv(out var latestRound, out var latestSession) &&
            TryBuildSummary(latestRound, latestSession, out var latestSummary))
        {
            summaries.Add(latestSummary);
            return true;
        }

        Debug.LogError(
                       $"[RegressionReport] Cannot collect matrix summaries: no '{MatrixPattern100}'/'{MatrixPattern300}' or latest round csv found.");
        return false;
    }

    private static bool TryFindLatestRoundCsv(out string roundCsvPath,
                                              out string sessionCsvPath,
                                              int        minRoundsRequired = 0)
    {
        roundCsvPath   = string.Empty;
        sessionCsvPath = string.Empty;

        var metricsDirectory = ResolveMetricsDirectory();
        if (!Directory.Exists(metricsDirectory))
            return false;

        var candidates = Directory.GetFiles(metricsDirectory, "*_round.csv", SearchOption.TopDirectoryOnly)
                                  .Select(path => new FileInfo(path))
                                  .OrderByDescending(info => info.LastWriteTimeUtc)
                                  .ToList();
        if (candidates.Count == 0)
            return false;

        for (var i = 0; i < candidates.Count; i++)
        {
            var candidateRoundPath = candidates[i].FullName;
            if (minRoundsRequired > 0 && CountRoundRowsUpTo(candidateRoundPath, minRoundsRequired) < minRoundsRequired)
                continue;

            roundCsvPath = candidateRoundPath;
            var roundFileName = Path.GetFileName(roundCsvPath);
            var prefix = roundFileName.EndsWith("_round.csv", StringComparison.OrdinalIgnoreCase)
                             ? roundFileName[..^"_round.csv".Length]
                             : Path.GetFileNameWithoutExtension(roundFileName);
            var sessionCandidate = Path.Combine(metricsDirectory, $"{prefix}_session.csv");
            sessionCsvPath = File.Exists(sessionCandidate) ? sessionCandidate : string.Empty;
            return true;
        }

        return false;
    }

    private static bool TryFindLatestRoundCsvByPattern(string     metricsDirectory,
                                                       string     pattern,
                                                       out string roundCsvPath,
                                                       out string sessionCsvPath)
    {
        roundCsvPath   = string.Empty;
        sessionCsvPath = string.Empty;

        if (!Directory.Exists(metricsDirectory))
            return false;

        var candidates = Directory.GetFiles(metricsDirectory, pattern, SearchOption.TopDirectoryOnly)
                                  .Select(path => new FileInfo(path))
                                  .OrderByDescending(info => info.LastWriteTimeUtc)
                                  .ToList();
        if (candidates.Count <= 0)
            return false;

        roundCsvPath = candidates[0].FullName;
        var roundFileName = Path.GetFileName(roundCsvPath);
        var prefix = roundFileName.EndsWith("_round.csv", StringComparison.OrdinalIgnoreCase)
                         ? roundFileName[..^"_round.csv".Length]
                         : Path.GetFileNameWithoutExtension(roundFileName);
        var sessionCandidate = Path.Combine(metricsDirectory, $"{prefix}_session.csv");
        sessionCsvPath = File.Exists(sessionCandidate) ? sessionCandidate : string.Empty;
        return true;
    }

    private static string ResolveMetricsDirectory()
    {
        var op = AssetDatabase.LoadAssetAtPath<GameOperation>(GameOperationAssetPath);
        var directoryName = op == null || string.IsNullOrWhiteSpace(op.MetricsCsvDirectoryName)
                                ? DefaultMetricsDirectoryName
                                : op.MetricsCsvDirectoryName.Trim();
        return Path.Combine(Application.persistentDataPath, directoryName);
    }

    private static int CountRoundRowsUpTo(string roundCsvPath, int stopAfter)
    {
        if (!File.Exists(roundCsvPath))
            return 0;

        try
        {
            var count = 0;
            using var reader = new StreamReader(roundCsvPath);
            if (reader.ReadLine() == null)
                return 0;

            while (!reader.EndOfStream)
            {
                var line = reader.ReadLine();
                if (string.IsNullOrWhiteSpace(line)) continue;

                count++;
                if (count >= stopAfter)
                    return count;
            }

            return count;
        }
        catch
        {
            return 0;
        }
    }

    private static List<Dictionary<string, string>> ReadCsvRows(string csvPath)
    {
        var result = new List<Dictionary<string, string>>();
        if (!File.Exists(csvPath))
            return result;

        var lines = File.ReadAllLines(csvPath);
        if (lines.Length <= 1)
            return result;

        var headers = ParseCsvLine(lines[0]);
        if (headers.Count == 0)
            return result;

        for (var i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;

            var values = ParseCsvLine(line);
            var row    = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var c = 0; c < headers.Count; c++)
            {
                var key = headers[c]?.Trim() ?? string.Empty;
                if (string.IsNullOrEmpty(key)) continue;
                row[key] = c < values.Count ? values[c]?.Trim() ?? string.Empty : string.Empty;
            }

            if (values.Count > headers.Count)
                ApplyLegacyRoundTailMapping(row, values, headers.Count);

            if (row.Count > 0)
                result.Add(row);
        }

        return result;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var values = new List<string>();
        if (line == null)
        {
            values.Add(string.Empty);
            return values;
        }

        var current  = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                    continue;
                }

                inQuotes = !inQuotes;
                continue;
            }

            if (ch == ',' && !inQuotes)
            {
                values.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.Append(ch);
        }

        values.Add(current.ToString());
        return values;
    }

    private static void ApplyLegacyRoundTailMapping(IDictionary<string, string> row, IReadOnlyList<string> values,
                                                    int                         extraStart)
    {
        if (row == null || values == null || extraStart >= values.Count)
            return;

        var extras = new List<string>();
        for (var i = extraStart; i < values.Count; i++)
            extras.Add(values[i]?.Trim() ?? string.Empty);
        if (extras.Count <= 0)
            return;

        if (!row.ContainsKey("linkage_count") && TryParseStrictInt(extras[0], out _))
        {
            row["linkage_count"] = extras[0];
            extras.RemoveAt(0);
        }

        var extraIndex = 1;
        for (var i = 0; i < extras.Count; i++)
        {
            var value = extras[i];
            if (string.IsNullOrWhiteSpace(value))
                continue;

            if (!row.ContainsKey("linkage_sources") && (value.Contains(":") || value.Contains("|")))
            {
                row["linkage_sources"] = value;
                continue;
            }

            if (!row.ContainsKey("is_long_round") && IsLikelyBooleanInt(value))
            {
                row["is_long_round"] = value;
                continue;
            }

            if (!row.ContainsKey("linkage_count") && TryParseStrictInt(value, out _))
            {
                row["linkage_count"] = value;
                continue;
            }

            if (!row.ContainsKey("linkage_sources"))
            {
                row["linkage_sources"] = value;
                continue;
            }

            row[$"extra_col_{extraIndex}"] = value;
            extraIndex++;
        }
    }

    private static bool IsLikelyBooleanInt(string raw)
    {
        if (!TryParseStrictInt(raw, out var value))
            return false;
        return value is 0 or 1;
    }

    private static bool TryParseStrictInt(string raw, out int value)
    {
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static RegressionSummary BuildSummary(List<Dictionary<string, string>> roundRows, string roundCsvPath,
                                                  string                           sessionCsvPath)
    {
        var summary = new RegressionSummary
        {
            RoundCsvPath   = roundCsvPath,
            SessionCsvPath = sessionCsvPath,
            RoundCount     = roundRows.Count
        };

        var totalLinkageCount           = 0;
        var totalTurnActions            = 0;
        var longRoundCount              = 0;
        var bigJokerUseTotal            = 0;
        var bigJokerOverLimitRoundCount = 0;
        var streetResetViolationTotal   = 0;
        var aiLevelCounter              = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var linkageSourceCounter        = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var failureReasonCounter        = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var totalLinkageSourceWeight    = 0;

        foreach (var row in roundRows)
        {
            var linkageCount = ParseInt(row, "linkage_count");
            totalLinkageCount += linkageCount;

            var turnActions = ParseInt(row, "turn_actions");
            totalTurnActions += turnActions;

            var isLongRound = ParseInt(row, "is_long_round");
            if (isLongRound > 0) longRoundCount++;

            var bigJokerCount = ParseInt(row, "big_joker_count");
            if (bigJokerCount > 0)
            {
                bigJokerUseTotal += bigJokerCount;
                if (bigJokerCount > 1)
                    bigJokerOverLimitRoundCount++;
            }

            var streetResetViolation = ParseInt(row, "street_reset_violation");
            if (streetResetViolation > 0)
                streetResetViolationTotal += streetResetViolation;

            var aiLevel = GetValue(row, "ai_level");
            if (!string.IsNullOrWhiteSpace(aiLevel))
            {
                if (aiLevelCounter.TryGetValue(aiLevel, out var current))
                    aiLevelCounter[aiLevel] = current + 1;
                else
                    aiLevelCounter[aiLevel] = 1;
            }

            var linkageSources = GetValue(row, "linkage_sources");
            if (!string.IsNullOrWhiteSpace(linkageSources))
                ParseAndAccumulateLinkageSources(linkageSources, linkageSourceCounter, ref totalLinkageSourceWeight);

            var failureReasons = GetValue(row, "failure_reasons");
            if (!string.IsNullOrWhiteSpace(failureReasons))
            {
                var ignoredWeight = 0;
                ParseAndAccumulateFailureReasons(failureReasons, failureReasonCounter, ref ignoredWeight);
            }
        }

        var safeRoundCount = Math.Max(1, summary.RoundCount);
        summary.AvgLinkageCount             = totalLinkageCount / (float)safeRoundCount;
        summary.AvgTurnActions              = totalTurnActions  / (float)safeRoundCount;
        summary.LongRoundCount              = longRoundCount;
        summary.LongRoundRatePercent        = longRoundCount * 100f / safeRoundCount;
        summary.BigJokerUseTotal            = bigJokerUseTotal;
        summary.BigJokerOverLimitRoundCount = bigJokerOverLimitRoundCount;
        summary.StreetResetViolationTotal   = streetResetViolationTotal;
        summary.AiLevelCounter              = aiLevelCounter;
        summary.LinkageSourceCounter        = linkageSourceCounter;
        summary.FailureReasonCounter        = failureReasonCounter;

        if (totalLinkageSourceWeight > 0 && linkageSourceCounter.Count > 0)
        {
            var dominant = linkageSourceCounter.OrderByDescending(p => p.Value).First();
            summary.DominantLinkageSource      = dominant.Key;
            summary.DominantLinkageWeight      = dominant.Value;
            summary.DominantLinkageRatePercent = dominant.Value * 100f / totalLinkageSourceWeight;
            summary.TotalLinkageSourceWeight   = totalLinkageSourceWeight;
        }

        if (failureReasonCounter.Count > 0)
        {
            var topFailure = failureReasonCounter.OrderByDescending(p => p.Value).First();
            summary.TopFailureReason = topFailure.Key;
            summary.TopFailureCount  = topFailure.Value;
        }

        return summary;
    }

    private static void ParseAndAccumulateLinkageSources(string                  raw,
                                                         Dictionary<string, int> counter,
                                                         ref int                 totalWeight)
    {
        ParseAndAccumulateNameWeightPairs(raw, counter, ref totalWeight);
    }

    private static void ParseAndAccumulateFailureReasons(string                  raw,
                                                         Dictionary<string, int> counter,
                                                         ref int                 totalWeight)
    {
        ParseAndAccumulateNameWeightPairs(raw, counter, ref totalWeight);
    }

    private static void ParseAndAccumulateNameWeightPairs(string                  raw,
                                                          Dictionary<string, int> counter,
                                                          ref int                 totalWeight)
    {
        var segments = raw.Split('|');
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i]?.Trim();
            if (string.IsNullOrWhiteSpace(segment)) continue;

            var splitIndex = segment.LastIndexOf(':');
            if (splitIndex <= 0 || splitIndex >= segment.Length - 1) continue;

            var source = segment[..splitIndex].Trim();
            if (string.IsNullOrWhiteSpace(source)) continue;

            if (!int.TryParse(segment[(splitIndex + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture,
                              out var weight))
                continue;
            if (weight <= 0) continue;

            totalWeight += weight;
            if (counter.TryGetValue(source, out var current))
                counter[source] = current + weight;
            else
                counter[source] = weight;
        }
    }

    private static bool EvaluateGate(RegressionSummary  summary,
                                     RegressionGateMode gateMode,
                                     out List<string>   failReasons)
    {
        failReasons = new List<string>();
        if (gateMode == RegressionGateMode.None)
            return true;

        if (summary.RoundCount < MinRoundsForStrictGate)
            failReasons.Add($"round_count={summary.RoundCount} < {MinRoundsForStrictGate}");

        if (gateMode == RegressionGateMode.Strict && summary.AvgLinkageCount < MinAvgLinkageCount)
            failReasons.Add($"avg_linkage={summary.AvgLinkageCount:F3} < {MinAvgLinkageCount:F1}");

        if (summary.LongRoundRatePercent > MaxLongRoundRatePercent)
            failReasons.Add(
                            $"long_round_rate={summary.LongRoundRatePercent:F2}% > {MaxLongRoundRatePercent:F1}%");

        if (summary.BigJokerOverLimitRoundCount > 0)
            failReasons.Add($"big_joker_over_limit_rounds={summary.BigJokerOverLimitRoundCount} > 0");

        if (summary.StreetResetViolationTotal > 0)
            failReasons.Add($"street_reset_violation_total={summary.StreetResetViolationTotal} > 0");

        if (summary.TotalLinkageSourceWeight <= 0)
            failReasons.Add("no linkage source data (total_linkage_source_weight=0)");
        else if (summary.DominantLinkageRatePercent > MaxLinkageDominanceRatePercent)
            failReasons.Add(
                            $"dominant_linkage_rate={summary.DominantLinkageRatePercent:F2}% > {MaxLinkageDominanceRatePercent:F1}% ({summary.DominantLinkageSource})");

        return failReasons.Count == 0;
    }

    private static bool TryBuildSummary(string roundCsvPath, string sessionCsvPath, out RegressionSummary summary)
    {
        summary = null;
        var roundRows = ReadCsvRows(roundCsvPath);
        if (roundRows.Count == 0)
        {
            Debug.LogError($"[RegressionReport] Round CSV is empty: {roundCsvPath}");
            return false;
        }

        summary = BuildSummary(roundRows, roundCsvPath, sessionCsvPath);
        return true;
    }

    private static RegressionMatrixEntry BuildMatrixEntry(string             label, RegressionSummary summary,
                                                          RegressionGateMode gateMode)
    {
        if (EvaluateGate(summary, gateMode, out var failReasons))
            return new RegressionMatrixEntry
            {
                Label       = label,
                Summary     = summary,
                GatePassed  = true,
                FailReasons = new List<string>()
            };

        return new RegressionMatrixEntry
        {
            Label       = label,
            Summary     = summary,
            GatePassed  = false,
            FailReasons = failReasons
        };
    }

    private static string WriteMatrixReport(string                      metricsDirectory,
                                            List<RegressionMatrixEntry> entries,
                                            RegressionGateMode          gateMode)
    {
        if (entries == null || entries.Count == 0)
            return string.Empty;

        var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
        var reportDir   = Path.Combine(projectRoot, MatrixReportDirectory);
        Directory.CreateDirectory(reportDir);

        var fileName    = $"RegressionMatrix_{DateTime.Now:yyyyMMdd_HHmmss}.md";
        var outputPath  = Path.Combine(reportDir, fileName);
        var generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        var sb = new StringBuilder(2048);
        sb.AppendLine("# Regression Matrix Report");
        sb.AppendLine();
        sb.AppendLine($"Generated: `{generatedAt}`");
        sb.AppendLine($"MetricsDir: `{metricsDirectory}`");
        sb.AppendLine($"GateMode: `{GetGateDisplayName(gateMode)}`");
        sb.AppendLine();
        sb.AppendLine("| Run | Rounds | AvgLinkage | AvgTurnActions | LongRoundRate | BigJoker>1 Rounds | StreetResetViolation | DominantLinkage | DominanceRate | TopFailure | Gate |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---|---:|---|---|");

        for (var i = 0; i < entries.Count; i++)
        {
            var entry   = entries[i];
            var summary = entry.Summary;
            var dominant = string.IsNullOrWhiteSpace(summary.DominantLinkageSource)
                               ? "n/a"
                               : summary.DominantLinkageSource;
            var topFailure = string.IsNullOrWhiteSpace(summary.TopFailureReason)
                                 ? "n/a"
                                 : $"{summary.TopFailureReason}:{summary.TopFailureCount}";
            var gateStatus = gateMode == RegressionGateMode.None ? "N/A" : entry.GatePassed ? "PASS" : "FAIL";
            sb.AppendLine(
                          $"| {entry.Label} | {summary.RoundCount} | {summary.AvgLinkageCount:F2} | {summary.AvgTurnActions:F2} | {summary.LongRoundRatePercent:F2}% | {summary.BigJokerOverLimitRoundCount} | {summary.StreetResetViolationTotal} | {EscapeMdCell(dominant)} | {summary.DominantLinkageRatePercent:F2}% | {EscapeMdCell(topFailure)} | {gateStatus} |");
        }

        sb.AppendLine();
        sb.AppendLine("## Gate Details");
        sb.AppendLine();
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            sb.AppendLine($"### {entry.Label}");
            sb.AppendLine($"- RoundCsv: `{entry.Summary.RoundCsvPath}`");
            sb.AppendLine($"- SessionCsv: `{(string.IsNullOrWhiteSpace(entry.Summary.SessionCsvPath) ? "n/a" : entry.Summary.SessionCsvPath)}`");
            sb.AppendLine($"- Gate: `{(gateMode == RegressionGateMode.None ? "N/A" : entry.GatePassed ? "PASS" : "FAIL")}`");
            sb.AppendLine($"- BigJokerTotal: `{entry.Summary.BigJokerUseTotal}`");
            sb.AppendLine($"- BigJokerOverLimitRounds: `{entry.Summary.BigJokerOverLimitRoundCount}`");
            sb.AppendLine($"- StreetResetViolationTotal: `{entry.Summary.StreetResetViolationTotal}`");
            if (!string.IsNullOrWhiteSpace(entry.Summary.TopFailureReason))
                sb.AppendLine($"- TopFailureReason: `{entry.Summary.TopFailureReason}:{entry.Summary.TopFailureCount}`");
            if (gateMode != RegressionGateMode.None && !entry.GatePassed && entry.FailReasons.Count > 0)
                for (var r = 0; r < entry.FailReasons.Count; r++)
                    sb.AppendLine($"- FailReason: {entry.FailReasons[r]}");

            sb.AppendLine();
        }

        sb.AppendLine("## First-Pass Tuning Hints");
        var hints = BuildTuningHints(entries);
        if (hints.Count == 0)
            sb.AppendLine("- No immediate retune suggestion from current matrix.");
        else
            for (var i = 0; i < hints.Count; i++)
                sb.AppendLine($"- {hints[i]}");

        File.WriteAllText(outputPath, sb.ToString());
        return outputPath;
    }

    private static List<string> BuildTuningHints(List<RegressionMatrixEntry> entries)
    {
        var result = new List<string>();
        if (entries == null || entries.Count == 0)
            return result;

        var avgLinkage       = entries.Average(e => e.Summary.AvgLinkageCount);
        var avgLongRoundRate = entries.Average(e => e.Summary.LongRoundRatePercent);
        var avgDominanceRate = entries.Average(e => e.Summary.DominantLinkageRatePercent);

        if (avgLinkage < MinAvgLinkageCount)
            result.Add(
                       $"avgLinkage={avgLinkage:F2} < {MinAvgLinkageCount:F1}: increase AI `MagicUseBaseChance` and `DiceUseBase` by +0.03~+0.06 (Junior/Intermediate first).");

        if (avgLongRoundRate > MaxLongRoundRatePercent)
            result.Add(
                       $"longRoundRate={avgLongRoundRate:F2}% > {MaxLongRoundRatePercent:F1}%: raise AI `Aggression` (+0.03) and lower `AllInThreshold` (-0.03) to shorten stalled rounds.");

        if (avgDominanceRate > MaxLinkageDominanceRatePercent)
            result.Add(
                       $"dominanceRate={avgDominanceRate:F2}% > {MaxLinkageDominanceRatePercent:F1}%: increase `RandomJitter` (+0.02~+0.04) and reduce top-chain dependency.");

        var totalBigJokerOverLimit = entries.Sum(e => Mathf.Max(0, e.Summary.BigJokerOverLimitRoundCount));
        if (totalBigJokerOverLimit > 0)
            result.Add(
                       $"bigJokerOverLimitRounds={totalBigJokerOverLimit}: inspect joker charge/consume path and ensure one-round one-boost rule remains enforced.");

        var totalStreetResetViolations = entries.Sum(e => Mathf.Max(0, e.Summary.StreetResetViolationTotal));
        if (totalStreetResetViolations > 0)
            result.Add(
                       $"streetResetViolationTotal={totalStreetResetViolations}: check street-start reset ordering (clear tags/momentum before anti-snowball grants).");

        return result;
    }

    private static string GetGateDisplayName(RegressionGateMode mode)
    {
        return mode switch
        {
            RegressionGateMode.Core   => "Core",
            RegressionGateMode.Strict => "Strict",
            _                         => "None"
        };
    }

    private static string EscapeMdCell(string value)
    {
        return string.IsNullOrEmpty(value) ? string.Empty : value.Replace("|", "\\|");
    }

    private static void LogSummary(RegressionSummary summary)
    {
        var aiSummary = summary.AiLevelCounter.Count == 0
                            ? "n/a"
                            : string.Join(" | ",
                                          summary.AiLevelCounter.OrderByDescending(p => p.Value)
                                                 .Select(p => $"{p.Key}:{p.Value}"));

        var topLinkageSummary = summary.LinkageSourceCounter.Count == 0
                                    ? "n/a"
                                    : string.Join(" | ",
                                                  summary.LinkageSourceCounter.OrderByDescending(p => p.Value)
                                                         .Take(5)
                                                         .Select(p => $"{p.Key}:{p.Value}"));
        var topFailureSummary = summary.FailureReasonCounter.Count == 0
                                    ? "n/a"
                                    : string.Join(" | ",
                                                  summary.FailureReasonCounter.OrderByDescending(p => p.Value)
                                                         .Take(3)
                                                         .Select(p => $"{p.Key}:{p.Value}"));

        var dominantSource = string.IsNullOrWhiteSpace(summary.DominantLinkageSource)
                                 ? "n/a"
                                 : summary.DominantLinkageSource;

        Debug.Log(
                  $"[RegressionReport] roundCsv={summary.RoundCsvPath}\n" +
                  $"[RegressionReport] sessionCsv={(string.IsNullOrWhiteSpace(summary.SessionCsvPath) ? "n/a" : summary.SessionCsvPath)}\n" +
                  $"[RegressionReport] rounds={summary.RoundCount}, avgTurnActions={summary.AvgTurnActions:F2}, avgLinkage={summary.AvgLinkageCount:F2}, longRound={summary.LongRoundCount}({summary.LongRoundRatePercent:F2}%)\n" +
                  $"[RegressionReport] bigJokerTotal={summary.BigJokerUseTotal}, bigJokerOverLimitRounds={summary.BigJokerOverLimitRoundCount}, streetResetViolation={summary.StreetResetViolationTotal}\n" +
                  $"[RegressionReport] dominantLinkage={dominantSource}:{summary.DominantLinkageWeight} ({summary.DominantLinkageRatePercent:F2}%), totalLinkageWeight={summary.TotalLinkageSourceWeight}\n" +
                  $"[RegressionReport] aiLevels={aiSummary}\n" +
                  $"[RegressionReport] topLinkageSources={topLinkageSummary}\n" +
                  $"[RegressionReport] topFailures={topFailureSummary}");
    }

    private static string GetValue(IReadOnlyDictionary<string, string> row, string key)
    {
        return row != null && row.TryGetValue(key, out var value)
                   ? value ?? string.Empty
                   : string.Empty;
    }

    private static int ParseInt(IReadOnlyDictionary<string, string> row, string key)
    {
        if (row == null || !row.TryGetValue(key, out var raw))
            return 0;

        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
    }

    private enum RegressionGateMode
    {
        None,
        Core,
        Strict
    }

    private sealed class RegressionSummary
    {
        public string                  RoundCsvPath                { get; set; }
        public string                  SessionCsvPath              { get; set; }
        public int                     RoundCount                  { get; set; }
        public float                   AvgLinkageCount             { get; set; }
        public float                   AvgTurnActions              { get; set; }
        public int                     LongRoundCount              { get; set; }
        public float                   LongRoundRatePercent        { get; set; }
        public int                     BigJokerUseTotal            { get; set; }
        public int                     BigJokerOverLimitRoundCount { get; set; }
        public int                     StreetResetViolationTotal   { get; set; }
        public string                  DominantLinkageSource       { get; set; }
        public int                     DominantLinkageWeight       { get; set; }
        public float                   DominantLinkageRatePercent  { get; set; }
        public int                     TotalLinkageSourceWeight    { get; set; }
        public string                  TopFailureReason            { get; set; }
        public int                     TopFailureCount             { get; set; }
        public Dictionary<string, int> AiLevelCounter              { get; set; }
        public Dictionary<string, int> LinkageSourceCounter        { get; set; }
        public Dictionary<string, int> FailureReasonCounter        { get; set; }
    }

    private sealed class RegressionMatrixEntry
    {
        public string            Label       { get; set; }
        public RegressionSummary Summary     { get; set; }
        public bool              GatePassed  { get; set; }
        public List<string>      FailReasons { get; set; }
    }

    private sealed class AiTuningTarget
    {
        public AiTuningTarget(string label, GameOperation.AIProfileTuning profile, float scale)
        {
            Label   = label;
            Profile = profile;
            Scale   = scale;
        }

        public string                        Label   { get; }
        public GameOperation.AIProfileTuning Profile { get; }
        public float                         Scale   { get; }
    }
}
#endif
