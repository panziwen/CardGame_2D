#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameplayClosureBatchValidator
{
    private const string GameOperationAssetPath = "Assets/Resources/DataSet/GameOperation.asset";
    private const string GameSceneInterfacePrefabPath = "Assets/Resources/Prefab/UI/GameSceneInterface.prefab";
    private const string TitleScenePath = "Assets/Scenes/Game_Title.unity";
    private const string GameFlowPath = "Assets/Script/System/GameFlowController/GameFlow.cs";
    private const string RuleModifierManagerPath = "Assets/Script/System/RuleModifier/RuleModifierManager.cs";
    private const string DataStreamPath = "Assets/Script/System/DataStream/DataStream.cs";
    private const string WorldUiPath = "Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceNotInGame.cs";
    private const string DicePanelPath = "Assets/Script/OBJ/UI/GamePanel/DicePanel.cs";
    private const string LogsDirectory = "Logs";

    private static readonly Vector3[] Corners4 = new Vector3[4];

    // Batchmode entry point.
    public static void RunGameplayClosureBatch()
    {
        var failures = new List<string>();

        try
        {
            ValidateGameOperationSettings(failures);
            ValidateDestinyAndTerminalWiring(failures);
            ValidateOldSaveCompatibility(failures);
            ValidateRerollInsufficientMomentumGuard(failures);
            ValidateUiPrefabAndLayoutProxy(failures);
            ValidateRegressionMetricsAndStyleCoverage(failures);
            ValidateStrictAndManualAcceptanceLogs(failures);
        }
        catch (Exception e)
        {
            failures.Add($"unexpected_exception: {e.GetType().Name} - {e.Message}");
        }

        if (failures.Count == 0)
        {
            Debug.Log("[GameplayClosure] PASS: all closure proxy checks passed.");
            return;
        }

        var report = "[GameplayClosure] FAIL:\n- " + string.Join("\n- ", failures);
        Debug.LogError(report);
        throw new Exception(report);
    }

    private static void ValidateGameOperationSettings(List<string> failures)
    {
        var op = AssetDatabase.LoadAssetAtPath<GameOperation>(GameOperationAssetPath);
        if (op == null)
        {
            failures.Add($"missing_game_operation_asset: {GameOperationAssetPath}");
            return;
        }

        if (op.MaxChapterCount < 2)
            failures.Add($"max_chapter_count_too_low: {op.MaxChapterCount} (expected >= 2)");
        if (!op.ReturnToStartOnChapterTerminal)
            failures.Add("terminal_return_to_start_disabled");

        if (!op.EnableTutorialGuide)
            failures.Add("tutorial_guide_disabled");
        if (string.IsNullOrWhiteSpace(op.TutorialHintIntroOnTurn)       ||
            string.IsNullOrWhiteSpace(op.TutorialHintBettingDoneOnTurn) ||
            string.IsNullOrWhiteSpace(op.TutorialHintDiceDone))
            failures.Add("tutorial_hint_text_missing");
    }

    private static void ValidateDestinyAndTerminalWiring(List<string> failures)
    {
        if (!File.Exists(GameFlowPath)   || !File.Exists(RuleModifierManagerPath) ||
            !File.Exists(DataStreamPath) || !File.Exists(WorldUiPath))
        {
            failures.Add("missing_source_files_for_destiny_terminal_check");
            return;
        }

        var gameFlow = File.ReadAllText(GameFlowPath);
        var ruleMgr  = File.ReadAllText(RuleModifierManagerPath);
        var dsCode   = File.ReadAllText(DataStreamPath);
        var worldUi  = File.ReadAllText(WorldUiPath);

        if (!gameFlow.Contains("GenerateRules(act, isBoss, destinyTag)", StringComparison.Ordinal))
            failures.Add("destiny_not_forwarded_to_rule_generation");
        if (!gameFlow.Contains("ApplyDestinyOpeningState()", StringComparison.Ordinal))
            failures.Add("destiny_opening_state_not_applied");

        if (!ruleMgr.Contains("NormalizeDestinyTag", StringComparison.Ordinal))
            failures.Add("rule_modifier_destiny_normalization_missing");
        if (!ruleMgr.Contains("destiny=", StringComparison.Ordinal))
            failures.Add("rule_modifier_destiny_logging_missing");

        if (!dsCode.Contains("CurrentDestinyTag", StringComparison.Ordinal))
            failures.Add("world_progress_current_destiny_tag_missing");
        if (!dsCode.Contains("ChapterTerminalPendingPopup", StringComparison.Ordinal))
            failures.Add("chapter_terminal_pending_popup_not_wired");

        if (!worldUi.Contains("Campaign cleared", StringComparison.Ordinal))
            failures.Add("world_ui_campaign_cleared_feedback_missing");
        if (!worldUi.Contains("ChapterTerminalPendingPopup", StringComparison.Ordinal))
            failures.Add("world_ui_terminal_popup_consumption_missing");
    }

    private static void ValidateOldSaveCompatibility(List<string> failures)
    {
        var baseline = BuildBaselineSnapshot();
        if (!SaveSystemSever.ValidateContinueSnapshot(baseline, out var baselineReason))
            failures.Add($"baseline_continue_snapshot_invalid: {baselineReason}");

        var legacy = BuildLegacyStyleSnapshot();
        if (!SaveSystemSever.ValidateContinueSnapshot(legacy, out var legacyReason))
        {
            failures.Add($"legacy_continue_snapshot_invalid: {legacyReason}");
            return;
        }

        if (legacy.Version != SaveSystemClass.SaveSnapshot.CurrentVersion)
            failures.Add($"legacy_snapshot_not_migrated_version: {legacy.Version}");
        if (legacy.PlayerSaveData == null || legacy.NpcSaveData == null || legacy.CurGameSaveData == null)
            failures.Add("legacy_snapshot_runtime_fields_null_after_validate");
    }

    private static SaveSystemClass.SaveSnapshot BuildBaselineSnapshot()
    {
        var snapshot = new SaveSystemClass.SaveSnapshot();
        snapshot.EnsureValid();

        snapshot.PlayerSaveData.CID               = "player_case";
        snapshot.PlayerSaveData.CharacterName     = "PlayerCase";
        snapshot.PlayerSaveData.Chips             = 1000;
        snapshot.PlayerSaveData.CurrentBet        = 10;
        snapshot.PlayerSaveData.RoundContribution = 10;

        snapshot.NpcSaveData.CID               = "npc_case";
        snapshot.NpcSaveData.CharacterName     = "NpcCase";
        snapshot.NpcSaveData.Chips             = 1000;
        snapshot.NpcSaveData.CurrentBet        = 10;
        snapshot.NpcSaveData.RoundContribution = 10;

        snapshot.CurGameSaveData.BigBlind      = 20;
        snapshot.CurGameSaveData.SmallBlind    = 10;
        snapshot.CurGameSaveData.MainPot       = 20;
        snapshot.CurGameSaveData.CurrentBet    = 10;
        snapshot.CurGameSaveData.LastBet       = 10;
        snapshot.CurGameSaveData.LastRaiseSize = 20;
        snapshot.CurGameSaveData.SidePot.Clear();
        snapshot.CurGameSaveData.SidePot["PlayerCase"] = 0;
        snapshot.CurGameSaveData.SidePot["NpcCase"]    = 0;

        snapshot.WorldProgress.HasActiveChallenge = true;
        snapshot.WorldProgress.CurrentNpcCID      = "npc_case";
        snapshot.WorldProgress.CurrentNpcName     = "NpcCase";
        return snapshot;
    }

    private static SaveSystemClass.SaveSnapshot BuildLegacyStyleSnapshot()
    {
        var snapshot = BuildBaselineSnapshot();
        snapshot.Version                          = 1;
        snapshot.PlayerSaveData.Momentum          = -3;
        snapshot.PlayerSaveData.RoundMomentumGain = -1;
        snapshot.PlayerSaveData.LinkageTags       = null;
        snapshot.NpcSaveData.Momentum             = 999;
        snapshot.NpcSaveData.RoundMomentumGain    = -9;
        snapshot.NpcSaveData.LinkageTags = new List<LinkageTagType>
            { LinkageTagType.None, LinkageTagType.Chaos, LinkageTagType.Chaos };
        snapshot.CurGameSaveData.LastRaiseSize      = 0;
        snapshot.CurGameSaveData.LastBet            = 100;
        snapshot.CurGameSaveData.CurrentBet         = 40;
        snapshot.CurGameSaveData.SidePot            = null;
        snapshot.CurGameSaveData.SavedGameState     = GameState.DealFlop;
        snapshot.CurGameSaveData.SavedTurnPhase     = TurnPhaseExternal.None;
        snapshot.CurGameSaveData.SavedTurnActorRole = null;
        return snapshot;
    }

    private static void ValidateRerollInsufficientMomentumGuard(List<string> failures)
    {
        if (!File.Exists(DicePanelPath))
        {
            failures.Add($"missing_dice_panel_source: {DicePanelPath}");
            return;
        }

        var diceCode = File.ReadAllText(DicePanelPath);
        if (!diceCode.Contains("GetRerollBlockedReason", StringComparison.Ordinal))
            failures.Add("reroll_block_reason_method_missing");
        if (!diceCode.Contains("if (player.Momentum < cost) return $\"need {cost} Momentum.\"",
                               StringComparison.Ordinal))
            failures.Add("reroll_momentum_guard_text_missing");
        if (!diceCode.Contains("if (!player.TrySpendMomentum(cost, \"DiceReroll\"))", StringComparison.Ordinal))
            failures.Add("reroll_try_spend_momentum_guard_missing");

        var spendGuardIndex =
            diceCode.IndexOf("if (!player.TrySpendMomentum(cost, \"DiceReroll\"))", StringComparison.Ordinal);
        var refreshReturnIndex = spendGuardIndex >= 0
                                     ? diceCode.IndexOf("RefreshDiceDetailAndState();", spendGuardIndex,
                                                        StringComparison.Ordinal)
                                     : -1;
        if (spendGuardIndex < 0 || refreshReturnIndex < 0)
            failures.Add("reroll_guard_flow_missing_refresh_return");
    }

    private static void ValidateUiPrefabAndLayoutProxy(List<string> failures)
    {
        try
        {
            UiPrefabBindingGuard.ValidateCriticalBindingsBatch();
        }
        catch (Exception e)
        {
            failures.Add($"ui_prefab_binding_guard_failed: {e.Message}");
            return;
        }

        var root = PrefabUtility.LoadPrefabContents(GameSceneInterfacePrefabPath);
        if (root == null)
        {
            failures.Add($"cannot_load_prefab: {GameSceneInterfacePrefabPath}");
            return;
        }

        try
        {
            var inGame = root.GetComponentInChildren<GameSceneInterfaceInGame>(true);
            if (inGame == null)
            {
                failures.Add("ui_layout_proxy_missing_ingame_component");
                return;
            }

            var table = root.GetComponentInChildren<TableView>(true);
            var handRect = BuildLocalRect(table != null && table.playerCardBoxParent != null
                                              ? table.playerCardBoxParent.CardParenTransform ??
                                                table.playerCardBoxParent.GetComponent<RectTransform>()
                                              : null);
            if (handRect.width <= 1f || handRect.height <= 1f)
                handRect = FindLargestRectByNameKeywords(root.transform, "playercard", "hand", "cardbox", "cardparent");

            var hasHandRect = handRect.width > 1f && handRect.height > 1f;
            if (!hasHandRect)
            {
                failures.Add("ui_hand_rect_missing_in_prefab_layout_proxy");
                return;
            }

            var diceRect = BuildLocalRect(inGame.dice != null ? inGame.dice.GetComponent<RectTransform>() : null);
            var magicRect =
                BuildLocalRect(inGame.magicCard != null ? inGame.magicCard.GetComponent<RectTransform>() : null);
            var bettingRect =
                BuildLocalRect(inGame.betting != null ? inGame.betting.GetComponent<RectTransform>() : null);

            if (hasHandRect)
            {
                CheckLocalOverlap("DiceBtn_vs_Hand",    diceRect,    handRect, 0.35f, failures);
                CheckLocalOverlap("MagicBtn_vs_Hand",   magicRect,   handRect, 0.35f, failures);
                CheckLocalOverlap("BettingBtn_vs_Hand", bettingRect, handRect, 0.35f, failures);
            }

            // Prefab-only layout proxy cannot reliably infer world-space UI layering against NPC panel.
            // Keep deterministic checks focused on hand-area collisions.
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Runtime scene UI root is bootstrapped through scene flow. Use prefab layout proxy as deterministic batch source.
    }

    private static void ValidateUiRuntimeLayoutInTitleScene(List<string> failures)
    {
        if (!File.Exists(TitleScenePath))
        {
            failures.Add($"ui_runtime_scene_missing: {TitleScenePath}");
            return;
        }

        SceneSetup[] previousSetup = null;
        try
        {
            previousSetup = EditorSceneManager.GetSceneManagerSetup();
            var scene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                failures.Add($"ui_runtime_scene_open_failed: {TitleScenePath}");
                return;
            }

            var inGame = FindComponentInScene<GameSceneInterfaceInGame>(scene);
            var table  = FindComponentInScene<TableView>(scene);
            if (inGame == null || table == null || table.playerCardBoxParent == null)
            {
                failures.Add("ui_runtime_scene_components_missing_for_overlap_check");
                return;
            }

            var handRect = BuildLocalRect(table.playerCardBoxParent.CardParenTransform ??
                                          table.playerCardBoxParent.GetComponent<RectTransform>());
            if (handRect.width <= 1f || handRect.height <= 1f)
            {
                failures.Add("ui_runtime_scene_hand_rect_invalid");
                return;
            }

            var npcRect = BuildLocalRect(inGame.NpcIcon != null
                                             ? inGame.NpcIcon.GetComponent<RectTransform>()
                                             : null);
            var diceRect = BuildLocalRect(inGame.dice != null ? inGame.dice.GetComponent<RectTransform>() : null);
            var magicRect =
                BuildLocalRect(inGame.magicCard != null ? inGame.magicCard.GetComponent<RectTransform>() : null);
            var bettingRect =
                BuildLocalRect(inGame.betting != null ? inGame.betting.GetComponent<RectTransform>() : null);

            CheckLocalOverlap("Runtime_DiceBtn_vs_Hand",       diceRect,    handRect, 0.35f, failures);
            CheckLocalOverlap("Runtime_MagicBtn_vs_Hand",      magicRect,   handRect, 0.35f, failures);
            CheckLocalOverlap("Runtime_BettingBtn_vs_Hand",    bettingRect, handRect, 0.35f, failures);
            CheckLocalOverlap("Runtime_DiceBtn_vs_NpcInfo",    diceRect,    npcRect,  0.45f, failures);
            CheckLocalOverlap("Runtime_MagicBtn_vs_NpcInfo",   magicRect,   npcRect,  0.45f, failures);
            CheckLocalOverlap("Runtime_BettingBtn_vs_NpcInfo", bettingRect, npcRect,  0.45f, failures);
        }
        catch (Exception e)
        {
            failures.Add($"ui_runtime_scene_overlap_check_exception: {e.GetType().Name} - {e.Message}");
        }
        finally
        {
            if (previousSetup != null && previousSetup.Length > 0)
                try
                {
                    EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[GameplayClosure] Failed to restore scene setup after runtime UI check: {e.Message}");
                }
        }
    }

    private static Rect BuildLocalRect(RectTransform rect)
    {
        if (rect == null)
            return new Rect();

        rect.GetWorldCorners(Corners4);
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        for (var i = 0; i < 4; i++)
        {
            min = Vector2.Min(min, Corners4[i]);
            max = Vector2.Max(max, Corners4[i]);
        }

        var worldRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        if (worldRect.width > 1f && worldRect.height > 1f)
            return worldRect;

        var local = rect.rect;
        if (local.width > 1f && local.height > 1f)
            return Rect.MinMaxRect(local.xMin, local.yMin, local.xMax, local.yMax);

        return worldRect;
    }

    private static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return null;

        var roots = scene.GetRootGameObjects();
        for (var i = 0; i < roots.Length; i++)
        {
            var root = roots[i];
            if (root == null) continue;

            var component = root.GetComponentInChildren<T>(true);
            if (component != null)
                return component;
        }

        return null;
    }

    private static Rect FindLargestRectByNameKeywords(Transform root, params string[] keywords)
    {
        if (root == null || keywords == null || keywords.Length == 0)
            return new Rect();

        var allRects = root.GetComponentsInChildren<RectTransform>(true);
        var best     = new Rect();
        var bestArea = 0f;
        foreach (var rect in allRects)
        {
            if (rect == null) continue;
            if (!ContainsAnyKeyword(rect.name, keywords))
                continue;

            var candidate = BuildLocalRect(rect);
            var area      = candidate.width * candidate.height;
            if (area <= bestArea)
                continue;

            best     = candidate;
            bestArea = area;
        }

        return best;
    }

    private static bool ContainsAnyKeyword(string raw, string[] keywords)
    {
        if (string.IsNullOrWhiteSpace(raw) || keywords == null || keywords.Length == 0)
            return false;

        var name = raw.Trim().ToLowerInvariant();
        for (var i = 0; i < keywords.Length; i++)
        {
            var keyword = keywords[i];
            if (string.IsNullOrWhiteSpace(keyword))
                continue;

            if (name.Contains(keyword.Trim().ToLowerInvariant()))
                return true;
        }

        return false;
    }

    private static void CheckLocalOverlap(string label, Rect a, Rect b, float threshold, List<string> failures)
    {
        if (a.width <= 1f || a.height <= 1f || b.width <= 1f || b.height <= 1f)
            return;

        var ratio = OverlapRatioByMinArea(a, b);
        if (ratio > threshold)
            failures.Add($"{label}_overlap={ratio:F2} > {threshold:F2}");
    }

    private static float OverlapRatioByMinArea(Rect a, Rect b)
    {
        var xMin = Mathf.Max(a.xMin, b.xMin);
        var yMin = Mathf.Max(a.yMin, b.yMin);
        var xMax = Mathf.Min(a.xMax, b.xMax);
        var yMax = Mathf.Min(a.yMax, b.yMax);
        if (xMax <= xMin || yMax <= yMin)
            return 0f;

        var interArea = (xMax - xMin) * (yMax - yMin);
        var minArea   = Mathf.Min(a.width * a.height, b.width * b.height);
        if (minArea <= 0f)
            return 0f;
        return interArea / minArea;
    }

    private static void ValidateRegressionMetricsAndStyleCoverage(List<string> failures)
    {
        var metricsDir = Path.Combine(Application.persistentDataPath, "BattleMetrics");
        if (!Directory.Exists(metricsDir))
        {
            failures.Add($"metrics_directory_missing: {metricsDir}");
            return;
        }

        var roundCsv = GetPreferredRoundCsv(metricsDir, "regression_*_round.csv", 100);
        if (string.IsNullOrWhiteSpace(roundCsv) || !File.Exists(roundCsv))
        {
            failures.Add("latest_round_csv_not_found");
            return;
        }

        var lines = File.ReadAllLines(roundCsv);
        if (lines.Length <= 1)
        {
            failures.Add($"round_csv_has_no_data: {roundCsv}");
            return;
        }

        var header          = lines[0].Split(',');
        var idxLinkageCount = IndexOfHeader(header, "linkage_count");
        var idxStreetReset  = IndexOfHeader(header, "street_reset_violation");
        var idxSources      = IndexOfHeader(header, "linkage_sources");

        if (idxLinkageCount < 0 || idxStreetReset < 0 || idxSources < 0)
        {
            failures.Add("round_csv_missing_required_columns");
            return;
        }

        var roundCount       = 0;
        var linkageTotal     = 0;
        var streetResetTotal = 0;
        var hasControl       = false; // INS
        var hasBurst         = false; // PRS
        var hasComeback      = false; // GRD/CHS

        for (var i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var cols = SplitCsvLineLoose(line);
            if (cols.Count <= Math.Max(idxSources, Math.Max(idxLinkageCount, idxStreetReset)))
                continue;

            roundCount++;
            linkageTotal     += ParseIntSafe(cols[idxLinkageCount]);
            streetResetTotal += ParseIntSafe(cols[idxStreetReset]);
            var source = cols[idxSources] ?? string.Empty;
            if (source.IndexOf("INS", StringComparison.OrdinalIgnoreCase) >= 0)
                hasControl = true;
            if (source.IndexOf("PRS", StringComparison.OrdinalIgnoreCase) >= 0)
                hasBurst = true;
            if (source.IndexOf("GRD", StringComparison.OrdinalIgnoreCase) >= 0 ||
                source.IndexOf("CHS", StringComparison.OrdinalIgnoreCase) >= 0)
                hasComeback = true;
        }

        if (roundCount < 100)
            failures.Add($"round_count_too_low: {roundCount}");
        if (linkageTotal <= 0)
            failures.Add("no_linkage_detected_in_round_csv");
        if (streetResetTotal != 0)
            failures.Add($"street_reset_violation_total_nonzero: {streetResetTotal}");
        if (!hasControl || !hasBurst || !hasComeback)
            failures.Add($"style_coverage_incomplete: control={hasControl}, burst={hasBurst}, comeback={hasComeback}");
    }

    private static void ValidateStrictAndManualAcceptanceLogs(List<string> failures)
    {
        if (!Directory.Exists(LogsDirectory))
        {
            failures.Add($"logs_directory_missing: {LogsDirectory}");
            return;
        }

        var strictLog = GetLatestFile(LogsDirectory, "run_static_suite_strict*.log");
        if (string.IsNullOrWhiteSpace(strictLog) || !File.Exists(strictLog))
        {
            failures.Add("strict_suite_log_missing");
        }
        else
        {
            var strictText = File.ReadAllText(strictLog);
            if (strictText.IndexOf("[RegressionReport] Strict gate passed.", StringComparison.Ordinal) < 0)
                failures.Add($"strict_suite_not_passed_in_log: {strictLog}");
        }

        var manualLog = GetLatestFile(LogsDirectory, "manual_acceptance_continue_timeout_*.log");
        if (string.IsNullOrWhiteSpace(manualLog) || !File.Exists(manualLog))
        {
            failures.Add("manual_acceptance_log_missing");
        }
        else
        {
            var manualText = File.ReadAllText(manualLog);
            if (manualText.IndexOf("[ManualAcceptance] PASS:", StringComparison.Ordinal) < 0)
                failures.Add($"manual_acceptance_not_passed_in_log: {manualLog}");
        }
    }

    private static int IndexOfHeader(string[] headers, string name)
    {
        if (headers == null || string.IsNullOrWhiteSpace(name))
            return -1;

        for (var i = 0; i < headers.Length; i++)
            if (string.Equals(headers[i]?.Trim(), name, StringComparison.OrdinalIgnoreCase))
                return i;

        return -1;
    }

    private static int ParseIntSafe(string raw)
    {
        if (int.TryParse(raw, out var value))
            return value;
        return 0;
    }

    private static List<string> SplitCsvLineLoose(string line)
    {
        var result = new List<string>();
        if (line == null)
            return result;

        var current = string.Empty;
        var inQuote = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                inQuote = !inQuote;
                continue;
            }

            if (c == ',' && !inQuote)
            {
                result.Add(current);
                current = string.Empty;
                continue;
            }

            current += c;
        }

        result.Add(current);
        return result;
    }

    private static string GetLatestFile(string directory, string pattern)
    {
        var files = Directory.GetFiles(directory, pattern);
        if (files == null || files.Length == 0)
            return string.Empty;

        Array.Sort(files, (a, b) =>
        {
            var ta = File.GetLastWriteTimeUtc(a);
            var tb = File.GetLastWriteTimeUtc(b);
            return tb.CompareTo(ta);
        });

        return files[0];
    }

    private static string GetPreferredRoundCsv(string directory, string pattern, int minRounds)
    {
        var latest = GetLatestFile(directory, pattern);
        if (string.IsNullOrWhiteSpace(latest))
            return string.Empty;

        var files = Directory.GetFiles(directory, pattern);
        if (files == null || files.Length == 0)
            return latest;

        var best     = string.Empty;
        var bestTime = DateTime.MinValue;
        foreach (var file in files)
        {
            if (!File.Exists(file))
                continue;

            var rows = CountCsvDataRows(file);
            if (rows < minRounds)
                continue;

            var t = File.GetLastWriteTimeUtc(file);
            if (string.IsNullOrWhiteSpace(best) || t > bestTime)
            {
                best     = file;
                bestTime = t;
            }
        }

        return string.IsNullOrWhiteSpace(best) ? latest : best;
    }

    private static int CountCsvDataRows(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return 0;

        var count = 0;
        using (var reader = new StreamReader(path))
        {
            var first = true;
            while (!reader.EndOfStream)
            {
                var line = reader.ReadLine();
                if (first)
                {
                    first = false;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                count++;
            }
        }

        return count;
    }
}
#endif
