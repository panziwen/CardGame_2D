using System;
using DG.Tweening;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

public class CardCell : OBJ, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler,
                        IDragHandler, IEndDragHandler, IPoolable
{
    public                     CardBox           box;
    [SerializeField] protected Face              CardFont;
    public                     Sprite            frontSprite;
    public                     Sprite            backSprite;
    public                     BelongTo          owner;
    public                     Draggable2D       draggable2D;
    public                     Vector3           DealStartPos;
    private                    AllGameUseDataSet _allGameUseDataSet;
    private                    Vector2           _dragLocalOffset;
    private                    RectTransform     _dragParentRect;
    private                    RectTransform     _dragRect;
    private                    bool              _isDealAnimating;
    private                    bool              _isDragging;
    private                    int               _originIndex;
    private                    SkillData         _skillData;
    private                    bool              _suppressDealAck;
    public                     CardAttribute     Attribute = new();
    private                    Tween             backTween;
    public                     Skill             Skill { get; private set; }

    public        CardType CardType              { get; private set; } = CardType.Poker;
    public        bool     IsConcealedForPlayer  { get; private set; }
    public static bool     IsApplicationQuitting { get; private set; }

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

    public void OnSpawnedFromPool()
    {
        _suppressDealAck = false;
    }

    public void OnRecycledToPool()
    {
        ResetForPool();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void RegisterQuitHook()
    {
        IsApplicationQuitting =  false;
        Application.quitting  -= HandleApplicationQuitting;
        Application.quitting  += HandleApplicationQuitting;
    }

    private static void HandleApplicationQuitting()
    {
        IsApplicationQuitting = true;
    }

    public void CardInit(PokerData __pokerData)
    {
        _suppressDealAck     = false;
        Skill                = null;
        _skillData           = null;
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

    public void InjectAllGameUseDataSet(AllGameUseDataSet allGameUseDataSet)
    {
        _allGameUseDataSet = allGameUseDataSet;
    }

    public void CardInit(SkillData __magicData, bool __flip, BelongTo __parent)
    {
        _suppressDealAck     =   false;
        Skill                =   null;
        _skillData           =   __magicData;
        IsConcealedForPlayer =   false;
        CardType             =   CardType.Magic;
        owner                =   __parent;
        _skillData           ??= GetDefaultCardSkillData();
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
                TryInvokeDealCheck();
                return;
            }
        }

        IsConcealedForPlayer = false;
        TryPlayFlipFlashVfx();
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
        SkillFlow.EmitCardPlayStart(CardType, ResolveSkillOwner(), this);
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
        SkillFlow.EmitCardPlayEnd(CardType, ResolveSkillOwner(), this);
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

        if (Skill != null)
            return;

        _skillData ??= GetDefaultCardSkillData();
        if (_skillData == null)
        {
            Debug.LogWarning($"Card {GetCardLogId()} ({CardType}) has no SkillData.");
            return;
        }

        Skill = SkillLibrary.GenSKillByCellName(_skillData);
        if (Skill == null)
        {
            Debug.LogWarning($"Card {GetCardLogId()} ({CardType}) failed to create skill: {_skillData.f_SkillName}");
            return;
        }

        Skill.Setup(_skillData, ResolveSkillOwner(), GlobalEventCenter);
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
        return DataStream.I?.GetRandomUnlockedMagicSkill();
    }

    private string GetCardLogId()
    {
        if (Attribute != null && Attribute.PokerData != null && !string.IsNullOrEmpty(Attribute.PokerData.f_ID))
            return Attribute.PokerData.f_ID;

        return gameObject != null ? gameObject.name : "UnknownCard";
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
            Skill.TriggerEnd();
            return;
        }

        var context = SkillFlow.EmitCardSpecificTiming(CardType.Magic, ResolveSkillOwner(), this);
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
            Skill.TriggerEnd();
            return;
        }

        var context = SkillFlow.EmitCardSpecificTiming(CardType.Joker, ResolveSkillOwner(), this);
        Skill.Trigger(context);
    }

    private void OnPokerCardEvent()
    {
    }

    private void OnPokerCardEventEnd()
    {
    }

    private void MagicCardEvent()
    {
        TriggerMagicCardSkill(false);
    }

    private void MagicCardEventEnd()
    {
        TriggerMagicCardSkill(true);
    }

    private void JokerCardEvent()
    {
        TriggerJokerSkill(false);
    }

    private void JokerCardEventEnd()
    {
        TriggerJokerSkill(true);
    }

    private void NoneCardEvent()
    {
    }

    private void NoneCardEventEnd()
    {
    }

    private void SendCardUI()
    {
        _suppressDealAck = false;
        TryPlayDealTrailVfx();
        if (box == null)
        {
            Debug.LogError($"CardCell {gameObject.name} (owner: {owner}) has no box assigned when calling SendCardUI. Waiting for box assignment.");
            // Fail-safe: avoid dealing flow deadlock on a broken card slot.
            TryInvokeDealCheck();
            return;
        }

        _isDealAnimating = true;
        var ackInvoked = false;

        void AckDealCheckOnce()
        {
            if (ackInvoked) return;
            ackInvoked       = true;
            _isDealAnimating = false;
            if (_suppressDealAck || IsApplicationQuitting) return;
            TryInvokeDealCheck();
        }

        void FlipAndAckFailSafe()
        {
            _isDealAnimating = false;
            if (this == null || _suppressDealAck || IsApplicationQuitting)
                return;

            try
            {
                // Player/Public normally ack when flip animation completes.
                FlipCardUpOne();
            }
            catch (Exception ex)
            {
                Debug.LogError($"CardCell.SendCardUI flip failed for {gameObject.name} owner={owner}: {ex}");
                AckDealCheckOnce();
            }
        }

        Action onArrived = owner is BelongTo.Player or BelongTo.Public
                               ? FlipAndAckFailSafe
                               : AckDealCheckOnce;

        var started = OBJAnimationUtil.SendCardUIRuntime(this, DealStartPos, box.posOrigin, onArrived);
        if (!started)
            AckDealCheckOnce();
    }

    private void TryPlayDealTrailVfx()
    {
        if (!FxSwitch.AllowVfx()) return;
        var dataSet = ResolveFxDataSet();
        if (dataSet == null || dataSet.FxCardDealTrail == null) return;
        EffectPool.PlayAttached(dataSet.FxCardDealTrail, transform, Vector3.zero, Quaternion.identity);
    }

    private void TryPlayFlipFlashVfx()
    {
        if (!FxSwitch.AllowVfx()) return;
        var dataSet = ResolveFxDataSet();
        if (dataSet == null || dataSet.FxCardFlipFlash == null) return;
        EffectPool.PlayAttached(dataSet.FxCardFlipFlash, transform, Vector3.zero, Quaternion.identity);
    }

    private AllGameUseDataSet ResolveFxDataSet()
    {
        if (_allGameUseDataSet != null)
            return _allGameUseDataSet;

        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.allGameUseDataSet != null)
            return manager.allGameUseDataSet;
        return null;
    }

    public void ResetForPool()
    {
        _suppressDealAck = true;
        backTween?.Kill();
        backTween = null;
        transform.DOKill();

        _isDealAnimating = false;
        _isDragging      = false;
        _dragRect        = null;
        _dragParentRect  = null;
        _dragLocalOffset = Vector2.zero;
        _originIndex     = 0;

        if (box != null && box.cell == this)
            box.cell = null;
        OBJAnimationUtil.CleanupCardRuntimeState(this);
        box   = null;
        owner = BelongTo.No;

        Skill                = null;
        _skillData           = null;
        CardType             = CardType.Poker;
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

        if (DataStream.TryGetExisting(out var ds) && ds?.EventCenter != null)
        {
            ds.EventCenter.FlopCardOne.RemoveListener(FlipCardOne);
            ds.EventCenter.FlopCardUpOne.RemoveListener(FlipCardUpOne);
            ds.EventCenter.FlopCardDownOne.RemoveListener(FlipCardDownOne);
        }
    }

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void RegisterEditorPlayModeHook()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode)
            IsApplicationQuitting = true;
        else if (state == PlayModeStateChange.EnteredPlayMode)
            IsApplicationQuitting = false;
    }
