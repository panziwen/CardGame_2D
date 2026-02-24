using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class RuleCardUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descText;
    [SerializeField] private TMP_Text categoryText;
    [SerializeField] private Image stabilityImage; // 可以用星级图片表示
    [SerializeField] private TMP_Text stabilityText;

    public void SetData(RuleModifierSO rule)
    {
        if (rule == null) return;
        
        string rName = rule.ruleName;
        string rDesc = rule.ruleDescription;
        string rCat = rule.category.ToString();
        int rStar = (int)rule.stability;

        // 优先从 DB 获取最新配置
        if (RuleModifierManager.I != null)
        {
            var dbData = RuleModifierManager.I.GetDBRuleData(rule.ruleId);
            if (dbData != null)
            {
                if (!string.IsNullOrEmpty(dbData.f_RuleName)) rName = dbData.f_RuleName;
                if (!string.IsNullOrEmpty(dbData.f_Description)) rDesc = dbData.f_Description;
                if (!string.IsNullOrEmpty(dbData.f_Category)) rCat = dbData.f_Category;
                rStar = dbData.f_Star;
            }
        }

        if (nameText) nameText.text = rName;
        if (descText) descText.text = rDesc;
        if (categoryText) categoryText.text = rCat;
        
        if (stabilityText) stabilityText.text = $"Stability: {rStar}/5";
        
        // 根据稳定性改变颜色
        if (stabilityImage)
        {
            Color c = Color.white;
            switch (rStar)
            {
                case 1: c = Color.red; break;
                case 2: c = new Color(1f, 0.5f, 0f); break; // Orange
                case 3: c = Color.yellow; break;
                case 4: c = Color.cyan; break;
                case 5: c = Color.green; break;
                default: c = Color.white; break;
            }
            stabilityImage.color = c;
        }
    }
}
