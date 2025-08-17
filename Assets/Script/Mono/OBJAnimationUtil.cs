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
    // public  List<CardCell>                       cardsInHand    = new();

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


    public static  float duration   = 0.5f;
    private static bool  isFlipping = false;

    public static void FlipAni(CardCell card, Action action = null)
    {
        if (isFlipping) return;
        isFlipping = true;
        var   isFront = card.CardFont.IsFaceUp;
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
                                   card.CardFont.IsFaceUp = isFront;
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
            isFront                      = !isFront;
            isFlipping                   = false;
            action?.Invoke();
        });
    }
}