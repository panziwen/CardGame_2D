using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

public static class OBJAnimationUtil
{
    private static GameOperation                        _gameOperation;
    private static Dictionary<BelongTo, List<CardCell>> characterCards = new();
    public static  float                                duration       = 0.5f;
    private static bool                                 isFlipping     = false;
    private static Queue<CardCell>                      _queue         = new();

    public static void Init(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
    }

    private static void ArrangeCards(bool onlyPlayer = false)
    {
        if (onlyPlayer)
        {
            var data = characterCards[BelongTo.Player];
            if (data != null)
            {
                DisPlay(data);
                return;
            }
        }

        foreach (var o in characterCards)
        {
            DisPlay(o.Value);
        }

        return;

        void DisPlay(List<CardCell> o)
        {
            Vector2 point = Vector2.zero;
            if (o == null || o.Count == 0) return;
            var cardsInHand = o;
            var count       = cardsInHand.Count;
            if (count == 0) return;
            var angleStep  = count > 1 ? _gameOperation.maxAngle / (count - 1) : 0f;
            var startAngle = -_gameOperation.maxAngle / 2f;
            for (var i = count - 1; i >= 0; i--)
            {
                var angle = startAngle + i * angleStep;

                var cardRT   = (RectTransform)cardsInHand[i].box.transform;
                var cardCell = cardsInHand[i];
                cardRT.pivot = new Vector2(0.5f, 0f); // 底部中心

                // 最左的牌 siblingIndex = 0，最右的 siblingIndex = count-1
                cardRT.SetSiblingIndex(count - i);

                // 堆叠展开：层级和顺序一致，弧形分布
                cardRT.DOAnchorPos(point, _gameOperation.CardDuration).SetEase(Ease.OutQuad);
                var b = cardRT.DOLocalRotate(new Vector3(0, 0, angle), _gameOperation.CardDuration)
                              .SetEase(Ease.OutQuad);
                b.onComplete += () => { cardCell.ChangePos(); };
            }
        }
    }

    public static void AddCard(CardCell card)
    {
        if (characterCards.ContainsKey(card.owner) == false)
        {
            characterCards.Add(card.owner, new List<CardCell>());
        }

        characterCards[card.owner].Add(card);

        ArrangeCards();
    }

    // 移除卡牌（比如打出时调用）
    public static void RemoveCard(CardCell card)
    {
        foreach (var o in characterCards.Where(o => o.Value.Contains(card)))
        {
            o.Value.Remove(card);
        }

        ArrangeCards();
    }

    // 清空手牌
    public static void ClearHand()
    {
        characterCards.Clear();
    }

    public static void UpAndResetPos(CardCell card)
    {
        if (characterCards.Values.Any(o => o.Contains(card)))
        {
            Debug.Log("卡牌上升并且摆正");
            return;
        }
    }

    public static void ReSetCardInHand(CardCell card)
    {
        if (characterCards.Values.Any(o => o.Contains(card)))
        {
            Debug.Log("卡牌回到手中并且以扇形展开");
            return;
        }
    }


    // private static bool  isFlipping = false;
    private static readonly HashSet<CardCell> s_FlippingCards = new HashSet<CardCell>();

    public static void FlipAniForce(CardCell card, bool _isFront, Action action = null)
    {
        if (card == null) return;
        if (s_FlippingCards.Contains(card)) return; // 同一张牌防重入
        s_FlippingCards.Add(card);

        // 终止这张牌上可能存在的翻转/旋转 tween，避免叠加
        card.transform.DOKill(false);

        var   isFront = _isFront;
        float startY  = isFront ? 180f : 360f;
        float endY    = isFront ? 0f : 180f;

        Sequence seq = DOTween.Sequence();
        seq.Append(
                   card.transform.DOLocalRotate(
                                                new Vector3(0, startY + 90f, 0), duration / 2f
                                               ).SetEase(Ease.InQuad)
                  );
        seq.Append(
                   card.transform.DOLocalRotate(
                                                new Vector3(0, endY, 0), duration / 2f
                                               ).SetEase(Ease.OutQuad)
                  );
        seq.OnComplete(() =>
        {
            card.transform.localRotation = Quaternion.Euler(0, endY % 360, 0);
            card.IsFaceUp                = !isFront;
            s_FlippingCards.Remove(card);
            action?.Invoke();
        });
        seq.OnKill(() =>
        {
            // 确保被提前Kill时也能释放锁
            s_FlippingCards.Remove(card);
        });
    }
// ... existing code ...

