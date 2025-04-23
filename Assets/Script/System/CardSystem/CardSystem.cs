using System.Collections.Generic;
using System.Linq;
using ExcleTool;
using UnityEngine;

public class CardSystem : BaseSystem
{
    public List<CardCell> AllCardCells = new List<CardCell>();
    private List<PokerData> deck;

    // 标记当前已经发出的牌索引
    private int deckIndex = 0;

    public void Init()
    {
        deck = PokerData._AllCardNoJoker;
    }

    public List<CardCell> GetCard()
    {
        var card = Object.Instantiate(GM.AllGameUseDataSet.Card);
        card.CardInit(RandomCard());
        AllCardCells.Add(card);
        GM.Table.SetCard(card);
        return new List<CardCell>() { card };
    }

    private PokerData RandomCard()
    {
        var randomSuit = CSharpExpand.EnumToList<Suits>().RandomList().First();
        var randomValue = Random.Range(1, 14);
        if (randomSuit == Suits.None)
        {
            randomValue = 14;
        }

        return PokerData.GetData(randomSuit, randomValue);
    }

    /// <summary>
    /// 从洗好的牌堆中抽牌，默认为 1 张，也可一次发多张
    /// </summary>
    /// <param name="count">要抽牌的数量</param>
    /// <returns>抽到的 CardCell 列表</returns>
    // public List<CardCell> GetCard(int count = 1)
    // {
    //     // 如果还没初始化或已经发完，再重新洗一次（可根据需求决定何时重新洗卡）
    //     if (deck.Count == 0 || deckIndex >= deck.Count)
    //     {
    //         InitializeDeck();
    //     }
    //
    //     List<CardCell> drawnCards = new List<CardCell>();
    //     for (int i = 0; i < count; i++)
    //     {
    //         // 若牌已发至末尾，重新洗牌
    //         if (deckIndex >= deck.Count)
    //         {
    //             InitializeDeck();
    //         }
    //
    //         // 取出一张 PokerData
    //         var cardData = deck[deckIndex];
    //         deckIndex++;
    //
    //         // 实例化对应的 CardCell
    //         var card = Object.Instantiate(GM.AllGameUseDataSet.Card);
    //         card.CardInit(cardData);
    //
    //         // 保存到管理列表并放在桌面
    //         AllCardCells.Add(card);
    //         GM.Table.SetCard(card);
    //
    //         drawnCards.Add(card);
    //     }
    //
    //     return drawnCards;
    // }
}