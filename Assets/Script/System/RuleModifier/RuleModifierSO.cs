using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewRuleModifier", menuName = "RuleModifier/Rule", order = 1)]
public class RuleModifierSO : CusScriptableObject
{
    [Header("Basic Info")] public string ruleId;

    public string ruleName;

    [TextArea] public string ruleDescription;

    public RuleCategory  category;
    public RuleStability stability = RuleStability.Stable3;

    [Header("Constraints")] public List<string> exclusiveRuleIds = new();

    public List<string> requiredRuleIds = new();

    [Header("Spawn Weights (0-100)")] public int act1Weight = 10;

    public int act2Weight = 25;
    public int act3Weight = 50;
    public int bossWeight = 100;

    [Header("Effect Data")] public List<RuleEffectParam> effectParams = new();

    public bool IsCompatibleWith(List<RuleModifierSO> currentRules)
    {
        foreach (var rule in currentRules)
        {
            if (exclusiveRuleIds.Contains(rule.ruleId)) return false;
            if (rule.exclusiveRuleIds.Contains(ruleId)) return false;
        }

        return true;
    }

    public bool MeetsRequirements(List<RuleModifierSO> currentRules)
    {
        if (requiredRuleIds.Count == 0) return true;

        var currentIds = new HashSet<string>();
        foreach (var r in currentRules) currentIds.Add(r.ruleId);

        foreach (var req in requiredRuleIds)
            if (!currentIds.Contains(req))
                return false;
        return true;
    }
}

[Serializable]
public class RuleEffectParam
{
    public string paramKey;
    public float  floatValue;
    public string stringValue;
}
