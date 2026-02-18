using System.Collections;
using UnityEngine;

public class ContinuePanel : BaseUI
{
    public TitleBtn continueButton;
    public TitleBtn exitButton;

    private Coroutine _autoContinueFailSafeCoroutine;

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
        StopAutoContinueFailSafe();

        if (DataStream.I != null && DataStream.I.CanContinueThisGame == false)
        {
            Hide();
            return;
        }

        if (GameOperation.I != null && GameOperation.I.AutoContinueNextRound)
        {
            StartAutoContinueFailSafe();
            return;
        }

        Show();
    }

    private void OnContinueClicked()
    {
        StopAutoContinueFailSafe();
        Hide();
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke();
        GlobalEventCenter.TableReTurn.Invoke();
        GlobalEventCenter.StartGameCardSystemInit.Invoke();
        GlobalEventCenter.BettingSystemNewGameInit.Invoke();
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void OnExitClicked()
    {
        StopAutoContinueFailSafe();
        Hide();
        GlobalEventCenter.DS_BackToWorld.Invoke();
        GlobalUIManager.SceneFlow.LoadScene(AppScene.World);
    }

    private void StartAutoContinueFailSafe()
    {
        StopAutoContinueFailSafe();
        if (CoroutineHost.I == null)
        {
            Show();
            return;
        }

        _autoContinueFailSafeCoroutine = CoroutineHost.I.Run(AutoContinueFailSafeRoutine());
    }

    private void StopAutoContinueFailSafe()
    {
        if (_autoContinueFailSafeCoroutine == null) return;
        if (CoroutineHost.I != null)
            CoroutineHost.I.StopRunning(_autoContinueFailSafeCoroutine);
        _autoContinueFailSafeCoroutine = null;
    }

    private IEnumerator AutoContinueFailSafeRoutine()
    {
        var delay = Mathf.Max(0.8f, (GameOperation.I?.AutoContinueDelay ?? 0f) + 0.8f);
        yield return new WaitForSeconds(delay);
        _autoContinueFailSafeCoroutine = null;

        if (this == null) yield break;
        if (DataStream.I == null) yield break;
        if (DataStream.I.CurrentState != GameState.EndRound) yield break;
        if (!DataStream.I.CanContinueThisGame) yield break;

        Debug.LogWarning("[ContinuePanel] Auto-continue timeout fallback, showing continue buttons.");
        Show();
    }
}
