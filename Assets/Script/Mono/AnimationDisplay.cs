using System.Collections;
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

    private void ArrangeCards(bool onlyPlayer = false)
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

    public void AddCard(CardCell card)
    {
        if (characterCards.ContainsKey(card.parent) == false)
        {
            characterCards.Add(card.parent, new List<CardCell>());
        }

        characterCards[card.parent].Add(card);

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

    public void UpAndResetPos(CardCell card)
    {
        if (characterCards.Values.Any(o => o.Contains(card)))
        {
            Debug.Log("卡牌上升并且摆正");
            return;
        }
    }

    public void ReSetCardInHand(CardCell card)
    {
        if (characterCards.Values.Any(o => o.Contains(card)))
        {
            Debug.Log("卡牌回到手中并且以扇形展开");
            return;
        }
    }

    protected override void EventListener()
    {
    }

    public  float duration   = 0.5f;
    private bool  isFront    = true;
    private bool  isFlipping = false;

    public void Flip(CardCell card)
    {
        FlipCoroutine(card);
    }

    private void FlipCoroutine(CardCell card)
    {
        isFlipping = true;
        float time  = 0;
        float start = 0;
        float end   = 180;
        // 判断当前面
        if (!isFront)
        {
            start = 180;
            end   = 360;
        }

        while (time < duration)
        {
            time += Time.deltaTime;
            float y = Mathf.Lerp(start, end, time / duration);
            // 曲线可以微调Mathf.Lerp为Slerp、EaseInOut等来更立体
            card.transform.localRotation = Quaternion.Euler(0, y, 0);

            // 在90度左右切换面
            if (isFront && y > 90)
            {
                // card.front.SetActive(false);
                // back.SetActive(true);
                // isFront = false;
                Debug.Log(1);
            }
            else if (!isFront && y > 270)
            {
                // back.SetActive(false);
                // front.SetActive(true);
                // isFront = true;
                Debug.Log(2);
            }
        }

        // 归正
        card.transform.localRotation = Quaternion.Euler(0, end % 360, 0);
        isFlipping                   = false;
    }
}