using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class UITransition : BaseUI
{
    public static UITransition I;

    [Header("UI 元素")] public CanvasGroup fadeGroup;
    public                   Slider      loadingBar;

    private void Awake()
    {
        if (I == null)
        {
            I = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        fadeGroup.alpha = 0;
        loadingBar.gameObject.SetActive(false);
    }

    public static IEnumerator FadeOut(float duration = 1f)
    {
        I.loadingBar.gameObject.SetActive(false);
        yield return I.Fade(0, 1, duration);
    }

    public static IEnumerator FadeIn(float duration = 1f)
    {
        I.loadingBar.gameObject.SetActive(false);
        yield return I.Fade(1, 0, duration);
    }

    public static IEnumerator ShowLoadingProgress(float progress)
    {
        I.loadingBar.gameObject.SetActive(true);
        I.loadingBar.value = progress;
        yield return null;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        var time = 0f;
        fadeGroup.blocksRaycasts = true;
        while (time < duration)
        {
            fadeGroup.alpha =  Mathf.Lerp(from, to, time / duration);
            time            += Time.deltaTime;
            yield return null;
        }

        fadeGroup.alpha          = to;
        fadeGroup.blocksRaycasts = to > 0f;
    }
}