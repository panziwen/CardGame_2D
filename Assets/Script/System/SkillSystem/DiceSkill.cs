using UnityEngine;

public class DiceSkill : Skill
{
    protected override void OnInit()
    {
        DiceInit();
    }

    protected sealed override void OnEffect()
    {
        DiceEffect();
    }

    protected override void OnUnload()
    {
        DiceUnload();
    }

    protected virtual void DiceInit()
    {
        Debug.Log($"骰子技能初始化: {SkillName}");
    }

    protected virtual void DiceEffect()
    {
        Debug.Log($"{Owner?.Attribute?.CharacterName} 触发骰子技能: {SkillName}");
    }

    protected virtual void DiceUnload()
    {
        Debug.Log($"骰子技能卸载: {SkillName}");
    }
}
