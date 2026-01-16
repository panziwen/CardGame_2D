using System;
using System.Collections.Generic;
using System.Linq;
using Org.BouncyCastle.Security;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public class TableSystem : BaseSystem
{
    private List<CardCell>      _allCardCells = new();
    private AllGameUseDataSet   _allGameUseDataSet;
    private GameState           CurrentState    { get; set; } = GameState.NotStarted;
    private int                 PlayerCardCount => DataStream.I.PlayerAtt.HandCards.Count;
    private int                 NpcCardCount    => DataStream.I.NpcAtt.HandCards.Count;
    private CharacterAttribute  PlayerAtt       => DataStream.I.PlayerAtt;
    private CharacterAttribute  NpcAtt          => DataStream.I.NpcAtt;
    private TableView           Table           { get; set; }
    private List<CardAttribute> PublicCardCells { get; } = new();
    private List<DiceAttribute> _publicDiceCells  = new();
    private List<DiceAttribute> _usedDiceCells    = new();
    private List<BelongTo>      _lastDealBelongTo = new();
    private BelongTo            LastDealBelongTo => _lastDealBelongTo.LastOrDefault();
    private BelongTo            _belongTo;

    private int      _phaseTargetCount;
    private int      _phaseDealtCount;
    private BelongTo _currentBelong;

    public void Init(AllGameUseDataSet allGameUseDataSet)
    {
        _allGameUseDataSet = allGameUseDataSet;
        EventListener();
    }

    private void SetAllDice(List<DiceAttribute> dices)
    {
        _publicDiceCells = dices;
    }

    private void AddUsedDice(List<DiceAttribute> dices)
    {
        _usedDiceCells.AddRange(dices);
        foreach (var dice in dices) CreateDiceOBJ(dice);
        Debug.Log($"当前公共骰子剩余数量{_publicDiceCells.Count}\n当前用过的骰子池数量{_usedDiceCells.Count}");
    }

    private void CreateDiceOBJ(DiceAttribute diceAttribute)
    {
        if (Table != null) Table.CreateDice(diceAttribute);
    }

    private void ReTurn()
    {
        Table.DestroyAllCard();
        _allCardCells.Clear();
        PublicCardCells.Clear();
        _lastDealBelongTo.Clear();
        _belongTo = BelongTo.No;
        OBJAnimationUtil.ClearHand(); // 清理动画工具中的卡牌缓存
    }

    private void FlipAllCard()
    {
        if (PublicCardCells.Count < 5)
        {
            _belongTo = BelongTo.Public;
            for (int i = PublicCardCells.Count; i < 5; i++)
            {
                DrawOneCard();
            }
        }
    }

    private void TableNewGameInit()
    {
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke();
        GlobalEventCenter.BettingSystemNewGameInit.Invoke();
        _lastDealBelongTo.Clear();
        _belongTo = BelongTo.No;
    }

    private void CreateTable()
    {
        Table = Object.Instantiate(_allGameUseDataSet.Table, Vector3.zero, Quaternion.identity);
        if (Table != null)
            Table.Init(_allGameUseDataSet, () =>
            {
                Table.Show();
                GlobalEventCenter.EndTableInit.Invoke();
            });
    }

    private void StartDealPhase(GameState phase)
    {
        CurrentState      = phase;
        _phaseDealtCount  = 0;
        _phaseTargetCount = GetPhaseTargetCount(phase);
        _lastDealBelongTo.Clear();
        _currentBelong = BelongTo.No;

        // 在发牌阶段开始前，根据阶段类型进行烧卡（Burn card）处理
        // 一般德州规则在发 Flop/Turn/River 前各烧一张牌
        if (phase == GameState.DealFlop || phase == GameState.DealTurn || phase == GameState.DealRiver)
        {
            GlobalEventCenter.CardSystemBurnCard.Invoke();
        }

        TryDealNext();
    }

    private int GetPhaseTargetCount(GameState state) => state switch
    {
        GameState.DealHoleCards => 4, // 玩家2 + NPC2
        GameState.DealFlop      => 3,
        GameState.DealTurn      => 1,
        GameState.DealRiver     => 1,
        GameState.Showdown      => 0,
        _                       => 0
    };

    private void TryDealNext()
    {
        if (_phaseDealtCount >= _phaseTargetCount)
        {
            // 如果是在发公共牌，需要检查是否所有牌都翻开并停止翻转
            if (CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
            {
                if (PublicCardCells.Count >= GetPublicTargetCount(CurrentState) &&
                    _allCardCells.Where(c => c.owner == BelongTo.Public).All(c => c.IsFaceUp && !c.IsFlipping))
                {
                    OnDealPhaseFinished();
                }

                // 否则等待 TableAfterDealCheck (来自 FlipAni 的回调) 再次触发此方法
                return;
            }

            OnDealPhaseFinished();
            return;
        }

        _currentBelong = CalcNextBelong();
        if (_currentBelong == BelongTo.No)
        {
            OnDealPhaseFinished();
            return;
        }

        DrawOneCard();
    }

    private int GetPublicTargetCount(GameState state) => state switch
    {
        GameState.DealFlop  => 3,
        GameState.DealTurn  => 4,
        GameState.DealRiver => 5,
        _                   => 0
    };

    private void OnOneCardDealt()
    {
        _phaseDealtCount++;
        _lastDealBelongTo.Add(_currentBelong);
        TryDealNext();
    }

    private void DrawOneCard()
    {
        GlobalEventCenter.CardSystemDrawCard.Invoke();
    }

    private BelongTo CalcNextBelong()
    {
        if (CurrentState == GameState.DealHoleCards)
        {
            if (PlayerCardCount >= 2 && NpcCardCount >= 2)
                return BelongTo.No;

            if (_lastDealBelongTo.Count == 0)
                return PlayerCardCount <= NpcCardCount ? BelongTo.Player : BelongTo.Npc;

            return LastDealBelongTo == BelongTo.Player ? BelongTo.Npc : BelongTo.Player;
        }

        if (CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
        {
            return BelongTo.Public;
        }

        return BelongTo.No;
    }

    private void GetCard(CardCell card)
    {
        _allCardCells.Add(card);
        SetOwner(card);
        if (card.box != null)
        {
            card.Event.SendCardUI.Invoke();
        }
        else
        {
            Debug.LogError($"Card {card.Attribute.ID} could not be assigned to a box for owner {_currentBelong}. CurrentState: {CurrentState}");
        }
    }

    private void SetOwner(CardCell card)
    {
        card.owner = _currentBelong;
        switch (_currentBelong)
        {
            case BelongTo.Player:
                Table.playerCardBoxParent.SetCell(card);
                PlayerAtt.Event.CharacterAddCardToHand.Invoke(card);
                break;
            case BelongTo.Npc:
                Table.npcCardBoxParent.SetCell(card);
                NpcAtt.Event.CharacterAddCardToHand.Invoke(card);
                break;
            case BelongTo.Public:
                Table.publicCardBoxParent.SetCell(card);
                PublicCardCells.Add(card.Attribute);
                DataStream.I.SetCardInHand(card.Attribute);
                break;
        }
    }

    private void CheckNextState()
    {
        if (CurrentState == GameState.DealHoleCards && PlayerAtt.AllCardInHandHadChecked)
        {
            OnDealPhaseFinished();
        }

        if (CurrentState == GameState.DealFlop && PublicCardCells.Count >= 3 &&
            _allCardCells.Where(c => c.owner == BelongTo.Public).All(c => c.IsFaceUp && !c.IsFlipping))
        {
            OnDealPhaseFinished();
        }

        if (CurrentState == GameState.DealTurn && PublicCardCells.Count >= 4 &&
            _allCardCells.Where(c => c.owner == BelongTo.Public).All(c => c.IsFaceUp && !c.IsFlipping))
        {
            OnDealPhaseFinished();
        }

        if (CurrentState == GameState.DealRiver && PublicCardCells.Count >= 5 &&
            _allCardCells.Where(c => c.owner == BelongTo.Public).All(c => c.IsFaceUp && !c.IsFlipping))
        {
            OnDealPhaseFinished();
        }

        if (CurrentState == GameState.Showdown && PlayerAtt.HasActed && NpcAtt.HasActed)
        {
            OnDealPhaseFinished();

            var data = _allCardCells.Find(d => !d.IsFlipping && !d.IsFaceUp);
            if (data != null)
            {
                FlipAllCard();
            }
        }
    }

    private void OnDealPhaseFinished()
    {
        // 增加防御性检查，确保公共牌发完且翻开
        if (CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
        {
            var publicCards = _allCardCells.Where(c => c.owner == BelongTo.Public).ToList();
            if (publicCards.Count < GetPublicTargetCount(CurrentState) ||
                publicCards.Any(c => !c.IsFaceUp || c.IsFlipping))
            {
                return;
            }
        }

        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    protected override void EventListener()
    {
        GlobalEventCenter.StartTableInit.AddListener(CreateTable);
        GlobalEventCenter.EndTableInit.AddListener(OnTableInitedOnce);
        GlobalEventCenter.TableCallCard.AddListener(StartDealPhase);
        GlobalEventCenter.TableGetCard.AddListener(GetCard);
        GlobalEventCenter.TableAfterDealCheck.AddListener(OnOneCardDealt);
        GlobalEventCenter.TableNewGameInit.AddListener(TableNewGameInit);
        GlobalEventCenter.TableFlipAllCard.AddListener(FlipAllCard);
        GlobalEventCenter.TableReTurn.AddListener(ReTurn);
        GlobalEventCenter.TableGetUsedDice.AddListener(AddUsedDice);
        GlobalEventCenter.TableSetAllDice.AddListener(SetAllDice);
    }

    private void OnTableInitedOnce()
    {
        GlobalEventCenter.EndTableInit.RemoveListener(OnTableInitedOnce);
        GlobalEventCenter.StartGameCardSystemInit.Invoke();
        GlobalEventCenter.StartGameDiceSystemInit.Invoke();
    }
}