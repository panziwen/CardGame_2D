using System;
using System.Collections.Generic;
using System.Linq;
using Org.BouncyCastle.Security;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public class TableSystem : BaseSystem
{
    public  List<CardCell>     _allCardCells = new();
    private AllGameUseDataSet  _allGameUseDataSet;
    private BettingSystem      _bettingSystem;
    private GameOperation      _gameOperation;
    public  GameState          CurrentState    { get; private set; } = GameState.NotStarted;
    public  GameOperation      GameOperation   => _gameOperation;
    private int                PlayerCardCount => DataStream.I.PlayerAtt.HandCards.Count;
    private int                NpcCardCount    => DataStream.I.NpcAtt.HandCards.Count;
    public  CharacterAttribute PlayerAtt       => DataStream.I.PlayerAtt;
    public  CharacterAttribute NpcAtt          => DataStream.I.NpcAtt;

    public TableView           Table           { get; private set; }
    public List<CardAttribute> PublicCardCells { get; } = new();
    public List<DiceAttribute> PublicDiceCells { get; } = new();

    public List<DiceAttribute> UsedDiceCells { get; } = new();


    public CardSystem CardSystem { get; private set; }

    public DiceSystem DiceSystem { get; private set; }

    public  bool           CanContinueThisGame => DataStream.I.CanContinueThisGame;
    private List<BelongTo> _lastDealBelongTo = new();
    private BelongTo       LastDealBelongTo => _lastDealBelongTo.LastOrDefault();
    private BelongTo       _belongTo;

    public void Init(AllGameUseDataSet allGameUseDataSet, GameOperation gameOperation)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _gameOperation     = gameOperation;
        EventListener();
    }

    public void SetCharacter()
    {
        DataStream.I.CurGameSaveData.Init();
        _bettingSystem.NewGameInit();
    }

    public void Connect(BettingSystem bettingSystem, CardSystem cardSystem, DiceSystem diceSystem)
    {
        _bettingSystem = bettingSystem;
        CardSystem     = cardSystem;
        DiceSystem     = diceSystem;
    }

    public void CreateDiceOBJ(DiceAttribute diceAttribute)
    {
        if (Table != null) Table.CreateDice(diceAttribute);
    }

    public void CreateTable()
    {
        Table = Object.Instantiate(_allGameUseDataSet.Table, Vector3.zero, Quaternion.identity);
        if (Table != null)
            Table.Init(this, _allGameUseDataSet, () =>
            {
                Table.Show();
                DataStream.I.EventCenter.EndTableInit.Invoke();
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
        GlobalEventCenter.DrawCard.Invoke();
    }

    private void GetCard(CardCell card)
    {
        _allCardCells.Add(card);
        SetOwner(card);

        //todo 这个后面调整 放在cardcell中
        OBJAnimationUtil.SendCardUI(card,
                                    _gameOperation.DealStartPos,
                                    card.box.posOrigin,
                                    AfterDealCheck);
    }

    private void AfterDealCheck()
    {
        SetBelongTo(CurrentState);
        if (_belongTo != BelongTo.No)
        {
            DrawCard();
        }
        else
        {
            if (CurrentState != GameState.DealHoleCards && LastDealBelongTo == BelongTo.Public)
            {
                var data = PublicCardCells.Where(d => d.Parent.IsFaceUp == false);
                foreach (var o in data)
                {
                    if (data.LastOrDefault() == o)
                    {
                        OBJAnimationUtil.FlipAni(o.Parent, () =>
                        {
                            o.Parent.ShowAndHide();
                            CheckNextState();
                        });
                    }
                    else
                    {
                        OBJAnimationUtil.FlipAni(o.Parent, o.Parent.ShowAndHide);
                    }
                }

                return;
            }

            var data2 = PlayerAtt.HandCards.Select(d => d.Parent).ToList();
            foreach (var cardCell in data2)
            {
                if (data2.LastOrDefault() == cardCell)
                {
                    OBJAnimationUtil.FlipAni(cardCell, () =>
                    {
                        cardCell.ShowAndHide();
                        CheckNextState();
                    });
                }
                else
                {
                    OBJAnimationUtil.FlipAni(cardCell, cardCell.ShowAndHide);
                }
            }
        }
    }

    public void CheckNextState()
    {
        if (CurrentState == GameState.DealHoleCards && PlayerAtt.AllCardInHandHadChecked)
        {
            DataStream.I.EventCenter.OnPhaseCompleted.Invoke();
        }

        if (CurrentState == GameState.DealFlop && PublicCardCells.Count >= 3 &&
            PublicCardCells.Any(d => d.Parent.IsFaceUp))
        {
            DataStream.I.EventCenter.OnPhaseCompleted.Invoke();
        }

        if (CurrentState == GameState.DealTurn && PublicCardCells.Count >= 4 &&
            PublicCardCells.Any(d => d.Parent.IsFaceUp))
        {
            DataStream.I.EventCenter.OnPhaseCompleted.Invoke();
        }

        if (CurrentState == GameState.DealRiver && PublicCardCells.Count >= 5 &&
            PublicCardCells.Any(d => d.Parent.IsFaceUp))
        {
            DataStream.I.EventCenter.OnPhaseCompleted.Invoke();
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


    public void SetBelongToNext(BelongTo belong)
    {
        _belongTo = belong;
    }

    public void GetChips(float playerScore, int npcScore)
    {
        DataStream.I.CurGameSaveData.ClearPot(playerScore, npcScore);
    }

    public void FlipAllCard() //todo 放到卡牌中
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
            GlobalEventCenter.FlopCardUp.Invoke();

            // foreach (var o in PlayerAtt.HandCards.Where(d => d.Parent.IsFaceUp == false)) CardSystem.PushCard(o);
            // foreach (var o in NpcAtt.HandCards.Where(d => d.Parent.IsFaceUp    == false)) CardSystem.PushCard(o);
            // foreach (var card in PublicCardCells.Where(card => card.Parent.IsFaceUp == false))
            //     CardSystem.PushCard(card);
        }
    }

    public void ReTurn()
    {
        Table.DestroyAllCard();
        PublicCardCells.Clear();
    }

    public void SetAllDice(List<DiceAttribute> dices)
    {
        foreach (var o in dices.Where(o => PublicDiceCells.Contains(o) == false))
        {
            PublicDiceCells.Add(o);
            DataStream.I.AddPublicDice(o);
        }
    }

    public List<DiceAttribute> GetRandomDice(int count = 1)
    {
        var result = new List<DiceAttribute>();
        if (PublicDiceCells.Count <= _gameOperation.PublicPoolDiceMinCount && UsedDiceCells.Any())
        {
            PublicDiceCells.AddRange(UsedDiceCells);
            UsedDiceCells.Clear();
        }

        for (var i = 0; i < count; i++) result.Add(PublicDiceCells.RandomList().FirstOrDefault());

        return result;
    }

    public void RemovePublicDice(List<DiceAttribute> dices)
    {
        foreach (var dice in dices) RemovePublicDice(dice);
    }

    public void AddUsedDice(List<DiceAttribute> dices)
    {
        UsedDiceCells.AddRange(dices);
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
    }

    // 防止重复绑定：一次性回调包装
    private void OnTableInitedOnce()
    {
        GlobalEventCenter.EndTableInit.RemoveListener(OnTableInitedOnce);
        GlobalEventCenter.StartCardInit.Invoke();
        GlobalEventCenter.StartDiceInit.Invoke();
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }
}