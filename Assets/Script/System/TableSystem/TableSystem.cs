using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

public class TableSystem : BaseSystem
{
    private readonly List<CardCell> _allCardCells = new();

    private AllGameUseDataSet _allGameUseDataSet;
    private AnimationDisplay  _animationDisplay;
    private BettingSystem     _bettingSystem;
    private EventCenter       _eventCenter;
    private GameOperation     _gameOperation;
    private int               _publicCardCount;
    public  GameState         CurrentState     { get; private set; } = GameState.NotStarted;
    public  AnimationDisplay  AnimationDisplay => _animationDisplay;
    public  BelongTo          Belong           { get; private set; }

    private int              PlayerCardCount => CurGameData.PlayerAtt.HandCards.Count;
    private int              NpcCardCount    => CurGameData.NpcAtt.HandCards.Count;
    public  CharacterPackage PlayerAtt       => CurGameData.PlayerAtt;
    public  CharacterPackage NpcAtt          => CurGameData.NpcAtt;

    public TableView         Table           { get; private set; }
    public List<CardPackage> PublicCardCells { get; } = new();
    public List<DicePackage> PublicDiceCells { get; } = new();

    public List<DicePackage> UsedDiceCells { get; } = new();

    public CurGameData CurGameData { get; } = new();

    public CardSystem CardSystem { get; private set; }

    public DiceSystem DiceSystem { get; private set; }

    public bool CanContinueThisGame => CurGameData.CanContinueThisGame;


    public void Init(AllGameUseDataSet allGameUseDataSet, EventCenter eventCenter, AnimationDisplay animationDisplay,
                     GameOperation     gameOperation)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _eventCenter       = eventCenter;
        _gameOperation     = gameOperation;
        _animationDisplay  = animationDisplay;
    }

    public void SetCharacter(Character player, Character npc)
    {
        CurGameData.Init(player, npc);
        _bettingSystem.NewGameInit();
    }

    public void Connect(BettingSystem bettingSystem, CardSystem cardSystem, DiceSystem diceSystem)
    {
        _bettingSystem = bettingSystem;
        CardSystem     = cardSystem;
        DiceSystem     = diceSystem;
    }

    public void CreateDiceOBJ(DicePackage dicePackage)
    {
        if (Table != null) Table.CreateDice(dicePackage);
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
                    _animationDisplay.AddCard(data);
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
        CurrentState = curState;
        // 只处理发底牌阶段（DealHoleCards）
        if (CurrentState == GameState.DealHoleCards)
        {
            // 若发牌结束直接重置并返回 No
            if (PlayerCardCount >= _gameOperation.PlayerPokerCount && NpcCardCount >= _gameOperation.NpcPokerCount)
            {
                Belong = BelongTo.No;
                return Belong;
            }

            // 首次决定谁先发
            if (Belong == BelongTo.No) Belong = PlayerAtt.IsDealer ? BelongTo.Npc : BelongTo.Player;

            var current = Belong;

            // 发牌 & 计数
            if (current == BelongTo.Player)
                // 下一个该NPC
                Belong = BelongTo.Npc;
            else if (current == BelongTo.Npc)
                // 下一个该Player
                Belong = BelongTo.Player;

            return current;
        }

        if (CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
        {
            var limit = CurrentState is GameState.DealFlop
                            ? _gameOperation.DealFlopPublicPokerLimit
                            : _gameOperation.OtherPublicPokerLimit;
            if (_publicCardCount >= limit)
            {
                _publicCardCount = 0;
                Belong           = BelongTo.No;
                return Belong;
            }

            _publicCardCount += 1;
            Belong           =  BelongTo.Public;
            return Belong;
        }

        return BelongTo.No;
    }

    public void SetBelongToNext(BelongTo belongto)
    {
        Belong = belongto;
    }

    public void GetChips(float playerScore, int npcScore)
    {
        CurGameData.ClearPot(playerScore, npcScore);
    }

    public void FlipCard()
    {
        //node 临时用
        PlayerAtt.Self.PushAllPoker();
        NpcAtt.Self.PushAllPoker();
        foreach (var card in PublicCardCells.Where(card => card.Parent.CardFont._isFaceUp == false))
            CardSystem.PushCard(card);
    }

    public void ReTurn()
    {
        Table.DestroyAllCard();
        PublicCardCells.Clear();
        _publicCardCount = 0;
        Belong           = BelongTo.No;
    }

    public void SetAllDice(List<DicePackage> dices)
    {
        foreach (var o in dices.Where(o => PublicDiceCells.Contains(o) == false)) PublicDiceCells.Add(o);
    }

    public List<DicePackage> GetRandomDice(int count = 1)
    {
        var result = new List<DicePackage>();
        if (PublicDiceCells.Count <= _gameOperation.PublicPoolDiceMinCount && UsedDiceCells.Any())
        {
            PublicDiceCells.AddRange(UsedDiceCells);
            UsedDiceCells.Clear();
        }

        for (var i = 0; i < count; i++) result.Add(PublicDiceCells.RandomList().FirstOrDefault());

        return result;
    }

    public void RemovePublicDice(List<DicePackage> dices)
    {
        foreach (var dice in dices) RemovePublicDice(dice);
    }

    public void AddUsedDice(List<DicePackage> dices)
    {
        UsedDiceCells.AddRange(dices);
    }

    private void RemovePublicDice(DicePackage dices)
    {
        PublicDiceCells.Remove(dices);
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}