#endif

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
        if (_isDealAnimating         || IsInDealPhase()) return;

        _isDragging = true;
        backTween?.Kill();

        _dragRect        = box.transform as RectTransform;
        _dragParentRect  = _dragRect != null ? _dragRect.parent as RectTransform : null;
        _dragLocalOffset = Vector2.zero;

        if (_dragRect != null && _dragParentRect != null)
        {
            _originIndex = _dragRect.GetSiblingIndex();
            _dragRect.SetSiblingIndex(_dragParentRect.childCount - 1);

            if (TryGetDragPointerLocal(eventData, out var localMousePos))
                _dragLocalOffset = localMousePos - _dragRect.anchoredPosition;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (owner != BelongTo.Player || !_isDragging || box == null) return;
        if (_isDealAnimating         || IsInDealPhase()) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (_dragRect == null || _dragParentRect == null) return;
        if (!TryGetDragPointerLocal(eventData, out var localMousePos)) return;

        _dragRect.anchoredPosition = localMousePos - _dragLocalOffset;
        // PushCard();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (owner != BelongTo.Player)
            return;
        if (_isDealAnimating || IsInDealPhase())
        {
            _isDragging = false;
            return;
        }

        _isDragging = false;

        if (box == null)
        {
            _dragRect        = null;
            _dragParentRect  = null;
            _dragLocalOffset = Vector2.zero;
            OBJAnimationUtil.RemoveCard(this);
            return;
        }

        var rt = _dragRect != null ? _dragRect : box.transform as RectTransform;
        if (rt != null) rt.SetSiblingIndex(_originIndex);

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
        if (owner == BelongTo.Player && !_isDragging && !_isDealAnimating && !IsInDealPhase())
        {
            if (box == null)
            {
                OBJAnimationUtil.RemoveCard(this);
                PointerEnter(eventData);
                return;
            }

            var cardRT = box.transform as RectTransform;
            if (cardRT != null)
            {
                _originIndex = cardRT.GetSiblingIndex();
                if (cardRT.parent != null) cardRT.SetSiblingIndex(cardRT.parent.childCount - 1);

                OBJAnimationUtil.UpAndResetPos(this);
            }
        }

        PointerEnter(eventData);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (owner == BelongTo.Player && !_isDragging && !_isDealAnimating && !IsInDealPhase())
        {
            if (box == null)
            {
                OBJAnimationUtil.RemoveCard(this);
                PointerExit(eventData);
                return;
            }

            var cardRT = box.transform as RectTransform;
            if (cardRT != null) cardRT.SetSiblingIndex(_originIndex);

            OBJAnimationUtil.ReSetCardInHand(this);
        }

        PointerExit(eventData);
    }

    private void OnDisable()
    {
        _isDealAnimating = false;
        if (!_isDragging) return;
        _isDragging      = false;
        _dragRect        = null;
        _dragParentRect  = null;
        _dragLocalOffset = Vector2.zero;
        if (owner == BelongTo.Player) OBJAnimationUtil.ReSetCardInHand(this);
    }

    private void OnDestroy()
    {
        _suppressDealAck = true;
        OBJAnimationUtil.CleanupCardRuntimeState(this);
        UnbindListeners();
    }

    private bool TryInvokeDealCheck()
    {
        if (_suppressDealAck) return false;
        if (IsApplicationQuitting) return false;
        if (!Application.isPlaying) return false;
        if (!DataStream.TryGetExisting(out var ds) || ds?.EventCenter == null) return false;
        ds.EventCenter.TableAfterDealCheck.Invoke();
        return true;
    }

    private bool TryGetDragPointerLocal(PointerEventData eventData, out Vector2 localMousePos)
    {
        localMousePos = Vector2.zero;
        if (_dragParentRect == null) return false;

        var cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : eventData.enterEventCamera;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(_dragParentRect, eventData.position, cam,
                                                                       out localMousePos);
    }

    private static bool IsInDealPhase()
    {
        var state = DataStream.I?.CurrentState ?? GameState.NotStarted;
        return state is GameState.DealHoleCards
                        or GameState.DealFlop
                        or GameState.DealTurn
                        or GameState.DealRiver;
    }

    #endregion
}
