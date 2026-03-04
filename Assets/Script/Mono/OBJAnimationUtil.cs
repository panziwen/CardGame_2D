using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

public static class OBJAnimationUtil
{
    private static readonly Dictionary<BelongTo, List<CardCell>> characterCards = new();
    private static          GameOperation                        _gameOperation;
    public static           float                                duration        = 0.5f; // 翻转耗时
    private static readonly HashSet<CardCell>                    s_FlippingCards = new();

    public static void Configure(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
    }

    /// <summary>
    ///     单张卡牌翻转动画（保持 XZ 轴锁定）
    /// </summary>
    public static void FlipAni(CardCell card, Action action = null)
    {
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

        card.transform.DOKill();
        var originScale = card.transform.localScale;

        var isFront = card.IsFaceUp;
        card.IsFlipping = true;

        var seq = DOTween.Sequence();

        // UI 下使用 X 轴压缩翻面比 3D Y 旋转更自然、更稳定
        seq.Append(card.transform.DOScaleX(0.06f, duration * 0.45f).SetEase(Ease.InSine));

        // 在中点切换正反面，视觉更自然
        seq.AppendCallback(() =>
        {
            card.IsFaceUp = !isFront;
            card.ShowAndHide();
        });

        seq.Append(card.transform.DOScaleX(originScale.x, duration * 0.55f).SetEase(Ease.OutBack));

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
        var dist    = Vector2.Distance(from, target);
        var dir     = dist     > 0.001f ? (target - from).normalized : Vector2.right;
        var arcSign = target.y >= from.y ? 1f : -1f;
        var curve   = Mathf.Max(arcHeight, dist * 0.14f);
        var control = Vector2.Lerp(from, target, 0.5f) + Vector2.up * curve * arcSign;

        var baseZ                                     = 0f;
        var spinMag                                   = Mathf.Clamp(dist * 0.06f, 18f, 70f);
        var spinDir                                   = Mathf.Sign(dir.x);
        if (Mathf.Approximately(spinDir, 0f)) spinDir = 1f;
        var spinTarget                                = baseZ + spinMag * spinDir;

        var progress = 0f;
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
                             var oneMinusT = 1f - t;
                             var pos = oneMinusT * oneMinusT * from        +
                                       2f        * oneMinusT * t * control +
                                       t         * t         * target;
                             rt.anchoredPosition = pos;

                             var easedT = Mathf.SmoothStep(0f, 1f, t);
                             var z      = Mathf.Lerp(spinTarget, 0f, easedT);
                             rt.localRotation = Quaternion.Euler(0f, 0f, z);
                             rt.localScale    = Vector3.one * Mathf.Lerp(0.92f, 1f, easedT);
                         }, 1f, moveDuration)
                         .SetEase(Ease.OutCubic)
                         .SetTarget(rt);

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
        CleanupInvalidCards(owner);
        if (!characterCards.TryGetValue(owner, out cards) || cards.Count == 0) return;

        // 公共牌可能不需要扇形排列，直接使用原本位置即可，这里可以根据需要扩展
        if (owner == BelongTo.Public) return;

        var count      = cards.Count;
        var maxAngle   = _gameOperation != null ? _gameOperation.maxAngle : 60f;
        var duration   = _gameOperation != null ? _gameOperation.CardDuration : 0.3f;
        var angleStep  = count          > 1 ? maxAngle / (count - 1) : 0f;
        var startAngle = -maxAngle / 2f;

        for (var i = 0; i < count; i++)
        {
            var card = cards[i];
            if (!IsValidLayoutCard(card)) continue;

            var rt = card.box.transform as RectTransform;
            if (rt == null) continue;

            var targetZ   = startAngle + i * angleStep;
            var targetPos = card.box.posOrigin;

            rt.DOKill();
            var go = rt.gameObject;
            if (go == null) continue;

            rt.DOAnchorPos(targetPos, duration)
              .SetEase(Ease.OutQuad)
              .SetLink(go, LinkBehaviour.KillOnDestroy);

            rt.DOLocalRotate(new Vector3(0, 0, targetZ), duration)
              .SetEase(Ease.OutQuad)
              .SetLink(go, LinkBehaviour.KillOnDestroy)
              .OnComplete(() =>
               {
                   if (IsValidLayoutCard(card))
                       card.ChangePos();
               });

            rt.DOScale(1f, duration * 0.85f)
              .SetEase(Ease.OutQuad)
              .SetLink(go, LinkBehaviour.KillOnDestroy);

            // 设置层级，让中间的牌或者右边的牌在上面
            rt.SetSiblingIndex(i);
        }
    }

    public static void UpAndResetPos(CardCell card)
    {
        if (!IsValidLayoutCard(card)) return;
        var rt = (RectTransform)card.box.transform;
        rt.DOKill();

        var currentZ                  = rt.localEulerAngles.z;
        if (currentZ > 180f) currentZ -= 360f;
        var targetZ                   = currentZ * 0.65f;

        // 轻抬 + 轻微拉直 + 轻微放大，触摸观感更自然
        var seq = DOTween.Sequence();
        seq.Append(rt.DOAnchorPos(card.box.posOrigin + new Vector2(0, 34f), 0.16f).SetEase(Ease.OutCubic));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, targetZ), 0.16f).SetEase(Ease.OutCubic));
        seq.Join(rt.DOScale(1.05f, 0.16f).SetEase(Ease.OutCubic));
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
}
