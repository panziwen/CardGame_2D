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

    public static void RemoveCard(CardCell card)
    {
        foreach (var o in characterCards.Where(o => o.Value.Contains(card)))
        {
            o.Value.Remove(card);
        }

        ArrangeCards();
    }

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

    private static void Join2DSwayOnly(Sequence seq, RectTransform rt, MotionParams2D p, float moveDuration, Vector2 to)
    {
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

        // 计算“发牌中的旋转”参数（全程与位移同步进行）
        float baseZ      = rt.localEulerAngles.z;
        float spinMag    = Mathf.Clamp(p.dist * 0.15f, 60f, 240f);      // 按距离调整旋转幅度
        float spinDir    = Mathf.Sign(Vector2.Dot(p.perp, Vector2.up)); // 根据移动法线决定顺/逆时针
        float spinTarget = baseZ + spinMag * spinDir;

        var seq = DOTween.Sequence();

        // 段1：位移+旋转（起手甩出，角度达到约60%）
        seq.Append(rt.DOAnchorPos(mid, moveDuration * 0.35f).SetEase(Ease.OutQuad));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, Mathf.LerpAngle(baseZ, spinTarget, 0.6f)), moveDuration * 0.35f)
                   .SetEase(Ease.OutQuad));

        // 段2：位移+旋转（持续甩出，角度到达峰值）
        seq.Append(rt.DOAnchorPos(overshoot, moveDuration * 0.40f).SetEase(Ease.OutCubic));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, spinTarget), moveDuration * 0.40f)
                   .SetEase(Ease.OutCubic));

        // 段3：位移+旋转（回正并到位，有轻微“吸附感”）
        seq.Append(rt.DOAnchorPos(to, moveDuration * 0.25f).SetEase(Ease.InQuad));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, baseZ), moveDuration * 0.25f)
                   .SetEase(Ease.InQuad));

        // 叠加侧向摆动（不额外叠加旋转抖动，避免与主旋转冲突）
        Join2DSwayOnly(seq, rt, p, moveDuration, to);

        seq.OnComplete(() =>
        {
            // 归一，确保终态稳定
            rt.localRotation = Quaternion.Euler(0, 0, baseZ);
            onArrived?.Invoke();
        });
        return seq;
    }

    public static Tween RotateZ(CardCell card,                float  zAngle, float duration = 0.3f, bool local = true,
                                Ease     ease = Ease.OutQuad, Action onComplete = null)
    {
        if (card == null) return null;

        // 目标欧拉角（仅修改Z，其余沿用当前角度）
        Vector3 endEuler = local
                               ? new Vector3(card.transform.localEulerAngles.x, card.transform.localEulerAngles.y,
                                             zAngle)
                               : new Vector3(card.transform.eulerAngles.x, card.transform.eulerAngles.y, zAngle);

        Tween t = local
                      ? card.transform.DOLocalRotate(endEuler, duration).SetEase(ease)
                      : card.transform.DORotate(endEuler, duration).SetEase(ease);

        if (onComplete != null) t.OnComplete(() => onComplete());
        return t;
    }

    // 纯移动：非UI，世界空间从from到to，不包含任何旋转/抖动/回弹
    public static Tween MoveCard(CardCell card,                Vector2 from, Vector2 to, Action onArrived = null,
                                 float    moveDuration = 0.5f, float   unusedArcHeight = 0f, Ease ease = Ease.OutQuad)
    {
        if (card == null || card.box == null) return null;
        var tr = card.transform;
        if (tr == null) return null;

        tr.DOKill(false);

        // 起点：如果传入from不是(0,0)，则将物体放到该起点；否则使用当前世界位置为起点
        if (from != Vector2.zero)
        {
            tr.position = new Vector3(from.x, from.y, tr.position.z);
        }

        // 终点（保持当前z）
        Vector3 to3 = new Vector3(to.x, to.y, tr.position.z);

        var tween = tr.DOMove(to3, moveDuration).SetEase(ease);
        if (onArrived != null) tween.OnComplete(() => onArrived());
        return tween;
    }
}