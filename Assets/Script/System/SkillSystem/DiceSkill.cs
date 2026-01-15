using UnityEngine;

public class DiceSkill : Skill
{
    protected override void OnInit()
    {
        if (GlobalEventCenter != null)
        {
            GlobalEventCenter.OnDicePlayed.AddListener(Execute);
        }
        DiceInit();
    }

    protected sealed override void OnEffect()
    {
        DiceEffect();
        // 骰子技能通常在触发后发送结束事件
        GlobalEventCenter?.OnDicePlayedEnd.Invoke();
        // 如果是触发即卸载的技能，可以在这里调用 Unload()
        // 但有些骰子技能可能持续生效，取决于具体逻辑
    }

    protected override void OnUnload()
    {
        if (GlobalEventCenter != null)
        {
            GlobalEventCenter.OnDicePlayed.RemoveListener(Execute);
        }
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