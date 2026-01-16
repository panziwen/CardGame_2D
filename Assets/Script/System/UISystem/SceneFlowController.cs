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
        GlobalUIManager.transition.FadeOut(null);
    }

    public void LoadScene(AppScene target)
    {
        NextScene = target;
        if (NextScene == CurrentScene) return;
        GlobalUIManager.HideAllPanel();
        GlobalUIManager.transition.FadeIn();
    }

    // ... existing code ...
    public IEnumerator DoLoad()
    {
        var            scene = GetSceneName(NextScene);
        AsyncOperation op    = null;

        if (scene != SceneManager.GetActiveScene().name)
        {
            BeforeLoadScene();

            op                      = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = false;

            // 先把资源加载到 90%（等待“可激活”状态）
            while (op.progress < 0.9f)
                yield return null;

            // 关键：现在才允许真正切场景
            op.allowSceneActivation = true;

            // 等待场景真正激活完成
            while (!op.isDone)
                yield return null;

            // 可选：等一帧，让新场景里的 Awake/Start/UI 初始化更稳
            yield return null;
        }

        CurrentScene = NextScene;

        // 新场景已激活完成后，再做 UI/业务切换更合理

        // 最后黑幕淡出：此时“完全看见新场景”
        yield return GlobalUIManager.transition.FadeOut(null);

        // 6. 场景真正进入&解锁，通知游戏业务/外部
    }
// ... existing code ...

    public void NotifySceneReady()
    {
        // 3. UI 面板切换（通常是让新场景的UI生效）
        GlobalUIManager.ShowOnly(CurrentScene);

        // 4. 内部状态更新
        switch (CurrentScene)
        {
            case AppScene.Title:
                GlobalUIManager.ShowBG();
                GlobalUIManager.titlePanel.OnSceneEnter(this);
                break;
            case AppScene.Start:
                GlobalUIManager.HideBG();
                GlobalUIManager.startPanel.OnSceneEnter(this);
                break;
            case AppScene.CharacterSelect:
                GlobalUIManager.ShowBG();
                GlobalUIManager.characterSelectPanel.OnSceneEnter(this);
                break;
            case AppScene.Game:
                GlobalUIManager.HideBG();
                GlobalUIManager.gamePanel_InGame.OnSceneEnter(this);
                GlobalUIManager.continuePanel.OnSceneEnter(this);
                break;
            case AppScene.Table:
                GlobalUIManager.HideBG();
                GlobalUIManager.npcTablePanel.OnSceneEnter(this);
                GlobalUIManager.gamePanel_NotInGame.OnSceneEnter(this);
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

    protected virtual void BeforeLoadScene()
    {
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}