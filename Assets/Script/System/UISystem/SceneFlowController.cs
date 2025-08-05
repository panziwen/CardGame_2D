using System;
using System.Collections;
using UnityEngine.SceneManagement;
using AsyncOperation = UnityEngine.AsyncOperation;

public class SceneFlowController : BaseSystem
{
    public AppScene CurrentScene { get; private set; }
    public AppScene NextScene    { get; private set; }

    public void Init()
    {
        CurrentScene = AppScene.Title;
        GlobalUIManager.I.transition.FadeOut(null);
    }

    public void LoadScene(AppScene target)
    {
        NextScene = target;
        if (NextScene == CurrentScene) return;
        GlobalUIManager.I.HideAllPanel();
        GlobalUIManager.I.transition.FadeIn();
    }

    // private IEnumerator DoLoad(AppScene target)
    // {
    //     // 1. 淡出
    //     yield return GlobalUIManager.I.TransitionTo(target); // 这里你只依赖接口行为
    //
    //     // 2. 物理加载 Unity 场景（假设场景名和枚举名称一致）
    //     var scene = GetSceneName(target);
    //     if (scene != SceneManager.GetActiveScene().name)
    //     {
    //         var op = SceneManager.LoadSceneAsync(scene);
    //         op.allowSceneActivation = true;
    //         while (!op.isDone)
    //             yield return null;
    //     }
    //
    //     // 3. UI 面板切换
    //     GlobalUIManager.I.ShowOnly(target);
    //
    //     // 4. 更新内部状态
    //     CurrentScene = target;
    //     // 2. 更新状态
    //     CurrentScene = target;
    //
    //     // 3. 通知场景进入
    //     NotifySceneReady(target);
    // }

    public IEnumerator DoLoad()
    {
        var            scene = GetSceneName(NextScene);
        AsyncOperation op    = null;
        if (scene != SceneManager.GetActiveScene().name)
        {
            op                      = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = false;
            // while (!op.isDone)
            //     yield return null;
            while (op.progress < 0.9f)
                yield return null;
        }

        CurrentScene = NextScene;

        // 5. 黑幕遮罩淡出（完全看见新场景！玩家仍然无法操作/界面仍锁定）
        yield return GlobalUIManager.I.transition.FadeOut(op);

        // 6. 场景真正进入&解锁，通知游戏业务/外部
    }

    public void NotifySceneReady()
    {
        // 3. UI 面板切换（通常是让新场景的UI生效）
        GlobalUIManager.I.ShowOnly(CurrentScene);

        // 4. 内部状态更新
        switch (CurrentScene)
        {
            case AppScene.Title:
                GlobalUIManager.I.ShowBG();
                GlobalUIManager.I.titlePanel.OnSceneEnter(this);
                break;
            case AppScene.Start:
                GlobalUIManager.I.HideBG();
                GlobalUIManager.I.startPanel.OnSceneEnter(this);
                break;
            case AppScene.CharacterSelect:
                GlobalUIManager.I.HideBG();
                GlobalUIManager.I.characterSelectPanel.OnSceneEnter(this);
                break;
            case AppScene.Game:
                GlobalUIManager.I.HideBG();
                GlobalUIManager.I.gamePanel.OnSceneEnter(this);
                break;
            case AppScene.Table:
                //TODO 这里需要调整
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
            AppScene.Table           => "Game_Table",
            _                        => throw new ArgumentOutOfRangeException(nameof(target), target, null)
        };

        return str;
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}