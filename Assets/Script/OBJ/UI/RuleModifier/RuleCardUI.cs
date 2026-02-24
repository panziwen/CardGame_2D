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
        
        if (nameText) nameText.text = rule.ruleName;
        if (descText) descText.text = rule.ruleDescription;
        if (categoryText) categoryText.text = rule.category.ToString();
        
        if (stabilityText) stabilityText.text = $"Stability: {(int)rule.stability}/5";
        
        // 可根据稳定性改变颜色
        if (stabilityImage)
        {
            Color c = Color.white;
            switch (rule.stability)
            {
                case RuleStability.Stable1: c = Color.red; break;
                case RuleStability.Stable2: c = new Color(1f, 0.5f, 0f); break; // Orange
                case RuleStability.Stable3: c = Color.yellow; break;
                case RuleStability.Stable4: c = Color.cyan; break;
                case RuleStability.Stable5: c = Color.green; break;
            }
            stabilityImage.color = c;
        }
    }
}
