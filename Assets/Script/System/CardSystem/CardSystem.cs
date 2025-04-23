using System.Collections.Generic;
using System.Linq;
using ExcleTool;
using UnityEngine;

public class CardSystem : BaseSystem
{
    public List<CardCell> AllCardCells = new List<CardCell>();
    private List<PokerData> deck = new List<PokerData>();
    public int _decksOfCards = 1;

    // 标记当前已经发出的牌索引
    private int _deckIndex = 1;

    public void Init()
    {
        deck.Clear();
        for (var i = 0; i < _decksOfCards; i++)
        {
            if (deck.Count == 0)
            {
                deck = new List<PokerData>(PokerData._AllCardNoJoker);
            }
            else
            {
                deck.AddRange(new List<PokerData>(PokerData._AllCardNoJoker));
            }
        }

        Shuffle();
    }

    public void Shuffle()
    {
        for (var i = deck.Count - 1; i > 0; i--)
        {
            var r = Random.Range(0, i + 1);
            // 交换
            (deck[i], deck[r]) = (deck[r], deck[i]);
        }

        // 重置发牌索引
        _deckIndex = 0;
    }

    public List<CardCell> GetCard(int __count = 1)
    {
        // 如果还没初始化或已经发完，再重新洗一次（可根据需求决定何时重新洗卡）
        if (deck.Count == 0 || _deckIndex >= deck.Count)
        {
            Init();
        }

        List<CardCell> drawnCards = new List<CardCell>();
        for (int i = 0; i < __count; i++)
        {
            // 若牌已发至末尾，重新洗牌
            if (_deckIndex >= deck.Count)
            {
                Init();
            }

            // 取出一张 PokerData
            var cardData = deck[_deckIndex];
            _deckIndex++;

            // 实例化对应的 CardCell
            var card = Object.Instantiate(GM.AllGameUseDataSet.Card);
            card.CardInit(cardData);

            // 保存到管理列表并放在桌面
            AllCardCells.Add(card);
            GM.Table.SetCard(card);

            drawnCards.Add(card);
        }

        return drawnCards;
    }

    public void SetDeck(int __deck)
    {
        _decksOfCards = __deck;
    }

    public void ClearDeck()
    {
        _decksOfCards = 1;
    }
}