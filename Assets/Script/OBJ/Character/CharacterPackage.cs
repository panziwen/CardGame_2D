using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.U2D.Animation;
using UnityEngine;

// 角色数据包，管理如筹码、手牌、积分等基础信息
public class CharacterPackage : BaseSystem
{
    public  Character         Self;
    private CharacterData     _characterData;
    private AISystem          _aiSystem;
    public  string            CharacterName;       // 角色名称（例如"Player1"、"AI1"）
    public  List<DicePackage> dicePackger = new(); // 骰子
    public  CharacterPackage  Enemy;               // 当前正在下注筹码数
    public  EventCenter       EventCenter = new();
    public  List<CardPackage> HandCards   = new();       // 当前手牌列表
    public  bool              HasActed;                  // 当前回合是否已行动
    public  bool              HasFolded;                 // 是否已弃牌
    public  bool              HasUsedDice;               // 
    public  bool              IsAllIn;                   // 
    public  bool              IsDealer;                  // 是否担任庄家
    public  bool              IsPlayer => Self.IsPlayer; // 是否是玩家本身
    public  int               Score;                     // 当前积分（用于累计得分或升级）

    public CharacterPackage(AISystem aiSystem)
    {
        _aiSystem = aiSystem;
    }

    public int CurrentBet { get; private set; }

    public int Chips { get; private set; } = 1000;

    public int DiceCount => dicePackger.Count; // 当前积分（用于累计得分或升级）

    // 初始化角色属性（创建角色或新游戏开始时调用）
    public void Init(CharacterData characterData, Character self)
    {
        Self           = self;
        _characterData = characterData;
        CharacterName  = _characterData.f_CharacterName;
        Chips          = _characterData.f_Chips;
        HandCards.Clear();
        Score = 0;
        Debug.Log($"{Self.CType.ToString()},角色属性初始化完毕");
        Debug.Log($"角色名字:{characterData.f_CharacterName}");
        Debug.Log($"角色资产:{characterData.f_Chips}");
        Debug.Log($"角色能力:{characterData.f_Dis}");
    }

    public void SetEnemy(CharacterPackage enemy)
    {
        Enemy = enemy;
    }

    // 添加单张手牌
    public void AddCardToHand(CardCell card)
    {
        if (card != null) HandCards.Add(card.Package);
    }

    // 添加多张手牌（如发起始手牌）
    public void AddCardsToHand(List<CardCell> cards)
    {
        if (cards != null) HandCards.AddRange(cards.Select(d => d.Package));
        foreach (var cardCell in cards)
        {
            cardCell.parent = IsPlayer ? BelongTo.Player : BelongTo.Npc;
        }
    }

    public void Bet()
    {
        if (IsPlayer)
        {
            _aiSystem.AIBet(this);
        }
        else
        {
            _aiSystem.AIBet(this);
        }
    }

    public DicePackage UseDice()
    {
        //node 这里测试用AI系统,并且这里不能随机 如果是AI得考虑多方面
        var useDice = false;
        if (IsPlayer)
        {
            useDice = _aiSystem.AIDice(this);
        }
        else
        {
            useDice = _aiSystem.AIDice(this);
        }

        if (useDice)
        {
            var dice = dicePackger.RandomList().FirstOrDefault();
            Debug.Log($"{CharacterName}正在使用骰子");
            if (dice == null) return null;
            dicePackger.Remove(dice);
            dice.InitDice(Self);
            return dice;
        }

        return null;
    }

    // 修改筹码数（下注、结算等增减筹码时使用）
    // delta为变更值，可正可负，筹码不会低于0
    public void ModifyChips(int delta)
    {
        var oldChips = Chips;
        Chips += delta;
        if (Chips < 0) Chips = 0;
        var actualDelta      = Chips - oldChips; // 实际变化量
        // 如果是下注（减少筹码），CurrentBet 增加实际减少的数量
        if (actualDelta < 0) CurrentBet = -actualDelta;
    }

    // 新回合重置手牌和积分
    public void SetBlind(int value)
    {
        ModifyChips(-value);
    }

    public void AddChips(int delta)
    {
        Chips += delta;
    }

    public void ResetForNewGame()
    {
        HandCards.Clear();
        HasFolded  = false;
        HasActed   = false;
        IsAllIn    = false;
        CurrentBet = 0;
        Score      = 0;
    }

    public void ResetForNewRound()
    {
        Score = 0;
        if (HasFolded || IsAllIn)
            HasActed = true;
        else
            HasActed = false;
    }

    public void SetCurrentDice(List<DicePackage> dice)
    {
        foreach (var o in dice) dicePackger.Add(o);
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}