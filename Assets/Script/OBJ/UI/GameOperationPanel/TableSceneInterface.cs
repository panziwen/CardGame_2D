using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TableSceneInterface : BaseUI
{
    private readonly List<CharacterTableParent> _allCharacterTable = new();
    private const float LayoutPaddingX = 120f;
    private const float LayoutPaddingY = 90f;
    private const float LayoutExtraSpacing = 28f;
    private const int   LayoutMaxTry = 120;
    private const float LayoutFallbackRadiusStep = 140f;

    private const int MinTableCount = 3;
    private const int MaxTableCount = 5;
    private const int MaxSameStakeCount = 2;
    private const int MaxPowerFiveCount = 1;
    private static readonly int[] StakeLadder = { 100, 300, 600, 1000, 1500, 2500, 4000, 5000, 8000 };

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
        var progress = DataStream.I?.WorldProgress;
        if (progress == null)
        {
            progress = new SaveSystemClass.WorldProgressSaveData();
            if (DataStream.I != null) DataStream.I.WorldProgress = progress;
        }

        if (progress.BossPointThreshold <= 0)
            progress.BossPointThreshold = 100;

        var enableBossTable = progress.IsBossUnlocked;
        var tableCount      = UnityEngine.Random.Range(MinTableCount, MaxTableCount + 1);
        var normalCount     = enableBossTable ? Mathf.Max(2, tableCount - 1) : tableCount;
        var offers          = GenerateTableOffers(allNpc, normalCount, playerChips);

        if (enableBossTable)
            TryAppendBossOffer(offers, progress, playerChips);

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

        foreach (var offer in offers)
        {
            if (offer == null || offer.NpcData == null) continue;
            var characterTable = Instantiate(dataSet.CharacterTableBase, transform, false);
            characterTable.Connect(offer, GameFlow, dataSet);
            if (_allCharacterTable.Contains(characterTable) == false)
                _allCharacterTable.Add(characterTable);
        }
        LayoutTableObjects();

        var offerText = string.Join(" | ",
                                    offers.Select(o =>
                                                      $"{o.NpcData.f_CharacterName}:{o.StakeRequirement}/P{o.PowerLevel}{(o.IsBossTable ? "-BOSS" : string.Empty)}"));
        Debug.Log(
            $"[Table] Refreshed tables={offers.Count}, chips={playerChips}, boss={progress.BossPoint}/{progress.BossPointThreshold}, bossPause={progress.BossUnlockPauseMatches}, lowSecPenalty={progress.LowSecurityPenaltyMatches}, offers={offerText}");
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        ClearAllTables();
    }

    private void ClearAllTables()
    {
        foreach (var table in _allCharacterTable)
        {
            if (table != null)
                Destroy(table.gameObject);
        }

        _allCharacterTable.Clear();
    }

    private void LayoutTableObjects()
    {
        if (_allCharacterTable.Count == 0) return;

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
        var halfW = Mathf.Max(200f, parentRect.rect.width * 0.5f - LayoutPaddingX);
        var halfH = Mathf.Max(140f, parentRect.rect.height * 0.5f - LayoutPaddingY);

        foreach (var table in _allCharacterTable)
        {
            if (table == null) continue;
            var rt = table.transform as RectTransform;
            if (rt == null)
            {
                table.transform.localPosition = RandomInsideBox(halfW, halfH);
                continue;
            }

            var size = rt.rect.size;
            if (size.x <= 1f || size.y <= 1f)
                size = new Vector2(280f, 420f);

            var scale = rt.localScale;
            size = new Vector2(Mathf.Abs(size.x * scale.x), Mathf.Abs(size.y * scale.y));

            var clampedHalfW = Mathf.Max(80f, halfW - size.x * 0.5f);
            var clampedHalfH = Mathf.Max(80f, halfH - size.y * 0.5f);

            var found = false;
            var chosen = Vector2.zero;
            for (var i = 0; i < LayoutMaxTry; i++)
            {
                var pos = new Vector2(UnityEngine.Random.Range(-clampedHalfW, clampedHalfW),
                                      UnityEngine.Random.Range(-clampedHalfH, clampedHalfH));
                if (HasOverlap(pos, size, placed)) continue;
                chosen = pos;
                found  = true;
                break;
            }

            if (!found)
                chosen = BuildFallbackPos(placed.Count);

            rt.anchoredPosition = chosen;
            placed.Add((chosen, size));
        }
    }

    private void LayoutAsLocalFallback()
    {
        for (var i = 0; i < _allCharacterTable.Count; i++)
        {
            var table = _allCharacterTable[i];
            if (table == null) continue;

            var pos = BuildFallbackPos(i);
            table.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        }
    }

    private static Vector3 RandomInsideBox(float halfW, float halfH)
    {
        return new Vector3(UnityEngine.Random.Range(-halfW, halfW),
                           UnityEngine.Random.Range(-halfH, halfH),
                           0f);
    }

    private static bool HasOverlap(Vector2 candidate, Vector2 size, List<(Vector2 pos, Vector2 size)> placed)
    {
        for (var i = 0; i < placed.Count; i++)
        {
            var p = placed[i];
            var overlapX = Mathf.Abs(candidate.x - p.pos.x) < (size.x + p.size.x) * 0.5f + LayoutExtraSpacing;
            var overlapY = Mathf.Abs(candidate.y - p.pos.y) < (size.y + p.size.y) * 0.5f + LayoutExtraSpacing;
            if (overlapX && overlapY) return true;
        }

        return false;
    }

    private static Vector2 BuildFallbackPos(int index)
    {
        var layer = index / 8;
        var ring  = index % 8;
        var angle = ring * 45f * Mathf.Deg2Rad;
        var radius = (1 + layer) * LayoutFallbackRadiusStep;
        return new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
    }

    private static List<TableChallengeInfo> GenerateTableOffers(List<CharacterData> allNpc, int tableCount,
                                                                int                 playerChips)
    {
        var offers      = new List<TableChallengeInfo>();
        var stakeCount  = new Dictionary<int, int>();
        var usedNpc     = new HashSet<string>();
        var powerMap    = BuildNpcPowerMap(allNpc);
        var playerRefChips = Mathf.Max(StakeLadder[0], playerChips);

        var seedStakes = new List<int>
        {
            GetClosestStake(Mathf.RoundToInt(playerRefChips * 0.6f), true),
            GetClosestStake(playerRefChips, true),
            GetClosestStake(Mathf.RoundToInt(playerRefChips * 1.35f), false)
        };

        foreach (var stake in seedStakes)
        {
            if (offers.Count >= tableCount) break;
            TryAddOffer(offers, allNpc, powerMap, usedNpc, stakeCount, stake, playerChips);
        }

        var guard = 0;
        while (offers.Count < tableCount && guard < 80)
        {
            guard++;
            var randomStake = PickStakeForPlayer(playerRefChips, stakeCount);
            if (TryAddOffer(offers, allNpc, powerMap, usedNpc, stakeCount, randomStake, playerChips) == false)
                continue;
        }

        EnsureAffordableTable(offers, allNpc, powerMap, usedNpc, stakeCount, playerChips);
        return offers;
    }

    private static void EnsureAffordableTable(List<TableChallengeInfo> offers, List<CharacterData> allNpc,
                                              Dictionary<string, int> powerMap, HashSet<string> usedNpc,
                                              Dictionary<int, int>    stakeCount, int playerChips)
    {
        if (offers == null || offers.Count == 0) return;
        if (playerChips < StakeLadder[0]) return;
        if (offers.Any(o => o != null && o.StakeRequirement <= playerChips)) return;

        var affordableStake = GetClosestStake(playerChips, true);
        var replace = offers.OrderByDescending(o => o.StakeRequirement).FirstOrDefault();
        if (replace == null) return;

        offers.Remove(replace);
        if (stakeCount.TryGetValue(replace.StakeRequirement, out var current))
            stakeCount[replace.StakeRequirement] = Mathf.Max(0, current - 1);

        if (!TryAddOffer(offers, allNpc, powerMap, usedNpc, stakeCount, affordableStake, playerChips))
            offers.Add(replace);
    }

    private static void TryAppendBossOffer(List<TableChallengeInfo> offers, SaveSystemClass.WorldProgressSaveData progress,
                                           int                     playerChips)
    {
        if (offers == null || progress == null) return;
        if (!progress.IsBossUnlocked) return;

        var bossPool = DBTool.AllCharacterData?.FindAll(d => d != null && d.IsBoss());
        if (bossPool == null || bossPool.Count == 0)
        {
            Debug.LogWarning("[Table] Boss unlocked but no boss data found.");
            return;
        }

        var bossNpc = bossPool[UnityEngine.Random.Range(0, bossPool.Count)];
        if (bossNpc == null) return;

        var baseStake = GetClosestStake(Mathf.RoundToInt(Mathf.Max(1200, playerChips * 1.2f)), false);
        var info = new TableChallengeInfo
        {
            NpcData              = bossNpc,
            StakeRequirement     = Mathf.Max(1000, baseStake),
            PowerLevel           = 5,
            AiLevel              = AILevel.Boss,
            RewardMultiplier     = 2.2f,
            NpcBuyIn             = CalculateNpcBuyIn(Mathf.Max(1000, baseStake), 5),
            IsBossTable          = true,
            BossPointRequirement = Mathf.Max(1, progress.BossPointThreshold)
        };

        offers.Add(info);
    }

    private static bool TryAddOffer(List<TableChallengeInfo> offers, List<CharacterData> allNpc,
                                    Dictionary<string, int> powerMap, HashSet<string> usedNpc,
                                    Dictionary<int, int>    stakeCount, int stake, int playerChips)
    {
        if (allNpc == null || allNpc.Count == 0) return false;
        if (stake <= 0) return false;

        stakeCount.TryGetValue(stake, out var sameStake);
        if (sameStake >= MaxSameStakeCount)
            return false;

        var power = RollPowerLevel(stake, playerChips, offers.Count(o => o.PowerLevel >= 5));
        var npc = PickNpcForPower(allNpc, powerMap, power, usedNpc);
        if (npc == null) return false;

        var tierIndex = Array.IndexOf(StakeLadder, stake);
        if (tierIndex < 0) tierIndex = 0;
        var rewardMultiplier = CalculateRewardMultiplier(tierIndex, power);

        var info = new TableChallengeInfo
        {
            NpcData           = npc,
            StakeRequirement  = stake,
            PowerLevel        = power,
            AiLevel           = MapPowerToAiLevel(power),
            RewardMultiplier  = rewardMultiplier,
            NpcBuyIn          = CalculateNpcBuyIn(stake, power),
            IsBossTable       = false,
            BossPointRequirement = 0
        };

        offers.Add(info);
        stakeCount[stake] = sameStake + 1;
        if (!string.IsNullOrWhiteSpace(npc.f_CID))
            usedNpc.Add(npc.f_CID);
        return true;
    }

    private static int PickStakeForPlayer(int playerRefChips, Dictionary<int, int> stakeCount)
    {
        var weights = new List<(int stake, float weight)>();
        var refValue = Mathf.Max(StakeLadder[0], playerRefChips);

        foreach (var stake in StakeLadder)
        {
            stakeCount.TryGetValue(stake, out var sameStake);
            if (sameStake >= MaxSameStakeCount)
                continue;

            var distance = Mathf.Abs(Mathf.Log(stake) - Mathf.Log(refValue));
            var weight   = 1f / (1f + distance);
            weights.Add((stake, weight));
        }

        if (weights.Count == 0)
            return StakeLadder[UnityEngine.Random.Range(0, StakeLadder.Length)];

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

    private static int RollPowerLevel(int stake, int playerChips, int powerFiveCount)
    {
        var ratio = stake / (float)Mathf.Max(StakeLadder[0], playerChips);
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

        if (weights.Count == 0) return 3;
        return WeightedPickPower(weights);
    }

    private static CharacterData PickNpcForPower(List<CharacterData> allNpc, Dictionary<string, int> powerMap, int targetPower,
                                                 HashSet<string>     usedNpc)
    {
        if (allNpc == null || allNpc.Count == 0) return null;

        var ordered = allNpc.OrderBy(npc => Mathf.Abs(GetNpcPower(powerMap, npc) - targetPower))
                            .ThenBy(_ => UnityEngine.Random.value)
                            .ToList();

        var unused = ordered.FirstOrDefault(npc => string.IsNullOrWhiteSpace(npc.f_CID) || usedNpc.Contains(npc.f_CID) == false);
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

        var text = $"{npc.f_Dis} {npc.f_PositiveEffect}".ToLowerInvariant();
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
        return power switch
        {
            <= 2 => AILevel.Junior,
            3    => AILevel.Intermediate,
            4    => AILevel.Senior,
            _    => AILevel.Boss
        };
    }

    private static float CalculateRewardMultiplier(int stakeTierIndex, int power)
    {
        var value = 1f + 0.12f * Mathf.Max(0, stakeTierIndex) + 0.16f * Mathf.Max(0, power - 1);
        return Mathf.Clamp(value, 1f, 3.5f);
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
            return weighted[UnityEngine.Random.Range(0, weighted.Count)].value;

        var roll = UnityEngine.Random.value * total;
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
            return weighted[UnityEngine.Random.Range(0, weighted.Count)].stake;

        var roll = UnityEngine.Random.value * total;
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
