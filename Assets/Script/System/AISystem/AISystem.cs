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

    public void AIBet(CharacterPackage self)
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