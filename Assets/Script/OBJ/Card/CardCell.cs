using System;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

public class CardCell : OBJ, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler,
                        IDragHandler, IEndDragHandler, IPoolable
{
    public                     CardBox       box;
    [SerializeField] protected Face          CardFont;
    public                     Sprite        frontSprite;
    public                     Sprite        backSprite;
    public                     BelongTo      owner;
    private                    int           _originIndex;
    private                    Tween         backTween;
    private                    bool          _isDragging;
    private                    Vector2       _dragLocalOffset;
    private                    RectTransform _dragRect;
    private                    RectTransform _dragParentRect;
    private                    Skill         _skill;
    private                    SkillData     _skillData;
    public                     CardAttribute Attribute = new();
    public                     Skill         Skill => _skill;
    public                     Draggable2D   draggable2D;
    public                     CardType      CardType { get; private set; } = CardType.Poker;
    public                     Vector3       DealStartPos;
    public                     bool          IsConcealedForPlayer { get; private set; }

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
        _skill     = null;
        _skillData = null;
        IsConcealedForPlayer = false;
        Attribute.SetData(__pokerData, this);
        CardFont.CardInit();
        draggable2D.Init();
        CardType = CardType.Poker;
        if (Attribute.NumberInt is 0 or 999)
        {
            CardType   = CardType.Joker;
            _skillData = GetDefaultCardSkillData();
        }

        EventListener();
    }

    public void CardFontInit()
    {
        CardFont.CardInit();
    }

    public void CardInit(SkillData __magicData, bool __flip, BelongTo __parent)
    {
        _skill     = null;
        _skillData = __magicData;
        IsConcealedForPlayer = false;
        CardType   = CardType.Magic;
        owner      = __parent;
        _skillData ??= GetDefaultCardSkillData();
        EventListener();
    }

    private void FlipCardOne()
    {
        CardFont.FlipCardOne();
    }

    private void FlipCardUpOne()
    {
        if (IsFaceUp || IsFlipping) return;

        if (owner == BelongTo.Public && DataStream.I?.CurrentState != GameState.Showdown)
        {
            var playerAtt = DataStream.I?.PlayerAtt;
            if (playerAtt != null && playerAtt.ConsumeLoseVision())
            {
                // Consume "lose vision" once and keep this public card face down for the player.
                IsConcealedForPlayer = true;
                GlobalEventCenter.TableAfterDealCheck.Invoke();
                return;
            }
        }

        IsConcealedForPlayer = false;
        CardFont.FlipCardOne();
    }

    private void FlipCardDownOne()
    {
        if (!IsFaceUp || IsFlipping) return;
        CardFont.FlipCardOne();
    }

    public void PushCard()
    {
        PrepareSkill();
        GlobalEventCenter.OnAnyCardPlayed.Invoke();
        EmitSkillTiming(TriggerTiming.OnCardPlayed, SkillSourceType.Card);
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
                Debug.LogException(new Exception(
                    $"Card {GetCardLogId()} type {CardType} is out of supported range. Please check call site."));
                break;
        }

        PushEnd();
    }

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
                Debug.LogException(new Exception(
                    $"Card {GetCardLogId()} type {CardType} is out of supported range. Please check call site."));
                break;
        }
    }

    protected override void EventListener()
    {
        base.EventListener();
        Event.OnPokerCardPlayed.RemoveListener(OnPokerCardEvent);
        Event.OnPokerCardPlayed.AddListener(OnPokerCardEvent);
        Event.OnPokerCardPlayedEnd.RemoveListener(OnPokerCardEventEnd);
        Event.OnPokerCardPlayedEnd.AddListener(OnPokerCardEventEnd);
        Event.OnMagicCardPlayed.RemoveListener(MagicCardEvent);
        Event.OnMagicCardPlayed.AddListener(MagicCardEvent);
        Event.OnMagicCardPlayedEnd.RemoveListener(MagicCardEventEnd);
        Event.OnMagicCardPlayedEnd.AddListener(MagicCardEventEnd);
        Event.OnJokerCardPlayed.RemoveListener(JokerCardEvent);
        Event.OnJokerCardPlayed.AddListener(JokerCardEvent);
        Event.OnJokerCardPlayedEnd.RemoveListener(JokerCardEventEnd);
        Event.OnJokerCardPlayedEnd.AddListener(JokerCardEventEnd);
        Event.OnNoneCardPlayed.RemoveListener(NoneCardEvent);
        Event.OnNoneCardPlayed.AddListener(NoneCardEvent);
        Event.OnNoneCardPlayedEnd.RemoveListener(NoneCardEventEnd);
        Event.OnNoneCardPlayedEnd.AddListener(NoneCardEventEnd);
        GlobalEventCenter.FlopCardOne.RemoveListener(FlipCardOne);
        GlobalEventCenter.FlopCardOne.AddListener(FlipCardOne);
        Event.FlopCardOne.RemoveListener(FlipCardOne);
        Event.FlopCardOne.AddListener(FlipCardOne);
        GlobalEventCenter.FlopCardUpOne.RemoveListener(FlipCardUpOne);
        GlobalEventCenter.FlopCardUpOne.AddListener(FlipCardUpOne);
        Event.FlopCardUpOne.RemoveListener(FlipCardUpOne);
        Event.FlopCardUpOne.AddListener(FlipCardUpOne);
        GlobalEventCenter.FlopCardDownOne.RemoveListener(FlipCardDownOne);
        GlobalEventCenter.FlopCardDownOne.AddListener(FlipCardDownOne);
        Event.FlopCardDownOne.RemoveListener(FlipCardDownOne);
        Event.FlopCardDownOne.AddListener(FlipCardDownOne);
        Event.SendCardUI.RemoveListener(SendCardUI);
        Event.SendCardUI.AddListener(SendCardUI);
    }

    public virtual void ChangePos()
    {
        // Keep card centered in its slot to avoid world/local coordinate jitter.
        transform.localPosition = Vector3.zero;
    }

    public void ShowAndHide()
    {
        CardFont.ShowAndHide();
    }

    private void PrepareSkill()
    {
        if (CardType is not (CardType.Magic or CardType.Joker))
            return;

        if (_skill != null)
            return;

        _skillData ??= GetDefaultCardSkillData();
        if (_skillData == null)
        {
            Debug.LogWarning($"Card {GetCardLogId()} ({CardType}) has no SkillData.");
            return;
        }

        _skill = SkillLibrary.GenSKillByCellName(_skillData);
        if (_skill == null)
        {
            Debug.LogWarning($"Card {GetCardLogId()} ({CardType}) failed to create skill: {_skillData.f_SkillName}");
            return;
        }

        _skill.Setup(_skillData, ResolveSkillOwner(), GlobalEventCenter);
    }

    private Character ResolveSkillOwner()
    {
        return owner switch
        {
            BelongTo.Player => DataStream.I.Player,
            BelongTo.Npc    => DataStream.I.Npc,
            _               => null
        };
    }

    private SkillData GetDefaultCardSkillData()
    {
        if (DBTool.AllMagicSkillSkillData == null || DBTool.AllMagicSkillSkillData.Count == 0)
            return null;

        return DBTool.AllMagicSkillSkillData.GetRandomElement();
    }

    private string GetCardLogId()
    {
        if (Attribute != null && Attribute.PokerData != null && string.IsNullOrEmpty(Attribute.PokerData.f_ID) == false)
            return Attribute.PokerData.f_ID;

        return gameObject != null ? gameObject.name : "UnknownCard";
    }

    private void EmitSkillTiming(TriggerTiming timing, SkillSourceType sourceType)
    {
        var context = BuildSkillContext(timing, sourceType);
        GlobalEventCenter.OnSkillTrigger.Invoke(context);
    }

    private SkillTriggerContext BuildSkillContext(TriggerTiming timing, SkillSourceType sourceType)
    {
        var sourceCharacter = ResolveSkillOwner();
        var context         = SkillTriggerContext.Create(timing, sourceType, sourceCharacter);
        context.SourceCard = this;
        context.TargetCharacter = sourceCharacter?.Enemy;
        context.GameState = DataStream.I.CurrentState;
        return context;
    }

    private void TriggerMagicCardSkill(bool isEnd)
    {
        if (CardType != CardType.Magic)
            return;

        PrepareSkill();
        if (Skill == null)
            return;

        if (isEnd)
        {
            EmitSkillTiming(TriggerTiming.OnMagicCardPlayedEnd, SkillSourceType.MagicCard);
            Skill.TriggerEnd();
            return;
        }

        var context = BuildSkillContext(TriggerTiming.OnMagicCardPlayed, SkillSourceType.MagicCard);
        GlobalEventCenter.OnSkillTrigger.Invoke(context);
        Skill.Trigger(context);
    }

    private void TriggerJokerSkill(bool isEnd)
    {
        if (CardType != CardType.Joker)
            return;

        PrepareSkill();
        if (Skill == null)
            return;

        if (isEnd)
        {
            EmitSkillTiming(TriggerTiming.OnJokerCardPlayedEnd, SkillSourceType.Joker);
            Skill.TriggerEnd();
            return;
        }

        var context = BuildSkillContext(TriggerTiming.OnJokerCardPlayed, SkillSourceType.Joker);
        GlobalEventCenter.OnSkillTrigger.Invoke(context);
        Skill.Trigger(context);
    }

    private void OnPokerCardEvent()
    {
        GlobalEventCenter.OnPokerCardPlayed.Invoke();
    }

    private void OnPokerCardEventEnd()
    {
        GlobalEventCenter.OnPokerCardPlayedEnd.Invoke();
    }

    private void MagicCardEvent()
    {
        GlobalEventCenter.OnMagicCardPlayed.Invoke();
        TriggerMagicCardSkill(false);
    }

    private void MagicCardEventEnd()
    {
        TriggerMagicCardSkill(true);
        GlobalEventCenter.OnMagicCardPlayedEnd.Invoke();
    }

    private void JokerCardEvent()
    {
        GlobalEventCenter.OnJokerCardPlayed.Invoke();
        TriggerJokerSkill(false);
    }

    private void JokerCardEventEnd()
    {
        TriggerJokerSkill(true);
        GlobalEventCenter.OnJokerCardPlayedEnd.Invoke();
    }

    private void NoneCardEvent()
    {
        GlobalEventCenter.OnNoneCardPlayed.Invoke();
    }

    private void NoneCardEventEnd()
    {
        GlobalEventCenter.OnNoneCardPlayedEnd.Invoke();
    }

    private void SendCardUI()
    {
        if (box == null)
        {
            Debug.LogError($"CardCell {gameObject.name} (owner: {owner}) has no box assigned when calling SendCardUI. Waiting for box assignment.");
            return;
        }

        if (owner is BelongTo.Player or BelongTo.Public)
        {
            OBJAnimationUtil.SendCardUI(this, DealStartPos, box.posOrigin, () =>
            {
                DOVirtual.DelayedCall(0.04f, Event.FlopCardUpOne.Invoke, false);
            });
        }
        else
        {
            OBJAnimationUtil.SendCardUI(this, DealStartPos, box.posOrigin,
                                        GlobalEventCenter.TableAfterDealCheck.Invoke);
        }
    }

    public void OnSpawnedFromPool()
    {
    }

    public void OnRecycledToPool()
    {
        ResetForPool();
    }

    public void ResetForPool()
    {
        backTween?.Kill();
        backTween = null;

        _isDragging      = false;
        _dragRect        = null;
        _dragParentRect  = null;
        _dragLocalOffset = Vector2.zero;
        _originIndex     = 0;

        if (box != null && box.cell == this)
            box.cell = null;
        OBJAnimationUtil.RemoveCard(this);
        box   = null;
        owner = BelongTo.No;

        _skill     = null;
        _skillData = null;
        CardType   = CardType.Poker;
        IsConcealedForPlayer = false;
        DealStartPos         = Vector3.zero;

        if (CardFont != null)
        {
            CardFont.IsFaceUp   = false;
            CardFont.IsFlipping = false;
            if (CardFont.cardInformation != null)
                CardFont.cardInformation.SetActive(false);
            if (CardFont.bg != null)
                CardFont.bg.sprite = backSprite;
        }

        IsFaceUp   = false;
        IsFlipping = false;

        UnbindListeners();
        Event = new EventCenter();

        Attribute = new CardAttribute();

        transform.localRotation = Quaternion.identity;
        transform.localScale    = Vector3.one;
    }

    private void UnbindListeners()
    {
        if (DataStream.I == null) return;
        Event.OnPokerCardPlayed.RemoveListener(OnPokerCardEvent);
        Event.OnPokerCardPlayedEnd.RemoveListener(OnPokerCardEventEnd);
        Event.OnMagicCardPlayed.RemoveListener(MagicCardEvent);
        Event.OnMagicCardPlayedEnd.RemoveListener(MagicCardEventEnd);
        Event.OnJokerCardPlayed.RemoveListener(JokerCardEvent);
        Event.OnJokerCardPlayedEnd.RemoveListener(JokerCardEventEnd);
        Event.OnNoneCardPlayed.RemoveListener(NoneCardEvent);
        Event.OnNoneCardPlayedEnd.RemoveListener(NoneCardEventEnd);
        Event.FlopCardOne.RemoveListener(FlipCardOne);
        Event.FlopCardUpOne.RemoveListener(FlipCardUpOne);
        Event.FlopCardDownOne.RemoveListener(FlipCardDownOne);
        Event.SendCardUI.RemoveListener(SendCardUI);

        GlobalEventCenter.FlopCardOne.RemoveListener(FlipCardOne);
        GlobalEventCenter.FlopCardUpOne.RemoveListener(FlipCardUpOne);
        GlobalEventCenter.FlopCardDownOne.RemoveListener(FlipCardDownOne);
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
        if (owner != BelongTo.Player || box == null) return;

        _isDragging = true;
        backTween?.Kill();

        _dragRect       = box.transform as RectTransform;
        _dragParentRect = _dragRect != null ? _dragRect.parent as RectTransform : null;
        _dragLocalOffset = Vector2.zero;

        if (_dragRect != null && _dragParentRect != null)
        {
            _originIndex = _dragRect.GetSiblingIndex();
            _dragRect.SetSiblingIndex(_dragParentRect.childCount - 1);

            if (TryGetDragPointerLocal(eventData, out var localMousePos))
            {
                _dragLocalOffset = localMousePos - _dragRect.anchoredPosition;
            }
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (owner != BelongTo.Player || _isDragging == false || box == null) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (_dragRect == null || _dragParentRect == null) return;
        if (TryGetDragPointerLocal(eventData, out var localMousePos) == false) return;

        _dragRect.anchoredPosition = localMousePos - _dragLocalOffset;
        // PushCard();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (owner != BelongTo.Player || box == null) return;

        _isDragging = false;

        var rt = _dragRect != null ? _dragRect : box.transform as RectTransform;
        if (rt != null)
        {
            rt.SetSiblingIndex(_originIndex);
        }

        _dragRect        = null;
        _dragParentRect  = null;
        _dragLocalOffset = Vector2.zero;

        // Force a unified hand re-layout after dragging to avoid wrong resting positions.
        OBJAnimationUtil.ReSetCardInHand(this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        PointerClick(eventData);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (owner == BelongTo.Player && !_isDragging)
        {
            var cardRT = box.transform as RectTransform;
            if (cardRT != null)
            {
                _originIndex = cardRT.GetSiblingIndex();
                if (cardRT.parent != null)
                {
                    cardRT.SetSiblingIndex(cardRT.parent.childCount - 1);
                }

                OBJAnimationUtil.UpAndResetPos(this);
            }
        }

        PointerEnter(eventData);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (owner == BelongTo.Player && !_isDragging)
        {
            var cardRT = box.transform as RectTransform;
            if (cardRT != null)
            {
                cardRT.SetSiblingIndex(_originIndex);
            }

            OBJAnimationUtil.ReSetCardInHand(this);
        }

        PointerExit(eventData);
    }

    private void OnDisable()
    {
        if (_isDragging == false) return;
        _isDragging = false;
        _dragRect        = null;
        _dragParentRect  = null;
        _dragLocalOffset = Vector2.zero;
        if (owner == BelongTo.Player)
        {
            OBJAnimationUtil.ReSetCardInHand(this);
        }
    }

    private void OnDestroy()
    {
        UnbindListeners();
    }

    private bool TryGetDragPointerLocal(PointerEventData eventData, out Vector2 localMousePos)
    {
        localMousePos = Vector2.zero;
        if (_dragParentRect == null) return false;

        var cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : eventData.enterEventCamera;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(_dragParentRect, eventData.position, cam,
                                                                        out localMousePos);
    }

    #endregion
}
