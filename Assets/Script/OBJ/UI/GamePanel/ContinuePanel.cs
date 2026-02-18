using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class ContinuePanel : BaseUI
{
    public TitleBtn continueButton;
    public TitleBtn exitButton;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        if (continueButton != null)
        {
            continueButton.self.onClick.RemoveListener(OnContinueClicked);
            continueButton.self.onClick.AddListener(OnContinueClicked);
        }

        if (exitButton != null)
        {
            exitButton.self.onClick.RemoveListener(OnExitClicked);
            exitButton.self.onClick.AddListener(OnExitClicked);
        }

        GlobalEventCenter.GameFlowEndRound.RemoveListener(OnGameFlowEndRound);
        GlobalEventCenter.GameFlowEndRound.AddListener(OnGameFlowEndRound);
        Hide();
    }

    private void OnGameFlowEndRound()
    {
        if (GameOperation.I != null && GameOperation.I.AutoContinueNextRound)
            return;
        Show();
    }

    private void OnContinueClicked()
    {
        Hide();
        // 恢复并开始下一局：重置存档、重置角色、重新发牌并重置下注系统
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke();
        GlobalEventCenter.TableReTurn.Invoke();
        GlobalEventCenter.StartGameCardSystemInit.Invoke();
        GlobalEventCenter.BettingSystemNewGameInit.Invoke();
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void OnExitClicked()
    {
        Hide();
        GlobalEventCenter.DS_BackToWorld.Invoke();
        GlobalUIManager.SceneFlow.LoadScene(AppScene.World);
    }
}
