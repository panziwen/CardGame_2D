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
        if (CoroutineHost.I == null)
        {
            Debug.LogError("[UITransition] CoroutineHost is null in FadeIn.");
            return null;
        }

        return CoroutineHost.I.Run(FadeAlpha(0f, 1f, duration));
    }

    // 淡出（黑幕消失）
    [Button]
    public Coroutine FadeOut(AsyncOperation op, float duration = 0.5f)
    {
        _curOP = op;
        if (CoroutineHost.I == null)
        {
            Debug.LogError("[UITransition] CoroutineHost is null in FadeOut.");
            return null;
        }

        return CoroutineHost.I.Run(FadeAlpha(1f, 0f, duration));
    }

    private IEnumerator FadeAlpha(float from, float to, float duration)
    {
        if (blackMask == null)
        {
            // Fallback: if transition mask is missing, continue scene flow directly.
            if (Mathf.Approximately(to, 0f))
            {
                if (_curOP != null) _curOP.allowSceneActivation = true;
                if (_curOP != null)
                    while (!_curOP.isDone)
                        yield return null;

                var flow = ResolveSceneFlow();
                if (flow != null)
                    flow.NotifySceneReady();

                _curOP = null;
            }
            else if (Mathf.Approximately(to, 1f))
            {
                var flow = ResolveSceneFlow();
                if (flow != null && CoroutineHost.I != null)
                    CoroutineHost.I.Run(flow.DoLoad());
            }

            yield break;
        }

        var color   = blackMask.color;
        var elapsed = 0f;

        color.a         = from;
        blackMask.color = color;
        if (!gameObject.activeInHierarchy) gameObject.SetActive(true);

        if (duration <= 0f) duration = 0.01f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            var t = Mathf.Clamp01(elapsed / duration);
            color.a         = Mathf.Lerp(from, to, t);
            blackMask.color = color;
            yield return null;
        }

        color.a         = to;
        blackMask.color = color;

        // 如果完全透明，隐藏黑幕
        if (Mathf.Approximately(to, 0f))
        {
            if (_curOP != null) _curOP.allowSceneActivation = true;

            gameObject.SetActive(false);
            if (_curOP != null)
                while (!_curOP.isDone)
                    yield return null;

            var flow = ResolveSceneFlow();
            if (flow != null)
            {
                flow.NotifySceneReady();
            }
            else
            {
                Debug.LogError("[UITransition] SceneFlow is null when FadeOut completed.");
            }

            _curOP = null;
        }
        else if (Mathf.Approximately(to, 1f))
        {
            var flow = ResolveSceneFlow();
            if (flow != null && CoroutineHost.I != null)
            {
                CoroutineHost.I.Run(flow.DoLoad());
            }
            else
            {
                Debug.LogError("[UITransition] SceneFlow/CoroutineHost is null when FadeIn completed.");
            }
        }
    }

    private SceneFlowController ResolveSceneFlow()
    {
        var managerFlow = GlobalUIManager?.SceneFlow;
        if (managerFlow != null)
            return managerFlow;

        return SceneFlowController.Active;
    }
}
