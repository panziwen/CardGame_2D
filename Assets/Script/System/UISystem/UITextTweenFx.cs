using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

public static class UITextTweenFx
{
    private static readonly Dictionary<UnityEngine.Object, int> s_Tokens = new();
    private static readonly List<UnityEngine.Object>            s_DeadKeys = new();
    private static          int                                 s_TokenSerial;
    private static          bool                                s_UseCustomAnimator = true;

    public static void SetCustomAnimatorEnabled(bool enabled)
    {
        s_UseCustomAnimator = enabled;
    }

    public static void Stop(TMP_Text text)
    {
        if (text == null) return;
        OBJAnimationUtil.StopTextScaleFade(text, resetScale: true, resetAlpha: false);
        Cancel(text);
        text.DOKill(false);

        var rect = text.rectTransform;
        if (rect == null) return;
        Cancel(rect);
        rect.DOKill(false);
        rect.localScale = Vector3.one;
    }

    public static void Pulse(TMP_Text text, float punch = 0.18f, float duration = 0.22f)
    {
        if (text == null) return;
        var rect = text.rectTransform;
        if (rect == null) return;

        var resolvedDuration = Mathf.Max(0.01f, duration);
        var resolvedPunch    = Mathf.Max(0f, punch);

        Stop(text);
        if (s_UseCustomAnimator && TryRunCustom(PulseRoutine(rect, resolvedPunch, resolvedDuration, BeginToken(rect))))
            return;

        rect.localScale = Vector3.one;
        var tween = rect.DOPunchScale(new Vector3(resolvedPunch, resolvedPunch, 0f), resolvedDuration, 1, 0.2f)
                        .SetUpdate(UpdateType.Late)
                        .SetRecyclable(true);
        if (text.gameObject != null)
            tween.SetLink(text.gameObject, LinkBehaviour.KillOnDestroy);
    }

    public static void Flash(TMP_Text text, Color flashColor, float duration = 0.18f)
    {
        if (text == null) return;
        var resolvedDuration = Mathf.Max(0.01f, duration);
        var baseColor        = text.color;

        Cancel(text);
        text.DOKill(false);

        if (s_UseCustomAnimator &&
            TryRunCustom(FlashRoutine(text, baseColor, flashColor, resolvedDuration, BeginToken(text))))
            return;

        var sequence = DOTween.Sequence()
                              .SetUpdate(UpdateType.Late)
                              .SetRecyclable(true);
        sequence.Append(text.DOColor(flashColor, resolvedDuration * 0.5f));
        sequence.Append(text.DOColor(baseColor,  resolvedDuration * 0.5f));
        if (text.gameObject != null)
            sequence.SetLink(text.gameObject, LinkBehaviour.KillOnDestroy);
    }

    public static void ColorTo(TMP_Text text, Color targetColor, float duration = 0.12f)
    {
        if (text == null) return;
        var resolvedDuration = Mathf.Max(0.01f, duration);
        var startColor       = text.color;

        Cancel(text);
        text.DOKill(false);

        if (s_UseCustomAnimator &&
            TryRunCustom(ColorToRoutine(text, startColor, targetColor, resolvedDuration, BeginToken(text))))
            return;

        var tween = text.DOColor(targetColor, resolvedDuration)
                        .SetEase(Ease.OutQuad)
                        .SetUpdate(UpdateType.Late)
                        .SetRecyclable(true);
        if (text.gameObject != null)
            tween.SetLink(text.gameObject, LinkBehaviour.KillOnDestroy);
    }

    public static void ScaleFadeOut(TMP_Text text, float fromScale = 1.06f, float toScale = 0.92f, float duration = 0.14f)
    {
        if (text == null) return;
        if (OBJAnimationUtil.PlayTextScaleFade(text, fromScale, toScale, 1f, 0f, duration))
            return;
    }

