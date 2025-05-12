using System.Collections;

public class SceneFlowController : BaseSystem
{
    public AppScene CurrentScene { get; private set; }

    public void LoadScene(AppScene target)
    {
        GlobalUIManager.I.HideAll();
        CoroutineHost.I.Run(DoLoad(target));
    }

    private IEnumerator DoLoad(AppScene target)
    {
        // 1. 淡出
        yield return GlobalUIManager.I.TransitionTo(target); // 这里你只依赖接口行为

        // 2. 更新状态
        CurrentScene = target;

        // 3. 通知场景进入
        NotifySceneReady(target);
    }

    private void NotifySceneReady(AppScene scene)
    {
        switch (scene)
        {
            case AppScene.Title:
                GlobalUIManager.I.titlePanel.OnSceneEnter(this);
                break;
            case AppScene.Start:
                GlobalUIManager.I.startPanel.OnSceneEnter(this);
                break;
            case AppScene.CharacterSelect:
                GlobalUIManager.I.characterSelectPanel.OnSceneEnter(this);
                break;
            case AppScene.Game:
                GlobalUIManager.I.gamePanel.OnSceneEnter(this);
                break;
        }
    }
}