using UnityEngine;
using System.Collections.Generic;

public class AISystem : BaseSystem
{
    // 可以存储一些AI需要的状态信息，如牌、当前筹码、AI风格等
    // private List<CardCell> aiHandCards = new List<CardCell>();
    // private int aiChips; // AI 当前可用筹码
    // private string aiName = "AI_Player";
    // public CharacterData CurrentCharacterData => GM.Table.Enemy;
    //
    // /// <summary>
    // /// AI 初始化，例如设置对应难度、初始筹码等
    // /// </summary>
    // public void Init(int initialChips, string name = "AI_Player")
    // {
    //     aiChips = initialChips;
    //     aiName = name;
    //
    //     // 其他AI行为或数值初始化
    //     Debug.Log($"{aiName} 已初始化，起始筹码：{aiChips}");
    // }
    //
    // /// <summary>
    // /// AI 获得牌。这里演示从 GameManager 的 CardSystem 抓2张牌到手牌中
    // /// </summary>
    // public void GetInitialCards()
    // {
    //     // 假设一次发两张
    //     var cards = GM.CardSystem.GetCard(BelongTo.Enemy, 2);
    //     aiHandCards.AddRange(cards);
    //
    //     // 输出调试信息，实际可根据需求隐藏
    //     Debug.Log($"{aiName} 抓到了 {cards.Count} 张手牌。");
    // }
    //
    // /// <summary>
    // /// 演示AI根据简单逻辑做决策：根据手牌评分进行下注、跟注或弃牌
    // /// </summary>
    // /// <param name="currentBet">当前桌上最高下注额</param>
    // /// <param name="communityCards">公共牌</param>
    // /// <returns>AI 决定下注的筹码量，返回0表示弃牌</returns>
    // public int MakeDecision(int currentBet, List<CardCell> communityCards)
    // {
    //     // 1. 简单获取AI自身牌力
    //     //    你可以调用之前实现的 EvaluateHand(hand, communityCards) 来评估牌分
    //     int aiScore = GM.Rule.EvaluateHand(aiHandCards, communityCards);
    //
    //     // 2. 定义一个非常基础的“牌分→动作”逻辑：
    //     //    - 分数特别低 → 可能直接弃牌
    //     //    - 分数中等且能跟注 → 就跟注
    //     //    - 分数高 → 考虑跟注或加注
    //     // 这一部分可根据需要写得更复杂，如结合AI风格、筹码量、已下注金额等
    //     if (aiScore < 5000)
    //     {
    //         // 牌力普遍较弱，AI 可能选择弃牌
    //         // 返回0表示弃牌
    //         Debug.Log($"{aiName} 牌力较差，选择弃牌");
    //         return 0;
    //     }
    //     else if (aiScore < 20000)
    //     {
    //         // N 倍分数策略加成
    //         int callAmount = currentBet;
    //         if (callAmount > aiChips)
    //         {
    //             // 无法匹配当前注，AI 若超出范围可全下或弃牌
    //             Debug.Log($"{aiName} 筹码不足，选择弃牌");
    //             return 0;
    //         }
    //
    //         Debug.Log($"{aiName} 牌力一般，选择跟注 {callAmount}");
    //         aiChips -= callAmount;
    //         return callAmount;
    //     }
    //     else
    //     {
    //         // 牌力较好，考虑加注
    //         // 简单示例：加注在当前注基础上 + 随机范围
    //         int raiseAmount = currentBet + Random.Range(10, 50);
    //         if (raiseAmount > aiChips)
    //         {
    //             // 若筹码不足就全下
    //             raiseAmount = aiChips;
    //             Debug.Log($"{aiName} 选择全下 {raiseAmount}");
    //         }
    //         else
    //         {
    //             Debug.Log($"{aiName} 牌力不错，选择加注至 {raiseAmount}");
    //         }
    //
    //         aiChips -= raiseAmount;
    //         return raiseAmount;
    //     }
    // }
    //
    // /// <summary>
    // /// AI清空上一局或退出游戏后的牌
    // /// 也可在这里恢复某些初始状态
    // /// </summary>
    // public void ResetAI()
    // {
    //     aiHandCards.Clear();
    //     Debug.Log($"{aiName} 重置完成。");
    // }
    //
    // /// <summary>
    // /// 获取AI剩余筹码
    // /// </summary>
    // public int GetChips()
    // {
    //     return aiChips;
    // }
}