    private static IEnumerator PulseRoutine(RectTransform rect, float punch, float duration, int token)
    {
        rect.localScale = Vector3.one;
        var elapsed = 0f;
        while (elapsed < duration)
        {
            if (!IsTokenActive(rect, token))
                yield break;
            if (rect == null)
                yield break;

            var t       = Mathf.Clamp01(elapsed / duration);
            var pulse   = Mathf.Sin(t * Mathf.PI);
            var damping = 1f - t * 0.35f;
            var scale   = 1f + punch * Mathf.Max(0f, pulse) * damping;
            rect.localScale = new Vector3(scale, scale, 1f);
            elapsed += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsTokenActive(rect, token))
            yield break;

        if (rect != null)
            rect.localScale = Vector3.one;
        Complete(rect, token);
    }

    private static IEnumerator FlashRoutine(TMP_Text text, Color baseColor, Color flashColor, float duration, int token)
    {
        var halfDuration = duration * 0.5f;
        var elapsed      = 0f;
        while (elapsed < duration)
        {
            if (!IsTokenActive(text, token))
                yield break;
            if (text == null)
                yield break;

            if (elapsed < halfDuration)
            {
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, halfDuration));
                text.color = Color.LerpUnclamped(baseColor, flashColor, EaseOutCubic(t));
            }
            else
            {
                var t = Mathf.Clamp01((elapsed - halfDuration) / Mathf.Max(0.001f, halfDuration));
                text.color = Color.LerpUnclamped(flashColor, baseColor, EaseInOutSine(t));
            }

            elapsed += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsTokenActive(text, token))
            yield break;

        if (text != null)
            text.color = baseColor;
        Complete(text, token);
    }

    private static IEnumerator ColorToRoutine(TMP_Text text, Color startColor, Color targetColor, float duration, int token)
    {
        var elapsed = 0f;
        while (elapsed < duration)
        {
            if (!IsTokenActive(text, token))
                yield break;
            if (text == null)
                yield break;

            var t = Mathf.Clamp01(elapsed / duration);
            text.color = Color.LerpUnclamped(startColor, targetColor, EaseOutCubic(t));
            elapsed += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsTokenActive(text, token))
            yield break;

        if (text != null)
            text.color = targetColor;
        Complete(text, token);
    }

    private static bool TryRunCustom(IEnumerator routine)
    {
        if (routine == null || CoroutineHost.I == null)
            return false;
        return CoroutineHost.I.Run(routine) != null;
    }

    private static int BeginToken(UnityEngine.Object key)
    {
        if (key == null) return -1;
        CleanupDeadKeys();
        var token = ++s_TokenSerial;
        if (s_TokenSerial == int.MaxValue)
            s_TokenSerial = 1;
        s_Tokens[key] = token;
        return token;
    }

    private static bool IsTokenActive(UnityEngine.Object key, int token)
    {
        if (key == null || token <= 0)
            return false;
        return s_Tokens.TryGetValue(key, out var active) && active == token;
    }

    private static void Complete(UnityEngine.Object key, int token)
    {
        if (key == null || token <= 0)
            return;
        if (s_Tokens.TryGetValue(key, out var active) && active == token)
            s_Tokens.Remove(key);
    }

    private static void Cancel(UnityEngine.Object key)
    {
        if (key == null) return;
        s_Tokens.Remove(key);
    }

    private static void CleanupDeadKeys()
    {
        if (s_Tokens.Count == 0) return;
        s_DeadKeys.Clear();
        foreach (var key in s_Tokens.Keys)
            if (key == null)
                s_DeadKeys.Add(key);

        for (var i = 0; i < s_DeadKeys.Count; i++)
            s_Tokens.Remove(s_DeadKeys[i]);
        s_DeadKeys.Clear();
    }

    private static float EaseOutCubic(float t)
    {
        var c = Mathf.Clamp01(t);
        var k = 1f - c;
        return 1f - k * k * k;
    }

    private static float EaseInOutSine(float t)
    {
        var c = Mathf.Clamp01(t);
        return 0.5f - 0.5f * Mathf.Cos(c * Mathf.PI);
    }
}
