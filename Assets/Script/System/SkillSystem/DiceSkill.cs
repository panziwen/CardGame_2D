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
        RuntimeLog.Debug($"Dice skill init: {SkillName}");
    }

    protected virtual void DiceEffect()
    {
        RuntimeLog.Debug($"{Owner?.Attribute?.CharacterName} triggered dice skill: {SkillName}");
    }

    protected virtual void DiceUnload()
    {
        RuntimeLog.Debug($"Dice skill unloaded: {SkillName}");
    }
}
