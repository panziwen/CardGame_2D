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
        Debug.Log($"Dice skill init: {SkillName}");
    }

    protected virtual void DiceEffect()
    {
        Debug.Log($"{Owner?.Attribute?.CharacterName} triggered dice skill: {SkillName}");
    }

    protected virtual void DiceUnload()
    {
        Debug.Log($"Dice skill unloaded: {SkillName}");
    }
}

