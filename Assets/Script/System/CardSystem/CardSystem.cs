using System;
using System.Collections.Generic;
using ExcleTool;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class CardSystem : BaseSystem
{
    private readonly TableSystem       _tableSystem;
    private readonly AllGameUseDataSet _allGameUseDataSet;
    private readonly GameOperation     _gameOperation;
    private readonly EventCenter       _eventCenter;
    public           List<CardCell>    AllCardCells  = new List<CardCell>();
    private          List<PokerData>   _deck         = new List<PokerData>();
    public           int               _decksOfCards = 1;

    // 标记当前已经发出的牌索引
    private int _deckIndex = 1;

    public CardSystem(TableSystem tableSystem, AllGameUseDataSet allGameUseDataSet, GameOperation gameOperation,
                      EventCenter eventCenter)
    {
        _tableSystem       = tableSystem;
        _allGameUseDataSet = allGameUseDataSet;
        _gameOperation     = gameOperation;
        _eventCenter       = eventCenter;
    }

    public void ReTurn()
    {
        Init();
    }

    public void Init()
    {
        _deck.Clear();
        for (var i = 0; i < _decksOfCards; i++)
        {
            if (_deck.Count == 0)
            {
                _deck = new List<PokerData>(PokerData._AllCardNoJoker);
            }
            else
            {
                _deck.AddRange(new List<PokerData>(PokerData._AllCardNoJoker));
            }
        }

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
        _tableSystem.SetCardData(_deck);
    }

    public List<PokerData> DrawCards(int count)
    {
        var result = new List<PokerData>();
        for (int i = 0; i < count; i++)
        {
            if (_deckIndex >= _deck.Count)
                Init();

            result.Add(_deck[_deckIndex++]);
        }

        return result;
    }

    public void SetDeck(int __deck = 1)
    {
        _decksOfCards = __deck;
    }

    public void ClearDeck()
    {
        _decksOfCards = 1;
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}