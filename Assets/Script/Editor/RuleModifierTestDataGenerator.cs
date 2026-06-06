using System.IO;
using UnityEditor;
using UnityEngine;

public class RuleModifierTestDataGenerator
{
#if UNITY_EDITOR
    [MenuItem("Tools/Generate Test Rules")]
    public static void Generate()
    {
        var path = "Assets/Resources/Rules";
        if (!Directory.Exists(path)) Directory.CreateDirectory(path);

        CreateRule("Base_Standard", "Standard Poker", "Standard poker rules apply.", RuleCategory.Base,
                   RuleStability.Stable5);
        CreateRule("Base_LowWin", "Low Hand Wins", "The lowest hand ranking wins the pot.", RuleCategory.Base,
                   RuleStability.Stable3);
        CreateRule("Base_HighCardOnly", "High Card Only", "Ignore all hand types, only the highest card counts.",
                   RuleCategory.Base,   RuleStability.Stable2);

        CreateRule("Proc_ForceBet", "Forced Action", "Every turn requires a minimum bet or fold.", RuleCategory.Process,
                   RuleStability.Stable4);
        CreateRule("Proc_NoRaise",       "No Raise Round", "Only Check, Call, or Fold allowed. No raising.",
                   RuleCategory.Process, RuleStability.Stable3);
        CreateRule("Proc_EarlyEnd",      "Early End", "Flop betting ends the round, skip Turn and River.",
                   RuleCategory.Process, RuleStability.Stable3);

        CreateRule("Info_OneOpen", "One Open", "NPC deals one hole card face-up.", RuleCategory.Information,
                   RuleStability.Stable2);
        CreateRule("Dice_Chaos", "Chaos Dice", "Dice values are randomized after each roll.", RuleCategory.Dice,
                   RuleStability.Stable1);

        var doubleGain = CreateRule("Buff_DoubleGain", "Double Gain", "Winner of the pot receives 20% bonus from bank.",
                                    RuleCategory.BuffDebuff, RuleStability.Stable4);
        doubleGain.effectParams.Add(new RuleEffectParam { paramKey = "BonusPercent", floatValue = 0.2f });

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Test Rules Generated in " + path);
    }

    private static RuleModifierSO CreateRule(string id, string name, string desc, RuleCategory cat, RuleStability stab)
    {
        var rule = ScriptableObject.CreateInstance<RuleModifierSO>();
        rule.ruleId          = id;
        rule.ruleName        = name;
        rule.ruleDescription = desc;
        rule.category        = cat;
        rule.stability       = stab;

        var fileName = $"Assets/Resources/Rules/{id}.asset";
        AssetDatabase.CreateAsset(rule, fileName);
        return rule;
    }
#endif
}
