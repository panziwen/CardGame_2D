using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class AnimationDisplay : BaseSystem
{
    private GameOperation  _gameOperation;
    public  List<CardCell> cardsInHand = new();

    public void Init(GameOperation gameOperation)
    {
        EventListener();
        _gameOperation = gameOperation;
    }

    public void ArrangeCards()
    {
        var count = cardsInHand.Count;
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
            cardRT.DOAnchorPos(Vector2.zero, _gameOperation.CardDuration).SetEase(Ease.OutQuad);
            var b = cardRT.DOLocalRotate(new Vector3(0, 0, angle), _gameOperation.CardDuration)
                          .SetEase(Ease.OutQuad);
            b.onComplete += () => { cardCell.ChangePos(); };
        }
    }

    public void AddCard(CardCell card)
    {
        cardsInHand.Add(card);
        ArrangeCards();
    }


    // 移除卡牌（比如打出时调用）
    public void RemoveCard(CardCell card)
    {
        cardsInHand.Remove(card);
        ArrangeCards();
    }

    // 清空手牌
    public void ClearHand()
    {
        cardsInHand.Clear();
    }

    protected override void EventListener()
    {
    }
}