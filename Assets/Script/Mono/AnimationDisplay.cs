using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class AnimationDisplay : BaseSystem
{
    public  List<CardCell> cardsInHand = new List<CardCell>();
    private GameOperation  _gameOperation;

    public void Init(GameOperation gameOperation)
    {
        EventListener();
        _gameOperation = gameOperation;
    }

    public void ArrangeCards()
    {
        int count = cardsInHand.Count;
        if (count == 0) return;

        float angleStep  = (count > 1) ? _gameOperation.maxAngle / (count - 1) : 0f;
        float startAngle = -_gameOperation.maxAngle / 2f;

        for (int i = count - 1; i >= 0; i--)
        {
            float angle = startAngle + i * angleStep;

            RectTransform cardRT   = (RectTransform)cardsInHand[i].box.transform;
            var           cardCell = cardsInHand[i];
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