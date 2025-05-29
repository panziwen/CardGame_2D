using UnityEngine;

/// <summary>
/// NPC AI 控制系统：用于处理敌方（NPC）在不同阶段的行为决策与执行
/// </summary>
public class AISystem : BaseSystem
{
    private readonly TableSystem   _tableSystem;
    private readonly EventCenter   _eventCenter;
    private          BettingSystem _bettingSystem;

    public AISystem(TableSystem tableSystem, EventCenter eventCenter)
    {
        _tableSystem = tableSystem;
        _eventCenter = eventCenter;
    }

    public void Init(BettingSystem bettingSystem)
    {
        _bettingSystem = bettingSystem;
    }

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
    // }if (_tableSystem.Table == null) return;
    public void AIBet(CharacterPackage self, CharacterPackage enemy)
    {
        if (_tableSystem.Table == null) return;

        int currentHighestBet = _bettingSystem.CurrentBet;
        int aiCurrentBet      = self.CurrentBet;
        int toCall            = currentHighestBet - aiCurrentBet;

        // 简易牌力评分（可换成真实手牌评分函数）
        float handStrength = EvaluateHandStrength(self); // 0.0 ~ 1.0

        // 简单策略：
        if (handStrength < 0.3f)
        {
            if (toCall == 0)
            {
                _bettingSystem.Check(self);
                Debug.Log($"{self.CharacterName} 选择 Check");
            }
            else
            {
                _bettingSystem.Fold(self);
                Debug.Log($"{self.CharacterName} 选择 Fold");
            }
        }
        else if (handStrength < 0.6f)
        {
            if (toCall <= self.Chips * 0.1f)
            {
                _bettingSystem.Call(self, toCall);
                Debug.Log($"{self.CharacterName} 选择 Call {toCall}");
            }
            else
            {
                _bettingSystem.Fold(self);
                Debug.Log($"{self.CharacterName} 选择 Fold（因为跟注成本太高）");
            }
        }
        else if (handStrength < 0.85f)
        {
            int raiseAmount                            = toCall + (int)(self.Chips * 0.2f);
            if (raiseAmount >= self.Chips) raiseAmount = self.Chips;
            _bettingSystem.Raise(self, raiseAmount);
            Debug.Log($"{self.CharacterName} 选择加注 Raise 到 {raiseAmount}");
        }
        else
        {
            _bettingSystem.AllIn(self);
            Debug.Log($"{self.CharacterName} 选择 All-In！");
        }

        _eventCenter.RotateAction.Invoke();
    }

    private float EvaluateHandStrength(CharacterPackage self)
    {
        // 这里返回一个假设的手牌强度值（你可以换成真实的牌力评估）
        return Random.Range(0, 1.0f); // 返回 0.0 ~ 1.0 随机值
    }

    protected override void EventListener()
    {
        throw new System.NotImplementedException();
    }
}