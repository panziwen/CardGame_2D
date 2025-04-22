using System.Linq;
using DG.Tweening;
using ExcleTool;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

public class CardCell : OBJ
{
    public CardPackage Package = new CardPackage();
    public Face CardFont;
    public Sprite frontSprite;
    public Sprite backSprite;

    public void CardInit()
    {
        RandomCard();
        CardFont.SetFace(true);
        CardFont.CardInit();
        Package.Init(this);
    }

    private void RandomCard()
    {
        var randomSuit = CSharpExpand.EnumToList<Suits>().RandomList().First();
        var randomValue = Random.Range(1, 14);
        if (randomSuit == Suits.None)
        {
            randomValue = 14;
        }

        Package.SetData(PokerData.GetData(randomSuit, randomValue));
    }

    [Button]
    public void FlipCard()
    {
        CardFont.FlipCard();
    }
}