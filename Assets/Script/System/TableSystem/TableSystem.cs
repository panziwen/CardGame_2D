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
    private GameOperation       _gameOperation;
    private GameState           CurrentState        { get; set; } = GameState.NotStarted;
    private int                 PlayerCardCount     => DataStream.I.PlayerAtt.HandCards.Count;
    private int                 NpcCardCount        => DataStream.I.NpcAtt.HandCards.Count;
    private CharacterAttribute  PlayerAtt           => DataStream.I.PlayerAtt;
    private CharacterAttribute  NpcAtt              => DataStream.I.NpcAtt;
    public  TableView           Table               { get; private set; }
    public  List<CardAttribute> PublicCardCells     { get; } = new();
    public  List<DiceAttribute> PublicDiceCells     { get; } = new();
    public  List<DiceAttribute> UsedDiceCells       { get; } = new();
    private List<BelongTo>      _lastDealBelongTo = new();
    private BelongTo            LastDealBelongTo => _lastDealBelongTo.LastOrDefault();
    private BelongTo            _belongTo;

    public void Init(AllGameUseDataSet allGameUseDataSet, GameOperation gameOperation)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _gameOperation     = gameOperation;
        EventListener();
    }


    public List<DiceAttribute> GetRandomDice(int count = 1)
    {
        var result = new List<DiceAttribute>();
        if (PublicDiceCells.Count <= _gameOperation.PublicPoolDiceMinCount && UsedDiceCells.Any())
        {
            PublicDiceCells.AddRange(UsedDiceCells);
            UsedDiceCells.Clear();
        }

        for (var i = 0; i < count; i++)
        {
            var dice = PublicDiceCells.RandomList().FirstOrDefault();
            if (dice != null)
            {
                result.Add(dice);
            }
            else
            {
                Debug.LogException(new Exception("Dice is Null,Place Check"));
            }
        }

        return result;
    }

    private void SetAllDice(List<DiceAttribute> dices)
    {
        foreach (var o in dices.Where(o => PublicDiceCells.Contains(o) == false))
        {
            PublicDiceCells.Add(o);
            DataStream.I.AddPublicDice(o);
        }
    }

    private void RemovePublicDice(List<DiceAttribute> dices)
    {
        foreach (var dice in dices) RemovePublicDice(dice);
    }

    private void AddUsedDice(List<DiceAttribute> dices)
    {
        UsedDiceCells.AddRange(dices);
        foreach (var dice in dices) CreateDiceOBJ(dice);
    }

    private void CreateDiceOBJ(DiceAttribute diceAttribute)
    {
        if (Table != null) Table.CreateDice(diceAttribute);
    }

    private void ReTurn()
    {
        Table.DestroyAllCard();
        PublicCardCells.Clear();
        _lastDealBelongTo.Clear();
        _belongTo = BelongTo.No;
    }

    private void FlipAllCard()
    {
        if (PublicCardCells.Count < 5)
        {
            _belongTo = BelongTo.Public;
            for (int i = PublicCardCells.Count; i < 5; i++)
            {
                DrawCard();
            }
        }
        else
        {
            GlobalEventCenter.FlopCardUpInLine.Invoke();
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
            Table.Init(this, _allGameUseDataSet, () =>
            {
                Table.Show();
                GlobalEventCenter.EndTableInit.Invoke();
            });
    }

    private void SetBelongTo(GameState curState)
    {
        CurrentState = curState;

        switch (CurrentState)
        {
            case GameState.DealHoleCards:
                SetBelongToHoleCards();
                return;

            case GameState.DealFlop:
            case GameState.DealTurn:
            case GameState.DealRiver:
            case GameState.Showdown:
                SetBelongToPublicCards();
                return;

            default:
                _belongTo = BelongTo.No;
                return;
        }
    }

    /// <summary>
    /// 决定底牌阶段这一次牌应该发给谁（玩家 / NPC / 不再发）
    /// </summary>
    private void SetBelongToHoleCards()
    {
        // 双方都已满两张，直接结束
        if (PlayerCardCount >= 2 && NpcCardCount >= 2)
        {
            _belongTo = BelongTo.No;
            return;
        }

        // 首次发牌：谁牌少先发谁（常见为玩家先手）
        if (_lastDealBelongTo.Count == 0)
        {
            _belongTo = PlayerCardCount <= NpcCardCount
                            ? BelongTo.Player
                            : BelongTo.Npc;
            return;
        }

        // 之后交替发牌
        _belongTo = LastDealBelongTo switch
        {
            BelongTo.Player => BelongTo.Npc,
            BelongTo.Npc    => BelongTo.Player,
            _               => BelongTo.No
        };
    }

    /// <summary>
    /// 决定公共牌阶段这一张是否还需要发（需要则归 Public，不需要则 No）
    /// </summary>
    private void SetBelongToPublicCards()
    {
        var targetCount = GetTargetPublicCardCount(CurrentState);

        // 已经达到该阶段需要的公共牌数量，不再发牌
        _belongTo = PublicCardCells.Count >= targetCount
                        ? BelongTo.No
                        : BelongTo.Public;
    }

    /// <summary>
    /// 各阶段所需公共牌总数
    /// </summary>
    private int GetTargetPublicCardCount(GameState state) => state switch
    {
        GameState.DealFlop  => 3,
        GameState.DealTurn  => 4,
        GameState.DealRiver => 5,
        GameState.Showdown  => 5,
        _                   => 0
    };

    /// <summary>
    /// 是否属于发牌阶段（用于 DrawCard 的简单判断）
    /// </summary>
    private bool IsDealingState(GameState state) => state is
                                                        GameState.DealHoleCards or
                                                        GameState.DealFlop or
                                                        GameState.DealTurn or
                                                        GameState.DealRiver or
                                                        GameState.Showdown;

    private void DrawCard()
    {
        SetBelongTo(DataStream.I.CurrentState);
        if (_belongTo == BelongTo.No || !IsDealingState(CurrentState)) return;
        GlobalEventCenter.CardSystemDrawCard.Invoke();
    }

    private void GetCard(CardCell card)
    {
        _allCardCells.Add(card);
        SetOwner(card);
        card.Event.SendCardUI.Invoke();
    }

    private void AfterDealCheck()
    {
        SetBelongTo(CurrentState);
        if (_belongTo != BelongTo.No)
        {
            DrawCard();
        }
        else //todo 这里调整
        {
            if (CurrentState != GameState.DealHoleCards && LastDealBelongTo == BelongTo.Public)
            {
                var data = PublicCardCells.Where(d => d.Parent.IsFaceUp == false);
                foreach (var o in data)
                {
                    o.Parent.Event.FlopCardOne.Invoke(data.LastOrDefault() == o);
                }

                return;
            }

            var data2 = PlayerAtt.HandCards.Select(d => d.Parent).ToList();
            foreach (var cardCell in data2)
            {
                cardCell.Event.FlopCardOne.Invoke(data2.LastOrDefault() == cardCell);
            }
        }
    }

    private void CheckNextState()
    {
        if (CurrentState == GameState.DealHoleCards && PlayerAtt.AllCardInHandHadChecked)
        {
            GlobalEventCenter.OnPhaseCompleted.Invoke();
        }

        if (CurrentState == GameState.DealFlop && PublicCardCells.Count >= 3 &&
            PublicCardCells.Any(d => d.Parent.IsFaceUp))
        {
            GlobalEventCenter.OnPhaseCompleted.Invoke();
        }

        if (CurrentState == GameState.DealTurn && PublicCardCells.Count >= 4 &&
            PublicCardCells.Any(d => d.Parent.IsFaceUp))
        {
            GlobalEventCenter.OnPhaseCompleted.Invoke();
        }

        if (CurrentState == GameState.DealRiver && PublicCardCells.Count >= 5 &&
            PublicCardCells.Any(d => d.Parent.IsFaceUp))
        {
            GlobalEventCenter.OnPhaseCompleted.Invoke();
        }

        if (CurrentState == GameState.Showdown && PlayerAtt.HasActed && NpcAtt.HasActed)
        {
            FlipAllCard();
        }
    }

    private void SetOwner(CardCell card)
    {
        switch (_belongTo)
        {
            case BelongTo.Player:
                Table.playerCardBoxParent.SetCell(card);
                PlayerAtt.AddCardToHand(card);
                OBJAnimationUtil.AddCard(card);
                break;
            case BelongTo.Npc:
                Table.npcCardBoxParent.SetCell(card);
                NpcAtt.AddCardToHand(card);
                OBJAnimationUtil.AddCard(card);
                break;
            case BelongTo.Public:
                Table.publicCardBoxParent.SetCell(card);
                PublicCardCells.Add(card.Attribute);
                break;
        }

        _lastDealBelongTo.Add(_belongTo);
    }

    private void RemovePublicDice(DiceAttribute dice)
    {
        PublicDiceCells.Remove(dice);
        DataStream.I.RemovePublicDice(dice);
    }

    protected override void EventListener()
    {
        GlobalEventCenter.StartTableInit.AddListener(CreateTable);
        GlobalEventCenter.EndTableInit.AddListener(OnTableInitedOnce);
        GlobalEventCenter.TableCallCard.AddListener(DrawCard);
        GlobalEventCenter.TableGetCard.AddListener(GetCard);
        GlobalEventCenter.TableAfterDealCheck.AddListener(AfterDealCheck);
        GlobalEventCenter.TableCheckNextState.AddListener(CheckNextState);
        GlobalEventCenter.TableNewGameInit.AddListener(TableNewGameInit);
        GlobalEventCenter.TableFlipAllCard.AddListener(FlipAllCard);
        GlobalEventCenter.TableReTurn.AddListener(ReTurn);
        GlobalEventCenter.TableGetUsedDice.AddListener(AddUsedDice);
        GlobalEventCenter.TableRemovePublicDice.AddListener(RemovePublicDice);
        GlobalEventCenter.TableSetAllDice.AddListener(SetAllDice);
    }

    // 防止重复绑定：一次性回调包装
    private void OnTableInitedOnce()
    {
        GlobalEventCenter.EndTableInit.RemoveListener(OnTableInitedOnce);
        GlobalEventCenter.StartGameCardSystemInit.Invoke();
        GlobalEventCenter.StartDiceInit.Invoke();
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }
}