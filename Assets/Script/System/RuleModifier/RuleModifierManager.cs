using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RuleModifierManager : MonoBehaviour
{
    public static RuleModifierManager I { get; private set; }

    private List<RuleModifierSO> _allRules = new List<RuleModifierSO>();
    private List<RuleModifierSO> _activeRules = new List<RuleModifierSO>();

    public List<RuleModifierSO> ActiveRules => _activeRules;

    private void Awake()
    {
        if (I == null)
        {
            I = this;
            DontDestroyOnLoad(gameObject);
            LoadAllRules();
        }
        else
        {
            Destroy(gameObject);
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

        _activeRules.Clear();
        var saveData = DataStream.I.CurGameSaveData;
        saveData.ActiveRuleIds.Clear();

        // 1. 抽取基础规则 (Base Category) - 必须有1条
        var basePool = _allRules.Where(r => r.category == RuleCategory.Base).ToList();
        var selectedBase = PickWeightedRule(basePool, act, isBoss);
        if (selectedBase != null)
        {
            _activeRules.Add(selectedBase);
            saveData.ActiveRuleIds.Add(selectedBase.ruleId);
        }

        // 2. 抽取附加规则 (0-2条)
        int extraCount = Random.Range(0, 3);
        if (isBoss) extraCount = 2; // Boss关固定2条附加规则 (按设计文档推测)

        var otherPool = _allRules.Where(r => r.category != RuleCategory.Base).ToList();
        
        for (int i = 0; i < extraCount; i++)
        {
            var candidates = otherPool
                .Where(r => !_activeRules.Contains(r))
                .Where(r => r.IsCompatibleWith(_activeRules))
                .Where(r => r.MeetsRequirements(_activeRules))
                .Where(r => _activeRules.All(ar => ar.category != r.category)) // 类别不可重复
                .ToList();

            if (candidates.Count == 0) break;

            var selectedExtra = PickWeightedRule(candidates, act, isBoss);
            if (selectedExtra != null)
            {
                _activeRules.Add(selectedExtra);
                saveData.ActiveRuleIds.Add(selectedExtra.ruleId);
            }
        }

        Debug.Log($"[RuleModifierManager] Generated {_activeRules.Count} rules: " + 
                  string.Join(", ", _activeRules.Select(r => r.ruleName)));
        
        DataStream.MarkSaveDirty();
        
        // 发送事件通知UI或其他系统
        if (DataStream.I.EventCenter != null)
        {
            DataStream.I.EventCenter.RulesChanged.Invoke();
        }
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
        if (isBoss) return rule.bossWeight;
        switch (act)
        {
            case 1: return rule.act1Weight;
            case 2: return rule.act2Weight;
            case 3: return rule.act3Weight;
            default: return rule.act1Weight;
        }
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
