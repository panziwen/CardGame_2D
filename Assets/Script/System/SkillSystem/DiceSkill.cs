using UnityEngine;

public class DiceSkill : Skill
{
    protected override void Init()
    {
        base.Init();
        EventCenter.OnDicePlayed.AddListener(Effect);
        EventCenter.OnDicePlayedEnd.AddListener(UnLoad);
        DiceInit();
    }

    protected sealed override void Effect()
    {
        base.Effect();
        DiceEffect();
        EventCenter.OnDicePlayedEnd.Invoke();
    }

    protected sealed override void UnLoad()
    {
        base.UnLoad();
        DiceUnload();
    }


    protected virtual void DiceInit()
    {
        Debug.Log("骰子技能初始化");
    }

    protected virtual void DiceEffect()
    {
        Debug.Log("骰子技能触发");
        Debug.Log($"{Owner.Attribute.CharacterName}触发骰子技能{SkillName}");
    }

    protected virtual void DiceUnload()
    {
        Debug.Log("骰子技能效果卸载");
    }
}