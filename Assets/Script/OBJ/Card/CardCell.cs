using System;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;

public class CardCell : OBJ
{
    public  CardBox     box;
    public  Face        CardFont;
    public  Sprite      frontSprite;
    public  Sprite      backSprite;
    public  BelongTo    parent;
    public  CardPackage Package = new();
    public  Skill       Skill => _skill;
    private Skill       _skill;
    public  CardType    CardType => _cardType;
    private CardType    _cardType = CardType.Poker;

    public void CardInit(PokerData __pokerData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    {
        Init(eventCenter);
        Package.SetData(__pokerData, this);
        CardFont.SetFace(__flip);
        CardFont.CardInit();
        parent    = __parent;
        _cardType = CardType.Poker;
        if (Package.NumberInt is 0 or 999)
        {
            _cardType = CardType.Joker;
        }

        EventListener();
    }

    public void CardInit(SkillData __magicData, EventCenter eventCenter, bool __flip, BelongTo __parent)
    {
        Init(eventCenter);
        _cardType = CardType.Magic;
        EventListener();
    }

    private void FlipCard()
    {
        CardFont.FlipCard();
    }

    public void PushCard()
    {
        _GlobalEventCenter.OnAnyCardPlayed.Invoke();
        switch (_cardType)
        {
            case CardType.Poker:
                SelfEventCenter.OnPokerCardPlayed.Invoke();
                break;
            case CardType.Magic:
                SelfEventCenter.OnMagicCardPlayed.Invoke();
                break;
            case CardType.Joker:
                SelfEventCenter.OnJokerCardPlayed.Invoke();
                break;
            case CardType.None:
                SelfEventCenter.OnNoneCardPlayed.Invoke();
                break;
            default:
                Debug.LogException(new Exception($"卡牌{Package.ID}卡牌类型为{_cardType}超出现有具有效果的卡牌,请检查调用"));
                break;
        }

        PushEnd();
    }

    private void PushEnd()
    {
        _GlobalEventCenter.OnAnyCardPlayedEnd.Invoke();
        switch (_cardType)
        {
            case CardType.Poker:
                SelfEventCenter.OnPokerCardPlayedEnd.Invoke();
                break;
            case CardType.Magic:
                SelfEventCenter.OnMagicCardPlayedEnd.Invoke();
                break;
            case CardType.Joker:
                SelfEventCenter.OnJokerCardPlayedEnd.Invoke();
                break;
            case CardType.None:
                SelfEventCenter.OnNoneCardPlayedEnd.Invoke();
                break;
            default:
                Debug.LogException(new Exception($"卡牌{Package.ID}卡牌类型为{_cardType}超出现有具有效果的卡牌,请检查调用"));
                break;
        }
    }

    protected override void EventListener()
    {
        base.EventListener();

        SelfEventCenter.OnPokerCardPlayed.AddListener(OnPokerCardEvent);
        SelfEventCenter.OnPokerCardPlayedEnd.AddListener(OnPokerCardEventEnd);

        SelfEventCenter.OnMagicCardPlayed.AddListener(MagicCardEvent);
        SelfEventCenter.OnMagicCardPlayedEnd.AddListener(MagicCardEventEnd);

        SelfEventCenter.OnJokerCardPlayed.AddListener(JokerCardEvent);
        SelfEventCenter.OnJokerCardPlayedEnd.AddListener(JokerCardEventEnd);

        SelfEventCenter.OnNoneCardPlayed.AddListener(NoneCardEvent);
        SelfEventCenter.OnNoneCardPlayedEnd.AddListener(NoneCardEventEnd);
    }

    public virtual void ChangePos()
    {
        transform.localPosition = new Vector3(transform.position.x, 161, transform.position.z);
    }

    //node 补全
    private void OnPokerCardEvent()
    {
        FlipCard();
        _skill?.EventCenter.OnPokerCardPlayed.Invoke();
    }

    private void OnPokerCardEventEnd()
    {
        _skill?.EventCenter.OnPokerCardPlayedEnd.Invoke();
    }

    private void MagicCardEvent()
    {
        _skill?.EventCenter.OnMagicCardPlayed.Invoke();
    }

    private void MagicCardEventEnd()
    {
        _skill?.EventCenter.OnMagicCardPlayedEnd.Invoke();
    }

    private void JokerCardEvent()
    {
        _skill?.EventCenter.OnJokerCardPlayed.Invoke();
    }

    private void JokerCardEventEnd()
    {
        _skill?.EventCenter.OnJokerCardPlayedEnd.Invoke();
    }

    private void NoneCardEvent()
    {
        _skill?.EventCenter.OnNoneCardPlayed.Invoke();
    }

    private void NoneCardEventEnd()
    {
        _skill?.EventCenter.OnNoneCardPlayedEnd.Invoke();
    }
}