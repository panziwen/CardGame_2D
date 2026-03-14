using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

public class TableSceneInterface : BaseUI
{
    private const float LayoutPaddingX               = 120f;
    private const float LayoutPaddingY               = 90f;
    private const float LayoutExtraSpacing           = 28f;
    private const int   LayoutMaxTry                 = 120;
    private const float LayoutFallbackRadiusStep     = 140f;
    private const float ReservedTopHudHeight         = 130f;
    private const float ReservedPlayerHudWidth       = 520f;
    private const float ReservedPlayerHudHeight      = 360f;
    private const float ReservedMetaPanelWidth       = 640f;
    private const float ReservedMetaPanelHeight      = 240f;
    private const float ReservedTopLeftNoSpawnWidth  = 620f;
    private const float ReservedTopLeftNoSpawnHeight = 430f;

    private const            int MinTableCount = 3;
    private const            int MaxTableCount = 5;
    private const            int MaxSameStakeCount = 2;
    private const            int MaxPowerFiveCount = 1;
    private static readonly  int[] StakeLadder = { 100, 300, 600, 1000, 1500, 2500, 4000, 5000, 8000 };
    [SerializeField] private List<CharacterTableParent> allCharacterTable = new();
    private                  bool _batchAutoChallengeQueued;
    private                  Coroutine _batchAutoChallengeRoutine;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        ClearAllTables();

        var allNpc = DBTool.AllUnlockedNpcData?.FindAll(d => d != null && d.IsNpc());
        if (allNpc == null || allNpc.Count == 0)
        {
            Debug.LogWarning("[Table] No unlocked NPC data found.");
            return;
        }

        var bankruptResult = DataStream.I?.HandleBankruptcyIfNeeded(StakeLadder[0]);
        if (!string.IsNullOrWhiteSpace(bankruptResult))
            Debug.Log($"[World] {bankruptResult}");

        var playerChips = DataStream.I?.PlayerAtt?.Chips ?? 0;
        var progress    = DataStream.I?.WorldProgress;
        if (progress == null)
        {
            progress = new SaveSystemClass.WorldProgressSaveData();
            if (DataStream.I != null) DataStream.I.WorldProgress = progress;
        }

        if (progress.ChapterTerminalReached)
        {
            Debug.Log(
                      $"[Table] Chapter terminal reached at chapter {Mathf.Max(1, progress.ChapterTerminalAt)}. No new table offers will be generated.");
            return;
        }

        if (progress.BossPointThreshold <= 0)
            progress.BossPointThreshold = 100;

        var chapter         = Mathf.Max(1, progress.Chapter);
        var enableBossTable = progress.IsBossUnlocked;
        var tableCount      = Random.Range(MinTableCount, MaxTableCount + 1);
        var normalCount     = enableBossTable ? Mathf.Max(2, tableCount - 1) : tableCount;
        var offers          = GenerateTableOffers(allNpc, normalCount, playerChips, chapter);

        if (enableBossTable)
            TryAppendBossOffer(offers, progress, playerChips, chapter);

        TryAppendDestinyOffer(offers, allNpc, playerChips, chapter);

        if (offers.Count == 0)
        {
            Debug.LogWarning("[Table] No table offer generated.");
            return;
        }

        var dataSet = GlobalUIManager?.allGameUseDataSet;
        if (dataSet == null || dataSet.CharacterTableBase == null)
        {
            Debug.LogError("[Table] Missing AllGameUseDataSet or CharacterTableBase prefab.");
            return;
        }

        foreach (var offer in offers.Where(offer => offer?.NpcData != null))
        {
            const int index = 0;
            foreach (var table in allCharacterTable.Where(table => index < allCharacterTable.Count))
            {
                table.Connect(offer, GameFlow, dataSet);
                table.gameObject.SetActive(true);
            }
        }

        LayoutTableObjects();

        var offerText = string.Join(" | ",
                                    offers.Select(o =>
                                                      $"{o.NpcData.f_CharacterName}:{o.StakeRequirement}/P{o.PowerLevel}{(o.IsBossTable ? "-BOSS" : string.Empty)}{(o.IsDestinyTable ? $"-{o.DestinyTag}" : string.Empty)}"));
        Debug.Log(
                  $"[Table] Refreshed tables={offers.Count}, chapter={chapter}, chips={playerChips}, boss={progress.BossPoint}/{progress.BossPointThreshold}, bossPause={progress.BossUnlockPauseMatches}, lowSecPenalty={progress.LowSecurityPenaltyMatches}, offers={offerText}");
        TryStartBatchAutoChallenge();
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        if (_batchAutoChallengeRoutine != null)
        {
            StopCoroutine(_batchAutoChallengeRoutine);
            _batchAutoChallengeRoutine = null;
        }

