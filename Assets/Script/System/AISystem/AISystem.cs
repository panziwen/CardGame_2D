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
        if (!TryUseJokerCard(self))
            TryUseMagicCard(self);

        // 验证桌面是否有效
        var enemy  = self.Enemy;
        var toCall = Mathf.Max(0, enemy.CurrentBet - self.Attribute.CurrentBet);

        // 处理特殊情况：对手已弃牌或全下
        if (enemy.ActionType == ActionType.Fold || enemy.ActionType == ActionType.AllIn)
        {
            if (enemy.ActionType == ActionType.Fold)
            {
                // 对手弃牌，我方直接获胜，不需要操作，但为了流程完整可以 Check
                SetAction(self, toCall, 0, ActionType.Check);
            }
            else
            {
                // 对手 All In，我方只能 Call 或 Fold
                var handStrength = EvaluateHandStrength(self);
                var action       = handStrength > 0.6f ? ActionType.Call : ActionType.Fold;
                SetAction(self, toCall, 0, action);
            }

            return;
        }

        // 常规情况下的AI决策
        var handStrengthEval = EvaluateHandStrength(self); // 评估牌力 (0.0 ~ 1.0)
        //node 这里需要给AI添加一个思考时间模拟操作
        var selfAction = GetActionByLevel(self, handStrengthEval, toCall); // 根据级别和牌力确定意图

        // 最小加注额
        var minRaise = DataStream.I.CurGameSaveData.MinRaise;

        SetAction(self, toCall, minRaise, selfAction); // 执行决定的行动
    }

    private bool TryUseJokerCard(Character self)
    {
        if (self?.Attribute == null) return false;
        if (!self.Attribute.CanUseAnyJoker()) return false;

        var useChance = self.AILevel switch
        {
            AILevel.Junior       => 0.15f,
            AILevel.Intermediate => 0.25f,
            AILevel.Senior       => 0.35f,
            AILevel.Boss         => 0.45f,
            _                    => 0.25f
        };

        if (Random.value > useChance) return false;

        if (self.Attribute.TryUseJokerCard())
        {
            Debug.Log($"{self.CharacterName} AI 在下注前使用了鬼牌");
            return true;
        }

        return false;
    }

    private bool TryUseMagicCard(Character self)
    {
        if (self?.Attribute == null) return false;
        if (!self.Attribute.CanUseMagicCardNow()) return false;

        var useChance = self.AILevel switch
        {
            AILevel.Junior       => 0.20f,
            AILevel.Intermediate => 0.30f,
            AILevel.Senior       => 0.40f,
            AILevel.Boss         => 0.50f,
            _                    => 0.30f
        };

        if (Random.value > useChance) return false;

        if (self.Attribute.TryUseMagicCard())
        {
            Debug.Log($"{self.CharacterName} AI 在下注前使用了一张魔法卡");
            return true;
        }

        return false;
    }

    private ActionType GetActionByLevel(Character self, float handStrength, int toCall)
    {
        return self.AILevel switch
        {
            AILevel.Junior       => JuniorIntention(self, handStrength, toCall),
            AILevel.Intermediate => IntermediateIntention(self, handStrength, toCall),
            AILevel.Senior       => SeniorIntention(self, handStrength, toCall),
            AILevel.Boss         => BossIntention(self, handStrength, toCall),
            _                    => Intention(self, handStrength, toCall)
        };
    }

    #region 不同等级的AI决策逻辑

    // 初级AI：完全基于阈值，比较保守，容易预测
    private ActionType JuniorIntention(Character self, float handStrength, int toCall)
    {
        return handStrength switch
        {
            < 0.4f  => toCall > 0 ? ActionType.Fold : ActionType.Check,
            < 0.6f  => toCall <= 0 ? ActionType.Check : ActionType.Call,
            < 0.85f => ActionType.Call,
            < 0.95f => ActionType.Raise,
            _       => ActionType.AllIn
        };
    }

    // 中级AI：加入少许随机扰动，使其不那么容易被完全看透
    private ActionType IntermediateIntention(Character self, float handStrength, int toCall)
    {
        var randomFactor = Random.Range(-0.05f, 0.05f);
        var strength     = handStrength + randomFactor;

        return strength switch
        {
            < 0.35f => toCall > 0 ? ActionType.Fold : ActionType.Check,
            < 0.55f => toCall <= 0 ? ActionType.Check : ActionType.Call,
            < 0.8f  => ActionType.Call,
            < 0.93f => ActionType.Raise,
            _       => ActionType.AllIn
        };
    }

    // 高级AI：更激进，会根据对手行为调整（如果对手表现弱则加注唬人）
    private ActionType SeniorIntention(Character self, float handStrength, int toCall)
    {
        // 模拟更复杂的逻辑
        var isBluffing = false;
        if (handStrength < 0.3f && Random.value < 0.15f) // 15%几率在烂牌时诈唬
        {
            isBluffing = true;
        }

        if (isBluffing) return ActionType.Raise;

        return handStrength switch
        {
            < 0.3f => toCall > 0
                          ? ActionType.Fold
                          : ActionType.Check,
            < 0.5f  => ActionType.Call,
            < 0.75f => Random.value < 0.3f ? ActionType.Raise : ActionType.Call,
            < 0.9f  => ActionType.Raise,
            _       => ActionType.AllIn
        };
    }

    // Boss级AI：高度激进且聪明，结合诈唬、陷阱和精准计算
    private ActionType BossIntention(Character self, float handStrength, int toCall)
    {
        // Boss可能会根据当前筹码量调整
        var chipAdvantage = (float)self.Chips / (self.Enemy.Chips + 1);

        // 如果筹码占优，更倾向于施压
        if (chipAdvantage > 2.0f && handStrength > 0.4f)
        {
            if (Random.value < 0.4f) return ActionType.Raise;
        }

        // 陷阱逻辑：强牌时偶尔只是跟注，诱导对手投入更多
        if (handStrength > 0.85f && Random.value < 0.2f)
        {
            return ActionType.Call;
        }

        return handStrength switch
        {
            < 0.25f => toCall > 50 ? ActionType.Fold : ActionType.Call,
            < 0.45f => ActionType.Call,
            < 0.7f  => ActionType.Raise,
            < 0.9f  => ActionType.Raise,
            _       => ActionType.AllIn
        };
    }

    #endregion

    private void AIUseDice(Character character)
    {
        //node 这里测试用AI系统,并且这里不能随机 如果是AI得考虑多方面
        if (character == null || character.Attribute.HasUsedDice)
        {
            return;
        }

        character.Attribute.HasUsedDice = true;
        if (Use(character))
        {
            var dice = character.Attribute.dicePackger.RandomList().FirstOrDefault();
            if (dice != null)
            {
                character.Attribute.ExecuteUseDice(dice);
            }
        }
        else
        {
            GlobalEventCenter.TurnActionCompleted.Invoke(character.Attribute);
        }
    }

    #region 使用骰子AI逻辑

    private bool Use(Character self)
    {
        // 简单AI逻辑：如果有骰子可用，则掷骰子
        if (self.DiceCount > 0)
        {
            Debug.Log($"{self.CharacterName} AI({self.AILevel})自动掷骰子。");
            // 根据AI等级和手牌强度决定是否使用骰子
            var handStrength = EvaluateHandStrength(self);

            var useThreshold = self.AILevel switch
            {
                AILevel.Junior       => 0.4f,
                AILevel.Intermediate => 0.5f,
                AILevel.Senior       => 0.6f,
                AILevel.Boss         => 0.7f,
                _                    => 0.5f
            };

            // Boss 如果处于劣势会更倾向于用骰子
            if (self.AILevel == AILevel.Boss && self.Chips < self.Enemy.Chips)
            {
                useThreshold += 0.1f;
            }

            if (handStrength < useThreshold)
            {
                Debug.Log($"{self.CharacterName} 由于手牌强度({handStrength:F2})低于阈值({useThreshold:F2})，AI决定使用骰子。");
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
                var selfAction   = Intention(self, handStrength, toCall);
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
                self.WantToBet = raise;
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

    private ActionType Intention(Character self, float intention, int toCall)
    {
        // 这是一个通用的基础逻辑，如果AI等级没有匹配到特定逻辑时使用
        return intention switch
        {
            < 0.3f  => toCall > 0 ? ActionType.Fold : ActionType.Check,
            < 0.5f  => toCall <= 0 ? ActionType.Check : ActionType.Call,
            < 0.8f  => ActionType.Call,
            < 0.95f => ActionType.Raise,
            _       => ActionType.AllIn
        };
    }

    #endregion

    protected override void EventListener()
    {
        GlobalEventCenter.AIBet.RemoveListener(AIBet);
        GlobalEventCenter.AIBet.AddListener(AIBet);
        GlobalEventCenter.AIUseDice.RemoveListener(AIUseDice);
        GlobalEventCenter.AIUseDice.AddListener(AIUseDice);
    }
}
