using System;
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
    public  Skill       Skill => _skill;
    private Skill       _skill;
    private CardType    _cardType = CardType.Poker;
    private EventCenter _eventCenter;

    public void CardInit(PokerData __pokerData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    {
        Package.SetData(__pokerData, this);
        CardFont.SetFace(__flip);
        CardFont.CardInit();
        parent       = __parent;
        _cardType    = CardType.Poker;
        _eventCenter = eventCenter;
    }

    public void CardInit(MagicData __magicData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    {
        _cardType    = CardType.Magic;
        _eventCenter = eventCenter;
    }
    //node joker
    // public void CardInit(MagicData __magicData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    // {
    //     cardType     = CardType.Magic;
    //     _eventCenter = eventCenter;
    // }
    //node none
    // public void CardInit(MagicData __magicData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    // {
    //     cardType     = CardType.Magic;
    //     _eventCenter = eventCenter;
    // }

    [Button]
    public void FlipCard()
    {
        CardFont.FlipCard();
    }

    [Button]
    public void PushCard()
    {
        _skill?.EventCenter.OnMagicCardPlayed.Invoke();
    }
}