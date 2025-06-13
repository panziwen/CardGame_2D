using System;
using System.Collections.Generic;
using System.Linq;
using ExcleTool;
using UnityEngine;
using Object = UnityEngine.Object;

public class TableSystem : BaseSystem
{
    private readonly List<CardCell>    _allCardCells = new();
    private readonly AllGameUseDataSet _allGameUseDataSet;
    private readonly EventCenter       _eventCenter;
    private          BettingSystem     _bettingSystem;
    private          GameState         _currentState = GameState.NotStarted;
    private          List<PokerData>   _deck;
    private          BelongTo          _next;
    private          int               _publicCardCount;


    public TableSystem(AllGameUseDataSet allGameUseDataSet, EventCenter eventCenter)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _eventCenter       = eventCenter;
    }

    private int              PlayerCardCount => CurGameData.Player.HandCards.Count;
    private int              NpcCardCount    => CurGameData.Npc.HandCards.Count;
    private CharacterPackage Player          => CurGameData.Player;
    private CharacterPackage Npc             => CurGameData.Npc;
    public  TableView        Table           { get; private set; }

    public List<CardPackage> PublicCardCells { get; } = new();

    public List<DicePackage> PublicDiceCells { get; } = new();

    public CurGameData CurGameData { get; } = new();

    public bool CanContinueThisGame => CurGameData.CanContinueThisGame;

    public void Init(CharacterPackage player, CharacterPackage npc, BettingSystem bettingSystem)
    {
        CurGameData.Init(player, npc);
        _bettingSystem = bettingSystem;
    }

    public void CreateTable()
    {
        Table = Object.Instantiate(_allGameUseDataSet.Table, Vector3.zero, Quaternion.identity);
        if (Table != null)
            Table.Init(this, () =>
            {
                Table.Show();
                _eventCenter.TableInit.Invoke();
            });
    }

    public void SetCards(List<PokerData> cards)
    {
        foreach (var data in cards)
        {
            var card = Object.Instantiate(_allGameUseDataSet.Card);
            var flip = CanFlip();
            card.CardInit(data, flip, _next);
            _allCardCells.Add(card);

            // 这里根据归属地，放到不同的区域
            switch (_next)
            {
                case BelongTo.Player:
                    Table.playerCardBoxParent.SetCell(card);
                    Player.HandCards.Add(card.Package);
                    break;
                case BelongTo.Npc:
                    Table.npcCardBoxParent.SetCell(card);
                    Npc.HandCards.Add(card.Package);
                    break;
                case BelongTo.Public:
                    Table.publicCardBoxParent.SetCell(card);
                    PublicCardCells.Add(card.Package);
                    break;
            }
        }

        bool CanFlip()
        {
            if (_currentState == GameState.DealHoleCards) return false;

            if (_currentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver) return true;

            return false;
        }
    }

    public void SetCardData(List<PokerData> pokerData)
    {
        _deck = pokerData;
    }

    public BelongTo SetBelongTo(GameState curState)
    {
        _currentState = curState;
        // 只处理发底牌阶段（DealHoleCards）
        if (_currentState == GameState.DealHoleCards)
        {
            // 若发牌结束直接重置并返回 No
            if (PlayerCardCount >= 2 && NpcCardCount >= 2)
            {
                _next = BelongTo.No;
                return _next;
            }

            // 首次决定谁先发
            if (_next == BelongTo.No) _next = Player.IsDealer ? BelongTo.Npc : BelongTo.Player;

            var current = _next;

            // 发牌 & 计数
            if (current == BelongTo.Player)
                // 下一个该NPC
                _next = BelongTo.Npc;
            else if (current == BelongTo.Npc)
                // 下一个该Player
                _next = BelongTo.Player;

            return current;
        }

        if (_currentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
        {
            var limit = _currentState is GameState.DealFlop ? 3 : 1;
            if (_publicCardCount >= limit)
            {
                _publicCardCount = 0;
                _next            = BelongTo.No;
                return _next;
            }

            _publicCardCount += 1;
            _next            =  BelongTo.Public;
            return _next;
        }

        return BelongTo.No;
    }

    public void SetBelongToNext(BelongTo belongto)
    {
        _next = belongto;
    }

    public void GetChips(float playerScore, int npcScore)
    {
        CurGameData.ClearPot(playerScore, npcScore);
    }

    public void FlipCard()
    {
        //node 临时用

        foreach (var card in _allCardCells.Where(card => card.CardFont._isFaceUp == false)) card.FlipCard();
    }

    public void ReTurn()
    {
        Table.DestroyAllCard();
        PublicCardCells.Clear();
        _publicCardCount = 0;
        _next            = BelongTo.No;
    }

    public void SetAllDice(List<DicePackage> dices)
    {
        foreach (var o in dices.Where(o => PublicDiceCells.Contains(o) == false))
        {
            var dice = Object.Instantiate(_allGameUseDataSet.Dice);
            dice.Init(o);
            PublicDiceCells.Add(o);
        }
    }

    public void RemovePublicDice(List<DicePackage> dices)
    {
        foreach (var dice in dices) RemovePublicDice(dice);
    }

    public void RemovePublicDice(DicePackage dices)
    {
        PublicDiceCells.Remove(dices);
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}