using ExcleTool;
using Sirenix.OdinInspector;
using UnityEngine;

public class CardCell : OBJ
{
    public  Face        CardFont;
    public  Sprite      frontSprite;
    public  Sprite      backSprite;
    public  BelongTo    parent;
    public  CardPackage Package = new();
    private Skill       skill;

    public void CardInit(PokerData __pokerData, bool __flip, BelongTo __parent)
    {
        Package.SetData(__pokerData, this);
        CardFont.SetFace(__flip);
        CardFont.CardInit();
        parent = __parent;
    }

    [Button]
    public void FlipCard()
    {
        CardFont.FlipCard();
    }
}