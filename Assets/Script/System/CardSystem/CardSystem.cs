using System.Collections.Generic;
using UnityEngine;

public class CardSystem : BaseSystem
{
    public List<CardCell> AllCardCells = new List<CardCell>();

    public List<CardCell> GetCard()
    {
        var card = Object.Instantiate(GM.AllGameUseDataSet.Card);
        card.CardInit();
        AllCardCells.Add(card);
        GM.Table.SetCard(card);
        return new List<CardCell>() { card };
    }
}