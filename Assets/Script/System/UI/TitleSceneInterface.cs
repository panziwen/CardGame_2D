using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TitleSceneInterface : BaseUI
{
    [Header("Logo & 闪烁设置")] [SerializeField]
    private Image logoImage;

    [SerializeField] private float blinkInterval = 0.5f; // 每次闪烁间隔
    [SerializeField] private int   blinkCount    = 2;    // 闪烁次数

    private SceneFlowController _sceneFlow;

    /// <summary>
    /// 由 SceneFlowController 调用，进入 Title 面板时触发
    /// </summary>
    // public void OnSceneEnter(SceneFlowController sceneFlow)
    // {
    //     gameObject.SetActive(true);
    //     _sceneFlow = sceneFlow;
    //     // 开始闪烁并在结束后切场景
    //     StartCoroutine(BlinkAndLoadNext());
    // }

    /// <summary>
    /// 由 SceneFlowController 调用，切出 Title 面板前触发
    /// </summary>
    public void OnSceneExit()
    {
        StopAllCoroutines();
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
        _sceneFlow.LoadScene(AppScene.Start);
    }
}