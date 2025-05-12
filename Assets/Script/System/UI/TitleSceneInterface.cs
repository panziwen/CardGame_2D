using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TitleSceneInterface : BaseUI
{
    [Header("Logo & 闪烁设置")] [SerializeField]
    private Image logoImage;

    [SerializeField] private float blinkInterval = 0.5f; // 每次闪烁间隔
    [SerializeField] private int   blinkCount    = 2;    // 闪烁次数

    private Coroutine           _coroutine;
    private SceneFlowController _flow;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        gameObject.SetActive(true);
        _flow = sceneFlowController;
        // 开始闪烁并在结束后切场景
        _coroutine = CoroutineHost.I.Run(BlinkAndLoadNext());
    }

    public void OnSceneExit()
    {
        CoroutineHost.I.StopRunning(_coroutine);
        gameObject.SetActive(false);
    }

    private IEnumerator BlinkAndLoadNext()
    {
        // 确保 Logo 初始可见
        logoImage.enabled = true;

        for (int i = 0; i < blinkCount; i++)
        {
            // 先隐藏
            yield return new WaitForSeconds(blinkInterval);
            logoImage.enabled = false;

            // 再显示
            yield return new WaitForSeconds(blinkInterval);
            logoImage.enabled = true;
        }

        // 闪烁完毕，异步切到 Start 场景
        _flow.LoadScene(AppScene.Start);
    }
}