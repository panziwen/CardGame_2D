using System;
using System.Collections;
using UnityEngine.SceneManagement;

public class SceneFlowController : BaseSystem
{
    /// <summary>
    /// 当前场景
    /// </summary>
    public AppScene CurrentScene { get; private set; }

    /// <summary>
    /// 切换到目标场景（带过渡动效）
    /// </summary>
    public void LoadScene(AppScene target)
    {
        // 启动切换协程
        GameManager.I.StartCoroutine(DoLoad(target));
    }

    private IEnumerator DoLoad(AppScene target)
    {
        // 1. 播放淡出动画
        yield return UITransition.FadeOut();

        // 2. 切换场景或面板
        // 如果你是用物理场景：
        //   var op = SceneManager.LoadSceneAsync(target.ToString());
        //   op.allowSceneActivation = true;
        //   while (!op.isDone) yield return null;
        // 如果你是单 Canvas 多 Panel：
        GlobalUIManager.I.ShowOnly(target);

        // 3. 播放淡入动画
        yield return UITransition.FadeIn();

        // 4. 更新状态并通知对应 SceneInterface
        CurrentScene = target;
        NotifySceneReady(target);
    }

    /// <summary>
    /// 切换完成后调用对应场景的初始化接口
    /// </summary>
    private void NotifySceneReady(AppScene scene)
    {
        switch (scene)
        {
            case AppScene.Title:
                // TitleSceneInterface.I.OnSceneEnter();
                break;
            case AppScene.Start:
                // StartSceneInterface.I.OnSceneEnter();
                break;
            case AppScene.CharacterSelect:
                // CharacterSelectInterface.I.OnSceneEnter();
                break;
            case AppScene.Game:
                // GameSceneInterface.I.OnSceneEnter();
                break;
        }
    }
}