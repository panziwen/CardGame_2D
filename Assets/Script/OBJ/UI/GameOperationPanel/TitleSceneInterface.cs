using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TitleSceneInterface : BaseUI
{
    [Header("Logo & Blink Settings")] [SerializeField]
    private Image logoImage;

    [SerializeField] private float blinkInterval = 3f; // 每次闪烁间隔
    [SerializeField] private int   blinkCount    = 1;  // 闪烁次数


    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        AudioSystem.Instance.PlayMusic("Audio/BGM/Route/ClockOfFate");
        // 开始闪烁并在结束后切场景
        _coroutine = CoroutineHost.I.Run(BlinkAndLoadNext());
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        CoroutineHost.I.StopRunning(_coroutine);
    }

    private IEnumerator BlinkAndLoadNext()
    {
        logoImage.enabled = true;

        for (var i = 0; i < blinkCount; i++)
        {
            // 淡出
            yield return FadeLogo(0f, 1f, blinkInterval * 0.5f);

            // 淡入
            yield return FadeLogo(1f, 0f, blinkInterval * 0.5f);
        }

        OnSceneExit();
        _flow.LoadScene(AppScene.Start);
    }

    private IEnumerator FadeLogo(float fromAlpha, float toAlpha, float duration)
    {
        var elapsed = 0f;
        var color   = logoImage.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(elapsed / duration);
            color.a         = Mathf.Lerp(fromAlpha, toAlpha, t);
            logoImage.color = color;
            yield return null;
        }

        color.a         = toAlpha;
        logoImage.color = color;
    }
}
