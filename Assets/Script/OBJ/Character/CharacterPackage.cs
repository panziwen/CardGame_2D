using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 用于绑定玩家或AI角色的基础数据，如名称、当前手牌、筹码、积分等。
/// </summary>
public class CharacterPackage : BaseSystem
{
    // public int Credit = 1000;

    /// <summary>
    /// 角色可用的筹码数量（用于下注）
    /// </summary>
    public int Chips = 1000;

    public int  CurrentBet = 0;
    public bool HasFolded; // 是否已弃牌
    public bool IsPlayer;  // 是否为玩家
    public bool IsDealer;  // 是否为玩家

    public bool HasActed;

    /// <summary>
    /// 角色名称（如 “Player1” 、“AI1”）
    /// </summary>
    public string CharacterName;

    /// <summary>
    /// 是否由AI控制（true表示AI，false表示真实玩家）
    /// </summary>
    public bool IsAI;


    /// <summary>
    /// 角色当前手中的牌
    /// </summary>
    public List<CardCell> HandCards = new List<CardCell>();

    /// <summary>
    /// 角色当前积分（可作为德州扑克中的分数或等级）
    /// </summary>
    public int Score;


    /// <summary>
    /// 初始化角色信息（可在角色创建或游戏开始时调用）
    /// </summary>
    /// <param name="name">角色名称</param>
    /// <param name="isAI">是否AI控制</param>
    /// <param name="initialChips">初始筹码</param>
    public void InitCharacter(string name, bool isAI, int initialChips)
    {
        CharacterName = name;
        IsAI          = isAI;
        Chips         = initialChips;
        HandCards.Clear();
        Score = 0;
    }

    /// <summary>
    /// 将卡牌加入到角色手牌中
    /// </summary>
    /// <param name="card">要加入的牌</param>
    public void AddCardToHand(CardCell card)
    {
        if (card != null)
        {
            HandCards.Add(card);
        }
    }

    /// <summary>
    /// 在加入多张卡牌时使用（如发初始牌时）
    /// </summary>
    /// <param name="cards">要加入的多张牌</param>
    public void AddCardsToHand(List<CardCell> cards)
    {
        if (cards != null)
        {
            HandCards.AddRange(cards);
        }
    }

    /// <summary>
    /// 修改角色筹码数，可在下注或结算时调用
    /// 正数表示增加，负数表示减少
    /// </summary>
    /// <param name="delta">变动数量，可能为负</param>
    public void ModifyChips(int delta)
    {
        Chips += delta;
        if (Chips < 0) Chips = 0; // 不允许出现负筹码，可根据需求调整
    }

    /// <summary>
    /// 重置手牌和临时积分，便于下一局游戏开始
    /// </summary>
    public void ResetForNewRound()
    {
        HandCards.Clear();
        Score = 0;
    }
}