        _batchAutoChallengeQueued = false;
        ClearAllTables();
    }

    private void ClearAllTables()
    {
        foreach (var table in allCharacterTable)
        {
            table.gameObject.SetActive(false);
        }
    }

    private static bool IsBatchRegressionAutoFlowEnabled()
    {
        if (!Application.isBatchMode) return false;
        var op = GameOperation.I;
        return op != null && op.EnableAutoPlayForPlayer && op.AutoContinueNextRound;
    }

    private void TryStartBatchAutoChallenge()
    {
        if (!IsBatchRegressionAutoFlowEnabled()) return;
        if (_batchAutoChallengeQueued) return;
        if (allCharacterTable.Count <= 0) return;

        _batchAutoChallengeQueued = true;
        if (_batchAutoChallengeRoutine != null)
            StopCoroutine(_batchAutoChallengeRoutine);
        _batchAutoChallengeRoutine = StartCoroutine(BatchAutoChallengeRoutine());
    }

    private IEnumerator BatchAutoChallengeRoutine()
    {
        yield return null;
        _batchAutoChallengeRoutine = null;
        try
        {
            if (!this || !isActiveAndEnabled)
                yield break;

            var sceneFlow = GlobalUIManager?.SceneFlow;
            if (sceneFlow == null || sceneFlow.CurrentScene != AppScene.World)
                yield break;

            var chips     = DataStream.I?.PlayerAtt?.Chips         ?? 0;
            var bossPoint = DataStream.I?.WorldProgress?.BossPoint ?? 0;
            var preferBossWhenUnlocked = Application.isBatchMode &&
                                         (DataStream.I?.WorldProgress?.IsBossUnlocked ?? false);
            var candidate = allCharacterTable
                            .Where(t => t                       != null &&
                                        t.cell                  != null &&
                                        t.ChallengeInfo         != null &&
                                        t.ChallengeInfo.NpcData != null &&
                                        t.ChallengeInfo.CanChallenge(chips, bossPoint))
                            .OrderBy(t => preferBossWhenUnlocked
                                              ? t.ChallengeInfo.IsBossTable ? 0 : 1
                                              : t.ChallengeInfo.IsBossTable
                                                  ? 1
                                                  : 0)
                            .ThenBy(t => t.ChallengeInfo.StakeRequirement)
                            .FirstOrDefault();

            if (candidate == null)
            {
                Debug.LogError("[Table-Batch] No affordable table found for auto challenge.");
                yield break;
            }

            var info = candidate.ChallengeInfo;
            Debug.Log(
                      $"[Table-Batch] Auto challenge -> {info.NpcData.f_CharacterName}, stake={info.StakeRequirement}, power={info.PowerLevel}, boss={info.IsBossTable}, destiny={info.IsDestinyTable}");
            candidate.cell.OnPointerClick(null);
        }
        catch (Exception e)
        {
            Debug.LogError($"[Table-Batch] Auto challenge failed: {e.Message}");
        }
        finally
        {
            _batchAutoChallengeQueued = false;
        }
    }

    private void LayoutTableObjects()
    {
        if (allCharacterTable.Count == 0) return;

        var parentRect = transform as RectTransform;
        if (parentRect != null)
        {
            LayoutAsUI(parentRect);
            return;
        }

        LayoutAsLocalFallback();
    }

    private void LayoutAsUI(RectTransform parentRect)
    {
        var placed = new List<(Vector2 pos, Vector2 size)>();
        var halfW  = Mathf.Max(200f, parentRect.rect.width  * 0.5f - LayoutPaddingX);
        var halfH  = Mathf.Max(140f, parentRect.rect.height * 0.5f - LayoutPaddingY);

        var ordered = allCharacterTable
                      .Where(t => t != null)
                      .OrderBy(t => t.ChallengeInfo?.IsBossTable == true ? 1 : 0)
                      .ThenBy(t => t.ChallengeInfo?.StakeRequirement ?? int.MaxValue)
                      .ThenBy(t => t.ChallengeInfo?.PowerLevel       ?? int.MaxValue)
                      .ToList();

        if (ordered.Count == 0) return;

        var nonBoss = ordered.Where(t => t.ChallengeInfo?.IsBossTable != true).ToList();
        var bosses  = ordered.Where(t => t.ChallengeInfo?.IsBossTable == true).ToList();

        var safeLeft   = -halfW + Mathf.Max(ReservedMetaPanelWidth, ReservedTopLeftNoSpawnWidth) + 88f;
        var safeRight  = halfW  - 120f;
        var safeBottom = -halfH + 110f;
        var safeTop    = halfH  - ReservedTopHudHeight - 96f;
        if (safeRight - safeLeft < 180f)
        {
            safeLeft  = -halfW + 120f;
            safeRight = halfW  - 120f;
        }

        if (safeTop - safeBottom < 180f)
        {
            safeBottom = -halfH + 120f;
            safeTop    = halfH  - 120f;
        }

        var nonBossTargets = BuildCompactTargets(nonBoss, safeLeft, safeRight, safeBottom, safeTop);
        for (var i = 0; i < nonBoss.Count; i++)
        {
            var table = nonBoss[i];
            var rt    = table.transform as RectTransform;
            if (rt == null)
            {
                PlaceTableLocal(table.transform, ResolveTableSize(table), nonBossTargets[i], placed, halfW, halfH);
                continue;
            }

            var target = nonBossTargets[i];
            PlaceTableUi(rt, target, placed, halfW, halfH);
        }

        for (var i = 0; i < bosses.Count; i++)
        {
            var table = bosses[i];
            var rt    = table.transform as RectTransform;
            var size  = rt != null ? ResolveRectSize(rt) : ResolveTableSize(table);
            var ratio = (i + 1f) / (bosses.Count + 1f);
            var target = new Vector2(
                                     safeRight - size.x * 0.52f - 18f,
                                     Mathf.Lerp(safeTop - size.y * 0.48f - 24f, safeBottom + size.y * 0.55f + 50f,
                                                ratio * 0.48f)
                                    );
            if (rt != null)
                PlaceTableUi(rt, target, placed, halfW, halfH);
            else
                PlaceTableLocal(table.transform, size, target, placed, halfW, halfH);
        }
    }

    private static List<Vector2> BuildCompactTargets(
        List<CharacterTableParent> tables,
        float                      safeLeft,
        float                      safeRight,
        float                      safeBottom,
        float                      safeTop)
    {
        var result = new List<Vector2>();
        if (tables == null || tables.Count == 0)
            return result;

        var areaW = Mathf.Max(260f, safeRight - safeLeft);
        var areaH = Mathf.Max(220f, safeTop   - safeBottom);

        var maxW = 240f;
        var maxH = 300f;
        for (var i = 0; i < tables.Count; i++)
        {
            var size = ResolveTableSize(tables[i]);
            maxW = Mathf.Max(maxW, size.x);
            maxH = Mathf.Max(maxH, size.y);
        }

        var cellW = maxW + LayoutExtraSpacing + 12f;
        var cellH = maxH + LayoutExtraSpacing + 8f;

        var count = tables.Count;
        var cols  = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(count)), 1, count);
        var rows  = Mathf.CeilToInt((float)count / cols);

        while (cols > 1 && (cols - 1) * cellW > areaW)
        {
            cols--;
            rows = Mathf.CeilToInt((float)count / cols);
        }

        while (rows > 1 && (rows - 1) * cellH > areaH && cols < count)
        {
            cols++;
            rows = Mathf.CeilToInt((float)count / cols);
        }

        var centerX = Mathf.Lerp(safeLeft,   safeRight, 0.6f);
        var centerY = Mathf.Lerp(safeBottom, safeTop,   0.42f);

        var naturalStepX = cols <= 1 ? 0f : areaW / (cols - 1f);
        var naturalStepY = rows <= 1 ? 0f : areaH / (rows - 1f);
        var stepX        = cols <= 1 ? 0f : Mathf.Clamp(naturalStepX, cellW, cellW * 1.35f);
        var stepY        = rows <= 1 ? 0f : Mathf.Clamp(naturalStepY, cellH, cellH * 1.28f);

        var totalW = stepX * (cols - 1f);
        var totalH = stepY * (rows - 1f);
        var startX = centerX - totalW * 0.5f;
        var startY = centerY + totalH * 0.5f;

        for (var i = 0; i < count; i++)
        {
            var row = i / cols;
            var col = i % cols;

            var x = startX + col * stepX;
            if (rows > 1 && cols > 1 && (row & 1) == 1)
                x += Mathf.Min(26f, stepX * 0.08f);

            var y = startY - row * stepY;
            result.Add(new Vector2(x, y));
        }

        return result;
    }

    private void LayoutAsLocalFallback()
    {
        for (var i = 0; i < allCharacterTable.Count; i++)
        {
            var table = allCharacterTable[i];
            if (table == null) continue;

            var pos = BuildFallbackPos(i);
            table.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        }
    }

    private static Vector3 RandomInsideBox(float halfW, float halfH)
    {
        return new Vector3(Random.Range(-halfW, halfW),
                           Random.Range(-halfH, halfH),
                           0f);
    }

    private static void PlaceTableUi(
        RectTransform                     rt,
        Vector2                           target,
        List<(Vector2 pos, Vector2 size)> placed,
        float                             halfW,
        float                             halfH)
    {
        var size   = ResolveRectSize(rt);
        var chosen = ClampInsideBounds(target, size, halfW, halfH);
        var found  = !HasOverlap(chosen, size, placed) && !OverlapsReservedUiZones(chosen, size, halfW, halfH);

        for (var i = 0; i < LayoutMaxTry && !found; i++)
        {
            var radius    = 30f + i * 7f;
            var angle     = i                                               * 47f * Mathf.Deg2Rad;
            var offset    = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            var candidate = ClampInsideBounds(target + offset, size, halfW, halfH);
            if (HasOverlap(candidate, size, placed)) continue;
            if (OverlapsReservedUiZones(candidate, size, halfW, halfH)) continue;
            chosen = candidate;
            found  = true;
        }

        if (!found)
            chosen = ClampInsideBounds(BuildFallbackPos(placed.Count), size, halfW, halfH);

        rt.anchoredPosition = chosen;
        placed.Add((chosen, size));
    }

    private static void PlaceTableLocal(
        Transform                         tr,
        Vector2                           size,
        Vector2                           target,
        List<(Vector2 pos, Vector2 size)> placed,
        float                             halfW,
        float                             halfH)
    {
        if (tr == null) return;

        var chosen = ClampInsideBounds(target, size, halfW, halfH);
        var found  = !HasOverlap(chosen, size, placed) && !OverlapsReservedUiZones(chosen, size, halfW, halfH);

        for (var i = 0; i < LayoutMaxTry && !found; i++)
        {
            var radius    = 30f + i * 7f;
            var angle     = i                                               * 47f * Mathf.Deg2Rad;
            var offset    = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            var candidate = ClampInsideBounds(target + offset, size, halfW, halfH);
            if (HasOverlap(candidate, size, placed)) continue;
            if (OverlapsReservedUiZones(candidate, size, halfW, halfH)) continue;
            chosen = candidate;
            found  = true;
        }

        if (!found)
            chosen = ClampInsideBounds(BuildFallbackPos(placed.Count), size, halfW, halfH);

        var local = tr.localPosition;
        tr.localPosition = new Vector3(chosen.x, chosen.y, local.z);
        placed.Add((chosen, size));
    }

    private static Vector2 ResolveRectSize(RectTransform rt)
    {
        var size = rt.rect.size;
        if (size.x <= 1f || size.y <= 1f)
            size = new Vector2(280f, 420f);

        var scale = rt.localScale;
        return new Vector2(Mathf.Abs(size.x * scale.x), Mathf.Abs(size.y * scale.y));
    }

    private static Vector2 ResolveTableSize(CharacterTableParent table)
    {
        if (table == null) return new Vector2(240f, 320f);

        if (table.transform is RectTransform rootRect)
            return ResolveRectSize(rootRect);

        var panelRect = table.cell != null && table.cell.canvas != null
                            ? table.cell.canvas.transform as RectTransform
                            : null;

        if (panelRect != null)
            return ResolveRectSize(panelRect);

        return new Vector2(240f, 320f);
    }

    private static Vector2 ClampInsideBounds(Vector2 center, Vector2 size, float halfW, float halfH)
    {
        var clampHalfW = Mathf.Max(80f, halfW - size.x * 0.5f);
        var clampHalfH = Mathf.Max(80f, halfH - size.y * 0.5f);
        return new Vector2(
                           Mathf.Clamp(center.x, -clampHalfW, clampHalfW),
                           Mathf.Clamp(center.y, -clampHalfH, clampHalfH)
                          );
    }

    private static bool HasOverlap(Vector2 candidate, Vector2 size, List<(Vector2 pos, Vector2 size)> placed)
    {
        for (var i = 0; i < placed.Count; i++)
        {
            var p        = placed[i];
            var overlapX = Mathf.Abs(candidate.x - p.pos.x) < (size.x + p.size.x) * 0.5f + LayoutExtraSpacing;
            var overlapY = Mathf.Abs(candidate.y - p.pos.y) < (size.y + p.size.y) * 0.5f + LayoutExtraSpacing;
            if (overlapX && overlapY) return true;
        }

        return false;
    }

    private static bool OverlapsReservedUiZones(Vector2 center, Vector2 size, float halfW, float halfH)
    {
        var halfSize = size * 0.5f;
        var min      = center - halfSize;
        var max      = center + halfSize;

        // Top world HUD strip.
        var topMin = new Vector2(-halfW, halfH - ReservedTopHudHeight);
        var topMax = new Vector2(halfW,  halfH);
        if (RectOverlap(min, max, topMin, topMax)) return true;

        // Top-left player icon/info block.
        var playerMin = new Vector2(-halfW, halfH - ReservedPlayerHudHeight);
        var playerMax = new Vector2(-halfW        + ReservedPlayerHudWidth, halfH);
        if (RectOverlap(min, max, playerMin, playerMax)) return true;

        // Additional guard to keep NPC tables away from the whole top-left HUD area.
        var topLeftGuardMin = new Vector2(-halfW, halfH - ReservedTopLeftNoSpawnHeight);
        var topLeftGuardMax = new Vector2(-halfW        + ReservedTopLeftNoSpawnWidth, halfH);
        if (RectOverlap(min, max, topLeftGuardMin, topLeftGuardMax)) return true;

        // Bottom-left meta unlock panel block.
        var metaMin = new Vector2(-halfW,                          -halfH);
        var metaMax = new Vector2(-halfW + ReservedMetaPanelWidth, -halfH + ReservedMetaPanelHeight);
        if (RectOverlap(min, max, metaMin, metaMax)) return true;

        return false;
    }

    private static bool RectOverlap(Vector2 aMin, Vector2 aMax, Vector2 bMin, Vector2 bMax)
    {
        var overlapX = aMin.x < bMax.x && aMax.x > bMin.x;
        var overlapY = aMin.y < bMax.y && aMax.y > bMin.y;
        return overlapX && overlapY;
    }

    private static Vector2 BuildFallbackPos(int index)
    {
        var layer  = index                  / 8;
        var ring   = index                  % 8;
        var angle  = ring                   * 45f * Mathf.Deg2Rad;
        var radius = (1 + layer)            * LayoutFallbackRadiusStep;
        return new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
    }

    private static List<TableChallengeInfo> GenerateTableOffers(List<CharacterData> allNpc,
                                                                int                 tableCount,
                                                                int                 playerChips,
                                                                int                 chapter)
    {
        var offers         = new List<TableChallengeInfo>();
        var stakeCount     = new Dictionary<int, int>();
        var usedNpc        = new HashSet<string>();
        var powerMap       = BuildNpcPowerMap(allNpc);
        var safeChapter    = NormalizeChapter(chapter);
        var playerRefChips = BuildChapterBiasedRefChips(playerChips, safeChapter);

        var seedStakes = new List<int>
        {
            GetClosestStake(Mathf.RoundToInt(playerRefChips * 0.6f),  true),
            GetClosestStake(playerRefChips,                           true),
            GetClosestStake(Mathf.RoundToInt(playerRefChips * 1.35f), false)
        };

        foreach (var stake in seedStakes)
        {
            if (offers.Count >= tableCount) break;
            TryAddOffer(offers, allNpc, powerMap, usedNpc, stakeCount, stake, playerChips, safeChapter);
        }

        var guard = 0;
        while (offers.Count < tableCount && guard < 80)
        {
            guard++;
            var randomStake = PickStakeForPlayer(playerRefChips, stakeCount, safeChapter);
            if (!TryAddOffer(offers, allNpc, powerMap, usedNpc, stakeCount, randomStake, playerChips, safeChapter))
                continue;
        }

        EnsureAffordableTable(offers, allNpc, powerMap, usedNpc, stakeCount, playerChips, safeChapter);
        return offers;
    }

    private static void EnsureAffordableTable(List<TableChallengeInfo> offers,     List<CharacterData> allNpc,
                                              Dictionary<string, int>  powerMap,   HashSet<string>     usedNpc,
                                              Dictionary<int, int>     stakeCount, int                 playerChips,
                                              int                      chapter)
    {
        if (offers == null || offers.Count == 0) return;
        if (playerChips < StakeLadder[0]) return;
        if (offers.Any(o => o != null && o.StakeRequirement <= playerChips)) return;

        var chapterFloor    = ResolveChapterSafeStakeFloor(chapter);
        var affordableStake = GetClosestStake(Mathf.Max(playerChips, chapterFloor), true);
        affordableStake = Mathf.Min(affordableStake, GetClosestStake(playerChips, true));
        var replace = offers.OrderByDescending(o => o.StakeRequirement).FirstOrDefault();
        if (replace == null) return;

        offers.Remove(replace);
        if (stakeCount.TryGetValue(replace.StakeRequirement, out var current))
            stakeCount[replace.StakeRequirement] = Mathf.Max(0, current - 1);

        if (!TryAddOffer(offers, allNpc, powerMap, usedNpc, stakeCount, affordableStake, playerChips, chapter))
            offers.Add(replace);
    }

    private static void TryAppendBossOffer(List<TableChallengeInfo>              offers,
                                           SaveSystemClass.WorldProgressSaveData progress,
                                           int                                   playerChips,
                                           int                                   chapter)
    {
        if (offers == null || progress == null) return;
        if (!progress.IsBossUnlocked) return;

        var bossPool = DBTool.AllCharacterData?.FindAll(d => d != null && d.IsBoss());
        if (bossPool == null || bossPool.Count == 0)
        {
            Debug.LogWarning("[Table] Boss unlocked but no boss data found.");
            return;
        }

        var bossNpc = bossPool[Random.Range(0, bossPool.Count)];
        if (bossNpc == null) return;

        var safeChapter = NormalizeChapter(chapter);
        var baseTarget = Mathf.RoundToInt(Mathf.Max(1200 + (safeChapter - 1) * 600,
                                                    playerChips * (1.18f + 0.06f * (safeChapter - 1))));
        var baseStake = GetClosestStake(baseTarget, false);
        var minBossStake = safeChapter switch
        {
            1 => 1000,
            2 => 1500,
            _ => 2500
        };
        var info = new TableChallengeInfo
        {
            NpcData              = bossNpc,
            StakeRequirement     = Mathf.Max(minBossStake, baseStake),
            PowerLevel           = 5,
            AiLevel              = AILevel.Boss,
            RewardMultiplier     = Mathf.Clamp(2.2f + (safeChapter - 1) * 0.15f, 2.2f, 3.2f),
            NpcBuyIn             = CalculateNpcBuyIn(Mathf.Max(minBossStake, baseStake), 5),
            IsBossTable          = true,
            BossPointRequirement = Mathf.Max(1, progress.BossPointThreshold),
            IsDestinyTable       = false,
            DestinyTag           = string.Empty
        };

        offers.Add(info);
    }

    private static void TryAppendDestinyOffer(List<TableChallengeInfo> offers,
                                              List<CharacterData>      allNpc,
                                              int                      playerChips,
                                              int                      chapter)
    {
        if (offers == null || allNpc == null || allNpc.Count == 0) return;
        var meta = DataStream.I?.MetaProgress;
        if (meta == null) return;

        var availableTags = new List<string>(4);
        if (meta.DestinyMadTableUnlocked) availableTags.Add("疯子赌局");
        if (meta.DestinyCheaterDuelUnlocked) availableTags.Add("老千对决");
        if (meta.DestinyDebtTableUnlocked) availableTags.Add("借债赌局");
        if (meta.DestinyFateTableUnlocked) availableTags.Add("宿命赌局");
        if (availableTags.Count <= 0) return;

        // Keep world readability: at most one destiny table per refresh.
        if (offers.Any(o => o != null && o.IsDestinyTable)) return;

        var chosenTag = availableTags[Random.Range(0, availableTags.Count)];
        var npc       = allNpc[Random.Range(0,        allNpc.Count)];
        if (npc == null) return;

        var safeChapter = NormalizeChapter(chapter);
        var stakeTarget =
            Mathf.RoundToInt(Mathf.Max(600 + (safeChapter - 1) * 300,
                                       playerChips * (1.12f + 0.06f * (safeChapter - 1))));
        var stake = GetClosestStake(stakeTarget, false);
        var power = safeChapter >= 3 ? 5 : 4;
        var info = new TableChallengeInfo
        {
            NpcData              = npc,
            StakeRequirement     = Mathf.Max(300, stake),
            PowerLevel           = power,
            AiLevel              = AILevel.Senior,
            RewardMultiplier     = Mathf.Clamp(1.9f + (safeChapter - 1) * 0.12f, 1.9f, 2.6f),
            NpcBuyIn             = CalculateNpcBuyIn(Mathf.Max(300, stake), power),
            IsBossTable          = false,
            BossPointRequirement = 0,
            IsDestinyTable       = true,
            DestinyTag           = chosenTag
        };

        offers.Add(info);
    }

    private static bool TryAddOffer(List<TableChallengeInfo> offers,     List<CharacterData> allNpc,
                                    Dictionary<string, int>  powerMap,   HashSet<string>     usedNpc,
                                    Dictionary<int, int>     stakeCount, int                 stake, int playerChips,
                                    int                      chapter)
    {
        if (allNpc == null || allNpc.Count == 0) return false;
        if (stake <= 0) return false;

        stakeCount.TryGetValue(stake, out var sameStake);
        if (sameStake >= MaxSameStakeCount)
            return false;

        var safeChapter = NormalizeChapter(chapter);
        var power       = RollPowerLevel(stake, playerChips, offers.Count(o => o.PowerLevel >= 5), safeChapter);
        var npc         = PickNpcForPower(allNpc, powerMap, power, usedNpc);
        if (npc == null) return false;

        var tierIndex                = Array.IndexOf(StakeLadder, stake);
        if (tierIndex < 0) tierIndex = 0;
        var rewardMultiplier         = CalculateRewardMultiplier(tierIndex, power, safeChapter);

        var info = new TableChallengeInfo
        {
            NpcData              = npc,
            StakeRequirement     = stake,
            PowerLevel           = power,
            AiLevel              = MapPowerToAiLevel(power),
            RewardMultiplier     = rewardMultiplier,
            NpcBuyIn             = CalculateNpcBuyIn(stake, power),
            IsBossTable          = false,
            BossPointRequirement = 0,
            IsDestinyTable       = false,
            DestinyTag           = string.Empty
        };

        offers.Add(info);
        stakeCount[stake] = sameStake + 1;
        if (!string.IsNullOrWhiteSpace(npc.f_CID))
            usedNpc.Add(npc.f_CID);
        return true;
    }

    private static int PickStakeForPlayer(int playerRefChips, Dictionary<int, int> stakeCount, int chapter)
    {
        var weights        = new List<(int stake, float weight)>();
        var safeChapter    = NormalizeChapter(chapter);
        var refValue       = BuildChapterBiasedRefChips(playerRefChips, safeChapter);
        var meta           = DataStream.I?.MetaProgress;
        var lastStake      = meta?.LastTableStake ?? 0;
        var lastStakeIndex = lastStake > 0 ? Array.IndexOf(StakeLadder, lastStake) : -1;
        if (meta != null)
        {
            var madness     = meta.GetObsession(ObsessionType.Madness);
            var rationality = meta.GetObsession(ObsessionType.Rationality);
            var broken      = meta.GetObsession(ObsessionType.Broken);
            var bias        = 1f + madness * 0.012f + broken * 0.008f - rationality * 0.012f;
            refValue = Mathf.RoundToInt(refValue                                    * Mathf.Clamp(bias, 0.7f, 1.55f));
        }

        foreach (var stake in StakeLadder)
        {
            stakeCount.TryGetValue(stake, out var sameStake);
            if (sameStake >= MaxSameStakeCount)
                continue;

            var distance                                  = Mathf.Abs(Mathf.Log(stake) - Mathf.Log(refValue));
            var weight                                    = 1f / (1f + distance);
            if (safeChapter == 2 && stake >= 1000) weight *= 1.12f;
            if (safeChapter >= 3 && stake >= 1500) weight *= 1.22f;
            if (safeChapter >= 3 && stake <= 300) weight  *= 0.65f;

            if (lastStakeIndex >= 0)
            {
                var stakeIndex = Array.IndexOf(StakeLadder, stake);
                if (stakeIndex == lastStakeIndex)
                    weight *= 0.45f;
                else if (Mathf.Abs(stakeIndex - lastStakeIndex) == 1)
                    weight *= 0.70f;
            }

            weights.Add((stake, weight));
        }

        if (weights.Count == 0)
            return StakeLadder[Random.Range(0, StakeLadder.Length)];

        return WeightedPickStake(weights);
    }

    private static int GetClosestStake(int target, bool preferLower)
    {
        if (preferLower)
        {
            var best = StakeLadder[0];
            foreach (var stake in StakeLadder)
            {
                if (stake > target) break;
                best = stake;
            }

            return best;
        }

        foreach (var stake in StakeLadder)
            if (stake >= target)
                return stake;

        return StakeLadder[StakeLadder.Length - 1];
    }

    private static int RollPowerLevel(int stake, int playerChips, int powerFiveCount, int chapter)
    {
        var ratio = stake / (float)Mathf.Max(StakeLadder[0], playerChips);
        ratio += (NormalizeChapter(chapter) - 1) * 0.08f;
        var weights = new List<(int power, float weight)>();

        if (ratio <= 0.7f)
        {
            weights.Add((1, 0.40f));
            weights.Add((2, 0.35f));
            weights.Add((3, 0.20f));
            weights.Add((4, 0.05f));
        }
        else if (ratio <= 1.1f)
        {
            weights.Add((1, 0.10f));
            weights.Add((2, 0.35f));
            weights.Add((3, 0.35f));
            weights.Add((4, 0.18f));
            weights.Add((5, 0.02f));
        }
        else
        {
            weights.Add((2, 0.12f));
            weights.Add((3, 0.33f));
            weights.Add((4, 0.37f));
            weights.Add((5, 0.18f));
        }

        if (powerFiveCount >= MaxPowerFiveCount)
            weights = weights.Where(w => w.power != 5).ToList();

        ApplyChapterPowerBias(weights, chapter);

        var meta = DataStream.I?.MetaProgress;
        if (meta != null && weights.Count > 0)
        {
            var madness     = meta.GetObsession(ObsessionType.Madness);
            var rationality = meta.GetObsession(ObsessionType.Rationality);
            var deceit      = meta.GetObsession(ObsessionType.Deceit);
            var unyielding  = meta.GetObsession(ObsessionType.Unyielding);
            var lastPower   = meta.LastTablePower;
            var lastWasBoss = meta.LastTableWasBoss;

            for (var i = 0; i < weights.Count; i++)
            {
                var item                    = weights[i];
                var w                       = item.weight;
                if (item.power >= 4) w      *= 1f + madness     * 0.015f + unyielding * 0.010f;
                if (item.power <= 2) w      *= 1f + rationality * 0.015f;
                if (item.power is 3 or 4) w *= 1f + deceit      * 0.010f;

                if (lastPower > 0)
                {
                    if (item.power == lastPower)
                        w *= 0.60f;
                    else if (Mathf.Abs(item.power - lastPower) == 1)
                        w *= 0.85f;
                }

                if (lastWasBoss && item.power >= 5)
                    w *= 0.55f;

                weights[i] = (item.power, Mathf.Clamp(w, 0.01f, 8f));
            }
        }

        if (weights.Count == 0) return 3;
        return WeightedPickPower(weights);
    }

    private static CharacterData PickNpcForPower(List<CharacterData> allNpc, Dictionary<string, int> powerMap,
                                                 int                 targetPower,
                                                 HashSet<string>     usedNpc)
    {
        if (allNpc == null || allNpc.Count == 0) return null;

        var ordered = allNpc.OrderBy(npc => Mathf.Abs(GetNpcPower(powerMap, npc) - targetPower))
                            .ThenBy(_ => Random.value)
                            .ToList();

        var unused =
            ordered.FirstOrDefault(npc => string.IsNullOrWhiteSpace(npc.f_CID) || !usedNpc.Contains(npc.f_CID));
        return unused ?? ordered.FirstOrDefault();
    }

    private static Dictionary<string, int> BuildNpcPowerMap(List<CharacterData> allNpc)
    {
        var map = new Dictionary<string, int>();
        if (allNpc == null) return map;

        foreach (var npc in allNpc)
        {
            if (npc == null || string.IsNullOrWhiteSpace(npc.f_CID)) continue;
            if (map.ContainsKey(npc.f_CID)) continue;
            map[npc.f_CID] = EstimateNpcPower(npc);
        }

        return map;
    }

    private static int GetNpcPower(Dictionary<string, int> powerMap, CharacterData npc)
    {
        if (npc == null) return 3;
        if (string.IsNullOrWhiteSpace(npc.f_CID)) return EstimateNpcPower(npc);
        if (powerMap != null && powerMap.TryGetValue(npc.f_CID, out var p))
            return p;
        return EstimateNpcPower(npc);
    }


    private static int EstimateNpcPower(CharacterData npc)
    {
        if (npc == null) return 3;
        if (npc.IsBoss()) return 5;

        var text  = $"{npc.f_Dis} {npc.f_PositiveEffect}".ToLowerInvariant();
        var score = 2;

        if (ContainsAny(text, "control", "combo", "exchange", "strategy", "strateg"))
            score += 2;
        if (ContainsAny(text, "magic", "joker", "dice", "gambler", "thief", "random", "illusion"))
            score += 1;
        if (ContainsAny(text, "support", "limit", "soft"))
            score -= 1;

        return Mathf.Clamp(score, 1, 5);
    }

    private static bool ContainsAny(string source, params string[] keys)
    {
        if (string.IsNullOrWhiteSpace(source) || keys == null || keys.Length == 0) return false;
        foreach (var key in keys)
        {
            if (string.IsNullOrWhiteSpace(key)) continue;
            if (source.Contains(key)) return true;
        }

        return false;
    }

    private static AILevel MapPowerToAiLevel(int power)
    {
        var level = power switch
        {
            <= 2 => AILevel.Junior,
            3    => AILevel.Intermediate,
            4    => AILevel.Senior,
            _    => AILevel.Boss
        };

        if (Application.isBatchMode                     &&
            GameManager.TryGetExisting(out var manager) &&
            manager               != null               &&
            manager.gameOperation != null               &&
            manager.gameOperation.EnableBatchMinAiLevel &&
            (int)level < (int)manager.gameOperation.BatchMinAiLevel)
        {
            level = manager.gameOperation.BatchMinAiLevel;
        }

        return level;
    }

    private static float CalculateRewardMultiplier(int stakeTierIndex, int power, int chapter)
    {
        var safeChapter = NormalizeChapter(chapter);
        var value = 1f
                    + 0.12f             * Mathf.Max(0, stakeTierIndex)
                    + 0.16f             * Mathf.Max(0, power - 1)
                    + (safeChapter - 1) * 0.08f;
        return Mathf.Clamp(value, 1f, 3.5f);
    }

    private static int NormalizeChapter(int chapter)
    {
        return Mathf.Clamp(chapter, 1, 3);
    }

    private static float ResolveChapterStakeBias(int chapter)
    {
        return NormalizeChapter(chapter) switch
        {
            1 => 1.00f,
            2 => 1.18f,
            _ => 1.35f
        };
    }

    private static int ResolveChapterSafeStakeFloor(int chapter)
    {
        return NormalizeChapter(chapter) switch
        {
            1 => 100,
            2 => 300,
            _ => 600
        };
    }

    private static int BuildChapterBiasedRefChips(int chips, int chapter)
    {
        var safeChapter = NormalizeChapter(chapter);
        var baseValue   = Mathf.Max(StakeLadder[0], chips);
        var biased      = Mathf.RoundToInt(baseValue * ResolveChapterStakeBias(safeChapter));
        if (chips >= ResolveChapterSafeStakeFloor(safeChapter))
            biased = Mathf.Max(biased, ResolveChapterSafeStakeFloor(safeChapter));
        return Mathf.Max(StakeLadder[0], biased);
    }

    private static void ApplyChapterPowerBias(List<(int power, float weight)> weights, int chapter)
    {
        if (weights == null || weights.Count == 0) return;
        var safeChapter = NormalizeChapter(chapter);
        if (safeChapter <= 1) return;

        for (var i = 0; i < weights.Count; i++)
        {
            var (power, weight) = weights[i];
            var w = weight;
            if (safeChapter == 2)
            {
                if (power <= 2) w *= 0.80f;
                if (power == 3) w *= 1.06f;
                if (power >= 4) w *= 1.25f;
            }
            else
            {
                if (power == 1) w *= 0.35f;
                if (power == 2) w *= 0.72f;
                if (power == 3) w *= 1.12f;
                if (power == 4) w *= 1.35f;
                if (power >= 5) w *= 1.55f;
            }

            weights[i] = (power, Mathf.Clamp(w, 0.01f, 8f));
        }
    }

    private static int CalculateNpcBuyIn(int stake, int power)
    {
        var multiplier = 0.9f + 0.12f * Mathf.Clamp(power, 1, 5);
        return Mathf.Max(200, Mathf.RoundToInt(stake * multiplier));
    }

    private static int WeightedPickPower(List<(int value, float weight)> weighted)
    {
        if (weighted == null || weighted.Count == 0) return 0;

        var total = 0f;
        foreach (var item in weighted)
            total += Mathf.Max(0f, item.weight);

        if (total <= 0f)
            return weighted[Random.Range(0, weighted.Count)].value;

        var roll = Random.value * total;
        var acc  = 0f;
        foreach (var item in weighted)
        {
            acc += Mathf.Max(0f, item.weight);
            if (roll <= acc)
                return item.value;
        }

        return weighted[weighted.Count - 1].value;
    }

    private static int WeightedPickStake(List<(int stake, float weight)> weighted)
    {
        if (weighted == null || weighted.Count == 0) return StakeLadder[0];

        var total = 0f;
        foreach (var item in weighted)
            total += Mathf.Max(0f, item.weight);

        if (total <= 0f)
            return weighted[Random.Range(0, weighted.Count)].stake;

        var roll = Random.value * total;
        var acc  = 0f;
        foreach (var item in weighted)
        {
            acc += Mathf.Max(0f, item.weight);
            if (roll <= acc)
                return item.stake;
        }

        return weighted[weighted.Count - 1].stake;
    }
}
