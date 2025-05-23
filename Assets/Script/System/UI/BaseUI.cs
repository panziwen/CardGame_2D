using UnityEngine;

public class BaseUI : Mono, ISceneInterface
{
    public    bool                IsOpen;
    protected Coroutine           _coroutine;
    protected SceneFlowController _flow;
    public    GameFlowController  GameFlow { get; set; }

    public void Show()
    {
        IsOpen = true;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        IsOpen = false;
        gameObject.SetActive(false);
    }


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
}