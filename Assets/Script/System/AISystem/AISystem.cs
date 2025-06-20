using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using UnityEngine;

//     NPC AI 控制系统：用于处理敌方（NPC）在不同阶段的行为决策与执行
public class AISystem : BaseSystem
{
    private readonly EventCenter   _eventCenter;
    private readonly TableSystem   _tableSystem;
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
        // 验证桌面是否有效
        if (!_tableSystem.Table) return;

        var        toCall = _bettingSystem.MinBet;
        var        toRise = _bettingSystem.MinRaise;
        float      handStrength;
        ActionType selfAction;

        // 处理特殊情况：对手已弃牌或全下
        if (self.Enemy.HasFolded || self.Enemy.IsAllIn)
        {
            HandleSpecialCase(self, toCall, toRise);
            return;
        }

        // 常规情况下的AI决策
        handStrength = EvaluateHandStrength(self);    // 评估牌力 (0.0 ~ 1.0)
        selfAction   = Intention(self, handStrength); // 根据牌力确定意图
        SetAction(self, toCall, toRise, selfAction);  // 执行决定的行动

        // 轮换行动
        if (_bettingSystem.CurGameData.NextState)
            _eventCenter.ChangeGameState.Invoke();
        else
            _eventCenter.RotateAction.Invoke();
    }

    public void AIDice(CharacterPackage self)
    {
        //node 逻辑待完善 还没想好谁先用.
        //以及后续内容.
        if (self == null || self.HasUsedDice)
        {
            Debug.LogWarning("AI尝试掷骰子，但已掷过或角色无效。");
            return;
        }

        if (!Use(self)) return;
        var dice = self.UseDice();
        if (dice != null)
        {
            _tableSystem.AddUsedDice(new List<DicePackage> { dice });
            _tableSystem.CreateDiceOBJ(dice);
            Debug.Log($"当前公共骰子剩余数量{_tableSystem.PublicDiceCells.Count}\n当前用过的骰子池数量{_tableSystem.UsedDiceCells.Count}");
        }
    }


    #region 下注AI逻辑

    /// <summary>
    ///     处理对手已弃牌或全下的特殊情况
    /// </summary>
    private void HandleSpecialCase(CharacterPackage self, int toCall, int toRise)
    {
        // 如果已经采取行动则不需要再决策
        if (!self.HasActed)
        {
            if (self.Enemy.HasFolded)
            {
                // 对手弃牌，直接获胜
                self.HasActed = true;
                Debug.Log($"{self.CharacterName} 自动获胜 - 对手已弃牌");
            }
            else if (self.Enemy.IsAllIn)
            {
                // 对手全下，需要决定是否跟注
                var handStrength = EvaluateHandStrength(self);
                var selfAction   = Intention(self, handStrength);
                SetAction(self, toCall, toRise, selfAction);
            }
        }

        // 触发下一个游戏状态
        _eventCenter.ChangeGameState.Invoke();
    }

    private void SetAction(CharacterPackage self, int call, int raise, ActionType action)
    {
        switch (action)
        {
            case ActionType.Check:
                _bettingSystem.Check(self);
                break;
            case ActionType.Call:
                _bettingSystem.Call(self, call);
                break;
            case ActionType.Raise:
                _bettingSystem.Raise(self, call + raise);
                break;
            case ActionType.Fold:
                _bettingSystem.Fold(self);
                break;
            case ActionType.AllIn:
                _bettingSystem.AllIn(self);
                break;
            case ActionType.None:
            default:
                Debug.LogError("无操作,有BUG");
                break;
        }
    }

    private float EvaluateHandStrength(CharacterPackage self)
    {
        // 结合手牌和公共牌
        var allCards = new List<CardPackage>();
        allCards.AddRange(self.HandCards);
        allCards.AddRange(_tableSystem.PublicCardCells);
        // 初始化手牌强度
        var handStrength = 0.0f;
        var totalCards   = allCards.Count;

        // 根据不同阶段采用不同的评估策略
        handStrength = totalCards <= 2
                           ? EvaluatePreFlop(allCards)
                           : EvaluatePostFlop(allCards);
        return handStrength;
    }

    // 翻牌前评估（只有两张手牌时）
    private float EvaluatePreFlop(List<CardPackage> cards)
    {
        if (cards.Count < 2) return 0.1f;

        // 获取两张手牌
        var card1    = cards[0].NumberInt;
        var card2    = cards[1].NumberInt;
        var suit1    = cards[0].Suit;
        var suit2    = cards[1].Suit;
        var isSuited = suit1 == suit2 && suit1 != Suits.None;

        // 将牌面值从小到大排序
        if (card1 > card2) (card1, card2) = (card2, card1);

        // 特定强牌型评分
        // 1. 高对：AA、KK、QQ、JJ
        if (card1 == card2) // 对子
        {
            if (card1 >= 11) return 0.9f; // AA, KK, QQ, JJ
            if (card1 >= 8) return 0.75f; // TT, 99, 88
            return 0.6f;                  // 小对
        }

        // 2. 高牌组合：AK, AQ, AJ, KQ
        if (card2 >= 11) // 有A、K、Q
        {
            if (card1 >= 10) // AK, AQ, AJ, KQ, KJ, QJ
                return isSuited ? 0.8f : 0.7f;

            if (card1 >= 8) // AT, A9, A8, KT, K9, K8
                return isSuited ? 0.7f : 0.6f;

            // Ax, Kx
            return isSuited ? 0.6f : 0.5f;
        }

        // 3. 中等连牌
        if (card2 - card1 <= 2 && card1 >= 8) // T9, 98, JT, etc.
            return isSuited ? 0.65f : 0.55f;

        // 4. 小连牌或间隔牌
        if (card2 - card1 <= 3) return isSuited ? 0.5f : 0.4f;

        // 5. 其他情况
        return isSuited ? 0.4f : 0.3f;
    }

    // 翻牌后评估（有公共牌时）
    private float EvaluatePostFlop(List<CardPackage> allCards)
    {
        // 计算当前持有的牌型和潜在牌型
        var handStrength = 0.5f; // 基础得分

        // 统计同花、顺子可能性
        var hasPair         = false;
        var hasTrips        = false;
        var hasStraightDraw = false;
        var hasFlushDraw    = false;

        // 1. 计算同数值牌的数量
        var valueCount = new Dictionary<int, int>();
        foreach (var card in allCards)
        {
            if (!valueCount.ContainsKey(card.NumberInt)) valueCount[card.NumberInt] = 0;

            valueCount[card.NumberInt]++;
        }

        // 检查对子、三条、四条
        var pairCount = 0;
        foreach (var count in valueCount.Values)
        {
            if (count == 2) pairCount++;
            if (count == 3) hasTrips = true;
            if (count == 4) return 0.95f; // 四条，非常强
        }

        hasPair = pairCount > 0;

        // 2. 计算同花可能性
        var suitCount = new Dictionary<Suits, int>();
        foreach (var card in allCards)
        {
            if (card.Suit == Suits.None) continue;
            if (!suitCount.ContainsKey(card.Suit)) suitCount[card.Suit] = 0;

            suitCount[card.Suit]++;
        }

        // 检查同花或同花听牌
        foreach (var count in suitCount.Values)
        {
            if (count >= 5) return 0.9f;         // 同花
            if (count == 4) hasFlushDraw = true; // 差一张同花
        }

        // 3. 检查顺子可能性（简化版）
        var sortedValues = allCards.Select(c => c.NumberInt).Distinct().OrderBy(v => v).ToList();

        // 检查是否有顺子
        for (var i = 0; i <= sortedValues.Count - 5; i++)
            if (sortedValues[i + 4] - sortedValues[i] == 4) // 连续5张
                return 0.85f;                               // 顺子

        // 检查顺子听牌（简化，只检查是否有4张连续）
        for (var i = 0; i <= sortedValues.Count - 4; i++)
            if (sortedValues[i + 3] - sortedValues[i] == 3) // 连续4张
            {
                hasStraightDraw = true;
                break;
            }

        // 4. 组合牌型评分
        if (hasTrips && hasPair) return 0.88f; // 葫芦
        if (hasTrips) return 0.8f;             // 三条
        if (pairCount >= 2) return 0.75f;      // 两对
        if (hasPair) return 0.6f;              // 一对

        // 5. 听牌情况评分
        if (hasFlushDraw && hasStraightDraw) return 0.7f; // 同花顺听牌
        if (hasFlushDraw) return 0.65f;                   // 同花听牌
        if (hasStraightDraw) return 0.6f;                 // 顺子听牌

        // 6. 高牌情况
        if (sortedValues.Max() >= 13) return 0.45f; // 有A或K的高牌
        if (sortedValues.Max() >= 10) return 0.4f;  // 有J或Q的高牌

        // 7. 弱牌
        return 0.3f;
    }

    private ActionType Intention(CharacterPackage self, float intention)
    {
        // intention值范围应该在0.0到1.0之间，代表AI行动的激进程度
        // 值越高表示越激进，越倾向于加注或跟注
        // 值越低表示越保守，越倾向于弃牌或过牌
        return intention switch
        {
            < 0.3f  => _bettingSystem.MinBet > 0 ? ActionType.Fold : ActionType.Check,
            < 0.5f  => _bettingSystem.MinBet == 0 ? ActionType.Check : ActionType.Call,
            < 0.8f  => ActionType.Call,
            < 0.95f => ActionType.Raise,
            _       => ActionType.AllIn
        };
    }

    #endregion

    #region 使用骰子AI逻辑

    private bool Use(CharacterPackage self)
    {
        // 简单AI逻辑：如果有骰子可用，则掷骰子
        if (self.DiceCount > 0)
        {
            Debug.Log($"{self.CharacterName} AI自动掷骰子。");
            // 根据手牌强度决定是否使用骰子
            var handStrength = EvaluateHandStrength(self);
            // 例如：手牌强度小于0.5时尝试使用骰子
            if (handStrength < 0.5f)
            {
                Debug.Log($"{self.CharacterName} 由于手牌较弱，AI决定使用骰子。");
                // 这里可以添加骰子使用逻辑
                return true;
            }

            Debug.Log($"{self.CharacterName} 牌力较强，AI选择不使用骰子。");
            return false;
        }

        Debug.Log($"{self.CharacterName} 没有可用的骰子。");
        return false;
    }

    #endregion

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}