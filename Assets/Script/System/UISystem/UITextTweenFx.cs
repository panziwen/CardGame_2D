using DG.Tweening;
using TMPro;
using UnityEngine;

public static class UITextTweenFx
{
    public static void Pulse(TMP_Text text, float punch = 0.18f, float duration = 0.22f)
    {
        if (text == null) return;
        var rect = text.rectTransform;
        if (rect == null) return;
        rect.DOKill();
        rect.localScale = Vector3.one;
        rect.DOPunchScale(new Vector3(punch, punch, 0f), duration, 1, 0.2f);
    }

    public static void Flash(TMP_Text text, Color flashColor, float duration = 0.18f)
    {
        if (text == null) return;
        text.DOKill();
        var baseColor = text.color;
        var sequence  = DOTween.Sequence();
        sequence.Append(text.DOColor(flashColor, duration * 0.5f));
        sequence.Append(text.DOColor(baseColor,  duration * 0.5f));
    }
}
