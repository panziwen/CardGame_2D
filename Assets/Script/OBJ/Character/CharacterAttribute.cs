using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 角色数据包，管理如筹码、手牌、积分等基础信息
public class CharacterAttribute : BaseSystem
{
    public  EventCenter                    Event => Self.Event;
    private CharacterData                  _characterData;
    public  string                         CharacterName;       // 角色名称（例如"Player1"、"AI1"）
    public  List<DiceAttribute>            dicePackger = new(); // 骰子
    public  CharacterAttribute             Enemy;               // 当前正在下注筹码数
    public  List<CardAttribute>            HandCards = new();   // 当前手牌列表
    public  bool                           HasUsedDice;         // 
    public  bool                           HasActed;            // 当前回合是否已行动
    public  ActionType                     ActionType;
    public  Character                      Self;
    public  AILevel                        AILevel = AILevel.Junior;
    public  CharacterData                  Data => Self?.Data;
    public  List<(Suits suit, int number)> allCardsState = new();
    public  int                            WantToBet;

    public SaveSystemClass.CharacterSaveData SelfSaveData =>
        IsPlayer ? DataStream.I.PlayerSaveData : DataStream.I.NpcSaveData;

    public bool IsPlayer => Self.IsPlayer; // 是否是玩家本身

    public int CurrentBet { get; private set; }

    public int Chips
    {
        get => SelfSaveData.Chips;
        set => SelfSaveData.Chips = value;
    }

    public int DiceCount => dicePackger.Count; // 当前积分（用于累计得分或升级）

    // 初始化角色属性（创建角色或新游戏开始时调用）
    public void Init(CharacterData characterData, Character self)
    {
        Self           = self;
        _characterData = characterData;
        CharacterName  = _characterData.f_CharacterName;
        HandCards.Clear();
        SelfSaveData.Score = 0;
        EventListener();
        Debug.Log($"{Self.CType.ToString()},角色属性初始化完毕");
        Debug.Log($"角色名字:{characterData.f_CharacterName}");
        Debug.Log($"角色资产:{characterData.f_Chips}");
        Debug.Log($"角色能力:{characterData.f_Dis}");
    }

    public void Init(SaveSystemClass.CharacterSaveData characterSaveData)
    {
        EventListener();
    }

    public void SetEnemy(CharacterAttribute enemy)
    {
        Enemy = enemy;
    }

    private void AddCardToHand(CardCell card)
    {
        if (card != null)
        {
            if (HandCards.Contains(card.Attribute) == false)
            {
                HandCards.Add(card.Attribute);
                allCardsState.Add((card.Attribute.Suit, card.Attribute.NumberInt));
                card.owner = IsPlayer ? BelongTo.Player : BelongTo.Npc;
                DataStream.I.SetCardInHand(card.Attribute);
                if (card.owner == BelongTo.Npc)
                {
                    card.transform.rotation = Quaternion.Euler(0, 0, 180);
                }
            }
            else
            {
                Debug.LogException(new Exception("抽到了一张重复的卡"));
            }
        }
        else
        {
            Debug.LogException(new Exception("传入的卡牌为空,请假查生成卡牌的代码"));
        }
    }

    private void Bet()
    {
        if (IsPlayer)
        {
            if (Enemy.HasActed && DataStream.I.CurrentState == GameState.PreFlopBetting)
            {
                HasActed = true;
                GlobalEventCenter.RotateAction.Invoke();
            }

            GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingPanel);
        }
        else
            GlobalEventCenter.AIBet.Invoke(Self);
    }

    private void UseDice()
    {
        if (HasUsedDice) return;
        if (IsPlayer)
        {
            if (dicePackger.Count > 0)
            {
                GlobalUIManager.I.gamePanel_InGame.EnableDiceBtn();
                GlobalUIManager.gamePanel_InGame.dice.self.onClick.RemoveAllListeners();
                GlobalUIManager.gamePanel_InGame.dice.self.onClick.AddListener(() => { Debug.LogError("点击使用骰子"); });
                Debug.Log("轮到玩家使用骰子");
                GlobalUIManager.ShowPanel(SceneInterfacePanel.DicePanel);
                return;
                var dice = dicePackger.FirstOrDefault();
                ExecuteUseDice(dice);
            }
        }
        else
        {
            GlobalEventCenter.AIUseDice.Invoke(Self);
        }
    }

    public void ExecuteUseDice(DiceAttribute dice)
    {
        if (dice == null) return;
        Debug.Log($"{CharacterName}正在使用骰子: {dice.Sides}面");
        DataStream.I.RemoveCharacterDice(IsPlayer, dice);
        dicePackger.Remove(dice);
        dice.InitDice(Self);
        // 骰子使用后可能产生效果，比如改变手牌、增加点数等
        GlobalEventCenter.TableGetUsedDice.Invoke(new List<DiceAttribute> { dice });
    }

    // 修改筹码数（下注、结算等增减筹码时使用）
    // delta为变更值，可正可负，筹码不会低于0
    private void ModifyChips(int delta)
    {
        var oldChips = Chips;
        Chips += delta;
        if (Chips < 0) Chips = 0;
        var actualDelta      = Chips - oldChips; // 实际变化量

        Debug.Log($"ModifyChips called on {CharacterName}: delta={delta}, oldChips={oldChips}, newChips={Chips}, actualDelta={actualDelta}");

        // 如果是下注（减少筹码），CurrentBet 增加实际减少的数量
        if (actualDelta < 0)
        {
            CurrentBet += -actualDelta;
            Debug.Log($"Updated CurrentBet for {CharacterName}: CurrentBet={CurrentBet}");
        }

        GlobalUIManager.I.gamePanel_InGame?.RefreshData();
    }

    // 新回合重置手牌和积分

    private void AddChips(int delta)
    {
        Chips += delta;
    }

    private void ResetForNewRound()
    {
        SelfSaveData.Score = 0;
        HasActed = (ActionType is ActionType.Fold or ActionType.AllIn) ||
                   (Enemy.ActionType is ActionType.Fold);
        CurrentBet = 0;
    }

    private void SetCurrentDice(List<DiceAttribute> dice)
    {
        foreach (var o in dice)
        {
            dicePackger.Add(o);
            DataStream.I.AddCharacterDice(Self.IsPlayer, o);
        }
    }

    private void NewTurnReset()
    {
        Debug.Log($"{CharacterName} 正在重置新回合属性...");
        HandCards.Clear();
        allCardsState.Clear();
        if (SelfSaveData != null)
        {
            SelfSaveData.CardInHand.Clear();
            SelfSaveData.Score = 0;
        }

        ActionType  = ActionType.None;
        HasActed    = false;
        CurrentBet  = 0;
        HasUsedDice = false;
    }

    protected sealed override void EventListener()
    {
        GlobalEventCenter.CharacterNewTurnReset.AddListener(NewTurnReset);
        Event.CharacterAddChips.AddListener(AddChips);
        Event.CharacterModifyChips.AddListener(ModifyChips);
        Event.CharacterResetForNewRound.AddListener(ResetForNewRound);
        Event.CharacterSetCurrentDice.AddListener(SetCurrentDice);
        Event.CharacterBet.AddListener(Bet);
        Event.CharacterAddCardToHand.AddListener(AddCardToHand);
        Event.CharacterUseDice.AddListener(UseDice);
    }
}