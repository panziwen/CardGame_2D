using System;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

public class CardCell : OBJ, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler,
                        IDragHandler, IEndDragHandler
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

    private int _originIndex;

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

    protected virtual void PointerClick(PointerEventData eventData)
    {
    }

    protected virtual void PointerEnter(PointerEventData eventData)
    {
    }

    protected virtual void PointerExit(PointerEventData eventData)
    {
    }

    protected virtual void TriggerEnter(Collider2D other)
    {
    }

    protected virtual void TriggerExit(Collider2D other)
    {
    }

    protected virtual void TriggerStay(Collider2D other)
    {
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TriggerEnter(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        TriggerExit(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TriggerStay(other);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        PointerClick(eventData);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (parent == BelongTo.Player)
        {
            var cardRT = (RectTransform)box.transform;
            if (cardRT != null)
            {
                _originIndex = cardRT.GetSiblingIndex();
                cardRT.SetSiblingIndex(5); //node 数据到时候提出
            }
        }

        PointerEnter(eventData);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (parent == BelongTo.Player)
        {
            var cardRT = (RectTransform)box.transform;
            if (cardRT != null)
            {
                cardRT.SetSiblingIndex(_originIndex); //node 数据到时候提出
            }
        }

        PointerExit(eventData);
    }

    private Vector3 originalPosition;
    private Tween   backTween;

    public void OnBeginDrag(PointerEventData eventData)
    {
        // 记录初始位置
        originalPosition = box.transform.position;
        // 如果有未完成的回弹动画，先停掉
        backTween?.Kill();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (parent == BelongTo.Player && eventData.button == PointerEventData.InputButton.Left)
        {
            //node 测试拖拽
            Vector2 globalMousePos;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(box.transform.parent as RectTransform,
                                                                        eventData.position, eventData.pressEventCamera,
                                                                        out globalMousePos))
            {
                ((RectTransform)box.transform).anchoredPosition = globalMousePos;
            }
            // PushCard();
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // 回到原来位置（0.3秒内缓动回去）
        backTween = box.transform.DOMove(originalPosition, 0.3f)
                       .SetEase(Ease.OutCubic);
    }
}