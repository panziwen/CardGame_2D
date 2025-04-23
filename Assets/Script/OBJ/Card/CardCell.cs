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
        CardFont.SetFace(true);
        CardFont.CardInit();
        Package.SetData(__pokerData, this);
    }


    [Button]
    public void FlipCard()
    {
        CardFont.FlipCard();
    }
}