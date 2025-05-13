using System.Collections.Generic;
using System.Linq;
using ExcleTool;
using UnityEngine;

public class GameRule : BaseSystem
{
    private readonly TableSystem          _tableSystem;
    private          List<List<CardCell>> playerHands    = new List<List<CardCell>>();
    private          List<CardCell>       communityCards = new List<CardCell>();
    private          int                  currentPlayerIndex;
    private          int                  currentBettingRound;
    private          int                  currentBet;
    private          int                  pot;
    private          int                  RoyalFlush    => CardPointData.GetData(CardPoints.RoyalFlush).f_Point;
    private          int                  StraightFlush => CardPointData.GetData(CardPoints.StraightFlush).f_Point;
    private          int                  FourOfAKind   => CardPointData.GetData(CardPoints.FourOfAKind).f_Point;
    private          int                  FullHouse     => CardPointData.GetData(CardPoints.FullHouse).f_Point;
    private          int                  Flush         => CardPointData.GetData(CardPoints.Flush).f_Point;
    private          int                  Straight      => CardPointData.GetData(CardPoints.Straight).f_Point;
    private          int                  ThreeOfAKind  => CardPointData.GetData(CardPoints.ThreeOfAKind).f_Point;
    private          int                  TwoPair       => CardPointData.GetData(CardPoints.TwoPair).f_Point;
    private          int                  Pair          => CardPointData.GetData(CardPoints.Pair).f_Point;
    private          int                  HighCard      => CardPointData.GetData(CardPoints.HighCard).f_Point;

    public GameRule(TableSystem tableSystem)
    {
        _tableSystem = tableSystem;
    }

    public void Init()
    {
    }

    public void EndRound()
    {
        if (_tableSystem == null) return;
        // var playerCard = _tableSystem.playerCardBoxParent.allCards;
        // var npcCard    = _tableSystem.npcCardBoxParent.allCards;
        // var publicCard = _tableSystem.publicCardBoxParent.allCards;
        var playerCard = new List<(Suits suit, int number)>();
        var npcCard    = new List<(Suits suit, int number)>();
        var publicCard = new List<(Suits suit, int number)>();

        // 将玩家手牌和公共牌合并
        var playerCombination = new List<(Suits suit, int number)>();
        playerCombination.AddRange(playerCard);
        playerCombination.AddRange(publicCard);

        // 将对家手牌和公共牌合并
        var npcCombination = new List<(Suits suit, int number)>();
        npcCombination.AddRange(npcCard);
        npcCombination.AddRange(publicCard);

        // 计算各自得分
        int playerScore = EvaluateHand(playerCombination);
        int npcScore    = EvaluateHand(npcCombination);

        // 输出调试信息或后续游戏逻辑
        Debug.Log($"玩家牌型得分: {playerScore}, 对家牌型得分: {npcScore}");

        // 如果需要在此判断胜负
        if (playerScore > npcScore)
        {
            Debug.Log("玩家胜利！");
        }
        else if (playerScore < npcScore)
        {
            Debug.Log("对家胜利！");
        }
        else
        {
            Debug.Log("平局");
        }
    }


    /// <summary>
    /// 根据德州扑克的规则，对传入的牌组合进行最优评估，并返回一个表示牌型强度的分数。
    /// 分数越大，代表组合越强。
    /// 
    /// 说明：
    /// 1. 最多可传入7张牌（2张手牌 + 5张公共牌）。
    /// 2. 在实际项目中，你需要在这里完整实现判断：皇家同花顺 > 同花顺 > 四条 > 葫芦 >
    ///    同花 > 顺子 > 三条 > 两对 > 对子 > 高牌 等牌型，并且在同牌型内部再作比较。
    /// 3. 为了演示方便，下面只提供一种可能性流程，你可自行完善。
    /// </summary>
    private int EvaluateHand(List<(Suits suit, int number)> allCards)
    {
        // 1. 如果卡牌少于 5 张，无法构成标准德州扑克组合
        if (allCards == null || allCards.Count < 5)
            return 0;

        // 2. 根据具体需求，可先将 CardCell 转为便于计算的数据结构，比如:
        //   - (牌面值, 花色)
        //   - 将牌面值 A(1 or 14?), J, Q, K 统一数值化
        // 在此先假设已经有类似值可以直接获取
        List<(int value, Suits suit)> parsedCards = new List<(int, Suits)>();
        foreach (var c in allCards)
        {
            // 这里示例假设你能从 CardCell 获取 Value (1~13) 和 Suits (None, Spade, Heart, etc.)
            // 如果你的项目中定义不同，需要自行取对应字段
            parsedCards.Add((c.number, c.suit));
        }

        // 3. 取出最优 5 张组合。手动遍历所有 5 张组合也可行（C(7,5)=21种），对于德扑来说这是常见做法。
        //    下面仅演示结构，你需先写一个获取所有 5 张子组合的方法：
        var allFiveCardCombos = GetAllFiveCardCombinations(parsedCards);

        int bestScore = 0;
        foreach (var combo in allFiveCardCombos)
        {
            int score = CalculateFiveCardsScore(combo);
            if (score > bestScore)
            {
                bestScore = score;
            }
        }

        return bestScore;
    }

