using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GameRule : BaseSystem
{
    private int RoyalFlush    => DBTool.GetCardPointData(CardPoints.RoyalFlush).f_Point;
    private int StraightFlush => DBTool.GetCardPointData(CardPoints.StraightFlush).f_Point;
    private int FourOfAKind   => DBTool.GetCardPointData(CardPoints.FourOfAKind).f_Point;
    private int FullHouse     => DBTool.GetCardPointData(CardPoints.FullHouse).f_Point;
    private int Flush         => DBTool.GetCardPointData(CardPoints.Flush).f_Point;
    private int Straight      => DBTool.GetCardPointData(CardPoints.Straight).f_Point;
    private int ThreeOfAKind  => DBTool.GetCardPointData(CardPoints.ThreeOfAKind).f_Point;
    private int TwoPair       => DBTool.GetCardPointData(CardPoints.TwoPair).f_Point;
    private int Pair          => DBTool.GetCardPointData(CardPoints.Pair).f_Point;
    private int HighCard      => DBTool.GetCardPointData(CardPoints.HighCard).f_Point;

    public void Init()
    {
        EventListener();
    }

    private void EndRound()
    {
        var playerAtt = DataStream.I?.PlayerAtt;
        var npcAtt    = DataStream.I?.NpcAtt;
        if (playerAtt == null || npcAtt == null || DataStream.I?.CurGameSaveData == null)
            return;

        // 弃牌优先于牌型比较：一方弃牌则另一方直接赢池。
        var playerFolded = playerAtt.ActionType == ActionType.Fold;
        var npcFolded    = npcAtt.ActionType == ActionType.Fold;
        if (playerFolded ^ npcFolded)
        {
            DataStream.I.CurGameSaveData.ClearPot(playerFolded ? 0 : 1, npcFolded ? 0 : 1);
            return;
        }

        var playerCard = DataStream.I.Player.Attribute.allCardsState;
        var npcCard    = DataStream.I.Npc.Attribute.allCardsState;
        var publicCard = DataStream.I.publicCardsState;

        // 将玩家手牌和公共牌合并
        var playerCombination = new List<(Suits suit, int number)>();
        playerCombination.AddRange(playerCard);
        playerCombination.AddRange(publicCard);

        // 将对家手牌和公共牌合并
        var npcCombination = new List<(Suits suit, int number)>();
        npcCombination.AddRange(npcCard);
        npcCombination.AddRange(publicCard);
        // 计算各自得分
        var playerScore = EvaluateHand(playerCombination);
        var npcScore    = EvaluateHand(npcCombination);

        // [RuleModifier] Base_HighCardOnly: 高牌对决
        if (RuleModifierManager.I != null && RuleModifierManager.I.HasRule("Base_HighCardOnly"))
        {
            Debug.Log("[RuleModifier] Base_HighCardOnly: Ignoring hand types, comparing high card.");
            playerScore = EvaluateHighCardOnly(playerCombination);
            npcScore = EvaluateHighCardOnly(npcCombination);
        }

        // [RuleModifier] Base_LowWin: 最小牌型获胜
        if (RuleModifierManager.I != null && RuleModifierManager.I.HasRule("Base_LowWin"))
        {
            const int MAX_SCORE = 200000000; 
            playerScore = MAX_SCORE - playerScore;
            npcScore    = MAX_SCORE - npcScore;
        }

        DataStream.I.CurGameSaveData.ClearPot(playerScore, npcScore);
    }


    /// <summary>
    ///     根据德州扑克的规则，对传入的牌组合进行最优评估，并返回一个表示牌型强度的分数。
    ///     分数越大，代表组合越强。
    ///     说明：
    ///     1. 最多可传入7张牌（2张手牌 + 5张公共牌）。
    ///     2. 在实际项目中，你需要在这里完整实现判断：皇家同花顺 > 同花顺 > 四条 > 葫芦 >
    ///     同花 > 顺子 > 三条 > 两对 > 对子 > 高牌 等牌型，并且在同牌型内部再作比较。
    ///     3. 为了演示方便，下面只提供一种可能性流程，你可自行完善。
    /// </summary>
    private int EvaluateHand(List<(Suits suit, int number)> allCards)
    {
        // 1. 如果卡牌少于 5 张，无法构成标准德州扑克组合
        if (allCards == null || allCards.Count < 5)
            return 0;

        // 2. 将卡牌转为统一数值系统（A 映射为 14）
        List<(int value, Suits suit)> parsedCards = new();
        foreach (var c in allCards)
        {
            var val = c.number;
            if (val == 1) val = 14; // 将 A 统一为 14
            parsedCards.Add((val, c.suit));
        }

        // 3. 取出最优 5 张组合。
        var allFiveCardCombos = GetAllFiveCardCombinations(parsedCards);

        var bestScore = 0;
        foreach (var combo in allFiveCardCombos)
        {
            var score                        = CalculateFiveCardsScore(combo);
            if (score > bestScore) bestScore = score;
        }

        return bestScore;
    }

    private int EvaluateHighCardOnly(List<(Suits suit, int number)> allCards)
    {
        if (allCards == null || allCards.Count == 0) return 0;
        
        // 获取所有牌的值（A=14）
        var values = allCards.Select(c => c.number == 1 ? 14 : c.number).OrderByDescending(v => v).ToList();
        
        // 计算高牌得分
        int score = HighCard;
        for (int i = 0; i < Math.Min(5, values.Count); i++)
        {
            score += values[i] * (int)Mathf.Pow(15, 4 - i);
        }
        return score;
    }

    /// <summary>
    ///     获取所有可能的 5 张组合（从最多 7 张牌中选 5 张）。
    ///     返回包含若干个 5 张牌的数据列表。
    /// </summary>
    private List<List<(int value, Suits suit)>> GetAllFiveCardCombinations(List<(int value, Suits suit)> cards)
    {
        var results = new List<List<(int value, Suits suit)>>();

        // 如果你的项目中使用 7 张牌进行组合，先判断是否超过 5 张
        // 这里写一个简单的 DFS/回溯 或者组合算法生成器
        // 为了示例简化：
        CombinationsHelper(cards, 0, new List<(int, Suits)>(), results);

        return results;
    }

    /// <summary>
    ///     一个简单的组合生成递归示例，用来从 n 张牌中选出 5 张所有组合
    /// </summary>
    private void CombinationsHelper(
        List<(int value, Suits suit)>       sourceCards,
        int                                 startIndex,
        List<(int value, Suits suit)>       currentCombo,
        List<List<(int value, Suits suit)>> results)
    {
        // 未写完 -> 组合算法说明
        // 当 currentCombo.Count == 5， 就把当前组合加进 results
        if (currentCombo.Count == 5)
        {
            results.Add(new List<(int value, Suits suit)>(currentCombo));
            return;
        }

        // 如果起始位置已无足够牌可选，直接返回
        for (var i = startIndex; i < sourceCards.Count; i++)
        {
            currentCombo.Add(sourceCards[i]);
            CombinationsHelper(sourceCards, i        + 1, currentCombo, results);
            currentCombo.RemoveAt(currentCombo.Count - 1);
        }
    }

    /// <summary>
    ///     针对已确定的 5 张组合进行牌型识别，并返回相应分数。
    ///     这里是最核心的“德州扑克牌型判定”逻辑，你可在这里写完整的判断流程。
    /// </summary>
    private int CalculateFiveCardsScore(List<(int value, Suits suit)> fiveCards)
    {
        // 将 5 张牌按从大到小排序
        fiveCards.Sort((a, b) => b.value.CompareTo(a.value));

        // 花色检测
        var isFlush = CheckIsFlush(fiveCards);

        // 顺子检测
        var isStraight = CheckIsStraight(fiveCards, out var straightHigh);

        // 统计每个牌值出现次数
        var valueCount = new Dictionary<int, int>();
        foreach (var c in fiveCards)
        {
            if (!valueCount.ContainsKey(c.value))
                valueCount[c.value] = 0;
            valueCount[c.value]++;
        }

        // 记录重复形式
        var isFourOfKind  = valueCount.ContainsValue(4);
        var isThreeOfKind = valueCount.ContainsValue(3);
        var pairs         = valueCount.Where(kvp => kvp.Value == 2).Select(kvp => kvp.Key).OrderByDescending(v => v).ToList();
        var pairCount     = pairs.Count;

        var isFullHouse = isThreeOfKind && pairCount > 0;

        // ============= 牌型判定顺序（从大到小） =============
        
        // 1. 皇家同花顺 (A-K-Q-J-10 同花)
        if (isStraight && isFlush && straightHigh == 14)
        {
            return RoyalFlush;
        }

        // 2. 同花顺
        if (isStraight && isFlush)
        {
            return StraightFlush + straightHigh;
        }

        // 3. 四条
        if (isFourOfKind)
        {
            var fourValue = valueCount.First(kvp => kvp.Value == 4).Key;
            var kicker    = valueCount.First(kvp => kvp.Value == 1).Key;
            return FourOfAKind + fourValue * 15 + kicker;
        }

        // 4. 葫芦 (三条 + 对子)
        if (isFullHouse)
        {
            var tripleValue = valueCount.First(kvp => kvp.Value == 3).Key;
            var pairValue   = pairs[0];
            return FullHouse + tripleValue * 15 + pairValue;
        }

        // 5. 同花
        if (isFlush)
        {
            // 使用 15 进制确保高位权重
            var score = Flush;
            for (var i = 0; i < 5; i++)
            {
                score += fiveCards[i].value * (int)Mathf.Pow(15, 4 - i);
            }
            return score;
        }

        // 6. 顺子
        if (isStraight)
        {
            return Straight + straightHigh;
        }

        // 7. 三条
        if (isThreeOfKind)
        {
            var tripleValue = valueCount.First(kvp => kvp.Value == 3).Key;
            var kickers     = valueCount.Where(kvp => kvp.Value == 1).Select(kvp => kvp.Key).OrderByDescending(v => v).ToList();
            return ThreeOfAKind + tripleValue * 225 + kickers[0] * 15 + kickers[1];
        }

        // 8. 两对
        if (pairCount == 2)
        {
            var kicker = valueCount.First(kvp => kvp.Value == 1).Key;
            return TwoPair + pairs[0] * 225 + pairs[1] * 15 + kicker;
        }

        // 9. 对子
        if (pairCount == 1)
        {
            var pairValue    = pairs[0];
            var singleValues = valueCount.Where(kvp => kvp.Value == 1).Select(kvp => kvp.Key).OrderByDescending(v => v).ToList();
            var score        = Pair + pairValue * (int)Mathf.Pow(15, 3);
            for (var i = 0; i < singleValues.Count; i++)
            {
                score += singleValues[i] * (int)Mathf.Pow(15, 2 - i);
            }
            return score;
        }

        // 10. 高牌
        {
            var score = HighCard;
            for (var i = 0; i < 5; i++)
            {
                score += fiveCards[i].value * (int)Mathf.Pow(15, 4 - i);
            }
            return score;
        }
    }

    // 判断是否同花
    private bool CheckIsFlush(List<(int value, Suits suit)> cards)
    {
        if (cards.Count == 0) return false;
        var firstSuit = cards[0].suit;
        return cards.All(c => c.suit == firstSuit);
    }

    // 判断是否顺子并输出顺子中最大牌值
    private bool CheckIsStraight(List<(int value, Suits suit)> cards, out int highest)
    {
        // 假设已经按降序排列
        // 正常顺子检查 (例如: 14, 13, 12, 11, 10)
        bool isNormal = true;
        for (int i = 0; i < cards.Count - 1; i++)
        {
            if (cards[i].value - 1 != cards[i + 1].value)
            {
                isNormal = false;
                break;
            }
        }

        if (isNormal)
        {
            highest = cards[0].value;
            return true;
        }

        // 特殊顺子检查: A-2-3-4-5 (在数值中表现为 14, 5, 4, 3, 2)
        if (cards[0].value == 14 && cards[1].value == 5 && cards[2].value == 4 && cards[3].value == 3 && cards[4].value == 2)
        {
            highest = 5; // A-5 顺子中 5 是最高牌
            return true;
        }

        highest = 0;
        return false;
    }

    protected override void EventListener()
    {
        GlobalEventCenter.GameFlowEndRound.RemoveListener(EndRound);
        GlobalEventCenter.GameFlowEndRound.AddListener(EndRound);
    }
}
