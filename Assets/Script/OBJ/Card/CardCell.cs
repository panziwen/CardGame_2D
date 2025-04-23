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

    public void CardInit(PokerData __pokerData)
    {
        Package.SetData(__pokerData, this);
        CardFont.SetFace(true);
        CardFont.CardInit();
    }


    [Button]
    public void FlipCard()
    {
        CardFont.FlipCard();
    }
}