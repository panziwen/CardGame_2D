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
        if (characterCards.ContainsKey(card.parent) == false)
        {
            characterCards.Add(card.parent, new List<CardCell>());
        }

        characterCards[card.parent].Add(card);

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
        seq.OnKill(() => { s_FlippingCards.Remove(card); });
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

    // 在“帮标处附近”新增：将牌从一个指定位置飞到另一个指定位置（UI/RectTransform 版本，常用于手牌UI）
    // from/to 为锚点坐标（anchoredPosition），arcHeight 控制抛物线高度
    public static Tween SendCardUI(CardCell card,            Vector2 from, Vector2 to, float moveDuration = 0.5f,
                                   float    arcHeight = 60f, Ease    ease = Ease.OutCubic, Action onArrived = null)
    {
        if (card == null || card.box == null) return null;
        var rt = card.box.transform as RectTransform;
        if (rt == null) return null;

        // 终止该UI对象上已有tween，避免叠加
        rt.DOKill(false);

        // 设置起点
        rt.anchoredPosition = from;

        // 计算中点（向上抬高 arcHeight）
        var mid = Vector2.Lerp(from, to, 0.5f) + Vector2.up * arcHeight;

        // 基于“摩擦减速”的分段动画 + 轻微抖动与回弹
        // 1) from -> mid（快速提速）
        // 2) mid -> to + overshoot（减速并略微超出）
        // 3) 回弹到 to（快速贴合）
        // 期间叠加小幅旋转抖动与侧向摆动，且振幅衰减
        var   dir     = (to - from).normalized;
        float dist    = Vector2.Distance(from, to);
        float overMag = Mathf.Clamp(dist * 0.06f, 8f, 30f); // 超冲幅度
        float wobbleZ = Mathf.Clamp(dist * 0.02f, 2f, 10f); // 旋转抖动角度
        var   perp    = new Vector2(-dir.y, dir.x);         // 垂直方向用于侧向抖动

        var seq = DOTween.Sequence();

        // 快速起步：更强的“甩出”感
        seq.Append(rt.DOAnchorPos(mid, moveDuration * 0.35f).SetEase(Ease.OutQuad));

        // 减速并略超出
        var overshoot = to + dir * overMag;
        seq.Append(rt.DOAnchorPos(overshoot, moveDuration * 0.4f).SetEase(Ease.OutCubic));

        // 回弹贴合：模拟摩擦末端吸附
        seq.Append(rt.DOAnchorPos(to, moveDuration * 0.25f).SetEase(Ease.InQuad));

        // 旋转抖动（Z轴轻微摆动，振幅逐渐收敛）
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, wobbleZ), moveDuration * 0.25f)
                   .SetEase(Ease.OutCubic).SetLoops(2, LoopType.Yoyo));
        seq.Join(rt.DOLocalRotate(new Vector3(0, 0, wobbleZ * 0.4f), moveDuration * 0.2f)
                   .SetDelay(moveDuration * 0.25f).SetEase(Ease.OutCubic).SetLoops(2, LoopType.Yoyo));

        // 侧向小抖动（沿垂直方向微摆，且快速衰减）
        float sway1 = Mathf.Clamp(dist * 0.03f, 6f, 18f);
        float sway2 = sway1 * 0.4f;
        seq.Join(rt.DOAnchorPos(to + perp * sway1, moveDuration * 0.18f)
                   .SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));
        seq.Join(rt.DOAnchorPos(to + perp * sway2, moveDuration * 0.12f)
                   .SetDelay(moveDuration * 0.24f).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));

        seq.OnComplete(() => { onArrived?.Invoke(); });
        return seq;
    }

    public static Tween SendCardWorld(CardCell card,             Vector3 from, Vector3 to, float moveDuration = 0.5f,
                                      float    jumpPower = 0.5f, Ease    ease = Ease.OutCubic, Action onArrived = null)
    {
        if (card == null) return null;

        var tr = card.transform;
        if (tr == null) return null;

        // 终止该物体上已有tween
        tr.DOKill(false);

        // 设置起点（世界坐标）
        tr.position = from;

        // 主运动：DOJump 提供弧线飞行
        var tw = tr.DOJump(to, jumpPower, 1, moveDuration).SetEase(ease);

        // 模拟“空气阻力 + 摩擦减速”的末端抖动与回弹
        var   dir     = (to - from).normalized;
        float dist    = Vector3.Distance(from, to);
        float overMag = Mathf.Clamp(dist * 0.06f, 0.05f, 0.5f);
        float wobbleZ = Mathf.Clamp(dist * 0.02f, 2f,    10f);
        var   perp    = Vector3.Cross(dir, Vector3.forward).normalized; // 近似屏幕法线下的垂直

        // 在主跳跃进行时叠加轻微旋转抖动
        tw.OnUpdate(() =>
        {
            // 旋转抖动（Z轴）
            // 注意：这里不使用 SetLoops 叠加，采用瞬时小幅摆动以避免与主Jump冲突
            float t     = DOTween.timeScale > 0 ? (Time.deltaTime * 60f) : 0f;
            float angle = Mathf.Sin(Time.time * 25f) * wobbleZ * 0.5f * Mathf.Clamp01(t);
            tr.localRotation = Quaternion.Euler(0, 0, angle);
        });

        // 末端回弹序列（与主跳跃串联）
        var endSeq = DOTween.Sequence();
        endSeq.AppendInterval(moveDuration * 0.98f);
        endSeq.Append(tr.DOMove(to + dir * overMag, moveDuration * 0.1f).SetEase(Ease.OutQuad));
        endSeq.Append(tr.DOMove(to,                 moveDuration * 0.08f).SetEase(Ease.InQuad));

        // 侧向摆动衰减
        float sway1 = Mathf.Clamp(dist * 0.03f, 0.05f, 0.4f);
        float sway2 = sway1 * 0.4f;
        endSeq.Join(tr.DOMove(to + perp * sway1, moveDuration * 0.08f).SetEase(Ease.OutQuad)
                      .SetLoops(2, LoopType.Yoyo));
        endSeq.Join(tr.DOMove(to + perp * sway2, moveDuration * 0.06f).SetDelay(moveDuration * 0.08f)
                      .SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));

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

        // 通过两段 localMove 模拟抛物线
        var midLocal = Vector3.Lerp(fromLocal, toLocal, 0.5f) + Vector3.up * arcHeight;

        // 同样加入摩擦减速 + 抖动回弹
        var   dir     = (toLocal - fromLocal).normalized;
        float dist    = Vector3.Distance(fromLocal, toLocal);
        float overMag = Mathf.Clamp(dist * 0.06f, 0.02f, 0.4f);
        float wobbleZ = Mathf.Clamp(dist * 0.02f, 2f,    10f);
        var   perp    = new Vector3(-dir.y, dir.x, 0f); // 本地空间的垂直方向

        var seq = DOTween.Sequence();
        // 快速起步
        seq.Append(tr.DOLocalMove(midLocal, moveDuration * 0.35f).SetEase(Ease.OutQuad));
        // 减速并略超出
        var overLocal = toLocal + dir * overMag;
        seq.Append(tr.DOLocalMove(overLocal, moveDuration * 0.4f).SetEase(Ease.OutCubic));
        // 回弹贴合
        seq.Append(tr.DOLocalMove(toLocal, moveDuration * 0.25f).SetEase(Ease.InQuad));

        // 旋转抖动（Z）
        seq.Join(tr.DOLocalRotate(new Vector3(0, 0, wobbleZ), moveDuration * 0.25f)
                   .SetEase(Ease.OutCubic).SetLoops(2, LoopType.Yoyo));
        seq.Join(tr.DOLocalRotate(new Vector3(0, 0, wobbleZ * 0.4f), moveDuration * 0.2f)
                   .SetDelay(moveDuration * 0.25f).SetEase(Ease.OutCubic).SetLoops(2, LoopType.Yoyo));

        // 侧向摆动衰减
        float sway1 = Mathf.Clamp(dist * 0.03f, 0.02f, 0.3f);
        float sway2 = sway1 * 0.4f;
        seq.Join(tr.DOLocalMove(toLocal + perp * sway1, moveDuration * 0.18f).SetEase(Ease.OutQuad)
                   .SetLoops(2, LoopType.Yoyo));
        seq.Join(tr.DOLocalMove(toLocal + perp * sway2, moveDuration * 0.12f).SetDelay(moveDuration * 0.24f)
                   .SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));

        seq.OnComplete(() =>
        {
            tr.localPosition = toLocal;
            tr.localRotation = Quaternion.identity;
            onArrived?.Invoke();
        });
        return seq;
    }
}