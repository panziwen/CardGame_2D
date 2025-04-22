using System.Collections.Generic;
using UnityEngine;

public class CardSystem : BaseSystem
{
    public List<CardCell> AllCardCells = new List<CardCell>();

    public List<CardCell> GetCard()
    {
        var card = GameObject.Instantiate(GM.AllGameUseDataSet.Card, Vector3.zero, Quaternion.identity);
        card.CardInit();
        AllCardCells.Add(card);
        return new List<CardCell>() { card };
    }
}