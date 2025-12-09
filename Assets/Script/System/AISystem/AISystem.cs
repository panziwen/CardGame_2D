using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//     NPC AI 控制系统：用于处理敌方（NPC）在不同阶段的行为决策与执行
public class AISystem : BaseSystem
{
    public void Init()
    {
        EventListener();
    }

    // private BettingSystem _bettingSystem;
    private void AIBet(Character self)
    {
        // 验证桌面是否有效

        var toCall = DataStream.I.CurGameSaveData.LastBet;
        var toRise = DataStream.I.CurGameSaveData.MinBet;

        // 处理特殊情况：对手已弃牌或全下
        if (self.Enemy.ActionType == ActionType.Fold || self.Enemy.ActionType == ActionType.AllIn)
        {
            HandleSpecialCase(self, toCall, toRise);
            return;
        }

        // 常规情况下的AI决策
        var handStrength = EvaluateHandStrength(self); // 评估牌力 (0.0 ~ 1.0)
        //node 这里需要给AI添加一个思考时间模拟操作
        var selfAction = Intention(self, handStrength); // 根据牌力确定意图
        SetAction(self, toCall, toRise, selfAction);    // 执行决定的行动

        // 轮换行动
        if (DataStream.I.NextState)
            DataStream.I.EventCenter.OnPhaseCompleted.Invoke();
        else
            DataStream.I.EventCenter.RotateAction.Invoke();
    }

    private void AIUseDice(Character character)
    {
        //node 这里测试用AI系统,并且这里不能随机 如果是AI得考虑多方面
        var useDice = false;

        //node 逻辑待完善 还没想好谁先用.
        // 以及后续内容.
        if (character == null || character.HasUsedDice)
        {
            Debug.LogWarning("AI尝试掷骰子，但已掷过或角色无效。");
        }
        else if (!Use(character))
        {
        }
        else
        {
            useDice = true;
        }

        if (useDice)
        {
            var dice = character.Attribute.dicePackger.RandomList().FirstOrDefault();
            Debug.Log($"{character.Attribute.CharacterName}正在使用骰子");
            if (dice != null)
            {
                DataStream.I.RemoveCharacterDice(character.IsPlayer, dice);
                character.Attribute.dicePackger.Remove(dice);
                dice.InitDice(character);
                GlobalEventCenter.TableGetUsedDice.Invoke(new List<DiceAttribute> { dice });
            }
        }
    }

    #region 使用骰子AI逻辑

    private bool Use(Character self)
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


    #region 下注AI逻辑

    /// <summary>
    ///     处理对手已弃牌或全下的特殊情况
    /// </summary>
    private void HandleSpecialCase(Character self, int toCall, int toRise)
    {
        // 如果已经采取行动则不需要再决策
        if (!self.HasActed)
        {
            if (self.Enemy.ActionType == ActionType.Fold)
            {
                // 对手弃牌，直接获胜
                self.HasActed = true;
                Debug.Log($"{self.CharacterName} 自动获胜 - 对手已弃牌");
            }
            else if (self.Enemy.ActionType == ActionType.AllIn)
            {
                // 对手全下，需要决定是否跟注
                var handStrength = EvaluateHandStrength(self);
                var selfAction   = Intention(self, handStrength);
                SetAction(self, toCall, toRise, selfAction);
            }
        }

        // 触发下一个游戏状态
        DataStream.I.EventCenter.OnPhaseCompleted.Invoke();
    }

    private void SetAction(Character self, int call, int raise, ActionType action)
    {
        switch (action)
        {
            case ActionType.Check:
                GlobalEventCenter.BettingSystemCheck.Invoke(self);
                // _bettingSystem.Check(self);
                break;
            case ActionType.Call:
                self.WantToBet = call;
                GlobalEventCenter.BettingSystemCall.Invoke(self);
                // _bettingSystem.Call(self);
                break;
            case ActionType.Raise:
                self.WantToBet = call + raise;
                GlobalEventCenter.BettingSystemRaise.Invoke(self);
                // _bettingSystem.Raise(self);
                break;
            case ActionType.Fold:
                GlobalEventCenter.BettingSystemFold.Invoke(self);
                // _bettingSystem.Fold(self);
                break;
            case ActionType.AllIn:
                GlobalEventCenter.BettingSystemAllIn.Invoke(self);
                // _bettingSystem.AllIn(self);
                break;
            case ActionType.None:
            default:
                Debug.LogError("无操作,有BUG");
                break;
        }
    }

    private float EvaluateHandStrength(Character self)
    {
        // 结合手牌和公共牌
        var allCards = new List<SaveSystemClass.CardInHand>();
        if (self.IsPlayer)
        {
            allCards.AddRange(DataStream.I._playerSaveData.CardInHand);
        }
        else
        {
            allCards.AddRange(DataStream.I._npcSaveData.CardInHand);
        }

        allCards.AddRange(DataStream.I.CurGameSaveData.PublicCard);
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
    private float EvaluatePreFlop(List<SaveSystemClass.CardInHand> cards)
    {
        if (cards.Count < 2) return 0.1f;

        // 获取两张手牌
        var card1    = cards[0].Number;
        var card2    = cards[1].Number;
        var suit1    = cards[0].Suits;
        var suit2    = cards[1].Suits;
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
    private float EvaluatePostFlop(List<SaveSystemClass.CardInHand> allCards)
    {
        // 统计同花、顺子可能性
        var hasPair         = false;
        var hasTrips        = false;
        var hasStraightDraw = false;
        var hasFlushDraw    = false;

        // 1. 计算同数值牌的数量
        var valueCount = new Dictionary<int, int>();
        foreach (var card in allCards)
        {
            if (!valueCount.ContainsKey(card.Number)) valueCount[card.Number] = 0;

            valueCount[card.Number]++;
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
            if (card.Suits == Suits.None) continue;
            if (!suitCount.ContainsKey(card.Suits)) suitCount[card.Suits] = 0;

            suitCount[card.Suits]++;
        }

        // 检查同花或同花听牌
        foreach (var count in suitCount.Values)
        {
            if (count >= 5) return 0.9f;         // 同花
            if (count == 4) hasFlushDraw = true; // 差一张同花
        }

        // 3. 检查顺子可能性（简化版）
        var sortedValues = allCards.Select(c => c.Number).Distinct().OrderBy(v => v).ToList();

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

    private ActionType Intention(Character self, float intention)
    {
        // intention值范围应该在0.0到1.0之间，代表AI行动的激进程度
        // 值越高表示越激进，越倾向于加注或跟注
        // 值越低表示越保守，越倾向于弃牌或过牌
        return intention switch
        {
            < 0.3f  => DataStream.I.CurGameSaveData.MinBet > 0 ? ActionType.Fold : ActionType.Check,
            < 0.5f  => DataStream.I.CurGameSaveData.MinBet == 0 ? ActionType.Check : ActionType.Call,
            < 0.8f  => ActionType.Call,
            < 0.95f => ActionType.Raise,
            _       => ActionType.AllIn
        };
    }

    #endregion

    protected override void EventListener()
    {
        GlobalEventCenter.AIBet.AddListener(AIBet);
        GlobalEventCenter.AIUseDice.AddListener(AIUseDice);
    }
}