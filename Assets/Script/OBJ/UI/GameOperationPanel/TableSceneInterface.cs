using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

public class TableSceneInterface : BaseUI
{
    private const            int MinTableCount = 3;
    private const            int MaxTableCount = 5;
    private const            int MaxSameStakeCount = 2;
    private const            int MaxPowerFiveCount = 1;
    private static readonly  int[] StakeLadder = { 100, 300, 600, 1000, 1500, 2500, 4000, 5000, 8000 };
    [SerializeField] private List<CharacterTableParent> allCharacterTable = new();
    private                  bool _batchAutoChallengeQueued;
    private                  Coroutine _batchAutoChallengeRoutine;

    // 进入世界场景时生成可挑战桌并初始化相关状态。
    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        ClearAllTables();

        var allNpc = DBTool.AllCanUseCharacterData?.FindAll(d => d != null && d.IsNpc());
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

        var index = 0;
        foreach (var npcData in offers.Where(npcData => npcData != null)
                                      .TakeWhile(_ => index     < allCharacterTable.Count))
        {
            allCharacterTable[index].Connect(npcData, GameFlow, dataSet);
            allCharacterTable[index].gameObject.SetActive(true);
            index += 1;
        }

        var offerText = string.Join(" | ",
                                    offers.Select(o =>
                                                      $"{o.NpcData.f_CharacterName}:{o.StakeRequirement}/P{o.PowerLevel}{(o.IsBossTable ? "-BOSS" : string.Empty)}{(o.IsDestinyTable ? $"-{o.DestinyTag}" : string.Empty)}"));
        Debug.Log(
                  $"[Table] Refreshed tables={offers.Count}, chapter={chapter}, chips={playerChips}, boss={progress.BossPoint}/{progress.BossPointThreshold}, bossPause={progress.BossUnlockPauseMatches}, lowSecPenalty={progress.LowSecurityPenaltyMatches}, offers={offerText}");
        TryStartBatchAutoChallenge();
    }

    // 离开场景时清理桌子与自动挑战协程。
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

    // 关闭并隐藏所有桌子条目。
    private void ClearAllTables()
    {
        foreach (var table in allCharacterTable)
        {
            table.gameObject.SetActive(false);
        }
    }

    // 判断批量回归流程是否允许自动挑战。
    private static bool IsBatchRegressionAutoFlowEnabled()
    {
        if (!Application.isBatchMode) return false;
        var op = GameOperation.I;
        return op != null && op.EnableAutoPlayForPlayer && op.AutoContinueNextRound;
    }

    // 满足条件时启动批量自动挑战协程。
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

    // 批量模式下自动挑选可挑战桌并触发挑战。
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

    // 生成一轮桌子挑战列表（含推荐 stake/power 的分布）。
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

    // 确保本轮至少存在一张玩家可负担的桌子。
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

    // 在 Boss 解锁时追加一张 Boss 桌。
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
            DestinyTag           = string.Empty,
            Tag                  = TableTag.Boss
        };

        offers.Add(info);
    }

    // 在命运桌解锁时追加一张命运桌（每轮最多一张）。
    private static void TryAppendDestinyOffer(List<TableChallengeInfo> offers,
                                              List<CharacterData>      allNpc,
                                              int                      playerChips,
                                              int                      chapter)
    {
        if (offers == null || allNpc == null || allNpc.Count == 0) return;
        var meta = DataStream.I?.MetaProgress;
        if (meta == null) return;

        var availableTags = new List<string>(4);
        if (meta.DestinyMadTableUnlocked) availableTags.Add("mad");
        if (meta.DestinyCheaterDuelUnlocked) availableTags.Add("cheat");
        if (meta.DestinyDebtTableUnlocked) availableTags.Add("debt");
        if (meta.DestinyFateTableUnlocked) availableTags.Add("fate");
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
            DestinyTag           = chosenTag,
            Tag                  = TableChallengeInfo.ResolveDestinyTag(chosenTag)
        };

        offers.Add(info);
    }

    // 尝试追加一张常规桌（stake/power/NPC 去重约束）。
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
            DestinyTag           = string.Empty,
            Tag                  = TableTag.Normal
        };

        offers.Add(info);
        stakeCount[stake] = sameStake + 1;
        if (!string.IsNullOrWhiteSpace(npc.f_CID))
            usedNpc.Add(npc.f_CID);
        return true;
    }

    // 按玩家筹码与章节偏置抽取 stake。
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

    // 将目标值映射到最接近的 stake 档位。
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

    // 根据 stake/筹码/章节权重抽取桌子强度等级。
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

    // 按目标强度从 NPC 池中挑选合适角色（优先未使用）。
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

    // 预估并缓存 NPC 强度映射。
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

    // 获取 NPC 强度（优先读取缓存）。
    private static int GetNpcPower(Dictionary<string, int> powerMap, CharacterData npc)
    {
        if (npc == null) return 3;
        if (string.IsNullOrWhiteSpace(npc.f_CID)) return EstimateNpcPower(npc);
        if (powerMap != null && powerMap.TryGetValue(npc.f_CID, out var p))
            return p;
        return EstimateNpcPower(npc);
    }


    // 基于描述关键词粗略估计 NPC 强度。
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

    // 判断字符串是否包含任一关键词。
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

    // 将强度映射到 AI 等级（批量模式可抬高最低等级）。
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

    // 计算本桌奖励倍数。
    private static float CalculateRewardMultiplier(int stakeTierIndex, int power, int chapter)
    {
        var safeChapter = NormalizeChapter(chapter);
        var value = 1f
                    + 0.12f             * Mathf.Max(0, stakeTierIndex)
                    + 0.16f             * Mathf.Max(0, power - 1)
                    + (safeChapter - 1) * 0.08f;
        return Mathf.Clamp(value, 1f, 3.5f);
    }

    // 统一章节范围到有效区间。
    private static int NormalizeChapter(int chapter)
    {
        return Mathf.Clamp(chapter, 1, 3);
    }

    // 章节对应的 stake 偏置倍率。
    private static float ResolveChapterStakeBias(int chapter)
    {
        return NormalizeChapter(chapter) switch
        {
            1 => 1.00f,
            2 => 1.18f,
            _ => 1.35f
        };
    }

    // 章节最低安全 stake 下限。
    private static int ResolveChapterSafeStakeFloor(int chapter)
    {
        return NormalizeChapter(chapter) switch
        {
            1 => 100,
            2 => 300,
            _ => 600
        };
    }

    // 根据章节偏置修正参考筹码值。
    private static int BuildChapterBiasedRefChips(int chips, int chapter)
    {
        var safeChapter = NormalizeChapter(chapter);
        var baseValue   = Mathf.Max(StakeLadder[0], chips);
        var biased      = Mathf.RoundToInt(baseValue * ResolveChapterStakeBias(safeChapter));
        if (chips >= ResolveChapterSafeStakeFloor(safeChapter))
            biased = Mathf.Max(biased, ResolveChapterSafeStakeFloor(safeChapter));
        return Mathf.Max(StakeLadder[0], biased);
    }

    // 根据章节对 power 权重进行整体偏置。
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

    // 计算 NPC 买入筹码。
    private static int CalculateNpcBuyIn(int stake, int power)
    {
        var multiplier = 0.9f + 0.12f * Mathf.Clamp(power, 1, 5);
        return Mathf.Max(200, Mathf.RoundToInt(stake * multiplier));
    }

    // 按权重抽取 power 值。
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

    // 按权重抽取 stake 档位。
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
