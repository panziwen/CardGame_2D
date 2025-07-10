using System.Collections;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

public class UITransition : BaseUI
{
    [Header("黑幕遮罩")] [SerializeField] private Image blackMask;

    private AsyncOperation _curOP;

    // 淡入（黑幕出现）
    [Button]
    public Coroutine FadeIn(float duration = 0.5f)
    {
        if (!gameObject.activeInHierarchy) gameObject.SetActive(true);
        return CoroutineHost.I.Run(FadeAlpha(0f, 1f, duration));
    }

    // 淡出（黑幕消失）
    [Button]
    public Coroutine FadeOut(AsyncOperation op, float duration = 0.5f)
    {
        _curOP = op;
        return CoroutineHost.I.Run(FadeAlpha(1f, 0f, duration));
    }

    private IEnumerator FadeAlpha(float from, float to, float duration)
    {
        if (blackMask == null) yield break;

        Color color   = blackMask.color;
        float elapsed = 0f;

        color.a         = from;
        blackMask.color = color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            color.a         = Mathf.Lerp(from, to, t);
            blackMask.color = color;
            yield return null;
        }

        color.a         = to;
        blackMask.color = color;

        // 如果完全透明，隐藏黑幕
        if (Mathf.Approximately(to, 0f))
        {
            if (_curOP != null)
            {
                _curOP.allowSceneActivation = true;
            }

            gameObject.SetActive(false);
            if (_curOP != null)
            {
                while (!_curOP.isDone)
                    yield return null;
            }

            GlobalUIManager.I.SceneFlow.NotifySceneReady();
            _curOP = null;
        }
        else if (Mathf.Approximately(to, 1f))
        {
            CoroutineHost.I.Run(GlobalUIManager.I.SceneFlow.DoLoad());
        }
    }
}