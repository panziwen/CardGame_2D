using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class CardSystem : BaseSystem
{
    private GameOperation     _gameOperation;
    private AllGameUseDataSet _allGameUseDataSet;
    private List<PokerData>   _deck = new();
    private BelongTo          _drawOwnerOverride = BelongTo.No;

    // 标记当前已经发出的牌索引
    private int _deckIndex    = 1;
    private int _decksOfCards = 1;

    public void Init(GameOperation gameOperation, AllGameUseDataSet allGameUseDataSet)
    {
        _gameOperation     = gameOperation;
        _allGameUseDataSet = allGameUseDataSet;
        EventListener();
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

    private void Shuffle()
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

    private void DrawCards()
    {
        if (_deckIndex >= _deck.Count)
        {
            NewGameInit();
        }

        var data = _deck[_deckIndex++];
        var card = Object.Instantiate(_allGameUseDataSet.Card);
        card.DealStartPos = _gameOperation.DealStartPos;
        card.CardInit(data);
        if (_drawOwnerOverride != BelongTo.No)
        {
            card.owner = _drawOwnerOverride;
        }

        if (card != null)
        {
            GlobalEventCenter.TableGetCard.Invoke(card);
        }
    }

    private void DrawCardsToOwner(BelongTo owner)
    {
        _drawOwnerOverride = owner;
        try
        {
            DrawCards();
        }
        finally
        {
            _drawOwnerOverride = BelongTo.No;
        }
    }

    private void BurnOneCard()
    {
        if (_deckIndex >= _deck.Count)
        {
            NewGameInit();
        }

        // 不实例化卡牌，直接丢弃一张牌（烧卡）
        if (_deckIndex < _deck.Count)
        {
            var burned = _deck[_deckIndex++];
            var context = SkillTriggerContext.Create(TriggerTiming.OnBurnCard, SkillSourceType.System);
            context.BurnedCard = burned;
            context.GameState  = DataStream.I.CurrentState;
            GlobalEventCenter.OnSkillTrigger.Invoke(context);
            Debug.Log($"Burned card: {burned.f_Suits}-{burned.f_Number} (index {_deckIndex - 1})");
        }
    }

    private void SetDeck(int __deck = 1)
    {
        _decksOfCards = __deck;
    }

    private void CardAndDiceInit()
    {
        SetDeck();
        NewGameInit();
    }

    protected override void EventListener()
    {
        GlobalEventCenter.StartGameCardSystemInit.RemoveListener(CardAndDiceInit);
        GlobalEventCenter.StartGameCardSystemInit.AddListener(CardAndDiceInit);
        GlobalEventCenter.CardSystemDrawCard.RemoveListener(DrawCards);
        GlobalEventCenter.CardSystemDrawCard.AddListener(DrawCards);
        GlobalEventCenter.CardSystemDrawCardToOwner.RemoveListener(DrawCardsToOwner);
        GlobalEventCenter.CardSystemDrawCardToOwner.AddListener(DrawCardsToOwner);
        GlobalEventCenter.CardSystemBurnCard.RemoveListener(BurnOneCard);
        GlobalEventCenter.CardSystemBurnCard.AddListener(BurnOneCard);
        GlobalEventCenter.CardSystemSetDeck.RemoveListener(SetDeck);
        GlobalEventCenter.CardSystemSetDeck.AddListener(SetDeck);
    }
}
