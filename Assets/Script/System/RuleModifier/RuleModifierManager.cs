using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RuleModifierManager : MonoBehaviour
{
    public static RuleModifierManager I { get; private set; }

    private List<RuleModifierSO> _allRules = new List<RuleModifierSO>();
    private List<RuleModifierSO> _activeRules = new List<RuleModifierSO>();

    public List<RuleModifierSO> ActiveRules => _activeRules;

    private Dictionary<string, RuleModifierData> _dbRules = new Dictionary<string, RuleModifierData>();
    private Dictionary<int, RuleGenPolicyData> _dbPolicies = new Dictionary<int, RuleGenPolicyData>();
    private Dictionary<int, RuleChapterWeightData> _dbChapterWeights = new Dictionary<int, RuleChapterWeightData>();
    private List<RuleConflictData> _dbConflicts = new List<RuleConflictData>();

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
        {
            foreach (var policy in DBTool.AllRuleGenPolicyData)
            {
                _dbPolicies[policy.f_Chapter] = policy;
            }
        }

        _dbChapterWeights.Clear();
        if (DBTool.AllRuleChapterWeightData != null)
        {
            foreach (var weight in DBTool.AllRuleChapterWeightData)
            {
                _dbChapterWeights[weight.f_Chapter] = weight;
            }
        }

        _dbConflicts.Clear();
        if (DBTool.AllRuleConflictData != null)
        {
            _dbConflicts.AddRange(DBTool.AllRuleConflictData.Where(c => c.f_Enabled));
        }
    }

    private void LoadAllRules()
    {
        // 假设规则存放在 Resources/Rules 目录下
        _allRules = Resources.LoadAll<RuleModifierSO>("Rules").ToList();
        Debug.Log($"[RuleModifierManager] Loaded {_allRules.Count} rules from Resources/Rules");

        // 尝试加载并初始化 UI
        TryInitUI();
    }


    private void TryInitUI()
    {
        if (GlobalUIManager.I == null || GlobalUIManager.I.gamePanel_InGame == null) return;

        var parent = GlobalUIManager.I.gamePanel_InGame.transform;
        var existing = parent.GetComponentInChildren<RuleDisplayPanel>(true);
        if (existing != null) return;

        // 从 Resources 加载 UI 预制体 (假设路径为 Prefabs/UI/RuleDisplayPanel)
        var prefab = Resources.Load<GameObject>("Prefabs/UI/RuleDisplayPanel");
        if (prefab != null)
        {
            var go = Instantiate(prefab, parent);
            go.name = "RuleDisplayPanel_Auto";
            Debug.Log("[RuleModifierManager] Auto-instantiated RuleDisplayPanel UI.");
        }
    }

    /// <summary>
    /// 根据当前关卡和是否是Boss关生成本局规则
    /// </summary>
    public void GenerateRules(int act, bool isBoss)
    {
        // 确保 UI 已经初始化
        TryInitUI();
        RefreshDBData(); // 确保 DB 数据最新

        _activeRules.Clear();
        var saveData = DataStream.I.CurGameSaveData;
        saveData.ActiveRuleIds.Clear();

        // 尝试从 DBPolicy 获取策略
        int chapter = act;
        RuleGenPolicyData policy = null;
        if (_dbPolicies.TryGetValue(chapter, out var p)) policy = p;
        else policy = _dbPolicies.Values.OrderBy(x => x.f_Chapter).LastOrDefault();

        int coreCount = policy != null ? policy.f_CoreCount : 1;
        int extraMin = policy != null ? policy.f_ExtraMin : 0;
        int extraMax = policy != null ? policy.f_ExtraMax : 2;
        bool noDuplicateCategory = policy == null || policy.f_NoDuplicateCategory == 1;
        if (isBoss) { extraMin = 2; extraMax = 2; }

        // 1. 抽取基础规则 (Base Category)
        var basePool = _allRules.Where(r => r.category == RuleCategory.Base).ToList();
        
        for (int i = 0; i < coreCount; i++)
        {
            var candidates = basePool.Where(r => !_activeRules.Contains(r)).ToList();
            var selectedBase = PickWeightedRule(candidates, act, isBoss);
            if (selectedBase != null)
            {
                _activeRules.Add(selectedBase);
                saveData.ActiveRuleIds.Add(selectedBase.ruleId);
            }
        }

        // 2. 抽取附加规则
        int extraCount = Random.Range(extraMin, extraMax + 1);
        var otherPool = _allRules.Where(r => r.category != RuleCategory.Base).ToList();
        
        for (int i = 0; i < extraCount; i++)
        {
            var candidates = otherPool
                .Where(r => !_activeRules.Contains(r))
                .Where(r => IsCompatibleWithDB(r.ruleId, _activeRules.Select(ar => ar.ruleId).ToList()))
                .Where(r => r.IsCompatibleWith(_activeRules))
                .Where(r => r.MeetsRequirements(_activeRules))
                .Where(r => !noDuplicateCategory || _activeRules.All(ar => ar.category != r.category))
                .ToList();

            if (candidates.Count == 0) break;

            var selectedExtra = PickWeightedRule(candidates, act, isBoss);
            if (selectedExtra != null)
            {
                _activeRules.Add(selectedExtra);
                saveData.ActiveRuleIds.Add(selectedExtra.ruleId);
            }
        }

        string report = string.Join(", ", _activeRules.Select(r => 
        {
            var dbData = GetDBRuleData(r.ruleId);
            return dbData != null ? $"{dbData.f_RuleName}(DB)" : $"{r.ruleName}(SO)";
        }));
        Debug.Log($"[RuleModifierManager] Act {act} (Boss:{isBoss}) Generated {_activeRules.Count} rules: {report}");
        
        DataStream.MarkSaveDirty();
        
        // 发送事件通知UI或其他系统
        if (DataStream.I.EventCenter != null)
        {
            DataStream.I.EventCenter.RulesChanged.Invoke();
        }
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
        _activeRules.Clear();
        var activeIds = DataStream.I.CurGameSaveData.ActiveRuleIds;
        foreach (var id in activeIds)
        {
            var rule = _allRules.FirstOrDefault(r => r.ruleId == id);
            if (rule != null) _activeRules.Add(rule);
        }
    }

    private RuleModifierSO PickWeightedRule(List<RuleModifierSO> pool, int act, bool isBoss)
    {
        if (pool.Count == 0) return null;

        int totalWeight = pool.Sum(r => GetWeight(r, act, isBoss));
        if (totalWeight <= 0) return pool[Random.Range(0, pool.Count)];

        int randomPoint = Random.Range(0, totalWeight);
        int currentSum = 0;
        foreach (var rule in pool)
        {
            currentSum += GetWeight(rule, act, isBoss);
            if (randomPoint < currentSum) return rule;
        }

        return pool[0];
    }

    private int GetWeight(RuleModifierSO rule, int act, bool isBoss)
    {
        float multiplier = 1.0f;
        
        // 应用章节类别权重
        if (_dbChapterWeights.TryGetValue(act, out var chapterWeight))
        {
            switch (rule.category)
            {
                case RuleCategory.Base: multiplier = chapterWeight.f_CoreWeight / 100f; break;
                case RuleCategory.Process: multiplier = chapterWeight.f_FlowWeight / 100f; break;
                case RuleCategory.Information: multiplier = chapterWeight.f_InfoWeight / 100f; break;
                case RuleCategory.Dice: multiplier = chapterWeight.f_DiceWeight / 100f; break;
                case RuleCategory.BuffDebuff: multiplier = chapterWeight.f_BettingWeight / 100f; break; // 表中列名为BettingWeight，对应增益/下注类
            }
        }

        int baseWeight = 0;
        // 优先检查 DB 中是否有该规则的具体权重定义
        if (_dbRules.TryGetValue(rule.ruleId, out var dbRule))
        {
            baseWeight = dbRule.f_Weight;
        }
        else
        {
            if (isBoss) baseWeight = rule.bossWeight;
            else
            {
                switch (act)
                {
                    case 1: baseWeight = rule.act1Weight; break;
                    case 2: baseWeight = rule.act2Weight; break;
                    case 3: baseWeight = rule.act3Weight; break;
                    default: baseWeight = rule.act1Weight; break;
                }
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
        return _activeRules.Any(r => r.ruleId == ruleId);
    }
    
    public RuleModifierSO GetRule(string ruleId)
    {
        return _activeRules.FirstOrDefault(r => r.ruleId == ruleId);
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
