using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

public class AnimationDisplay : BaseSystem
{
    private GameOperation                        _gameOperation;
    private Dictionary<BelongTo, List<CardCell>> characterCards = new();
    // public  List<CardCell>                       cardsInHand    = new();

    public void Init(GameOperation gameOperation)
    {
        EventListener();
        _gameOperation = gameOperation;
    }

    private void ArrangeCards()
    {
        //node 原版
        // foreach (var o in characterCards)
        // {
        //     var point = Vector2.zero;
        //     if (o.Key == BelongTo.Player)
        //     {
        //         point = Vector2.zero;
        //     }
        //     else if (o.Key == BelongTo.Npc)
        //     {
        //         point = Vector2.zero;
        //     }
        //     if (o.Value == null || o.Value.Count == 0) return;
        //     var cardsInHand = o.Value;
        //     var count       = cardsInHand.Count;
        //     if (count == 0) return;
        //     var angleStep  = count > 1 ? _gameOperation.maxAngle / (count - 1) : 0f;
        //     var startAngle = -_gameOperation.maxAngle / 2f;
        //     for (var i = count - 1; i >= 0; i--)
        //     {
        //         var angle = startAngle + i * angleStep;
        //         var cardRT   = (RectTransform)cardsInHand[i].box.transform;
        //         var cardCell = cardsInHand[i];
        //         cardRT.pivot = new Vector2(0.5f, 0f); // 底部中心
        //         // 最左的牌 siblingIndex = 0，最右的 siblingIndex = count-1
        //         cardRT.SetSiblingIndex(count - i);
        //         // 堆叠展开：层级和顺序一致，弧形分布
        //         cardRT.DOAnchorPos(point, _gameOperation.CardDuration).SetEase(Ease.OutQuad);
        //         var b = cardRT.DOLocalRotate(new Vector3(0, 0, angle), _gameOperation.CardDuration)
        //                       .SetEase(Ease.OutQuad);
        //         b.onComplete += () => { cardCell.ChangePos(); };
        //     }
        // }


        const float Y = 160; // 卡牌展开基准高度，按实际UI布局调整

        foreach (var o in characterCards)
        {
            Vector2 point = Vector2.zero;
            // if (o.Key == BelongTo.Player)
            // {
            //     // 底部中心
            //     point = new Vector2(0, -Y);
            // }
            // else if (o.Key == BelongTo.Npc)
            // {
            //     // 顶部中心
            //     point = new Vector2(0, Y);
            // }

            if (o.Value == null || o.Value.Count == 0) continue;
            var cardsInHand = o.Value;
            var count       = cardsInHand.Count;
            if (count == 0) continue;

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

    public void AddCard(CardCell card, BelongTo belong)
    {
        if (characterCards.ContainsKey(belong) == false)
        {
            characterCards.Add(belong, new List<CardCell>());
        }

        characterCards[belong].Add(card);

        ArrangeCards();
    }


    // 移除卡牌（比如打出时调用）
    public void RemoveCard(CardCell card)
    {
        foreach (var o in characterCards.Where(o => o.Value.Contains(card)))
        {
            o.Value.Remove(card);
        }

        ArrangeCards();
    }

    // 清空手牌
    public void ClearHand()
    {
        characterCards.Clear();
    }

    protected override void EventListener()
    {
    }
}