    public static void FlipAni(CardCell card, Action action = null)
    {
        if (card == null) return;
        if (s_FlippingCards.Contains(card)) return; // 同一张牌防重入
        s_FlippingCards.Add(card);

        // 终止这张牌上可能存在的翻转/旋转 tween，避免叠加
        card.transform.DOKill(false);

        var   isFront = card.IsFaceUp;
        float startY  = isFront ? 0f : 180f;
        float endY    = isFront ? 180f : 360f;

        // 锁定初始的 X/Z 欧拉角，整个翻转过程中保持不变，确保“Z轴不旋转”
        var   baseEuler = card.transform.localEulerAngles;
        float baseX     = baseEuler.x;
        float baseZ     = baseEuler.z;

        Sequence seq = DOTween.Sequence();
        // 前半段：仅改变Y轴，保持XZ
        seq.Append(
                   card.transform.DOLocalRotate(
                                                new Vector3(baseX, startY + 90f, baseZ), duration / 2f
                                               ).SetEase(Ease.InQuad)
                       .OnUpdate(() =>
                       {
                           // 强制锁定XZ，避免层级/插值导致Z偏移
                           var e = card.transform.localEulerAngles;
                           card.transform.localRotation = Quaternion.Euler(baseX, e.y, baseZ);
                       })
                  );
        // 后半段：仅改变Y轴，保持XZ
        seq.Append(
                   card.transform.DOLocalRotate(
                                                new Vector3(baseX, endY, baseZ), duration / 2f
                                               ).SetEase(Ease.OutQuad)
                       .OnUpdate(() =>
                       {
                           var e = card.transform.localEulerAngles;
                           card.transform.localRotation = Quaternion.Euler(baseX, e.y, baseZ);
                       })
                  );
        seq.OnComplete(() =>
        {
            card.transform.localRotation = Quaternion.Euler(baseX, endY % 360, baseZ);
            card.IsFaceUp                = !isFront;
            s_FlippingCards.Remove(card);
            action?.Invoke();
        });
        seq.OnKill(() =>
        {
            // 提前Kill也要恢复XZ锁定，避免中途中断留下异常Z
            var e = card.transform.localEulerAngles;
            card.transform.localRotation = Quaternion.Euler(baseX, e.y, baseZ);
            s_FlippingCards.Remove(card);
        });
    }

// ... existing code ...
    public static void FlipAniInLine(CardCell card, Action action = null)
    {
        if (isFlipping)
        {
            if (!_queue.Contains(card) && card != null)
            {
                _queue.Enqueue(card);
            }

            return;
        }

        isFlipping = true;
        var   isFront = card.IsFaceUp;
        float startY  = isFront ? 0f : 180f;
        float endY    = isFront ? 180f : 360f;

        Sequence seq = DOTween.Sequence();
        // 前半段：0°->90°
        seq.Append(
                   card.transform.DOLocalRotate(
                                                new Vector3(0, startY + 90f, 0), duration / 2f
                                               ).SetEase(Ease.InQuad)
                       .OnUpdate(() =>
                       {
                           switch (isFront)
                           {
                               // 保证只切换一次正反面
                               case true when card.transform.localEulerAngles.y  >= 90f:
                               case false when card.transform.localEulerAngles.y >= 270f:
                                   break;
                           }
                       })
                  );
        // 后半段：90°->180°
        seq.Append(
                   card.transform.DOLocalRotate(
                                                new Vector3(0, endY, 0), duration / 2f
                                               ).SetEase(Ease.OutQuad)
                  );
        seq.OnComplete(() =>
        {
            card.transform.localRotation = Quaternion.Euler(0, endY % 360, 0);
            card.IsFaceUp                = !isFront;
            isFlipping                   = false;
            action?.Invoke();
            if (_queue.Count <= 0) return;
            var newCard = _queue.Dequeue();
            if (newCard == null || newCard == card) return;
            FlipAniInLine(newCard, newCard.ShowAndHide);
        });
    }

    private struct MotionParams2D
    {
        public Vector2 dir;
        public Vector2 perp;
        public float   dist;
        public float   overMag;
        public float   wobbleZ;
        public float   sway1;
        public float   sway2;
    }

