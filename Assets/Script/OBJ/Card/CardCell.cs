using ExcleTool;
using Sirenix.OdinInspector;
using UnityEngine;

public class CardCell : OBJ
{
    public CardPackage Package = new CardPackage();
    public Face        CardFont;
    public Sprite      frontSprite;
    public Sprite      backSprite;

    public void CardInit(PokerData __pokerData, bool __flip)
    {
        Package.SetData(__pokerData, this);
        CardFont.SetFace(__flip);
        CardFont.CardInit();
    }


    [Button]
    public void FlipCard()
    {
        CardFont.FlipCard();
    }
}