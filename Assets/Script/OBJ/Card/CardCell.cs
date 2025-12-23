using System;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

public class CardCell : OBJ, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler,
                        IDragHandler, IEndDragHandler
{
    public                     CardBox       box;
    [SerializeField] protected Face          CardFont;
    public                     Sprite        frontSprite;
    public                     Sprite        backSprite;
    public                     BelongTo      owner;
    private                    int           _originIndex;
    private                    Tween         backTween;
    private                    Vector3       originalPosition;
    public                     CardAttribute Attribute = new();
    public                     Skill         Skill { get; }
    public                     Draggable2D   draggable2D;
    public                     CardType      CardType { get; private set; } = CardType.Poker;
    public                     Vector3       DealStartPos;

    public bool IsFaceUp
    {
        get => CardFont.IsFaceUp;
        set => CardFont.IsFaceUp = value;
    }

    public bool IsFlipping
    {
        get => CardFont.IsFlipping;
        set => CardFont.IsFlipping = value;
    }

    public void CardInit(PokerData __pokerData)
    {
        Attribute.SetData(__pokerData, this);
        CardFont.CardInit();
        draggable2D.Init();
        CardType = CardType.Poker;
        if (Attribute.NumberInt is 0 or 999) CardType = CardType.Joker;
        EventListener();
    }

    public void CardFontInit()
    {
        CardFont.CardInit();
    }

    public void CardInit(SkillData __magicData, bool __flip, BelongTo __parent)
    {
        CardType = CardType.Magic;
        EventListener();
    }

    // private void FlipCardInLine()
    // {
    //     CardFont.FlipCardInLine();
    // }

    // private void FlipCardUpInLine()
    // {
    //     if (IsFaceUp || IsFlipping) return;
    //     CardFont.FlipCardInLine();
    // }

    // private void FlipCardDownInLine()
    // {
    //     if (!IsFaceUp || IsFlipping) return;
    //     CardFont.FlipCardInLine();
    // }

    private void FlipCardOne(bool lastCard)
    {
        CardFont.FlipCardOne(lastCard);
    }

    private void FlipCardUpOne(bool lastCard)
    {
        if (IsFaceUp || IsFlipping) return;
        CardFont.FlipCardOne(lastCard);
    }

    private void FlipCardDownOne(bool lastCard)
    {
        if (!IsFaceUp || IsFlipping) return;
        CardFont.FlipCardOne(lastCard);
    }

    public void PushCard()
    {
        GlobalEventCenter.OnAnyCardPlayed.Invoke();
        switch (CardType)
        {
            case CardType.Poker:
                Event.OnPokerCardPlayed.Invoke();
                break;
            case CardType.Magic:
                Event.OnMagicCardPlayed.Invoke();
                break;
            case CardType.Joker:
                Event.OnJokerCardPlayed.Invoke();
                break;
            case CardType.None:
                Event.OnNoneCardPlayed.Invoke();
                break;
            default:
                Debug.LogException(new Exception($"卡牌{Attribute.ID}卡牌类型为{CardType}超出现有具有效果的卡牌,请检查调用"));
                break;
        }

        PushEnd();
    }

    //todo
    // public void PushCard(CardAttribute cardCell)
    // {
    //     if (cardCell == null) return;
    //     OBJAnimationUtil.FlipAni(cardCell.Parent, () =>
    //     {
    //         cardCell.Parent.ShowAndHide();
    //         //_tableSystem.CheckNextState();
    //     });
    //     cardCell.Parent.PushCard();
    // }

    private void PushEnd()
    {
        GlobalEventCenter.OnAnyCardPlayedEnd.Invoke();
        switch (CardType)
        {
            case CardType.Poker:
                Event.OnPokerCardPlayedEnd.Invoke();
                break;
            case CardType.Magic:
                Event.OnMagicCardPlayedEnd.Invoke();
                break;
            case CardType.Joker:
                Event.OnJokerCardPlayedEnd.Invoke();
                break;
            case CardType.None:
                Event.OnNoneCardPlayedEnd.Invoke();
                break;
            default:
                Debug.LogException(new Exception($"卡牌{Attribute.ID}卡牌类型为{CardType}超出现有具有效果的卡牌,请检查调用"));
                break;
        }
    }

    protected override void EventListener()
    {
        base.EventListener();

        Event.OnPokerCardPlayed.AddListener(OnPokerCardEvent);
        Event.OnPokerCardPlayedEnd.AddListener(OnPokerCardEventEnd);

        Event.OnMagicCardPlayed.AddListener(MagicCardEvent);
        Event.OnMagicCardPlayedEnd.AddListener(MagicCardEventEnd);

        Event.OnJokerCardPlayed.AddListener(JokerCardEvent);
        Event.OnJokerCardPlayedEnd.AddListener(JokerCardEventEnd);

        Event.OnNoneCardPlayed.AddListener(NoneCardEvent);
        Event.OnNoneCardPlayedEnd.AddListener(NoneCardEventEnd);

        // GlobalEventCenter.FlopCardInLine.AddListener(FlipCardInLine);
        // Event.FlopCardInLine.AddListener(FlipCardInLine);
        // GlobalEventCenter.FlopCardUpInLine.AddListener(FlipCardUpInLine);
        // Event.FlopCardUpInLine.AddListener(FlipCardUpInLine);
        // GlobalEventCenter.FlopCardDownInLine.AddListener(FlipCardDownInLine);
        // Event.FlopCardDownInLine.AddListener(FlipCardDownInLine);

        GlobalEventCenter.FlopCardOne.AddListener(FlipCardOne);
        Event.FlopCardOne.AddListener(FlipCardOne);
        GlobalEventCenter.FlopCardUpOne.AddListener(FlipCardUpOne);
        Event.FlopCardUpOne.AddListener(FlipCardUpOne);
        GlobalEventCenter.FlopCardDownOne.AddListener(FlipCardDownOne);
        Event.FlopCardDownOne.AddListener(FlipCardDownOne);

        Event.SendCardUI.AddListener(SendCardUI);
    }

    public virtual void ChangePos()
    {
        if (owner == BelongTo.Player)
        {
            transform.localPosition = new Vector3(transform.position.x, 161, transform.position.z);
        }
        else
        {
            transform.localPosition = new Vector3(transform.position.x, -161, transform.position.z);
        }
    }

    public void ShowAndHide()
    {
        CardFont.ShowAndHide();
    }

    //node 补全
    private void OnPokerCardEvent()
    {
        // FlipCard();
        Skill?.EventCenter.OnPokerCardPlayed.Invoke();
    }

    private void OnPokerCardEventEnd()
    {
        Skill?.EventCenter.OnPokerCardPlayedEnd.Invoke();
    }

    private void MagicCardEvent()
    {
        Skill?.EventCenter.OnMagicCardPlayed.Invoke();
    }

    private void MagicCardEventEnd()
    {
        Skill?.EventCenter.OnMagicCardPlayedEnd.Invoke();
    }

    private void JokerCardEvent()
    {
        Skill?.EventCenter.OnJokerCardPlayed.Invoke();
    }

    private void JokerCardEventEnd()
    {
        Skill?.EventCenter.OnJokerCardPlayedEnd.Invoke();
    }

    private void NoneCardEvent()
    {
        Skill?.EventCenter.OnNoneCardPlayed.Invoke();
    }

    private void NoneCardEventEnd()
    {
        Skill?.EventCenter.OnNoneCardPlayedEnd.Invoke();
    }

    private void SendCardUI()
    {
        OBJAnimationUtil.SendCardUI(this, DealStartPos, box.posOrigin, GlobalEventCenter.TableAfterDealCheck.Invoke);
    }

    #region CardTouchAndDrag_Self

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

    #endregion

    #region CardTouchAndDrag_System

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

    public void OnBeginDrag(PointerEventData eventData)
    {
        // 记录初始位置
        originalPosition = box.transform.position;
        // 如果有未完成的回弹动画，先停掉
        backTween?.Kill();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (owner == BelongTo.Player && eventData.button == PointerEventData.InputButton.Left)
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(box.transform.parent as RectTransform,
                                                                        eventData.position, eventData.pressEventCamera,
                                                                        out var globalMousePos))
                ((RectTransform)box.transform).anchoredPosition = globalMousePos;
        // PushCard();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // 回到原来位置（0.3秒内缓动回去）
        backTween = box.transform.DOMove(originalPosition, 0.3f)
                       .SetEase(Ease.OutCubic);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        PointerClick(eventData);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (owner == BelongTo.Player)
        {
            var cardRT = (RectTransform)box.transform;
            if (cardRT != null)
            {
                _originIndex = cardRT.GetSiblingIndex();
                cardRT.SetSiblingIndex(5);
                OBJAnimationUtil.UpAndResetPos(this);
            }
        }

        PointerEnter(eventData);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (owner == BelongTo.Player)
        {
            var cardRT = (RectTransform)box.transform;
            if (cardRT != null) cardRT.SetSiblingIndex(_originIndex);
            OBJAnimationUtil.ReSetCardInHand(this);
        }

        PointerExit(eventData);
    }

    #endregion
}