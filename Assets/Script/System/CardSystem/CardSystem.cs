using System;
using System.Collections.Generic;
using UnityEngine;
using Object = System.Object;
using Random = UnityEngine.Random;

public class CardSystem : BaseSystem
{
    private EventCenter       _eventCenter;
    private TableSystem       _tableSystem;
    private AllGameUseDataSet _allGameUseDataSet;
    private CardRule          _cardRule;
    private List<PokerData>   _deck = new();

    private CharacterPackage player       => _tableSystem.PlayerAtt;
    private CharacterPackage enemy        => _tableSystem.NpcAtt;
    private GameState        CurrentState => _tableSystem.CurrentState;

    // 标记当前已经发出的牌索引
    private int _deckIndex    = 1;
    public  int _decksOfCards = 1;

    public void Init(TableSystem       tableSystem, EventCenter eventCenter, CardRule cardRule,
                     AllGameUseDataSet allGameUseDataSet)
    {
        _tableSystem       = tableSystem;
        _eventCenter       = eventCenter;
        _cardRule          = cardRule;
        _allGameUseDataSet = allGameUseDataSet;
    }

    public void ReTurn()
    {
        NewGameInit();
    }

    public void NewGameInit()
    {
        _deck.Clear();
        for (var i = 0; i < _decksOfCards; i++)
            if (_deck.Count == 0)
                _deck = new List<PokerData>(DBTool.AllCardNoJoker);
            else
                _deck.AddRange(new List<PokerData>(DBTool.AllCardNoJoker));

        Shuffle();
    }

    public void Shuffle()
    {
        for (var i = _deck.Count - 1; i > 0; i--)
        {
            var r = Random.Range(0, i + 1);
            // 交换
            (_deck[i], _deck[r]) = (_deck[r], _deck[i]);
        }

        // 重置发牌索引
        _deckIndex = 0;
    }

    public List<CardCell> DrawCards(int count)
    {
        var result = new List<CardCell>();
        for (var i = 0; i < count; i++)
        {
            if (_deckIndex >= _deck.Count)
                NewGameInit();
            var data = _deck[_deckIndex++];
            var card = CreateCard(data);
            if (card != null)
            {
                result.Add(card);
            }
        }

        return result;
    }

    private CardCell CreateCard(PokerData pokerData)
    {
        var card = GameObject.Instantiate(_allGameUseDataSet.Card);
        var flip = CanFlip();
        card.CardInit(pokerData, _eventCenter, flip, _tableSystem.Belong);
        return card;
    }

    private bool CanFlip()
    {
        if (CurrentState == GameState.DealHoleCards) return false;

        if (CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver) return true;

        return false;
    }

    public void SetDeck(int __deck = 1)
    {
        _decksOfCards = __deck;
    }

    public void EndRound()
    {
        _cardRule.EndRound();
    }

    public void ClearDeck()
    {
        _decksOfCards = 1;
    }

    public void PushCard(CardCell cardCell)
    {
        cardCell.FlipCard();
    }

    public void FlipCard(CardCell cardCell)
    {
        if (cardCell.Skill != null)
        {
            cardCell.Skill.EventCenter.OnMagicCardPlayed.Invoke();
        }

        cardCell.FlipCard();
    }

    public void FlipAllCard(bool isPlayer)
    {
        var cur = isPlayer ? player : enemy;
        if (cur == null) return;

        foreach (var card in cur.HandCards)
        {
            if (card.Parent.CardFont._isFaceUp == false)
            {
                FlipCard(card.Parent);
            }
        }
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}