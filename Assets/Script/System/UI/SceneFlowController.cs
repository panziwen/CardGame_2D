using System;
using System.Collections;
using UnityEngine.SceneManagement;

public class SceneFlowController : BaseSystem
{
    public void Init()
    {
    }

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

        // 2. 物理加载 Unity 场景（假设场景名和枚举名称一致）
        var scene = GetSceneName(target);
        if (scene != SceneManager.GetActiveScene().name)
        {
            var op = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = true;
            while (!op.isDone)
                yield return null;
        }

        // 3. UI 面板切换
        GlobalUIManager.I.ShowOnly(target);

        // 4. 更新内部状态
        CurrentScene = target;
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

    private string GetSceneName(AppScene target)
    {
        var str = target switch
        {
            AppScene.Title           => "Game_Title",
            AppScene.Start           => "Game_Start",
            AppScene.CharacterSelect => "Game_CharacterSelect",
            AppScene.Game            => "Game_Game",
            _                        => throw new ArgumentOutOfRangeException(nameof(target), target, null)
        };

        return str;
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}