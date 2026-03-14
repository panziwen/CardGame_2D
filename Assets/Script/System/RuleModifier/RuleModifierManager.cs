using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class RuleModifierManager : MonoBehaviour
{
    private enum DestinyFlavor
    {
        None,
        Mad,
        Cheat,
        Debt,
        Fate
    }

    private readonly Dictionary<int, RuleChapterWeightData> _dbChapterWeights = new();
    private readonly List<RuleConflictData>                 _dbConflicts      = new();
    private readonly Dictionary<int, RuleGenPolicyData>     _dbPolicies       = new();
    private readonly Dictionary<string, RuleModifierData>   _dbRules          = new();

    private List<RuleModifierSO> _allRules = new();

    public static RuleModifierManager I { get; private set; }

    public List<RuleModifierSO> ActiveRules { get; } = new();

    private void Awake()
    {
        if (I == null)
        {
            I = this;
            DontDestroyOnLoad(gameObject);
            LoadAllRules();
            RefreshDBData();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void RefreshDBData()
    {
        if (DBTool.AllRuleModifierData == null) return;

        _dbRules.Clear();
        foreach (var data in DBTool.AllRuleModifierData)
        {
            if (string.IsNullOrEmpty(data.f_RuleID)) continue;
            _dbRules[data.f_RuleID] = data;
        }

        _dbPolicies.Clear();
        if (DBTool.AllRuleGenPolicyData != null)
            foreach (var policy in DBTool.AllRuleGenPolicyData)
                _dbPolicies[policy.f_Chapter] = policy;

        _dbChapterWeights.Clear();
        if (DBTool.AllRuleChapterWeightData != null)
            foreach (var weight in DBTool.AllRuleChapterWeightData)
                _dbChapterWeights[weight.f_Chapter] = weight;

        _dbConflicts.Clear();
        if (DBTool.AllRuleConflictData != null)
            _dbConflicts.AddRange(DBTool.AllRuleConflictData.Where(c => c.f_Enabled));
    }

    private void LoadAllRules()
    {
        _allRules = Resources.LoadAll<RuleModifierSO>("Rules").ToList();
        Debug.Log($"[RuleModifierManager] Loaded {_allRules.Count} rules from Resources/Rules");
        TryInitUI();
    }

    private void TryInitUI()
    {
        if (GlobalUIManager.I == null || GlobalUIManager.I.gamePanel_InGame == null) return;

        var parent   = GlobalUIManager.I.gamePanel_InGame.transform;
        var existing = parent.GetComponentInChildren<RuleDisplayPanel>(true);
        if (existing != null) return;

        var prefab = Resources.Load<GameObject>("Prefabs/UI/RuleDisplayPanel");
        if (prefab == null) return;

        var go = Instantiate(prefab, parent);
        go.name = "RuleDisplayPanel_Auto";
        Debug.Log("[RuleModifierManager] Auto-instantiated RuleDisplayPanel UI.");
    }

    public void GenerateRules(int act, bool isBoss, string destinyTag = null)
    {
        TryInitUI();
        RefreshDBData();

        ActiveRules.Clear();
        var saveData = DataStream.I.CurGameSaveData;
        saveData.ActiveRuleIds.Clear();

        var               chapter = act;
        RuleGenPolicyData policy  = null;
        if (_dbPolicies.TryGetValue(chapter, out var p))
            policy = p;
        else
            policy = _dbPolicies.Values.OrderBy(x => x.f_Chapter).LastOrDefault();

        var coreCount                = policy != null ? policy.f_CoreCount : 1;
        var extraMin                 = policy != null ? policy.f_ExtraMin : 0;
        var extraMax                 = policy != null ? policy.f_ExtraMax : 2;
        var noDuplicateCategory      = policy == null || policy.f_NoDuplicateCategory == 1;
        var normalizedDestinyTag     = NormalizeDestinyTag(destinyTag);
        var preferredDestinyCategory = ResolveDestinyPreferredCategory(normalizedDestinyTag);
        if (isBoss)
        {
            extraMin = 2;
            extraMax = 2;
        }

        ApplyDestinyPolicyOverrides(normalizedDestinyTag, ref coreCount, ref extraMin, ref extraMax,
                                    ref noDuplicateCategory);

        var basePool = _allRules.Where(r => r.category == RuleCategory.Base).ToList();

        for (var i = 0; i < coreCount; i++)
        {
            var candidates   = basePool.Where(r => !ActiveRules.Contains(r)).ToList();
            var selectedBase = PickWeightedRule(candidates, act, isBoss);
            if (selectedBase == null) continue;

            ActiveRules.Add(selectedBase);
            saveData.ActiveRuleIds.Add(selectedBase.ruleId);
        }

        var extraCount = Random.Range(extraMin, extraMax + 1);
        var otherPool  = _allRules.Where(r => r.category != RuleCategory.Base).ToList();

        var destinyFlavor = ResolveDestinyFlavor(normalizedDestinyTag);
        var destinyPack   = BuildDestinyRulePack(destinyFlavor, out var destinyKeywords);
        var destinyTarget = ResolveDestinyRuleCount(destinyFlavor, isBoss);
        var destinyInjected =
            TryInjectDestinyRulePack(act, isBoss, destinyPack, noDuplicateCategory, saveData,
                                     Mathf.Min(destinyTarget, extraCount));
        extraCount = Mathf.Max(0, extraCount - destinyInjected);

        var destinySet = destinyPack != null && destinyPack.Count > 0
                             ? new HashSet<RuleModifierSO>(destinyPack)
                             : null;

        for (var i = 0; i < extraCount; i++)
        {
            var activeIds = ActiveRules.Select(ar => ar.ruleId).ToList();
            var candidates = otherPool
                             .Where(r => !ActiveRules.Contains(r))
                             .Where(r => IsCompatibleWithDB(r.ruleId, activeIds))
                             .Where(r => r.IsCompatibleWith(ActiveRules))
                             .Where(r => r.MeetsRequirements(ActiveRules))
                             .Where(r => !noDuplicateCategory || ActiveRules.All(ar => ar.category != r.category))
                             .ToList();

            if (candidates.Count == 0) break;

            RuleModifierSO selectedExtra = null;
            if (destinySet != null && destinySet.Count > 0)
            {
                var destinyCandidates = candidates.Where(r => destinySet.Contains(r)).ToList();
                if (destinyCandidates.Count > 0)
                    selectedExtra = PickWeightedRule(destinyCandidates, act, isBoss);
            }

            selectedExtra ??= PickWeightedRule(candidates, act, isBoss);
            if (selectedExtra == null) continue;

            ActiveRules.Add(selectedExtra);
            saveData.ActiveRuleIds.Add(selectedExtra.ruleId);
        }

        TryInjectPreferredDestinyRule(act, isBoss, preferredDestinyCategory, noDuplicateCategory, saveData);

        var report = string.Join(", ", ActiveRules.Select(r =>
        {
            var dbData = GetDBRuleData(r.ruleId);
            return dbData != null ? $"{dbData.f_RuleName}(DB)" : $"{r.ruleName}(SO)";
        }));

        var destinySuffix = string.IsNullOrWhiteSpace(normalizedDestinyTag)
                                ? string.Empty
                                : $", destiny={normalizedDestinyTag}, destinyPack={destinyPack.Count}, injected={destinyInjected}" +
                                  (string.IsNullOrWhiteSpace(destinyKeywords) ? string.Empty : $", keys={destinyKeywords}");
        Debug.Log(
                  $"[RuleModifierManager] Act {act} (Boss:{isBoss}) Generated {ActiveRules.Count} rules{destinySuffix}: {report}");

        DataStream.MarkSaveDirty();

        if (DataStream.I.EventCenter != null)
            DataStream.I.EventCenter.RulesChanged.Invoke();
    }

    private static string NormalizeDestinyTag(string destinyTag)
    {
        return string.IsNullOrWhiteSpace(destinyTag) ? string.Empty : destinyTag.Trim();
    }

    private static void ApplyDestinyPolicyOverrides(string  destinyTag, ref int  coreCount, ref int extraMin,
                                                    ref int extraMax,   ref bool noDuplicateCategory)
    {
        if (string.IsNullOrWhiteSpace(destinyTag))
            return;

        const string MadTagZh   = "\u75AF\u5B50";
        const string CheatTagZh = "\u8001\u5343";
        const string DebtTagZh  = "\u501F\u503A";
        const string FateTagZh  = "\u5BBF\u547D";

        extraMin = Mathf.Max(extraMin, 1);

        if (ContainsAnyDestinyKeyword(destinyTag, MadTagZh, "mad"))
        {
            extraMin            = Mathf.Max(extraMin, 2);
            extraMax            = Mathf.Max(extraMax, 3);
            noDuplicateCategory = false;
        }
        else if (ContainsAnyDestinyKeyword(destinyTag, CheatTagZh, "cheat"))
        {
            extraMin = Mathf.Max(extraMin, 1);
            extraMax = Mathf.Max(extraMax, 2);
        }
        else if (ContainsAnyDestinyKeyword(destinyTag, DebtTagZh, "debt"))
        {
            coreCount = Mathf.Max(coreCount, 2);
            extraMin  = Mathf.Max(extraMin,  1);
            extraMax  = Mathf.Max(extraMax,  2);
        }
        else if (ContainsAnyDestinyKeyword(destinyTag, FateTagZh, "fate"))
        {
            extraMin = Mathf.Max(extraMin, 2);
            extraMax = Mathf.Max(extraMax, 2);
        }

        extraMax = Mathf.Max(extraMin, extraMax);
    }

    private static RuleCategory? ResolveDestinyPreferredCategory(string destinyTag)
    {
        if (string.IsNullOrWhiteSpace(destinyTag))
            return null;

        const string MadTagZh   = "\u75AF\u5B50";
        const string CheatTagZh = "\u8001\u5343";
        const string DebtTagZh  = "\u501F\u503A";
        const string FateTagZh  = "\u5BBF\u547D";

        if (ContainsAnyDestinyKeyword(destinyTag, CheatTagZh, "cheat"))
            return RuleCategory.Information;
        if (ContainsAnyDestinyKeyword(destinyTag, DebtTagZh, "debt"))
            return RuleCategory.BuffDebuff;
        if (ContainsAnyDestinyKeyword(destinyTag, FateTagZh, "fate"))
            return RuleCategory.Process;
        if (ContainsAnyDestinyKeyword(destinyTag, MadTagZh, "mad"))
            return RuleCategory.Dice;

        return null;
    }

    private static DestinyFlavor ResolveDestinyFlavor(string destinyTag)
    {
        if (string.IsNullOrWhiteSpace(destinyTag))
            return DestinyFlavor.None;

        const string MadTagZh   = "\u75AF\u5B50";
        const string CheatTagZh = "\u8001\u5343";
        const string DebtTagZh  = "\u501F\u503A";
        const string FateTagZh  = "\u5BBF\u547D";

        if (ContainsAnyDestinyKeyword(destinyTag, MadTagZh, "mad", "crazy", "chaos", "\u75AF", "\u4E71", "\u70C8"))
            return DestinyFlavor.Mad;
        if (ContainsAnyDestinyKeyword(destinyTag, CheatTagZh, "cheat", "trick", "rig", "steal", "\u8BC8", "\u9A97",
                                      "\u5077"))
            return DestinyFlavor.Cheat;
        if (ContainsAnyDestinyKeyword(destinyTag, DebtTagZh, "debt", "tax", "interest", "loan", "cost", "\u503A",
                                      "\u5229", "\u7A0E"))
            return DestinyFlavor.Debt;
        if (ContainsAnyDestinyKeyword(destinyTag, FateTagZh, "fate", "destiny", "oracle", "\u547D", "\u5BBF\u547D",
                                      "\u9884\u8A00"))
            return DestinyFlavor.Fate;

        return DestinyFlavor.None;
    }

    private static int ResolveDestinyRuleCount(DestinyFlavor flavor, bool isBoss)
    {
        if (flavor == DestinyFlavor.None) return 0;
        var count = flavor is DestinyFlavor.Mad or DestinyFlavor.Fate ? 2 : 1;
        if (isBoss)
            count = Mathf.Max(count, 2);
        return count;
    }

    private List<RuleModifierSO> BuildDestinyRulePack(DestinyFlavor flavor, out string keywordSummary)
    {
        keywordSummary = string.Empty;
        if (flavor == DestinyFlavor.None)
            return new List<RuleModifierSO>();

        var keywords = GetDestinyRuleKeywords(flavor);
        keywordSummary = string.Join("|", keywords.Where(k => !string.IsNullOrWhiteSpace(k)));

        var matched = _allRules
                      .Where(r => r != null && IsRuleKeywordMatch(r, keywords))
                      .ToList();

        if (matched.Count == 0)
            return new List<RuleModifierSO>();

        var nonBase = matched.Where(r => r.category != RuleCategory.Base).ToList();
        return nonBase.Count > 0 ? nonBase : matched;
    }

    private static string[] GetDestinyRuleKeywords(DestinyFlavor flavor)
    {
        return flavor switch
        {
            DestinyFlavor.Mad   => new[] { "mad", "crazy", "chaos", "\u75AF", "\u4E71", "\u66B4", "\u70C8" },
            DestinyFlavor.Cheat => new[] { "cheat", "trick", "rig", "steal", "bluff", "\u8BC8", "\u9A97", "\u5077" },
            DestinyFlavor.Debt  => new[] { "debt", "tax", "interest", "loan", "cost", "drain", "\u503A", "\u7A0E",
                                           "\u5229" },
            DestinyFlavor.Fate  => new[] { "fate", "destiny", "oracle", "wheel", "\u547D", "\u5BBF\u547D", "\u8F6E",
                                           "\u9884\u8A00" },
            _                   => Array.Empty<string>()
        };
    }

    private static bool IsRuleKeywordMatch(RuleModifierSO rule, string[] keywords)
    {
        if (rule == null || keywords == null || keywords.Length == 0)
            return false;

        var hay = $"{rule.ruleId} {rule.ruleName} {rule.ruleDescription}";
        for (var i = 0; i < keywords.Length; i++)
        {
            var key = keywords[i];
            if (string.IsNullOrWhiteSpace(key)) continue;
            if (hay.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    private int TryInjectDestinyRulePack(int act, bool isBoss, List<RuleModifierSO> destinyPack,
                                         bool noDuplicateCategory, SaveSystemClass.CurGameSaveData saveData,
                                         int desiredCount)
    {
        if (destinyPack == null || destinyPack.Count <= 0 || desiredCount <= 0)
            return 0;

        var injected = 0;
        for (var i = 0; i < desiredCount; i++)
        {
            var activeIds = ActiveRules.Select(ar => ar.ruleId).ToList();
            var candidates = destinyPack
                             .Where(r => !ActiveRules.Contains(r))
                             .Where(r => IsCompatibleWithDB(r.ruleId, activeIds))
                             .Where(r => r.IsCompatibleWith(ActiveRules))
                             .Where(r => r.MeetsRequirements(ActiveRules))
                             .Where(r => !noDuplicateCategory || ActiveRules.All(ar => ar.category != r.category))
                             .ToList();
            if (candidates.Count == 0) break;

            var selected = PickWeightedRule(candidates, act, isBoss);
            if (selected == null) break;

            ActiveRules.Add(selected);
            saveData?.ActiveRuleIds?.Add(selected.ruleId);
            injected++;
        }

        return injected;
    }

    private void TryInjectPreferredDestinyRule(int  act,                 bool isBoss, RuleCategory? preferredCategory,
                                               bool noDuplicateCategory, SaveSystemClass.CurGameSaveData saveData)
    {
        if (!preferredCategory.HasValue) return;
        if (ActiveRules.Any(r => r.category == preferredCategory.Value)) return;

        var activeIds = ActiveRules.Select(ar => ar.ruleId).ToList();
        var candidates = _allRules
                         .Where(r => r.category == preferredCategory.Value)
                         .Where(r => !ActiveRules.Contains(r))
                         .Where(r => IsCompatibleWithDB(r.ruleId, activeIds))
                         .Where(r => r.IsCompatibleWith(ActiveRules))
                         .Where(r => r.MeetsRequirements(ActiveRules))
                         .Where(r => !noDuplicateCategory || ActiveRules.All(ar => ar.category != r.category))
                         .ToList();
        if (candidates.Count <= 0) return;

        var selected = PickWeightedRule(candidates, act, isBoss);
        if (selected == null) return;

        ActiveRules.Add(selected);
        saveData?.ActiveRuleIds?.Add(selected.ruleId);
    }

    private static bool ContainsAnyDestinyKeyword(string source, params string[] keywords)
    {
        if (string.IsNullOrWhiteSpace(source) || keywords == null || keywords.Length == 0)
            return false;

        for (var i = 0; i < keywords.Length; i++)
        {
            var key = keywords[i];
            if (string.IsNullOrWhiteSpace(key)) continue;
            if (source.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    private bool IsCompatibleWithDB(string ruleId, List<string> activeIds)
    {
        foreach (var conflict in _dbConflicts)
        {
            if (conflict.f_RuleID_A == ruleId && activeIds.Contains(conflict.f_RuleID_B)) return false;
            if (conflict.f_RuleID_B == ruleId && activeIds.Contains(conflict.f_RuleID_A)) return false;
        }

        return true;
    }

    public void RestoreRulesFromSave()
    {
        ActiveRules.Clear();
        var activeIds = DataStream.I.CurGameSaveData.ActiveRuleIds;
        foreach (var id in activeIds)
        {
            var rule = _allRules.FirstOrDefault(r => r.ruleId == id);
            if (rule != null) ActiveRules.Add(rule);
        }
    }

    private RuleModifierSO PickWeightedRule(List<RuleModifierSO> pool, int act, bool isBoss)
    {
        if (pool.Count == 0) return null;

        var totalWeight = pool.Sum(r => GetWeight(r, act, isBoss));
        if (totalWeight <= 0) return pool[Random.Range(0, pool.Count)];

        var randomPoint = Random.Range(0, totalWeight);
        var currentSum  = 0;
        foreach (var rule in pool)
        {
            currentSum += GetWeight(rule, act, isBoss);
            if (randomPoint < currentSum) return rule;
        }

        return pool[0];
    }

    private int GetWeight(RuleModifierSO rule, int act, bool isBoss)
    {
        var multiplier = 1.0f;

        if (_dbChapterWeights.TryGetValue(act, out var chapterWeight))
            switch (rule.category)
            {
                case RuleCategory.Base:
                    multiplier = chapterWeight.f_CoreWeight / 100f;
                    break;
                case RuleCategory.Process:
                    multiplier = chapterWeight.f_FlowWeight / 100f;
                    break;
                case RuleCategory.Information:
                    multiplier = chapterWeight.f_InfoWeight / 100f;
                    break;
                case RuleCategory.Dice:
                    multiplier = chapterWeight.f_DiceWeight / 100f;
                    break;
                case RuleCategory.BuffDebuff:
                    multiplier = chapterWeight.f_BettingWeight / 100f;
                    break;
            }

        var baseWeight = 0;
        if (_dbRules.TryGetValue(rule.ruleId, out var dbRule))
        {
            baseWeight = dbRule.f_Weight;
        }
        else
        {
            if (isBoss)
                baseWeight = rule.bossWeight;
            else
                switch (act)
                {
                    case 1:
                        baseWeight = rule.act1Weight;
                        break;
                    case 2:
                        baseWeight = rule.act2Weight;
                        break;
                    case 3:
                        baseWeight = rule.act3Weight;
                        break;
                    default:
                        baseWeight = rule.act1Weight;
                        break;
                }
        }

        return Mathf.RoundToInt(baseWeight * multiplier);
    }

    public RuleModifierData GetDBRuleData(string ruleId)
    {
        _dbRules.TryGetValue(ruleId, out var data);
        return data;
    }

    public bool HasRule(string ruleId)
    {
        return ActiveRules.Any(r => r.ruleId == ruleId);
    }

    public RuleModifierSO GetRule(string ruleId)
    {
        return ActiveRules.FirstOrDefault(r => r.ruleId == ruleId);
    }

    public float GetFloatParam(string ruleId, string paramKey, float defaultValue = 0f)
    {
        var rule = GetRule(ruleId);
        if (rule == null) return defaultValue;
        var param = rule.effectParams.FirstOrDefault(p => p.paramKey == paramKey);
        return param != null ? param.floatValue : defaultValue;
    }

    public string GetStringParam(string ruleId, string paramKey, string defaultValue = "")
    {
        var rule = GetRule(ruleId);
        if (rule == null) return defaultValue;
        var param = rule.effectParams.FirstOrDefault(p => p.paramKey == paramKey);
        return param != null ? param.stringValue : defaultValue;
    }
}
