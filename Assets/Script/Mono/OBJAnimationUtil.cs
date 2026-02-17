using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

public static class OBJAnimationUtil
{
    private static          Dictionary<BelongTo, List<CardCell>> characterCards  = new();
    public static           float                                duration        = 0.5f; // 翻转耗时
    private static readonly HashSet<CardCell>                    s_FlippingCards = new();

    /// <summary>
    /// 单张卡牌翻转动画（保持 XZ 轴锁定）
    /// </summary>
    public static void FlipAni(CardCell card, Action action = null)
    {
        if (card == null || s_FlippingCards.Contains(card)) return;
        s_FlippingCards.Add(card);

        card.transform.DOKill(false);
        var originScale = card.transform.localScale;

        var isFront = card.IsFaceUp;
        card.IsFlipping = true;

        Sequence seq = DOTween.Sequence();

        // UI 下使用 X 轴压缩翻面比 3D Y 旋转更自然、更稳定
        seq.Append(card.transform.DOScaleX(0.06f, duration * 0.45f).SetEase(Ease.InSine));

        // 在中点切换正反面，视觉更自然
        seq.AppendCallback(() =>
        {
            card.IsFaceUp = !isFront;
            card.ShowAndHide();
        });

        seq.Append(card.transform.DOScaleX(originScale.x, duration * 0.55f).SetEase(Ease.OutBack));

        seq.OnComplete(() =>
        {
            card.transform.localScale = originScale;
            card.IsFlipping              = false;
            s_FlippingCards.Remove(card);
            action?.Invoke();
        });

        seq.OnKill(() =>
        {
            card.transform.localScale = originScale;
            card.IsFlipping = false;
            s_FlippingCards.Remove(card);
        });
    }

    /// <summary>
    /// UI 发牌动画：从 from 移动到 to，带有弧度和旋转
    /// </summary>
    public static Tween SendCardUI(CardCell card,                Vector2 from, Vector2 to, Action onArrived = null,
                                   float    moveDuration = 0.5f, float   arcHeight = 60f)
    {
        if (card == null || card.box == null) return null;
        var rt = card.box.transform as RectTransform;
        if (rt == null) return null;

        if (from == Vector2.zero && GameOperation.I != null)
        {
            from = GameOperation.I.DealStartPos;
        }

        // 目标位优先使用当前槽位坐标；若调用方明确传入 to，则使用 to
        var target = to != Vector2.zero ? to : rt.anchoredPosition;
        card.box.posOrigin = target;

        rt.DOKill(false);
        rt.anchoredPosition = from;
        rt.localScale       = Vector3.one * 0.92f;

        // 计算路径和旋转参数
        var dist = Vector2.Distance(from, target);
        var dir  = dist > 0.001f ? (target - from).normalized : Vector2.right;
        var arcSign = target.y >= from.y ? 1f : -1f;
        var curve   = Mathf.Max(arcHeight, dist * 0.14f);
        var control = Vector2.Lerp(from, target, 0.5f) + Vector2.up * curve * arcSign;

        float baseZ      = 0f;
        float spinMag    = Mathf.Clamp(dist * 0.06f, 18f, 70f);
        float spinDir    = Mathf.Sign(dir.x);
        if (Mathf.Approximately(spinDir, 0f)) spinDir = 1f;
        float spinTarget = baseZ + spinMag * spinDir;

        float progress = 0f;
        var posTween = DOTween.To(() => progress, t =>
            {
                progress = t;
                var oneMinusT = 1f - t;
                var pos = oneMinusT * oneMinusT * from +
                          2f * oneMinusT * t * control +
                          t * t * target;
                rt.anchoredPosition = pos;

                var easedT = Mathf.SmoothStep(0f, 1f, t);
                var z      = Mathf.Lerp(spinTarget, 0f, easedT);
                rt.localRotation = Quaternion.Euler(0f, 0f, z);
                rt.localScale    = Vector3.one * Mathf.Lerp(0.92f, 1f, easedT);
            }, 1f, moveDuration)
            .SetEase(Ease.OutCubic);

        posTween.OnComplete(() =>
        {
            rt.anchoredPosition = target;
            rt.localRotation    = Quaternion.identity;
            rt.localScale       = Vector3.one;
            AddCard(card);
            onArrived?.Invoke();
        });

        return posTween;
    }

    public static void AddCard(CardCell card)
    {
        if (characterCards.ContainsKey(card.owner) == false)
        {
            characterCards.Add(card.owner, new List<CardCell>());
        }

        if (!characterCards[card.owner].Contains(card))
        {
            characterCards[card.owner].Add(card);
        }

        ArrangeCards(card.owner);
    }

    public static void RemoveCard(CardCell card)
    {
        if (characterCards.TryGetValue(card.owner, out var list))
        {
            if (list.Remove(card))
            {
                ArrangeCards(card.owner);
            }
        }
    }

    public static void ClearHand()
    {
        characterCards.Clear();
    }

    private static void ArrangeCards(BelongTo owner)
    {
        if (!characterCards.TryGetValue(owner, out var cards) || cards.Count == 0) return;

        // 公共牌可能不需要扇形排列，直接使用原本位置即可，这里可以根据需要扩展
        if (owner == BelongTo.Public) return;

        var count      = cards.Count;
        var op         = GameOperation.I;
        var maxAngle   = op.maxAngle;
        var duration   = op.CardDuration;
        var angleStep  = count > 1 ? maxAngle / (count - 1) : 0f;
        var startAngle = -maxAngle / 2f;

        for (var i = 0; i < count; i++)
        {
            var card      = cards[i];
            var rt        = (RectTransform)card.box.transform;
            var targetZ   = startAngle + i * angleStep;
            var targetPos = card.box.posOrigin;

            rt.DOKill();
            rt.DOAnchorPos(targetPos, duration).SetEase(Ease.OutQuad);
            rt.DOLocalRotate(new Vector3(0, 0, targetZ), duration).SetEase(Ease.OutQuad)
              .OnComplete(() => { card.ChangePos(); });
            rt.DOScale(1f, duration * 0.85f).SetEase(Ease.OutQuad);

            // 设置层级，让中间的牌或者右边的牌在上面
            rt.SetSiblingIndex(i);
        }
    }

    public static void UpAndResetPos(CardCell card)
    {
        if (card == null || card.box == null) return;
        var rt = (RectTransform)card.box.transform;
        rt.DOKill();

        var currentZ = rt.localEulerAngles.z;
        if (currentZ > 180f) currentZ -= 360f;
        var targetZ = currentZ * 0.65f;

        // 轻抬 + 轻微拉直 + 轻微放大，触摸观感更自然
        var seq = DOTween.Sequence();
        seq.Append(rt.DOAnchorPos(card.box.posOrigin + new Vector2(0, 34f), 0.16f).SetEase(Ease.OutCubic));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, targetZ), 0.16f).SetEase(Ease.OutCubic));
        seq.Join(rt.DOScale(1.05f, 0.16f).SetEase(Ease.OutCubic));
    }

    public static void ReSetCardInHand(CardCell card)
    {
        if (card == null || card.owner == BelongTo.No) return;
        ArrangeCards(card.owner);
    }
}
