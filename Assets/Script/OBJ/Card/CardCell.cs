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
    private Skill       skill;
    private CardType    cardType = CardType.Poker;
    private EventCenter _eventCenter;

    public void CardInit(PokerData __pokerData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    {
        Package.SetData(__pokerData, this);
        CardFont.SetFace(__flip);
        CardFont.CardInit();
        parent       = __parent;
        cardType     = CardType.Poker;
        _eventCenter = eventCenter;
    }

    public void CardInit(MagicData __magicData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    {
        cardType     = CardType.Magic;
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
        switch (cardType)
        {
            case CardType.Poker:
                _eventCenter.OnPokerCardPlayed.Invoke();
                break;
            case CardType.Magic:
                _eventCenter.OnMagicCardPlayed.Invoke();
                break;
            case CardType.Joker:
                _eventCenter.OnJokerCardPlayed.Invoke();
                break;
            case CardType.None:
                _eventCenter.OnNoneCardPlayed.Invoke();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        _eventCenter.OnAnyCardPlayed.Invoke();

        _eventCenter.OnPokerCardPlayedEnd.Invoke();
        _eventCenter.OnPokerCardPlayedEnd.Invoke();
        _eventCenter.OnPokerCardPlayedEnd.Invoke();
        _eventCenter.OnPokerCardPlayedEnd.Invoke();
        _eventCenter.OnAnyCardPlayedEnd.Invoke();
    }
}