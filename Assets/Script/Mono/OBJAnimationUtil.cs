using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

public static class OBJAnimationUtil
{
    private static          GameOperation                        _gameOperation;
    private static          Dictionary<BelongTo, List<CardCell>> characterCards  = new();
    public static           float                                duration        = 0.5f; // 翻转耗时
    private static readonly HashSet<CardCell>                    s_FlippingCards = new();

    public static void Init(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
    }

    /// <summary>
    /// 单张卡牌翻转动画（保持 XZ 轴锁定）
    /// </summary>
    public static void FlipAni(CardCell card, Action action = null)
    {
        if (card == null || s_FlippingCards.Contains(card)) return;
        s_FlippingCards.Add(card);

        card.transform.DOKill(false);

        var   isFront = card.IsFaceUp;
        float startY  = isFront ? 0f : 180f;
        float endY    = isFront ? 180f : 360f;

        var   baseEuler = card.transform.localEulerAngles;
        float baseX     = baseEuler.x;
        float baseZ     = baseEuler.z;

        Sequence seq = DOTween.Sequence();

        // 前半段：转到 90 度
        seq.Append(card.transform.DOLocalRotate(new Vector3(baseX, startY + 90f, baseZ), duration / 2f)
                       .SetEase(Ease.InQuad)
                       .OnUpdate(() => card.IsFlipping = true));

        // 后半段：转到终点角度
        seq.Append(card.transform.DOLocalRotate(new Vector3(baseX, endY, baseZ), duration / 2f)
                       .SetEase(Ease.OutQuad));

        seq.OnComplete(() =>
        {
            card.transform.localRotation = Quaternion.Euler(baseX, endY % 360, baseZ);
            card.IsFaceUp                = !isFront;
            card.IsFlipping              = false;
            s_FlippingCards.Remove(card);
            action?.Invoke();
        });

        seq.OnKill(() =>
        {
            var e = card.transform.localEulerAngles;
            card.transform.localRotation = Quaternion.Euler(baseX, e.y, baseZ);
            s_FlippingCards.Remove(card);
        });
    }

    /// <summary>
    /// UI 发牌动画：从 from 移动到 to，带有弧度和旋转
    /// </summary>
    public static Tween SendCardUI(CardCell card,                Vector2 from, Vector2 to, Action onArrived = null,
                                   float    moveDuration = 0.5f, float   arcHeight = 60f)
    {
        if (from == Vector2.zero && _gameOperation != null)
        {
            from = _gameOperation.DealStartPos;
        }

        if (card == null || card.box == null) return null;
        var rt = card.box.transform as RectTransform;
        if (rt == null) return null;

        rt.DOKill(false);
        rt.anchoredPosition = from;

        // 计算路径和旋转参数
        var dist      = Vector2.Distance(from, to);
        var dir       = (to - from).normalized;
        var perp      = new Vector2(-dir.y, dir.x);
        var mid       = Vector2.Lerp(from, to, 0.5f) + Vector2.up * arcHeight;
        var overshoot = to                           + dir        * Mathf.Clamp(dist * 0.06f, 8f, 30f);

        float baseZ      = rt.localEulerAngles.z;
        float spinMag    = Mathf.Clamp(dist * 0.15f, 60f, 240f);
        float spinDir    = Mathf.Sign(Vector2.Dot(perp, Vector2.up));
        float spinTarget = baseZ + spinMag * spinDir;

        var seq = DOTween.Sequence();

        // 阶段式位移组合：起手 -> 延伸 -> 回弹
        seq.Append(rt.DOAnchorPos(mid, moveDuration * 0.35f).SetEase(Ease.OutQuad));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, Mathf.LerpAngle(baseZ, spinTarget, 0.6f)), moveDuration * 0.35f)
                   .SetEase(Ease.OutQuad));

        seq.Append(rt.DOAnchorPos(overshoot, moveDuration                     * 0.40f).SetEase(Ease.OutCubic));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, spinTarget), moveDuration * 0.40f).SetEase(Ease.OutCubic));

        seq.Append(rt.DOAnchorPos(to, moveDuration                       * 0.25f).SetEase(Ease.InQuad));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, baseZ), moveDuration * 0.25f).SetEase(Ease.InQuad));

        seq.OnComplete(() =>
        {
            rt.localRotation = Quaternion.Euler(0, 0, baseZ);
            onArrived?.Invoke();
            AddCard(card);
        });

        return seq;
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
        var op         = _gameOperation != null ? _gameOperation : GameOperation.I;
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

            // 设置层级，让中间的牌或者右边的牌在上面
            rt.SetSiblingIndex(i);
        }
    }

    public static void UpAndResetPos(CardCell card)
    {
        if (card == null || card.box == null) return;
        var rt = (RectTransform)card.box.transform;
        rt.DOKill();
        // 向上移动一段距离并摆正
        rt.DOAnchorPos(card.box.posOrigin + new Vector2(0, 30f), 0.2f).SetEase(Ease.OutQuad);
        rt.DOLocalRotate(Vector3.zero, 0.2f).SetEase(Ease.OutQuad);
    }

    public static void ReSetCardInHand(CardCell card)
    {
        if (card == null || card.owner == BelongTo.No) return;
        ArrangeCards(card.owner);
    }
}