    /// <summary>
    /// 获取所有可能的 5 张组合（从最多 7 张牌中选 5 张）。 
    /// 返回包含若干个 5 张牌的数据列表。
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
    /// 一个简单的组合生成递归示例，用来从 n 张牌中选出 5 张所有组合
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
        for (int i = startIndex; i < sourceCards.Count; i++)
        {
            currentCombo.Add(sourceCards[i]);
            CombinationsHelper(sourceCards, i        + 1, currentCombo, results);
            currentCombo.RemoveAt(currentCombo.Count - 1);
        }
    }

    /// <summary>
    /// 针对已确定的 5 张组合进行牌型识别，并返回相应分数。
    /// 这里是最核心的“德州扑克牌型判定”逻辑，你可在这里写完整的判断流程。
    /// </summary>
    private int CalculateFiveCardsScore(List<(int value, Suits suit)> fiveCards)
    {
        // 将 5 张牌按从大到小排序（假定 A 的数值 >= K 的数值）
        fiveCards.Sort((a, b) => b.value.CompareTo(a.value));

        // 花色检测
        bool isFlush = CheckIsFlush(fiveCards);

        // 顺子检测，并顺便获取顺子最高牌值
        bool isStraight = CheckIsStraight(fiveCards, out int straightHigh);

        // 统计每个牌值出现次数，比如 {牌值->出现次数}
        Dictionary<int, int> valueCount = new Dictionary<int, int>();
        foreach (var c in fiveCards)
        {
            if (!valueCount.ContainsKey(c.value))
                valueCount[c.value] = 0;
            valueCount[c.value]++;
        }

        // 根据出现次数拆分，例如：
        // 四条：有一个牌值出现4次
        // 葫芦：有一个牌值出现3次，另一个牌值出现2次
        // 三条：有一个牌值出现3次，余下各不同
        // 两对：有两个牌值分别出现2次
        // 对子：有一个牌值出现2次
        // 高牌：上述都不满足时

        // 记录最大重复形式，比如(4条,3条,2条)
        bool isFourOfKind  = valueCount.ContainsValue(4);
        bool isThreeOfKind = valueCount.ContainsValue(3);
        int  pairCount     = 0; // 记录有多少“对子”
        foreach (var pair in valueCount.Values)
        {
            if (pair == 2) pairCount++;
        }

        bool isFullHouse = (isThreeOfKind && pairCount > 0); // 三条 + 对子

        // ============= 牌型判定顺序（从大到小） =============
        // 1. 皇家同花顺（最高顺子 + 同花 + 最高牌为A）
        //    这里简化为：如果是顺子+同花，且最高牌是14（A视为14），视为皇家同花顺
        if (isStraight && isFlush)
        {
            if (straightHigh == 14)
            {
                return RoyalFlush + straightHigh; // 皇家同花顺
            }

            if (straightHigh == 13 && fiveCards.Exists(d => d.value == 1))
            {
                return RoyalFlush + straightHigh; // 皇家同花顺
            }
        }

        // 2. 同花顺
        if (isStraight && isFlush)
        {
            return StraightFlush + straightHigh; // 同花顺
        }

        // 3. 四条
        if (isFourOfKind)
        {
            // 找到“四条”的那张牌值
            int fourValue = 0;
            int kicker    = 0;
            foreach (var kvp in valueCount)
            {
                if (kvp.Value == 4)
                    fourValue = kvp.Key;
                else
                    kicker = Mathf.Max(kicker, kvp.Key); // 剩余那一张牌当做kicker
            }

            return FourOfAKind + fourValue * 100 + kicker;
        }

        // 4. 葫芦（三条+对子）
        if (isFullHouse)
        {
            int tripleValue = 0;
            int pairValue   = 0;
            foreach (var kvp in valueCount)
            {
                if (kvp.Value == 3)
                    tripleValue = kvp.Key;
                else if (kvp.Value == 2)
                    pairValue = Mathf.Max(pairValue, kvp.Key);
            }

            return FullHouse + tripleValue * 100 + pairValue;
        }

        // 5. 同花
        if (isFlush)
        {
            // 同花时，把五张牌从大到小依次加入分值
            // 例如最高卡 * (14^4) + 第二高 * (14^3) + ...
            int score = Flush;
            int power = 1;
            // 我们采用 14 进位拆分，也可用更简单或更复杂的方式
            for (int i = fiveCards.Count - 1; i >= 0; i--)
            {
                score += fiveCards[i].value * power;
                power *= 14;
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
            // 找到三条和剩余两个Kicker
            int       tripleValue = 0;
            List<int> kickers     = new List<int>();
            foreach (var kvp in valueCount)
            {
                if (kvp.Value == 3)
                    tripleValue = kvp.Key;
                else
                    kickers.Add(kvp.Key);
            }

            // 按降序对kicker排序 
            kickers.Sort((a, b) => b.CompareTo(a));
            // 示例计算：基础分 + 三条牌值*10000 + kicker1*100 + kicker2
            int result                    = ThreeOfAKind + tripleValue * 10000;
            if (kickers.Count > 0) result += kickers[0] * 100;
            if (kickers.Count > 1) result += kickers[1];
            return result;
        }

        // 8. 两对
        if (pairCount == 2)
        {
            // 找到两个对子与剩余Kicker
            List<int> pairValues = new List<int>();
            int       kicker     = 0;
            foreach (var kvp in valueCount)
            {
                if (kvp.Value == 2)
                    pairValues.Add(kvp.Key);
                else if (kvp.Value == 1)
                    kicker = kvp.Key; // 只会有一个单张
            }

            // 对子大小由高到低
            pairValues.Sort((a, b) => b.CompareTo(a));
            // 计算示例： 200000 + 大对*10000 + 小对*100 + kicker
            return TwoPair + pairValues[0] * 10000 + pairValues[1] * 100 + kicker;
        }

        // 9. 对子
        if (pairCount == 1)
        {
            int pairValue = 0;
            // 剩余三张单牌（kickers）
            List<int> singleValues = new List<int>();
            foreach (var kvp in valueCount)
            {
                if (kvp.Value == 2)
                    pairValue = kvp.Key;
                else if (kvp.Value == 1)
                    singleValues.Add(kvp.Key);
            }

            // 将三张单牌从大到小排序
            singleValues.Sort((a, b) => b.CompareTo(a));

            // 计算示例：100000 + pairValue*14^3 + kicker1*14^2 + kicker2*14^1 + kicker3
            int result = Pair;
            int power  = 1;
            // 先加对子
            result += pairValue * (int)Mathf.Pow(14, 3);
            // 再加kickers
            for (int i = 0; i < singleValues.Count; i++)
            {
                result += singleValues[i] * (int)Mathf.Pow(14, (2 - i));
            }

            return result;
        }

        // 10. 高牌
        // 没有任何组合时，根据五张牌由大到小累加，保证高牌之间也有区分度
        {
            int baseScore = HighCard;
            int power     = 1;
            // 从最小到最大依次加入
            for (int i = fiveCards.Count - 1; i >= 0; i--)
            {
                baseScore += fiveCards[i].value * power;
                power     *= 14;
            }

            return baseScore; // 基础分0 + 高牌权重
        }
    }

    // 判断是否同花
    private bool CheckIsFlush(List<(int value, Suits suit)> cards)
    {
        // 若 5 张牌花色相同即同花
        if (cards.Count <= 0) return false;
        var firstSuit = cards.First().suit;
        return cards.All(c => c.suit == firstSuit);
    }

    // 判断是否顺子并输出顺子中最大牌值
    private bool CheckIsStraight(List<(int value, Suits suit)> cards, out int highest)
    {
        highest = cards[0].value;
        for (int i = 0; i < cards.Count - 1; i++)
        {
            // 如果相邻两张牌值不连续（示例仅支持一般顺子），则返回 false
            if (cards[i].value - 1 != cards[i + 1].value)
            {
                return false;
            }
        }

        return true;
    }
}