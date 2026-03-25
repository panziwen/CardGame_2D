using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public class SceneFlowController : BaseSystem
{
    public static SceneFlowController Active { get; private set; }

    public AppScene CurrentScene  { get; private set; }
    public AppScene NextScene     { get; private set; }
    public AppScene PreviousScene { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Active = null;
    }

    public void Init()
    {
        Active = this;
        var ui = ResolveGlobalUIManager();
        if (ui != null)
            ui.SceneFlow = this;

        CurrentScene  = ResolveCurrentSceneByLoadedScene();
        NextScene     = CurrentScene;
        PreviousScene = CurrentScene;

        var transition = ui?.transition;
        if (transition != null)
            transition.FadeOut(null);
        else
            NotifySceneReady();
    }

    public void LoadScene(AppScene target)
    {
        Active = this;
        var ui = ResolveGlobalUIManager();
        if (ui != null)
            ui.SceneFlow = this;

        NextScene = target;
        if (NextScene == CurrentScene) return;

        ui?.HideAllPanel();

        var transition = ui?.transition;
        if (transition != null)
        {
            transition.FadeIn();
            return;
        }

        // Fallback: this scene doesn't bind transition UI.
        if (CoroutineHost.I != null)
            CoroutineHost.I.Run(DoLoad());
        else
            Debug.LogError("[SceneFlow] CoroutineHost is null, cannot load scene.");
    }

    public IEnumerator DoLoad()
    {
        var fromScene = CurrentScene;
        var scene     = GetSceneName(NextScene);
        if (NextScene == AppScene.World)
        {
            var worldUi = ResolveGlobalUIManager();
            worldUi?.gamePanel_NotInGame?.RefreshProgress();
        }

        if (scene != SceneManager.GetActiveScene().name)
        {
            BeforeLoadScene();

            var op = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = false;

            while (op.progress < 0.9f)
                yield return null;

            op.allowSceneActivation = true;

            while (!op.isDone)
                yield return null;

            // Wait one frame so new scene UI has a chance to initialize.
            yield return null;
        }

        PreviousScene = fromScene;
        CurrentScene  = NextScene;

        var ui         = ResolveGlobalUIManager();
        var transition = ui?.transition;
        if (transition != null)
            yield return transition.FadeOut(null);
        else
            NotifySceneReady();
    }

    public void NotifySceneReady()
    {
        var ui = ResolveGlobalUIManager();
        if (ui == null)
        {
            _  = GameManager.I;
            ui = ResolveGlobalUIManager();
        }

        if (ui == null)
        {
            Debug.LogError("[SceneFlow] GlobalUIManager is null in NotifySceneReady.");
            return;
        }

        ui.SceneFlow ??= this;
        ui.ShowOnly(CurrentScene);

        switch (CurrentScene)
        {
            case AppScene.Title:
                ui.ShowBG();
                if (ui.titlePanel == null)
                    Debug.LogError("[SceneFlow] TitleSceneInterface is missing in current scene.");
                ui.titlePanel?.OnSceneEnter(this);
                break;
            case AppScene.Start:
                ui.HideBG();
                if (ui.startPanel == null)
                    Debug.LogError("[SceneFlow] StartSceneInterface is missing in current scene.");
                ui.startPanel?.OnSceneEnter(this);
                break;
            case AppScene.CharacterSelect:
                ui.ShowBG();
                if (ui.characterSelectPanel == null)
                    Debug.LogError("[SceneFlow] CharacterSelectInterface is missing in current scene.");
                ui.characterSelectPanel?.OnSceneEnter(this);
                if (ui.gamePanel_NotInGame == null)
                    Debug.LogError("[SceneFlow] GameSceneInterfaceNotInGame is missing in current scene.");
                ui.gamePanel_NotInGame?.OnSceneEnter(this);
                break;
            case AppScene.Game:
                ui.HideBG();
                if (ui.gamePanel_InGame == null)
                    Debug.LogError("[SceneFlow] GameSceneInterfaceInGame is missing in current scene.");
                ui.gamePanel_InGame?.OnSceneEnter(this);
                ui.continuePanel?.OnSceneEnter(this);
                break;
            case AppScene.World:
                ui.HideBG();
                if (ui.npcTablePanel == null)
                    Debug.LogError("[SceneFlow] TableSceneInterface is missing in current scene.");
                ui.npcTablePanel?.OnSceneEnter(this);
                ui.gamePanel_NotInGame?.OnSceneEnter(this);
                break;
            case AppScene.MetaUnlock:
                ui.HideBG();
                if (ui.gamePanel_NotInGame == null)
                    Debug.LogError("[SceneFlow] GameSceneInterfaceNotInGame is missing in current scene.");
                ui.gamePanel_NotInGame?.OnSceneEnter(this);
                break;
        }
    }

    private string GetSceneName(AppScene target)
    {
        return target switch
        {
            AppScene.Title           => "Game_Title",
            AppScene.Start           => "Game_Start",
            AppScene.CharacterSelect => "Game_CharacterSelect",
            AppScene.Game            => "Game_Game",
            AppScene.World           => "Game_Table",
            AppScene.MetaUnlock      => "Game_MetaUnlock",
            _                        => throw new ArgumentOutOfRangeException(nameof(target), target, null)
        };
    }

    private static AppScene ResolveCurrentSceneByLoadedScene()
    {
        var sceneName = SceneManager.GetActiveScene().name;
        return sceneName switch
        {
            "Game_Title"           => AppScene.Title,
            "Game_Start"           => AppScene.Start,
            "Game_CharacterSelect" => AppScene.CharacterSelect,
            "Game_Game"            => AppScene.Game,
            "Game_Table"           => AppScene.World,
            "Game_MetaUnlock"      => AppScene.MetaUnlock,
            _                      => AppScene.Title
        };
    }

    protected virtual void BeforeLoadScene()
    {
    }

    protected override void EventListener()
    {
        // Scene flow currently doesn't use EventCenter callbacks.
    }

    private GlobalUIManager ResolveGlobalUIManager()
    {
        var ui = Object.FindFirstObjectByType<GlobalUIManager>(FindObjectsInactive.Include);
        if (ui == null) return null;

        if (ui.SceneFlow == null)
            ui.SceneFlow = this;

        if (ui.allGameUseDataSet == null                &&
            GameManager.TryGetExisting(out var manager) &&
            manager                   != null           &&
            manager.allGameUseDataSet != null)
            ui.allGameUseDataSet = manager.allGameUseDataSet;

        if (ui.gameOperation == null                                &&
            GameManager.TryGetExisting(out var managerForOperation) &&
            managerForOperation               != null               &&
            managerForOperation.gameOperation != null)
            ui.gameOperation = managerForOperation.gameOperation;

        return ui;
    }
}
