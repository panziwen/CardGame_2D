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
    }

    protected virtual void DiceEffect()
    {
    }

    protected virtual void DiceUnload()
    {
    }
}