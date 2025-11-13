using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class CardSystem : BaseSystem
{
    private AllGameUseDataSet _allGameUseDataSet;
    private CardRule          _cardRule;
    private List<PokerData>   _deck = new();

    // 标记当前已经发出的牌索引
    private int         _deckIndex    = 1;
    public  int         _decksOfCards = 1;
    private TableSystem _tableSystem;

    private CharacterAttribute player       => _tableSystem.PlayerAtt;
    private CharacterAttribute enemy        => _tableSystem.NpcAtt;
    private GameState          CurrentState => _tableSystem.CurrentState;

    public void Init(TableSystem       tableSystem, CardRule cardRule,
                     AllGameUseDataSet allGameUseDataSet)
    {
        _tableSystem       = tableSystem;
        _cardRule          = cardRule;
        _allGameUseDataSet = allGameUseDataSet;
        EventListener();
    }

    public void DrawCard(BelongTo cardBelongTo)
    {
        //bug todo
    }

    public void ReTurn()
    {
        NewGameInit();
    }

    private void NewGameInit()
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

    public CardCell DrawCards()
    {
        CardCell result = null;
        if (_deckIndex >= _deck.Count)
            NewGameInit();
        var data = _deck[_deckIndex++];
        return CreateCard(data);
    }

    private CardCell CreateCard(PokerData pokerData)
    {
        var card = Object.Instantiate(_allGameUseDataSet.Card);
        card.transform.position = _tableSystem.GameOperation.DealStartPos;
        card.CardInit(pokerData);
        if (_tableSystem._allCardCells.Contains(card) == false)
        {
            _tableSystem._allCardCells.Add(card);
        }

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

    public void PushCard(CardAttribute cardCell)
    {
        if (cardCell == null) return;
        OBJAnimationUtil.FlipAni(cardCell.Parent, () =>
        {
            cardCell.Parent.ShowAndHide();
            _tableSystem.CheckNextState();
        });
        cardCell.Parent.PushCard();
    }


    protected override void EventListener()
    {
        GlobalEventCenter.StartCardInit.AddListener(CardAndDiceInit);
        GlobalEventCenter.DrawCard.AddListener(DrawCard);
    }

    private void CardAndDiceInit()
    {
        SetDeck();
        NewGameInit();
    }
}