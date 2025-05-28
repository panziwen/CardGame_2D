using UnityEngine;

/// <summary>
/// NPC AI 控制系统：用于处理敌方（NPC）在不同阶段的行为决策与执行
/// </summary>
public class AISystem : BaseSystem
{
    // // 当前是否已经完成操作（用于流程判断）
    // public bool HasActed { get; private set; } = false;
    //
    // /// <summary>
    // /// AI 决策类型枚举
    // /// </summary>
    // public enum AIDecision
    // {
    //     Fold, // 弃牌
    //     Call, // 跟注
    //     Raise, // 加注
    //     Check // 过牌
    // }
    //
    // /// <summary>
    // /// 根据当前游戏阶段决定 NPC 的行为
    // /// </summary>
    // public AIDecision DecideAction(GameState state)
    // {
    //     int roll = Random.Range(0, 100);
    //
    //     switch (state)
    //     {
    //         case GameState.PreFlop:
    //             if (roll < 20) return AIDecision.Fold;
    //             if (roll < 60) return AIDecision.Call;
    //             if (roll < 90) return AIDecision.Check;
    //             return AIDecision.Raise;
    //
    //         case GameState.Flop:
    //         case GameState.Turn:
    //         case GameState.River:
    //             if (roll < 10) return AIDecision.Fold;
    //             if (roll < 70) return AIDecision.Call;
    //             return AIDecision.Check;
    //
    //         default:
    //             return AIDecision.Check;
    //     }
    // }
    //
    // /// <summary>
    // /// 执行 NPC 行动
    // /// </summary>
    // public void DoAction(GameState currentState)
    // {
    //     AIDecision decision = DecideAction(currentState);
    //
    //     switch (decision)
    //     {
    //         case AIDecision.Fold:
    //             Debug.Log("[AI] 决定弃牌");
    //             GM.Actor.Enemy.Fold(); // 示例方法：你需要在 Enemy 类中实现
    //             break;
    //
    //         case AIDecision.Call:
    //             Debug.Log("[AI] 决定跟注");
    //             GM.Actor.Enemy.Call(); // 示例方法：你需要在 Enemy 类中实现
    //             break;
    //
    //         case AIDecision.Raise:
    //             Debug.Log("[AI] 决定加注");
    //             GM.Actor.Enemy.Raise(10); // 示例方法，加注金额可调
    //             break;
    //
    //         case AIDecision.Check:
    //             Debug.Log("[AI] 决定检查");
    //             GM.Actor.Enemy.Check(); // 示例方法
    //             break;
    //     }
    //
    //     HasActed = true;
    // }
    //
    // /// <summary>
    // /// 每回合开始前重置 AI 的行为状态
    // /// </summary>
    // public void ResetAction()
    // {
    //     HasActed = false;
    // }

    private PlayerAction GetActionFor(CharacterPackage actor, CharacterPackage other)
    {
        // 若未下注和当前最高注持平，可选择check，否则只能call/raise/fold
        if (actor.IsPlayer)
        {
            // 这里可以接UI，根据UI玩家点击选择动作
            // 但本示例自动化：补齐时优先call（可根据需求自定义）
            int diff = _currentBet - actor.CurrentBet;
            if (diff == 0) return PlayerAction.Check;
            if (actor.Chips > diff) return PlayerAction.Call;
            else return PlayerAction.Fold;
        }
        else
        {
            // 简易NPC逻辑：优先call，有20%概率raise，有小概率fold
            int diff = _currentBet - actor.CurrentBet;
            if (diff                     == 0) return PlayerAction.Check;
            if (UnityEngine.Random.value < 0.1f) return PlayerAction.Fold;
            if (UnityEngine.Random.value < 0.2f && actor.Chips > diff + _bigBlind) return PlayerAction.Raise;
            return PlayerAction.Call;
        }
    }
}