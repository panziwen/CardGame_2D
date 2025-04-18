using UnityEngine;

public class CardSystem : BaseSystem
{
    public CardCell GetCard()
    {
        var card = GameObject.Instantiate(GM.AllGameUseDataSet.Card, Vector3.zero, Quaternion.identity);
        card.CardInit();
        return card;
    }
}