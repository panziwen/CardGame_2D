using System.Collections;
using UnityEngine.SceneManagement;

public class SceneInterface : BaseSystem
{
    // 简单持有当前场景
    public AppScene CurrentScene { get; private set; }

    /// <summary>
    /// 切换到下一个场景
    /// </summary>
    public void LoadScene(AppScene target)
    {
        // 可以在这里播放黑屏渐隐、Logo 过场等
        GameManager.I.StartCoroutine(DoLoad(target));
    }

    private IEnumerator DoLoad(AppScene target)
    {
        // 播放渐出动画
        yield return UITransition.FadeOut();

        // 真正加载
        string sceneName = target.ToString();
        var op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;
        while (op.progress < 0.9f)
            yield return null;
        yield return UITransition.ShowLoadingProgress(op.progress);
        op.allowSceneActivation = true;
        yield return null; // 等待一帧

        // 播放渐入动画
        yield return UITransition.FadeIn();

        CurrentScene = target;
        // 通知“场景就绪”
        OnSceneReady(target);
    }

    private void OnSceneReady(AppScene scene)
    {
        switch (scene)
        {
            // case AppScene.Title:
            //     TitleSceneInterface.I?.OnReady();
            //     break;
            // case AppScene.Start:
            //     StartSceneInterface.I?.OnReady();
            //     break;
            // case AppScene.CharacterSelect:
            //     CharacterSelectInterface.I?.OnReady();
            //     break;
            // case AppScene.Game:
            //     GameSceneInterface.I?.OnReady();
            //     break;
        }
    }
}