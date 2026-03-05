using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class OBJAnimationUtil
{
    private static readonly Dictionary<BelongTo, List<CardCell>> characterCards = new();
    private static          GameOperation                        _gameOperation;
    public static           float                                duration         = 0.5f; // 翻转耗时
    private static readonly HashSet<CardCell>                    s_FlippingCards  = new();
    private const           float                                MinTweenDuration = 0.08f;
    private const           float                                MaxTweenDuration = 0.85f;
    private const           float                                PosEpsilon       = 0.2f;
    private const           float                                RotEpsilon       = 0.15f;
    private const           float                                ScaleEpsilon     = 0.001f;
    private static          bool                                 s_TweenConfigured;
    private static          bool                                 s_UseCustomAnimator = true;
    private static readonly Dictionary<UnityEngine.Object, int>  s_CustomAnimTokens  = new();
    private static          int                                  s_CustomAnimSerial;

    public static void Configure(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
        duration       = Mathf.Clamp((_gameOperation?.CardDuration ?? 0.3f) * 1.55f, 0.24f, 0.72f);
        EnsureTweenConfigured();
    }

    public static void SetCustomAnimatorEnabled(bool enabled)
    {
        s_UseCustomAnimator = enabled;
        UITextTweenFx.SetCustomAnimatorEnabled(enabled);
    }

    public static void StopUiScaleAnimation(Transform target, Vector3? resetScale = null)
    {
        if (target == null) return;
        CancelCustomAnimation(target);
        target.DOKill(false);
        if (resetScale.HasValue)
            target.localScale = resetScale.Value;
    }

    public static void StopUiRectMoveScaleAnimation(RectTransform target, bool resetPosition = false,
                                                    Vector2?      resetAnchoredPosition = null, bool resetScale = false,
                                                    Vector3?      resetLocalScale       = null)
    {
        if (target == null) return;
        CancelCustomAnimation(target);
        target.DOKill(false);
        if (resetPosition && resetAnchoredPosition.HasValue)
            target.anchoredPosition = resetAnchoredPosition.Value;
        if (resetScale && resetLocalScale.HasValue)
            target.localScale = resetLocalScale.Value;
    }

    public static bool PlayUiRectMoveScale(RectTransform target,      Vector2 toAnchoredPosition, Vector3 toLocalScale,
                                           float         durationSec, float   delaySec = 0f)
    {
        EnsureTweenConfigured();
        if (target == null) return false;

        var resolvedDuration = Mathf.Clamp(durationSec, 0.04f, 0.42f);
        var resolvedDelay    = Mathf.Clamp(delaySec,    0f,    0.3f);
        var startPos         = target.anchoredPosition;
        var startScale       = target.localScale;

        CancelCustomAnimation(target);
        target.DOKill(false);

        if (s_UseCustomAnimator)
        {
            var token = BeginCustomAnimation(target);
            if (TryRunCustom(UiRectMoveScaleRoutine(target, startPos, toAnchoredPosition, startScale, toLocalScale,
                                                    resolvedDuration, resolvedDelay, token)))
                return true;
        }

        var sequence = DOTween.Sequence()
                              .SetUpdate(UpdateType.Late)
                              .SetRecyclable(true);
        sequence.SetDelay(resolvedDelay);
        sequence.Join(target.DOAnchorPos(toAnchoredPosition, resolvedDuration).SetEase(Ease.OutCubic));
        sequence.Join(target.DOScale(toLocalScale, resolvedDuration).SetEase(Ease.OutCubic));
        if (target.gameObject != null)
            sequence.SetLink(target.gameObject, LinkBehaviour.KillOnDestroy);
        return true;
    }

    public static void StopGraphicColorAnimation(Graphic graphic, Color? resetColor = null)
    {
        if (graphic == null) return;
        CancelCustomAnimation(graphic);
        graphic.DOKill(false);
        if (resetColor.HasValue)
            graphic.color = resetColor.Value;
    }

    public static bool PlayGraphicColor(Graphic graphic, Color targetColor, float durationSec)
    {
        EnsureTweenConfigured();
        if (graphic == null) return false;

        var startColor       = graphic.color;
        var resolvedDuration = Mathf.Clamp(durationSec, 0.04f, 0.42f);

        CancelCustomAnimation(graphic);
        graphic.DOKill(false);

        if (s_UseCustomAnimator)
        {
            var token = BeginCustomAnimation(graphic);
            if (TryRunCustom(GraphicColorRoutine(graphic, startColor, targetColor, resolvedDuration, token)))
                return true;
        }

        var tween = graphic.DOColor(targetColor, resolvedDuration)
                           .SetEase(Ease.OutCubic)
                           .SetUpdate(UpdateType.Late)
                           .SetRecyclable(true);
        if (graphic.gameObject != null)
            tween.SetLink(graphic.gameObject, LinkBehaviour.KillOnDestroy);
        return true;
    }

    public static bool PlayUiPress(Transform target, Vector3 baseScale, float pressScale = 0.94f,
                                   float     durationSec = 0.08f)
    {
        if (target == null) return false;
        var resolvedScale = Mathf.Clamp(pressScale, 0.82f, 1f);
        return PlayUiScaleTo(target, baseScale * resolvedScale, durationSec);
    }

    public static bool PlayUiRelease(Transform target, Vector3 baseScale, float durationSec = 0.11f)
    {
        if (target == null) return false;
        return PlayUiScaleTo(target, baseScale, durationSec);
    }

    public static bool PlayUiScale(Transform target, Vector3 targetScale, float durationSec = 0.11f)
    {
        if (target == null) return false;
        return PlayUiScaleTo(target, targetScale, durationSec);
    }

    public static bool PlayUiClickBounce(Transform target, Vector3 baseScale, float punch = 0.1f,
                                         float     durationSec = 0.14f)
    {
        EnsureTweenConfigured();
        if (target == null) return false;
        var resolvedPunch = Mathf.Clamp(punch,       0f,    0.35f);
        var resolvedDur   = Mathf.Clamp(durationSec, 0.06f, 0.32f);

        CancelCustomAnimation(target);
        target.DOKill(false);
        target.localScale = baseScale;

        if (s_UseCustomAnimator)
        {
            var token = BeginCustomAnimation(target);
            if (TryRunCustom(UiClickBounceRoutine(target, baseScale, resolvedPunch, resolvedDur, token)))
                return true;
        }

        var tween = target.DOPunchScale(new Vector3(resolvedPunch, resolvedPunch, 0f), resolvedDur, 1, 0.2f)
                          .SetUpdate(UpdateType.Late)
                          .SetRecyclable(true);
        if (target.gameObject != null)
            tween.SetLink(target.gameObject, LinkBehaviour.KillOnDestroy);
        return true;
    }

    public static bool PlayTextScaleFade(TMP_Text text, float fromScale = 1.06f, float toScale = 0.92f,
                                         float    fromAlpha = 1f,
                                         float    toAlpha = 0f, float durationSec = 0.14f, bool resetOnComplete = false)
    {
        EnsureTweenConfigured();
        if (text == null || text.rectTransform == null) return false;

        var rect            = text.rectTransform;
        var resolvedDur     = Mathf.Clamp(durationSec, 0.04f, 0.5f);
        var resolvedFrom    = Mathf.Clamp(fromScale,   0.5f,  2f);
        var resolvedTo      = Mathf.Clamp(toScale,     0.5f,  2f);
        var resolvedAlphaIn = Mathf.Clamp01(fromAlpha);
        var resolvedAlphaTo = Mathf.Clamp01(toAlpha);

        StopTextScaleFade(text, false, false);

        rect.localScale = Vector3.one * resolvedFrom;
        var startColor = text.color;
        startColor.a = resolvedAlphaIn;
        text.color   = startColor;

        if (s_UseCustomAnimator)
        {
            var token = BeginCustomAnimation(text);
            if (TryRunCustom(TextScaleFadeRoutine(text,  rect, startColor, resolvedTo, resolvedAlphaTo, resolvedDur,
                                                  token, resetOnComplete)))
                return true;
        }

        var targetColor = new Color(startColor.r, startColor.g, startColor.b, resolvedAlphaTo);
        var seq = DOTween.Sequence()
                         .SetUpdate(UpdateType.Late)
                         .SetRecyclable(true);
        seq.Join(rect.DOScale(resolvedTo, resolvedDur).SetEase(Ease.OutCubic));
        seq.Join(text.DOColor(targetColor, resolvedDur).SetEase(Ease.OutCubic));
        if (text.gameObject != null)
            seq.SetLink(text.gameObject, LinkBehaviour.KillOnDestroy);
        seq.OnComplete(() =>
        {
            if (text == null || rect == null) return;
            if (!resetOnComplete) return;
            rect.localScale = Vector3.one;
            text.color      = startColor;
        });
        seq.OnKill(() =>
        {
            if (text == null || rect == null) return;
            if (!resetOnComplete) return;
            rect.localScale = Vector3.one;
            text.color      = startColor;
        });
        return true;
    }

    public static void StopTextScaleFade(TMP_Text text, bool resetScale = true, bool resetAlpha = true)
    {
        if (text == null) return;
        CancelCustomAnimation(text);
        if (text.rectTransform != null)
            CancelCustomAnimation(text.rectTransform);

        text.DOKill(false);
        var rect = text.rectTransform;
        if (rect != null)
        {
            rect.DOKill(false);
            if (resetScale)
                rect.localScale = Vector3.one;
        }

        if (resetAlpha)
        {
            var color = text.color;
            color.a    = 1f;
            text.color = color;
        }
    }

    /// <summary>
    ///     单张卡牌翻转动画（保持 XZ 轴锁定）
    /// </summary>
    public static void FlipAni(CardCell card, Action action = null)
    {
        EnsureTweenConfigured();
        if (card == null) return;
        if (s_FlippingCards.Contains(card))
        {
            // Reused pooled card may leave stale flag in static set.
            if (!card.IsFlipping)
                s_FlippingCards.Remove(card);
            else
                return;
        }

        s_FlippingCards.Add(card);

        card.transform.DOKill(false);
        var originScale = card.transform.localScale;

        var isFront = card.IsFaceUp;
        card.IsFlipping = true;

        if (s_UseCustomAnimator && TryFlipAniCustom(card, originScale, isFront, action))
            return;

        var flipDuration   = Mathf.Clamp(duration, 0.2f, 0.75f);
        var shrinkDuration = flipDuration * 0.44f;
        var expandDuration = flipDuration - shrinkDuration;
        var seq = DOTween.Sequence()
                         .SetUpdate(UpdateType.Late)
                         .SetRecyclable(true);

        // UI 下使用 X 轴压缩翻面比 3D Y 旋转更自然、更稳定
        seq.Append(card.transform.DOScaleX(0.02f, shrinkDuration).SetEase(Ease.InCubic));
        seq.Join(card.transform.DOScaleY(originScale.y * 1.01f, shrinkDuration).SetEase(Ease.OutSine));

        // 在中点切换正反面，视觉更自然
        seq.AppendCallback(() =>
        {
            card.IsFaceUp = !isFront;
            card.ShowAndHide();
        });

        seq.Append(card.transform.DOScaleX(originScale.x, expandDuration).SetEase(Ease.OutCubic));
        seq.Join(card.transform.DOScaleY(originScale.y, expandDuration).SetEase(Ease.OutSine));

        var callbackInvoked = false;

        void InvokeFinishOnce()
        {
            if (callbackInvoked) return;
            callbackInvoked = true;
            action?.Invoke();
        }

        seq.OnComplete(() =>
        {
            if (card != null && card.transform != null)
            {
                card.transform.localScale = originScale;
                card.IsFlipping           = false;
            }

            s_FlippingCards.Remove(card);
            InvokeFinishOnce();
        });

        seq.OnKill(() =>
        {
            if (card != null && card.transform != null)
            {
                card.transform.localScale = originScale;
                card.IsFlipping           = false;
                // If tween was killed before midpoint callback toggled face,
                // force final face state so flow won't block on "still face down".
                if (card.IsFaceUp == isFront)
                {
                    card.IsFaceUp = !isFront;
                    card.ShowAndHide();
                }
            }

            s_FlippingCards.Remove(card);
            InvokeFinishOnce();
        });
    }

    /// <summary>
    ///     UI 发牌动画：从 from 移动到 to，带有弧度和旋转
    /// </summary>
    public static Tween SendCardUI(CardCell card,                Vector2 from, Vector2 to, Action onArrived = null,
                                   float    moveDuration = 0.5f, float   arcHeight = 60f)
    {
        EnsureTweenConfigured();
        if (card == null || card.box == null) return null;
        var rt = card.box.transform as RectTransform;
        if (rt == null) return null;

        if (from == Vector2.zero && _gameOperation != null) from = _gameOperation.DealStartPos;

        // 目标位优先使用当前槽位坐标；若调用方明确传入 to，则使用 to
        var target = to != Vector2.zero ? to : rt.anchoredPosition;
        card.box.posOrigin = target;

        rt.DOKill();
        rt.anchoredPosition = from;
        rt.localScale       = Vector3.one * 0.92f;

        // 计算路径和旋转参数
        var dist                 = Vector2.Distance(from, target);
        var dir                  = dist     > 0.001f ? (target - from).normalized : Vector2.right;
        var arcSign              = target.y >= from.y ? 1f : -1f;
        var curve                = Mathf.Max(arcHeight, dist * 0.14f);
        var control              = Vector2.Lerp(from, target, 0.5f) + Vector2.up * curve * arcSign;
        var moveDurationResolved = ResolveDealDuration(moveDuration, dist);

        var baseZ                                     = 0f;
        var spinMag                                   = Mathf.Clamp(dist * 0.06f, 18f, 70f);
        var spinDir                                   = Mathf.Sign(dir.x);
        if (Mathf.Approximately(spinDir, 0f)) spinDir = 1f;
        var spinTarget                                = baseZ + spinMag * spinDir;

        var   progress = 0f;
        Tween posTween = null;
        posTween = DOTween.To(() => progress, t =>
                          {
                              if (rt == null || card == null || card.box == null)
                              {
                                  if (posTween != null && posTween.IsActive())
                                      posTween.Kill(false);
                                  return;
                              }

                              progress = t;
                              // Use eased path-time to avoid abrupt start/stop velocity.
                              var pathT     = EaseInOutSine(t);
                              var oneMinusT = 1f - pathT;
                              var pos = oneMinusT * oneMinusT * from            +
                                        2f        * oneMinusT * pathT * control +
                                        pathT     * pathT     * target;
                              rt.anchoredPosition = pos;

                              var easedT = Mathf.SmoothStep(0f, 1f, t);
                              var z      = Mathf.Lerp(spinTarget, 0f, easedT);
                              rt.localRotation = Quaternion.Euler(0f, 0f, z);
                              rt.localScale    = Vector3.one * Mathf.Lerp(0.92f, 1f, easedT);
                          }, 1f, moveDurationResolved)
                          .SetEase(Ease.OutCubic)
                          .SetTarget(rt)
                          .SetUpdate(UpdateType.Late)
                          .SetRecyclable(true);

        if (rt.gameObject != null)
            posTween.SetLink(rt.gameObject, LinkBehaviour.KillOnDestroy);

        var arrivedInvoked = false;

        void InvokeArrivedOnce(bool keepLayout)
        {
            if (arrivedInvoked) return;
            arrivedInvoked = true;

            if (rt != null)
            {
                rt.localRotation = Quaternion.identity;
                rt.localScale    = Vector3.one;
                if (keepLayout)
                    rt.anchoredPosition = target;
            }

            if (keepLayout && card != null && card.box != null)
                try
                {
                    AddCard(card);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"SendCardUI AddCard failed: {ex}");
                }

            onArrived?.Invoke();
        }

        posTween.OnComplete(() => { InvokeArrivedOnce(true); });

        posTween.OnKill(() => { InvokeArrivedOnce(false); });

        return posTween;
    }

    public static bool SendCardUIRuntime(CardCell card, Vector2 from, Vector2 to, Action onArrived = null,
                                         float    moveDuration = 0.5f, float arcHeight = 60f)
    {
        if (s_UseCustomAnimator && TrySendCardUICustom(card, from, to, onArrived, moveDuration, arcHeight))
            return true;

        return SendCardUI(card, from, to, onArrived, moveDuration, arcHeight) != null;
    }

    public static void AddCard(CardCell card)
    {
        if (!IsValidLayoutCard(card)) return;
        if (card.owner == BelongTo.Public) return;

        CleanupInvalidCards(card.owner);
        if (!characterCards.TryGetValue(card.owner, out var cards) || cards == null)
        {
            cards                      = new List<CardCell>();
            characterCards[card.owner] = cards;
        }

        if (!cards.Contains(card)) cards.Add(card);

        ArrangeCards(card.owner);
    }

    public static void RemoveCard(CardCell card)
    {
        if (card == null) return;

        if (characterCards.TryGetValue(card.owner, out var list))
            if (list.Remove(card))
                ArrangeCards(card.owner);

        // owner changed or reset-to-pool cases: try remove from all buckets.
        var keys = characterCards.Keys.ToList();
        foreach (var key in keys)
        {
            if (!characterCards.TryGetValue(key, out var cards) || cards == null) continue;
            if (cards.Remove(card))
                ArrangeCards(key);
        }
    }

    public static void ClearHand()
    {
        characterCards.Clear();
    }

    private static void ArrangeCards(BelongTo owner)
    {
        if (!characterCards.TryGetValue(owner, out var cards) || cards.Count == 0) return;
        EnsureTweenConfigured();
        CleanupInvalidCards(owner);
        if (!characterCards.TryGetValue(owner, out cards) || cards.Count == 0) return;

        // 公共牌可能不需要扇形排列，直接使用原本位置即可，这里可以根据需要扩展
        if (owner == BelongTo.Public) return;

        var count    = cards.Count;
        var maxAngle = _gameOperation != null ? _gameOperation.maxAngle : 60f;
        maxAngle = Mathf.Clamp(maxAngle, 20f, 76f);
        if (count <= 2)
            maxAngle *= 0.65f;
        else if (count == 3)
            maxAngle *= 0.82f;
        var baseDuration = Mathf.Clamp(_gameOperation != null ? _gameOperation.CardDuration : 0.3f, 0.12f, 0.42f);
        var angleStep    = count > 1 ? maxAngle / (count - 1) : 0f;
        var startAngle   = -maxAngle / 2f;

        for (var i = 0; i < count; i++)
        {
            var card = cards[i];
            if (!IsValidLayoutCard(card)) continue;

            var rt = card.box.transform as RectTransform;
            if (rt == null) continue;

            var targetZ                   = startAngle + i * angleStep;
            var targetPos                 = card.box.posOrigin;
            var currentZ                  = rt.localEulerAngles.z;
            if (currentZ > 180f) currentZ -= 360f;

            var posDelta   = Vector2.Distance(rt.anchoredPosition, targetPos);
            var rotDelta   = Mathf.Abs(Mathf.DeltaAngle(currentZ, targetZ));
            var scaleDelta = Mathf.Abs(rt.localScale.x - 1f);
            if (posDelta <= PosEpsilon && rotDelta <= RotEpsilon && scaleDelta <= ScaleEpsilon)
            {
                rt.anchoredPosition = targetPos;
                rt.localRotation    = Quaternion.Euler(0f, 0f, targetZ);
                rt.localScale       = Vector3.one;
                card.ChangePos();
                rt.SetSiblingIndex(i);
                continue;
            }

            var durationFactor = Mathf.Clamp01(Mathf.Max(posDelta / 140f, rotDelta / 40f));
            var tweenDuration  = Mathf.Lerp(baseDuration * 0.52f, baseDuration * 1.18f, durationFactor);
            tweenDuration = Mathf.Clamp(tweenDuration, MinTweenDuration, MaxTweenDuration);

            if (s_UseCustomAnimator &&
                TryAnimateArrangeCardCustom(rt, card, targetPos, targetZ, tweenDuration, Mathf.Min(0.02f, i * 0.004f)))
            {
                rt.SetSiblingIndex(i);
                continue;
            }

            rt.DOKill(false);
            var go = rt.gameObject;
            if (go == null) continue;

            var seq = DOTween.Sequence();
            seq.Join(rt.DOAnchorPos(targetPos, tweenDuration).SetEase(Ease.OutCubic));
            seq.Join(rt.DOLocalRotate(new Vector3(0, 0, targetZ), tweenDuration).SetEase(Ease.OutCubic));
            seq.Join(rt.DOScale(1f, tweenDuration * 0.85f).SetEase(Ease.OutSine));
            seq.SetDelay(Mathf.Min(0.02f, i       * 0.004f));
            seq.SetUpdate(UpdateType.Late);
            seq.SetRecyclable(true);
            seq.SetLink(go, LinkBehaviour.KillOnDestroy);
            seq.OnComplete(() =>
            {
                if (IsValidLayoutCard(card))
                    card.ChangePos();
            });

            // 设置层级，让中间的牌或者右边的牌在上面
            rt.SetSiblingIndex(i);
        }
    }

    public static void UpAndResetPos(CardCell card)
    {
        EnsureTweenConfigured();
        if (!IsValidLayoutCard(card)) return;
        var rt = (RectTransform)card.box.transform;
        rt.DOKill(false);

        var currentZ                  = rt.localEulerAngles.z;
        if (currentZ > 180f) currentZ -= 360f;
        var targetZ                   = currentZ * 0.65f;

        if (s_UseCustomAnimator &&
            TryLiftCardCustom(rt, card.box.posOrigin + new Vector2(0, 34f), targetZ, 0.16f, 1.05f))
            return;

        // 轻抬 + 轻微拉直 + 轻微放大，触摸观感更自然
        var seq = DOTween.Sequence();
        seq.Append(rt.DOAnchorPos(card.box.posOrigin + new Vector2(0, 34f), 0.16f).SetEase(Ease.OutCubic));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, targetZ), 0.16f).SetEase(Ease.OutCubic));
        seq.Join(rt.DOScale(1.05f, 0.16f).SetEase(Ease.OutCubic));
        seq.SetUpdate(UpdateType.Late);
        seq.SetRecyclable(true);
        if (rt.gameObject != null)
            seq.SetLink(rt.gameObject, LinkBehaviour.KillOnDestroy);
    }

    public static void ReSetCardInHand(CardCell card)
    {
        if (card == null || card.owner == BelongTo.No) return;
        if (!IsValidLayoutCard(card))
        {
            RemoveCard(card);
            return;
        }

        ArrangeCards(card.owner);
    }

    public static void CleanupCardRuntimeState(CardCell card)
    {
        if (card == null) return;
        CancelCustomAnimation(card.transform);
        if (card.box != null && card.box.transform != null)
            CancelCustomAnimation(card.box.transform);
        s_FlippingCards.Remove(card);
        RemoveCard(card);
    }

    private static bool IsValidLayoutCard(CardCell card)
    {
        return card               != null        &&
               card.owner         != BelongTo.No &&
               card.box           != null        &&
               card.box.transform != null;
    }

    private static void CleanupInvalidCards(BelongTo owner)
    {
        if (!characterCards.TryGetValue(owner, out var cards) || cards == null) return;

        cards.RemoveAll(card => !IsValidLayoutCard(card) || card.owner != owner);
        if (cards.Count == 0)
            characterCards.Remove(owner);
    }

    private static void EnsureTweenConfigured()
    {
        if (s_TweenConfigured) return;
        DOTween.SetTweensCapacity(1200, 180);
        s_TweenConfigured = true;
    }

    private static float ResolveDealDuration(float requestedDuration, float distance)
    {
        var defaultDuration = Mathf.Max(0.12f, (_gameOperation?.CardDuration ?? 0.3f) * 1.35f);
        var baseDuration    = requestedDuration > 0f ? requestedDuration : defaultDuration;
        if (_gameOperation != null && Mathf.Approximately(requestedDuration, 0.5f))
            baseDuration = defaultDuration;

        var distanceFactor = Mathf.Clamp01(distance  / 760f);
        var resolved       = Mathf.Lerp(baseDuration * 0.84f, baseDuration * 1.12f, distanceFactor);
        return Mathf.Clamp(resolved, MinTweenDuration, MaxTweenDuration);
    }

    private static float EaseInOutSine(float t)
    {
        var clamped = Mathf.Clamp01(t);
        return 0.5f - 0.5f * Mathf.Cos(clamped * Mathf.PI);
    }

    private static bool TryFlipAniCustom(CardCell card, Vector3 originScale, bool isFront, Action action)
    {
        if (card == null || card.transform == null)
            return false;

        var token = BeginCustomAnimation(card.transform);
        return TryRunCustom(FlipAniCustomRoutine(card, originScale, isFront, action, token));
    }

    private static IEnumerator FlipAniCustomRoutine(CardCell card, Vector3 originScale, bool isFront, Action action,
                                                    int      token)
    {
        var flipDuration    = Mathf.Clamp(duration, 0.2f, 0.75f);
        var shrinkDuration  = flipDuration * 0.44f;
        var expandDuration  = flipDuration - shrinkDuration;
        var callbackInvoked = false;
        var switchedFace    = false;

        void InvokeFinishOnce()
        {
            if (callbackInvoked) return;
            callbackInvoked = true;
            action?.Invoke();
        }

        void FinalizeFlip(bool forceFinalFace)
        {
            if (card != null)
            {
                if (card.transform != null)
                    card.transform.localScale = originScale;

                card.IsFlipping = false;
                if (forceFinalFace && !switchedFace && card.IsFaceUp == isFront)
                {
                    card.IsFaceUp = !isFront;
                    card.ShowAndHide();
                    switchedFace = true;
                }
            }

            s_FlippingCards.Remove(card);
            CompleteCustomAnimation(card != null ? card.transform : null, token);
            InvokeFinishOnce();
        }

        var elapsed = 0f;
        while (elapsed < shrinkDuration)
        {
            if (!IsCustomAnimationActive(card != null ? card.transform : null, token))
            {
                FinalizeFlip(true);
                yield break;
            }

            if (card == null || card.transform == null)
                yield break;

            var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, shrinkDuration));
            var p = EaseInCubic(t);
            var x = Mathf.Lerp(originScale.x, 0.02f,                 p);
            var y = Mathf.Lerp(originScale.y, originScale.y * 1.01f, EaseOutSine(t));
            card.transform.localScale =  new Vector3(x, y, originScale.z);
            elapsed                   += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (card != null)
        {
            card.IsFaceUp = !isFront;
            card.ShowAndHide();
            switchedFace = true;
        }

        elapsed = 0f;
        while (elapsed < expandDuration)
        {
            if (!IsCustomAnimationActive(card != null ? card.transform : null, token))
            {
                FinalizeFlip(false);
                yield break;
            }

            if (card == null || card.transform == null)
                yield break;

            var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, expandDuration));
            var p = EaseOutCubic(t);
            var x = Mathf.Lerp(0.02f,                 originScale.x, p);
            var y = Mathf.Lerp(originScale.y * 1.01f, originScale.y, EaseOutSine(t));
            card.transform.localScale =  new Vector3(x, y, originScale.z);
            elapsed                   += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        FinalizeFlip(false);
    }

    private static bool TrySendCardUICustom(CardCell card,         Vector2 from, Vector2 to, Action onArrived,
                                            float    moveDuration, float   arcHeight)
    {
        if (card == null || card.box == null)
            return false;

        var rt = card.box.transform as RectTransform;
        if (rt == null)
            return false;

        if (from == Vector2.zero && _gameOperation != null)
            from = _gameOperation.DealStartPos;

        var target = to != Vector2.zero ? to : rt.anchoredPosition;
        card.box.posOrigin = target;

        rt.anchoredPosition = from;
        rt.localScale       = Vector3.one * 0.92f;
        rt.localRotation    = Quaternion.identity;

        var dist             = Vector2.Distance(from, target);
        var dir              = dist     > 0.001f ? (target - from).normalized : Vector2.right;
        var arcSign          = target.y >= from.y ? 1f : -1f;
        var curve            = Mathf.Max(arcHeight, dist * 0.14f);
        var control          = Vector2.Lerp(from, target, 0.5f) + Vector2.up * curve * arcSign;
        var durationResolved = ResolveDealDuration(moveDuration, dist);

        var spinMag                                   = Mathf.Clamp(dist * 0.06f, 18f, 70f);
        var spinDir                                   = Mathf.Sign(dir.x);
        if (Mathf.Approximately(spinDir, 0f)) spinDir = 1f;
        var spinTarget                                = spinMag * spinDir;

        var token = BeginCustomAnimation(rt);
        return TryRunCustom(SendCardUICustomRoutine(rt,    card, from, target, control, spinTarget, durationResolved,
                                                    token, onArrived));
    }

    private static IEnumerator SendCardUICustomRoutine(RectTransform rt, CardCell card, Vector2 from, Vector2 target,
                                                       Vector2       control, float spinTarget, float durationResolved,
                                                       int           token, Action onArrived)
    {
        var arrivedInvoked = false;

        void InvokeArrivedOnce(bool keepLayout)
        {
            if (arrivedInvoked) return;
            arrivedInvoked = true;

            if (rt != null)
            {
                rt.localRotation = Quaternion.identity;
                rt.localScale    = Vector3.one;
                if (keepLayout)
                    rt.anchoredPosition = target;
            }

            if (keepLayout && card != null && card.box != null)
            {
                try
                {
                    AddCard(card);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"SendCardUI(custom) AddCard failed: {ex}");
                }
            }

            onArrived?.Invoke();
        }

        var elapsed = 0f;
        while (elapsed < durationResolved)
        {
            if (!IsCustomAnimationActive(rt, token))
            {
                InvokeArrivedOnce(false);
                yield break;
            }

            if (rt == null || card == null || card.box == null)
            {
                InvokeArrivedOnce(false);
                yield break;
            }

            var t         = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, durationResolved));
            var pathT     = EaseInOutSine(t);
            var oneMinusT = 1f - pathT;
            var pos = oneMinusT * oneMinusT * from            +
                      2f        * oneMinusT * pathT * control +
                      pathT     * pathT     * target;
            rt.anchoredPosition = pos;

            var easedT = Mathf.SmoothStep(0f, 1f, t);
            var z      = Mathf.Lerp(spinTarget, 0f, easedT);
            rt.localRotation = Quaternion.Euler(0f, 0f, z);
            rt.localScale    = Vector3.one * Mathf.Lerp(0.92f, 1f, easedT);

            elapsed += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsCustomAnimationActive(rt, token))
        {
            InvokeArrivedOnce(false);
            yield break;
        }

        CompleteCustomAnimation(rt, token);
        InvokeArrivedOnce(true);
    }

    private static bool TryAnimateArrangeCardCustom(RectTransform rt, CardCell card, Vector2 targetPos, float targetZ,
                                                    float         duration, float delay)
    {
        if (rt == null)
            return false;

        var token = BeginCustomAnimation(rt);
        return TryRunCustom(ArrangeCardCustomRoutine(rt, card, targetPos, targetZ, duration, delay, token));
    }

    private static IEnumerator ArrangeCardCustomRoutine(RectTransform rt, CardCell card, Vector2 targetPos,
                                                        float         targetZ,
                                                        float         duration, float delay, int token)
    {
        if (delay > 0f)
        {
            var wait = 0f;
            while (wait < delay)
            {
                if (!IsCustomAnimationActive(rt, token))
                    yield break;
                wait += Mathf.Max(0f, Time.deltaTime);
                yield return null;
            }
        }

        if (rt == null) yield break;
        var startPos                  = rt.anchoredPosition;
        var startRot                  = rt.localEulerAngles.z;
        if (startRot > 180f) startRot -= 360f;
        var startScale                = rt.localScale.x;

        var elapsed = 0f;
        while (elapsed < duration)
        {
            if (!IsCustomAnimationActive(rt, token))
                yield break;
            if (rt == null)
                yield break;

            var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
            var p = EaseOutCubic(t);
            rt.anchoredPosition = Vector2.Lerp(startPos, targetPos, p);
            var z = Mathf.LerpAngle(startRot, targetZ, p);
            rt.localRotation =  Quaternion.Euler(0f, 0f, z);
            rt.localScale    =  Vector3.one * Mathf.Lerp(startScale, 1f, EaseOutSine(t));
            elapsed          += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (rt != null)
        {
            rt.anchoredPosition = targetPos;
            rt.localRotation    = Quaternion.Euler(0f, 0f, targetZ);
            rt.localScale       = Vector3.one;
        }

        CompleteCustomAnimation(rt, token);
        if (IsValidLayoutCard(card))
            card.ChangePos();
    }

    private static bool TryLiftCardCustom(RectTransform rt, Vector2 targetPos, float targetZ, float duration,
                                          float         targetScale)
    {
        if (rt == null)
            return false;

        var token = BeginCustomAnimation(rt);
        return TryRunCustom(LiftCardCustomRoutine(rt, targetPos, targetZ, duration, targetScale, token));
    }

    private static IEnumerator LiftCardCustomRoutine(RectTransform rt, Vector2 targetPos, float targetZ, float duration,
                                                     float         targetScale, int token)
    {
        if (rt == null) yield break;
        var startPos                  = rt.anchoredPosition;
        var startRot                  = rt.localEulerAngles.z;
        if (startRot > 180f) startRot -= 360f;
        var startScale                = rt.localScale.x;

        var elapsed = 0f;
        while (elapsed < duration)
        {
            if (!IsCustomAnimationActive(rt, token))
                yield break;
            if (rt == null)
                yield break;

            var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
            var p = EaseOutCubic(t);
            rt.anchoredPosition = Vector2.Lerp(startPos, targetPos, p);
            var z = Mathf.LerpAngle(startRot, targetZ, p);
            rt.localRotation =  Quaternion.Euler(0f, 0f, z);
            rt.localScale    =  Vector3.one * Mathf.Lerp(startScale, targetScale, p);
            elapsed          += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (rt != null)
        {
            rt.anchoredPosition = targetPos;
            rt.localRotation    = Quaternion.Euler(0f, 0f, targetZ);
            rt.localScale       = Vector3.one * targetScale;
        }

        CompleteCustomAnimation(rt, token);
    }

    private static bool PlayUiScaleTo(Transform target, Vector3 targetScale, float durationSec)
    {
        EnsureTweenConfigured();
        if (target == null) return false;

        var resolvedDur = Mathf.Clamp(durationSec, 0.04f, 0.36f);
        var startScale  = target.localScale;

        CancelCustomAnimation(target);
        target.DOKill(false);

        if (s_UseCustomAnimator)
        {
            var token = BeginCustomAnimation(target);
            if (TryRunCustom(UiScaleRoutine(target, startScale, targetScale, resolvedDur, token)))
                return true;
        }

        var tween = target.DOScale(targetScale, resolvedDur)
                          .SetEase(Ease.OutCubic)
                          .SetUpdate(UpdateType.Late)
                          .SetRecyclable(true);
        if (target.gameObject != null)
            tween.SetLink(target.gameObject, LinkBehaviour.KillOnDestroy);
        return true;
    }

    private static IEnumerator UiScaleRoutine(Transform target, Vector3 startScale, Vector3 targetScale,
                                              float     durationSec,
                                              int       token)
    {
        var elapsed = 0f;
        while (elapsed < durationSec)
        {
            if (!IsCustomAnimationActive(target, token))
                yield break;
            if (target == null)
                yield break;

            var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, durationSec));
            var p = EaseOutCubic(t);
            target.localScale =  Vector3.LerpUnclamped(startScale, targetScale, p);
            elapsed           += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsCustomAnimationActive(target, token))
            yield break;

        if (target != null)
            target.localScale = targetScale;
        CompleteCustomAnimation(target, token);
    }

    private static IEnumerator UiRectMoveScaleRoutine(RectTransform target,     Vector2 startPos,    Vector2 targetPos,
                                                      Vector3       startScale, Vector3 targetScale, float durationSec,
                                                      float         delaySec,   int     token)
    {
        if (delaySec > 0f)
        {
            var wait = 0f;
            while (wait < delaySec)
            {
                if (!IsCustomAnimationActive(target, token))
                    yield break;
                if (target == null)
                    yield break;
                wait += Mathf.Max(0f, Time.deltaTime);
                yield return null;
            }
        }

        var elapsed = 0f;
        while (elapsed < durationSec)
        {
            if (!IsCustomAnimationActive(target, token))
                yield break;
            if (target == null)
                yield break;

            var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, durationSec));
            var p = EaseOutCubic(t);
            target.anchoredPosition =  Vector2.LerpUnclamped(startPos, targetPos, p);
            target.localScale       =  Vector3.LerpUnclamped(startScale, targetScale, p);
            elapsed                 += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsCustomAnimationActive(target, token))
            yield break;

        if (target != null)
        {
            target.anchoredPosition = targetPos;
            target.localScale       = targetScale;
        }

        CompleteCustomAnimation(target, token);
    }

    private static IEnumerator UiClickBounceRoutine(Transform target, Vector3 baseScale, float punch, float durationSec,
                                                    int       token)
    {
        var elapsed = 0f;
        while (elapsed < durationSec)
        {
            if (!IsCustomAnimationActive(target, token))
                yield break;
            if (target == null)
                yield break;

            var t       = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, durationSec));
            var pulse   = Mathf.Sin(t           * Mathf.PI);
            var damping = 1f - t     * 0.4f;
            var scale   = 1f + punch * Mathf.Max(0f, pulse) * damping;
            target.localScale =  baseScale * scale;
            elapsed           += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsCustomAnimationActive(target, token))
            yield break;

        if (target != null)
            target.localScale = baseScale;
        CompleteCustomAnimation(target, token);
    }

    private static IEnumerator TextScaleFadeRoutine(TMP_Text text, RectTransform rect, Color startColor,
                                                    float    targetScale,
                                                    float    targetAlpha, float durationSec, int token,
                                                    bool     resetOnComplete)
    {
        var endColor   = new Color(startColor.r, startColor.g, startColor.b, targetAlpha);
        var startScale = rect != null ? rect.localScale.x : 1f;
        var elapsed    = 0f;
        while (elapsed < durationSec)
        {
            if (!IsCustomAnimationActive(text, token))
                yield break;
            if (text == null || rect == null)
                yield break;

            var t     = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, durationSec));
            var p     = EaseOutCubic(t);
            var scale = Mathf.LerpUnclamped(startScale, targetScale, p);
            rect.localScale =  new Vector3(scale, scale, 1f);
            text.color      =  Color.LerpUnclamped(startColor, endColor, p);
            elapsed         += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsCustomAnimationActive(text, token))
            yield break;

        if (text != null && rect != null)
        {
            rect.localScale = Vector3.one * targetScale;
            text.color      = endColor;
            if (resetOnComplete)
            {
                rect.localScale = Vector3.one;
                text.color      = startColor;
            }
        }

        CompleteCustomAnimation(text, token);
    }

    private static IEnumerator GraphicColorRoutine(Graphic graphic, Color startColor, Color targetColor,
                                                   float   durationSec,
                                                   int     token)
    {
        var elapsed = 0f;
        while (elapsed < durationSec)
        {
            if (!IsCustomAnimationActive(graphic, token))
                yield break;
            if (graphic == null)
                yield break;

            var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, durationSec));
            var p = EaseOutCubic(t);
            graphic.color =  Color.LerpUnclamped(startColor, targetColor, p);
            elapsed       += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsCustomAnimationActive(graphic, token))
            yield break;

        if (graphic != null)
            graphic.color = targetColor;
        CompleteCustomAnimation(graphic, token);
    }

    private static bool TryRunCustom(IEnumerator routine)
    {
        if (routine == null || CoroutineHost.I == null)
            return false;
        return CoroutineHost.I.Run(routine) != null;
    }

    private static int BeginCustomAnimation(UnityEngine.Object key)
    {
        if (key == null) return -1;
        CleanupDeadCustomAnimationKeys();
        var token = ++s_CustomAnimSerial;
        if (s_CustomAnimSerial == int.MaxValue)
            s_CustomAnimSerial = 1;
        s_CustomAnimTokens[key] = token;
        return token;
    }

    private static bool IsCustomAnimationActive(UnityEngine.Object key, int token)
    {
        if (key == null || token <= 0)
            return false;
        return s_CustomAnimTokens.TryGetValue(key, out var active) && active == token;
    }

    private static void CompleteCustomAnimation(UnityEngine.Object key, int token)
    {
        if (key == null || token <= 0)
            return;
        if (s_CustomAnimTokens.TryGetValue(key, out var active) && active == token)
            s_CustomAnimTokens.Remove(key);
    }

    private static void CancelCustomAnimation(UnityEngine.Object key)
    {
        if (key == null) return;
        s_CustomAnimTokens.Remove(key);
    }

    private static void CleanupDeadCustomAnimationKeys()
    {
        if (s_CustomAnimTokens.Count == 0) return;
        var keys = s_CustomAnimTokens.Keys.ToArray();
        for (var i = 0; i < keys.Length; i++)
            if (keys[i] == null)
                s_CustomAnimTokens.Remove(keys[i]);
    }

    private static float EaseInCubic(float t)
    {
        var c = Mathf.Clamp01(t);
        return c * c * c;
    }

    private static float EaseOutCubic(float t)
    {
        var c = Mathf.Clamp01(t);
        var k = 1f - c;
        return 1f - k * k * k;
    }

    private static float EaseOutSine(float t)
    {
        var c = Mathf.Clamp01(t);
        return Mathf.Sin(c * Mathf.PI * 0.5f);
    }
}
