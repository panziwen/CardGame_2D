using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

public class TableSystem : BaseSystem
{
    private readonly List<CardCell>    _allCardCells = new();
    private          AllGameUseDataSet _allGameUseDataSet;
    private          EventCenter       _eventCenter;
    private          BettingSystem     _bettingSystem;
    private          GameOperation     _gameOperation;
    private          AnimationDisplay  _animationDisplay;
    private          GameState         _currentState = GameState.NotStarted;
    public           GameState         CurrentState => _currentState;
    private          BelongTo          _next;
    public           BelongTo          Belong => _next;
    private          int               _publicCardCount;


    public void Init(AllGameUseDataSet allGameUseDataSet, EventCenter eventCenter, AnimationDisplay animationDisplay,
                     GameOperation     gameOperation)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _eventCenter       = eventCenter;
        _gameOperation     = gameOperation;
        _animationDisplay  = animationDisplay;
    }

    private int              PlayerCardCount => _curGameData.PlayerAtt.HandCards.Count;
    private int              NpcCardCount    => _curGameData.NpcAtt.HandCards.Count;
    public  CharacterPackage PlayerAtt       => _curGameData.PlayerAtt;
    public  CharacterPackage NpcAtt          => _curGameData.NpcAtt;

    public TableView         Table           { get; private set; }
    public List<CardPackage> PublicCardCells { get; } = new();
    public List<DicePackage> PublicDiceCells => _publicDiceCells;
    public List<DicePackage> UsedDiceCells   => _usedDiceCells;

    private List<DicePackage> _publicDiceCells = new();
    private List<DicePackage> _usedDiceCells   = new();
    public  CurGameData       CurGameData => _curGameData;
    private CurGameData       _curGameData = new();
    private CardSystem        _cardSystem;
    private DiceSystem        _diceSystem;
    public  CardSystem        CardSystem          => _cardSystem;
    public  DiceSystem        DiceSystem          => _diceSystem;
    public  bool              CanContinueThisGame => _curGameData.CanContinueThisGame;

    public void Connect(Character  player, Character npc, BettingSystem bettingSystem,
                        CardSystem cardSystem,
                        DiceSystem diceSystem)
    {
        _curGameData.Init(player, npc);
        _bettingSystem = bettingSystem;
        _cardSystem    = cardSystem;
        _diceSystem    = diceSystem;
    }

    public void CreateDiceOBJ(DicePackage dicePackage)
    {
        if (Table != null)
        {
            Table.CreateDice(dicePackage);
        }
    }

    public void CreateTable()
    {
        Table = Object.Instantiate(_allGameUseDataSet.Table, Vector3.zero, Quaternion.identity);
        if (Table != null)
            Table.Init(this, _animationDisplay, _allGameUseDataSet, () =>
            {
                Table.Show();
                _eventCenter.TableInit.Invoke();
            });
    }


    public void SetCards(List<CardCell> cards, BelongTo belong)
    {
        foreach (var data in cards)
        {
            _allCardCells.Add(data);
            switch (belong)
            {
                case BelongTo.Player:
                    Table.playerCardBoxParent.SetCell(data);
                    _animationDisplay.AddCard(data);
                    break;
                case BelongTo.Npc:
                    Table.npcCardBoxParent.SetCell(data);
                    break;
                case BelongTo.Public:
                    Table.publicCardBoxParent.SetCell(data);
                    PublicCardCells.Add(data.Package);
                    break;
            }
        }
    }

    public BelongTo SetBelongTo(GameState curState)
    {
        _currentState = curState;
        // 只处理发底牌阶段（DealHoleCards）
        if (_currentState == GameState.DealHoleCards)
        {
            // 若发牌结束直接重置并返回 No
            if (PlayerCardCount >= _gameOperation.PlayerPokerCount && NpcCardCount >= _gameOperation.NpcPokerCount)
            {
                _next = BelongTo.No;
                return _next;
            }

            // 首次决定谁先发
            if (_next == BelongTo.No) _next = PlayerAtt.IsDealer ? BelongTo.Npc : BelongTo.Player;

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
            var limit = _currentState is GameState.DealFlop
                            ? _gameOperation.DealFlopPublicPokerLimit
                            : _gameOperation.OtherPublicPokerLimit;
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
        _curGameData.ClearPot(playerScore, npcScore);
    }

    public void FlipCard()
    {
        //node 临时用
        PlayerAtt.Self.PushAllPoker();
        NpcAtt.Self.PushAllPoker();
        foreach (var card in PublicCardCells.Where(card => card.Parent.CardFont._isFaceUp == false))
        {
            _cardSystem.PushCard(card);
        }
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
        foreach (var o in dices.Where(o => _publicDiceCells.Contains(o) == false))
        {
            _publicDiceCells.Add(o);
        }
    }

    public List<DicePackage> GetRandomDice(int count = 1)
    {
        var result = new List<DicePackage>();
        if (_publicDiceCells.Count <= _gameOperation.PublicPoolDiceMinCount && _usedDiceCells.Any())
        {
            _publicDiceCells.AddRange(_usedDiceCells);
            _usedDiceCells.Clear();
        }

        for (int i = 0; i < count; i++)
        {
            result.Add(_publicDiceCells.RandomList().FirstOrDefault());
        }

        return result;
    }

    public void RemovePublicDice(List<DicePackage> dices)
    {
        foreach (var dice in dices) RemovePublicDice(dice);
    }

    public void AddUsedDice(List<DicePackage> dices)
    {
        _usedDiceCells.AddRange(dices);
    }

    private void RemovePublicDice(DicePackage dices)
    {
        _publicDiceCells.Remove(dices);
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}