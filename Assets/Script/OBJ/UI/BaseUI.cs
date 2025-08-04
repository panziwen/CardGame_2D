using UnityEngine;

public class BaseUI : Mono, ISceneInterface
{
    public    bool                IsOpen;
    protected Coroutine           _coroutine;
    protected SceneFlowController _flow;
    public    GameFlowController  GameFlow        { get; set; }
    protected GlobalUIManager     GlobalUIManager => GlobalUIManager.I;


    public virtual void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        Show();
        _flow    =   sceneFlowController;
        GameFlow ??= GameManager.I.GameController;
    }

    public virtual void OnSceneExit()
    {
        Hide();
    }

    public virtual void Show()
    {
        IsOpen = true;
        gameObject.SetActive(true);
    }

    public virtual void Hide()
    {
        IsOpen = false;
        gameObject.SetActive(false);
    }
}