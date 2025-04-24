using System.Collections.Generic;
using System.Linq;

public class GameRule : BaseSystem
{
    private List<List<CardCell>> playerHands = new List<List<CardCell>>();
    private List<CardCell> communityCards = new List<CardCell>();
    private int currentPlayerIndex;
    private int currentBettingRound;
    private int currentBet;
    private int pot;

    public void Init()
    {
    }
    
    // public void InitializeGame(int numberOfPlayers)
    // {
    //     playerHands.Clear();
    //     communityCards.Clear();
    //     for (int i = 0; i < numberOfPlayers; i++)
    //     {
    //         playerHands.Add(new List<CardCell>());
    //     }
    //
    //     currentPlayerIndex = 0;
    //     currentBettingRound = 0;
    //     currentBet = 0;
    //     pot = 0;
    // }
    //
    // public void DealInitialCards()
    // {
    //     for (int i = 0; i < playerHands.Count; i++)
    //     {
    //         var cards = GM.CardSystem.GetCard();
    //         playerHands[i].AddRange(cards);
    //         cards = GM.CardSystem.GetCard();
    //         playerHands[i].AddRange(cards);
    //     }
    // }
    //
    // public void DealCommunityCards(int count)
    // {
    //     for (int i = 0; i < count; i++)
    //     {
    //         var card = GM.CardSystem.GetCard();
    //         communityCards.AddRange(card);
    //     }
    // }
    //
    // public void PlaceBet(int playerId, int amount)
    // {
    //     if (amount >= currentBet)
    //     {
    //         pot += amount;
    //         currentBet = amount;
    //         currentPlayerIndex = (currentPlayerIndex + 1) % playerHands.Count;
    //     }
    // }
    //
    // /// <summary>
    // /// 扩展 EvaluateHand 以支持完整的德州扑克牌型评估
    // /// 该示例使用数字评分算法，数值越大代表牌型越强。
    // /// 仅供参考，可根据需求微调或改写。
    // /// </summary>
    // public int EvaluateHand(List<CardCell> hand, List<CardCell> communityCards)
    // {
    //     // 将玩家手牌和公共牌合并
    //     var allCards = new List<CardCell>();
    //     allCards.AddRange(hand);
    //     allCards.AddRange(communityCards);
    //
    //     // 如果牌不满 7 张，可以先简单返回当前基础评分（也可直接 return 0 等待后续逻辑）
    //     if (allCards.Count < 5)
    //     {
    //         // 简单处理：返回之前的基础评分或 0
    //         return 0;
    //     }
    //
    //     // 1. 对全部牌进行按大小（Number）升序排序，便于后续检查顺子、对子等
    //     //    （假设游戏中：A=1、J=11、Q=12、K=13、A 在这里可视为 14，需要和后续顺子判断结合处理）
    //     allCards = allCards.OrderBy(c => c.Package.Number).ToList();
    //
    //     // 将牌中 Ace 处理为既可作 1 也可作 14（如需区分，需在判断顺子时做双重检查）
    //     // 这里简单直接把 Ace 当作 14 处理，如果 Number==1 则视为14
    //     // 若想做更完善，检测到顺子时再做一次把 Ace 当 1 的补充判断
    //     for (int i = 0; i < allCards.Count; i++)
    //     {
    //         if (allCards[i].Package.NumberInt == 1)
    //         {
    //             // 将 A 视为 14
    //             allCards[i].Package.NumberInt = 14;
    //         }
    //     }
    //
    //     // 重新排序
    //     allCards = allCards.OrderBy(c => c.Package.NumberInt).ToList();
    //
    //     // 2. 检查同花 (Flush) 和统计花色
    //     bool isFlush = false;
    //     var suitGroups = allCards.GroupBy(c => c.Package.Suit);
    //     var flushSuit = Suits.None; // 记录同花的花色
    //     foreach (var g in suitGroups)
    //     {
    //         if (g.Count() >= 5)
    //         {
    //             isFlush = true;
    //             flushSuit = g.Key;
    //             break;
    //         }
    //     }
    //
    //     // 3. 检查顺子 (Straight)
    //     bool isStraight = false;
    //     int highestStraight = 0; // 顺子的最高点数
    //
    //     // 用一段逻辑来判断连续五张牌
    //     var distinctByNumber = allCards
    //         .Select(c => c.Package.NumberInt)
    //         .Distinct()
    //         .OrderBy(n => n)
    //         .ToList();
    //
    //     // 遍历 distinctByNumber 来查找是否有 5 张连续
    //     int consecutive = 1; // 连续数起始
    //     for (int i = 1; i < distinctByNumber.Count; i++)
    //     {
    //         if (distinctByNumber[i] == distinctByNumber[i - 1] + 1)
    //         {
    //             consecutive++;
    //             if (consecutive >= 5)
    //             {
    //                 isStraight = true;
    //                 highestStraight = distinctByNumber[i];
    //             }
    //         }
    //         else
    //         {
    //             consecutive = 1;
    //         }
    //     }
    //
    //     // ※可再补充特殊情况：A(14) 出现在类似 5,4,3,2,A 的顺子中
    //     // 如果 distinctByNumber 包含 14, 5,4,3,2，则也是顺子，最高点按 5 处理
    //     // 这里可以检测一下
    //     if (!isStraight && distinctByNumber.Contains(14) &&
    //         distinctByNumber.Contains(2) &&
    //         distinctByNumber.Contains(3) &&
    //         distinctByNumber.Contains(4) &&
    //         distinctByNumber.Contains(5))
    //     {
    //         isStraight = true;
    //         highestStraight = 5; // A2345 最终算 5 的顺子
    //     }
    //
    //     // 4. 检查同花顺 (Straight Flush) & 皇家同花顺 (Royal Flush)
    //     bool isStraightFlush = false;
    //     bool isRoyalFlush = false;
    //     if (isFlush && isStraight)
    //     {
    //         // 在同花里再检测是否构成顺子
    //         // 先获取同花牌
    //         var flushCards = allCards.Where(c => c.Package.Suit == flushSuit)
    //             .OrderBy(c => c.Package.NumberInt)
    //             .ToList();
    //
    //         // 重复类似检查顺子的逻辑
    //         var flushDistinct = flushCards
    //             .Select(c => c.Package.NumberInt)
    //             .Distinct()
    //             .OrderBy(n => n)
    //             .ToList();
    //
    //         int flushConsecutive = 1;
    //         int flushHighest = 0;
    //         for (int i = 1; i < flushDistinct.Count; i++)
    //         {
    //             if (flushDistinct[i] == flushDistinct[i - 1] + 1)
    //             {
    //                 flushConsecutive++;
    //                 if (flushConsecutive >= 5)
    //                 {
    //                     isStraightFlush = true;
    //                     flushHighest = flushDistinct[i];
    //                 }
    //             }
    //             else
    //             {
    //                 flushConsecutive = 1;
    //             }
    //         }
    //
    //         // 同样做特殊 A2345 检查
    //         if (!isStraightFlush && flushDistinct.Contains(14) &&
    //             flushDistinct.Contains(5) &&
    //             flushDistinct.Contains(4) &&
    //             flushDistinct.Contains(3) &&
    //             flushDistinct.Contains(2))
    //         {
    //             isStraightFlush = true;
    //             flushHighest = 5;
    //         }
    //
    //         if (isStraightFlush && flushHighest == 14)
    //         {
    //             // 如果最高点数为 A（视为14），则是皇家同花顺
    //             isRoyalFlush = true;
    //         }
    //     }
    //
    //     // 5. 检查重复：对子、三条、四条、葫芦
    //     var numberGroups = allCards
    //         .GroupBy(c => c.Package.NumberInt)
    //         .Select(g => new { NumberInt = g.Key, Count = g.Count() })
    //         .OrderByDescending(g => g.Count)
    //         .ThenByDescending(g => g.NumberInt) // 如果需要比较相同对子时，以最大点数为先
    //         .ToList();
    //
    //     bool hasFourOfKind = numberGroups.Any(g => g.Count == 4);
    //     bool hasThreeOfKind = numberGroups.Any(g => g.Count == 3);
    //     int threeOfKindNumber = numberGroups.FirstOrDefault(g => g.Count == 3)?.NumberInt ?? -1;
    //     var pairCount = numberGroups.Count(g => g.Count == 2);
    //     bool hasFullHouse = hasThreeOfKind && pairCount >= 1;
    //
    //     // 6. 根据牌型计算评分
    //     //    这里给出一种简单评分：每种牌型先给一个基准分，再加上一些高牌/关键点数信息做补充
    //     //    数值仅作示例，可根据需要自定义
    //     int score = 0;
    //
    //     if (isRoyalFlush)
    //     {
    //         // 皇家同花顺
    //         score = 90000;
    //     }
    //     else if (isStraightFlush)
    //     {
    //         // 同花顺
    //         // 最高点数越高评分越高
    //         score = 80000 + highestStraight;
    //     }
    //     else if (hasFourOfKind)
    //     {
    //         // 四条
    //         // 找到四条的牌点数
    //         var fourNum = numberGroups.First(g => g.Count == 4).NumberInt;
    //         score = 70000 + fourNum;
    //     }
    //     else if (hasFullHouse)
    //     {
    //         // 葫芦 (三条 + 对子)
    //         score = 60000;
    //         // 三条点数可作为加分
    //         score += threeOfKindNumber;
    //     }
    //     else if (isFlush)
    //     {
    //         // 同花
    //         // 在所有同花牌中最高点数 * 价值，可以再综合其他高牌
    //         var flushMax = allCards
    //             .Where(c => c.Package.Suit == flushSuit)
    //             .Max(c => c.Package.NumberInt);
    //         score = 50000 + flushMax;
    //     }
    //     else if (isStraight)
    //     {
    //         // 顺子
    //         score = 40000 + highestStraight;
    //     }
    //     else if (hasThreeOfKind)
    //     {
    //         // 三条
    //         score = 30000 + threeOfKindNumber;
    //     }
    //     else if (pairCount == 2)
    //     {
    //         // 两对
    //         // 找出主对和副对
    //         var pairs = numberGroups.Where(p => p.Count == 2).OrderByDescending(p => p.NumberInt).ToList();
    //         int mainPair = pairs[0].NumberInt;
    //         int secondPair = pairs[1].NumberInt;
    //         score = 20000 + mainPair * 100 + secondPair;
    //     }
    //     else if (pairCount == 1)
    //     {
    //         // 一对
    //         var pairNumber = numberGroups.First(p => p.Count == 2).NumberInt;
    //         score = 10000 + pairNumber;
    //     }
    //     else
    //     {
    //         // 高牌
    //         // 找到最高牌
    //         int maxNum = distinctByNumber.Last();
    //         score = 0 + maxNum;
    //     }
    //
    //     return score;
    // }
    //
    // public int DetermineWinner()
    // {
    //     int winningPlayer = 0;
    //     int highestScore = -1;
    //
    //     for (int i = 0; i < playerHands.Count; i++)
    //     {
    //         int score = EvaluateHand(playerHands[i], communityCards);
    //         if (score > highestScore)
    //         {
    //             highestScore = score;
    //             winningPlayer = i;
    //         }
    //     }
    //
    //     return winningPlayer;
    // }
}