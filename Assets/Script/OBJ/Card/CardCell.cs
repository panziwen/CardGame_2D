using System;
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

    public void CardInit(PokerData __pokerData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    {
        Init(eventCenter);
        Package.SetData(__pokerData, this);
        CardFont.SetFace(__flip);
        CardFont.CardInit();
        parent    = __parent;
        _cardType = CardType.Poker;
    }

    public void CardInit(SkillData __magicData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    {
        Init(eventCenter);
        _cardType = CardType.Magic;
    }

    //bug
    // public void CardInit(MagicData __magicData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    // {
    //     cardType     = CardType.Magic;
    //     _eventCenter = eventCenter;
    // }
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
        _skill?.GlobalEventCenter.OnAnyCardPlayed.Invoke();
        if (_cardType == CardType.Magic)
        {
            _skill?.EventCenter.OnMagicCardPlayed.Invoke();
        }

        _skill?.GlobalEventCenter.OnAnyCardPlayedEnd.Invoke();
    }
}