using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class HandCardFanDisplay : Mono
{
    [Header("配置参数")] public float     radius            = 300f; // 扇形半径
    public                  float     maxAngle          = 30f;  // 左右卡牌的最大角度（总共是 maxAngle * 2）
    public                  float     animationDuration = 0.3f;
    public                  Transform handCenter; // 手牌中心点（通常在屏幕底部中间）

    [Header("卡牌列表")] public List<Transform> cardsInHand = new List<Transform>();

    public void ArrangeCards()
    {
        int count = cardsInHand.Count;
        if (count == 0) return;

        float   angleStep = (count > 1) ? maxAngle * 2f / (count - 1) : 0f;
        Vector2 center    = ((RectTransform)handCenter).anchoredPosition;

        for (int i = 0; i < count; i++)
        {
            float angle = -maxAngle + i * angleStep;
            float rad   = angle * Mathf.Deg2Rad;

            RectTransform card = (RectTransform)cardsInHand[i];
            card.SetSiblingIndex(i);

            // 获取卡牌Rect尺寸（假设pivot在0.5, 0 即下中点）
            float cardHeight = card.rect.height;

            // 计算圆弧上的【底边中心点】位置
            Vector2 arcPos    = center + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
            Vector3 targetRot = new Vector3(0, 0, angle);

            // 【关键！！！】往圆心方向“回推”半张高度，底边踩在圆弧上
            Vector2 dirToCenter = (center - arcPos).normalized;
            Vector2 realPos     = arcPos + dirToCenter * (cardHeight * card.pivot.y);

            card.DOAnchorPos(realPos, animationDuration).SetEase(Ease.OutQuad);
            card.DOLocalRotate(targetRot, animationDuration).SetEase(Ease.OutQuad);
        }
    }

    // 移除卡牌（比如打出时调用）
    public void RemoveCard(Transform card)
    {
        cardsInHand.Remove(card);
        ArrangeCards();
    }

    // 清空手牌
    public void ClearHand()
    {
        cardsInHand.Clear();
    }
}