    private static MotionParams2D Build2DParams(Vector2 from, Vector2 to)
    {
        var dir  = (to - from).sqrMagnitude > 0.0001f ? (to - from).normalized : Vector2.right;
        var dist = Vector2.Distance(from, to);
        var perp = new Vector2(-dir.y, dir.x);

        return new MotionParams2D
        {
            dir     = dir,
            perp    = perp,
            dist    = dist,
            overMag = Mathf.Clamp(dist * 0.06f, 8f, 30f),
            wobbleZ = Mathf.Clamp(dist * 0.02f, 2f, 10f),
            sway1   = Mathf.Clamp(dist * 0.03f, 6f, 18f),
            sway2   = Mathf.Clamp(dist * 0.03f, 6f, 18f) * 0.4f
        };
    }

    private static void Join2DWobble(Sequence seq, RectTransform rt, MotionParams2D p, float moveDuration, Vector2 to)
    {
        // 旋转抖动（Z轴，振幅逐步衰减）
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, p.wobbleZ), moveDuration * 0.25f)
                   .SetEase(Ease.OutCubic).SetLoops(2, LoopType.Yoyo));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, p.wobbleZ * 0.4f), moveDuration * 0.2f)
                   .SetDelay(moveDuration * 0.25f).SetEase(Ease.OutCubic).SetLoops(2, LoopType.Yoyo));

        // 侧向摆动（沿垂直方向微摆，快速衰减）
        seq.Join(rt.DOAnchorPos(to + p.perp * p.sway1, moveDuration * 0.18f)
                   .SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));
        seq.Join(rt.DOAnchorPos(to + p.perp * p.sway2, moveDuration * 0.12f)
                   .SetDelay(moveDuration * 0.24f).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));
    }

    public static Tween SendCardUI(CardCell card,                Vector2 from, Vector2 to, Action onArrived = null,
                                   float    moveDuration = 0.5f, float   arcHeight = 60f, Ease ease = Ease.OutCubic)
    {
        if (from == Vector2.zero)
        {
            from = _gameOperation.DealStartPos;
        }

        if (card == null || card.box == null) return null;
        var rt = card.box.transform as RectTransform;
        if (rt == null) return null;

        rt.DOKill(false);
        rt.anchoredPosition = from;

        // 抛物线中点
        var mid = Vector2.Lerp(from, to, 0.5f) + Vector2.up * arcHeight;
        var p   = Build2DParams(from, to);

        // from -> mid（快速起步），mid -> overshoot（减速超冲），overshoot -> to（回弹贴合）
        var overshoot = to + p.dir * p.overMag;
        var seq       = DOTween.Sequence();
        seq.Append(rt.DOAnchorPos(mid,       moveDuration * 0.35f).SetEase(Ease.OutQuad));
        seq.Append(rt.DOAnchorPos(overshoot, moveDuration * 0.40f).SetEase(Ease.OutCubic));
        seq.Append(rt.DOAnchorPos(to,        moveDuration * 0.25f).SetEase(Ease.InQuad));

        // 叠加 2D 抖动/摆动
        Join2DWobble(seq, rt, p, moveDuration, to);

        seq.OnComplete(() => { onArrived?.Invoke(); });
        return seq;
    }

    #region 暂时隐藏

    private struct MotionParams3D
    {
        public Vector3 dir;
        public Vector3 perp;
        public float   dist;
        public float   overMag;
        public float   wobbleZ;
        public float   sway1;
        public float   sway2;
    }

    private static void Join3DEndWobble(Sequence seq, Transform tr, MotionParams3D p, float moveDuration, Vector3 to)
    {
        // 末端超冲与回弹（与侧向摆动叠加）
        seq.Append(tr.DOMove(to + p.dir * p.overMag, moveDuration * 0.10f).SetEase(Ease.OutQuad));
        seq.Append(tr.DOMove(to,                     moveDuration * 0.08f).SetEase(Ease.InQuad));

        // 侧向摆动衰减
        seq.Join(tr.DOMove(to + p.perp * p.sway1, moveDuration * 0.08f).SetEase(Ease.OutQuad)
                   .SetLoops(2, LoopType.Yoyo));
        seq.Join(tr.DOMove(to + p.perp * p.sway2, moveDuration * 0.06f).SetDelay(moveDuration * 0.08f)
                   .SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));
    }

    private static MotionParams3D Build3DParams(Vector3 from, Vector3 to)
    {
        var dir  = (to - from).sqrMagnitude > 0.0001f ? (to - from).normalized : Vector3.right;
        var dist = Vector3.Distance(from, to);
        // 以屏幕法线近似（Z朝外）求垂直向，避免与主方向共线
        var perp = Vector3.Cross(dir, Vector3.forward).sqrMagnitude > 0.0001f
                       ? Vector3.Cross(dir, Vector3.forward).normalized
                       : Vector3.up;

        return new MotionParams3D
        {
            dir     = dir,
            perp    = perp,
            dist    = dist,
            overMag = Mathf.Clamp(dist * 0.06f, 0.05f, 0.5f),
            wobbleZ = Mathf.Clamp(dist * 0.02f, 2f,    10f),
            sway1   = Mathf.Clamp(dist * 0.03f, 0.05f, 0.4f),
            sway2   = Mathf.Clamp(dist * 0.03f, 0.05f, 0.4f) * 0.4f
        };
    }

    public static Tween SendCardWorld(CardCell card,             Vector3 from, Vector3 to, float moveDuration = 0.5f,
                                      float    jumpPower = 0.5f, Ease    ease = Ease.OutCubic, Action onArrived = null)
    {
        if (card == null) return null;

        var tr = card.transform;
        if (tr == null) return null;

        tr.DOKill(false);
        tr.position = from;

        var p  = Build3DParams(from, to);
        var tw = tr.DOJump(to, jumpPower, 1, moveDuration).SetEase(ease);

        // 在主跳跃过程中做轻微旋转抖动（Z轴），避免与位移冲突
        tw.OnUpdate(() =>
        {
            // 以正弦节奏产生小幅摆动；不固定 timeScale 时按帧做轻量扰动
            float angle = Mathf.Sin(Time.time * 25f) * p.wobbleZ * 0.5f;
            tr.localRotation = Quaternion.Euler(0, 0, angle);
        });

        // 收尾回弹/侧摆（与主跳跃串联，确保时序）
        var endSeq = DOTween.Sequence();
        endSeq.AppendInterval(moveDuration * 0.98f);
        Join3DEndWobble(endSeq, tr, p, moveDuration, to);
        endSeq.OnComplete(() =>
        {
            tr.position      = to;
            tr.localRotation = Quaternion.identity;
            onArrived?.Invoke();
        });

        return endSeq;
    }

    public static Tween SendCardLocal(CardCell card, Vector3 fromLocal, Vector3 toLocal, float moveDuration = 0.5f,
                                      float    arcHeight = 0.5f, Ease ease = Ease.OutCubic, Action onArrived = null)
    {
        if (card == null) return null;
        var tr = card.transform;
        if (tr == null) return null;

        tr.DOKill(false);
        tr.localPosition = fromLocal;

        // 抛物线中点（本地）
        var midLocal = Vector3.Lerp(fromLocal, toLocal, 0.5f) + Vector3.up * arcHeight;
        var p        = Build3DParams(fromLocal, toLocal);

        // 本地分段运动：起步 -> 超冲 -> 回弹
        var overLocal = toLocal + p.dir * p.overMag;
        var seq       = DOTween.Sequence();
        seq.Append(tr.DOLocalMove(midLocal,  moveDuration * 0.35f).SetEase(Ease.OutQuad));
        seq.Append(tr.DOLocalMove(overLocal, moveDuration * 0.40f).SetEase(Ease.OutCubic));
        seq.Append(tr.DOLocalMove(toLocal,   moveDuration * 0.25f).SetEase(Ease.InQuad));

        // 旋转抖动（Z轴）
        seq.Join(tr.DOLocalRotate(new Vector3(0, 0, p.wobbleZ), moveDuration * 0.25f)
                   .SetEase(Ease.OutCubic).SetLoops(2, LoopType.Yoyo));
        seq.Join(tr.DOLocalRotate(new Vector3(0, 0, p.wobbleZ * 0.4f), moveDuration * 0.2f)
                   .SetDelay(moveDuration * 0.25f).SetEase(Ease.OutCubic).SetLoops(2, LoopType.Yoyo));

        // 侧向摆动衰减（本地）
        seq.Join(tr.DOLocalMove(toLocal + p.perp * p.sway1, moveDuration * 0.18f).SetEase(Ease.OutQuad)
                   .SetLoops(2, LoopType.Yoyo));
        seq.Join(tr.DOLocalMove(toLocal + p.perp * p.sway2, moveDuration * 0.12f).SetDelay(moveDuration * 0.24f)
                   .SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));

        seq.OnComplete(() =>
        {
            tr.localPosition = toLocal;
            tr.localRotation = Quaternion.identity;
            onArrived?.Invoke();
        });
        return seq;
    }

    #endregion
}