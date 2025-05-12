using UnityEngine;

public class BaseUI : Mono, ISceneInterface
{
    public    bool                IsOpen;
    protected Coroutine           _coroutine;
    protected SceneFlowController _flow;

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
        gameObject.SetActive(true);
        _flow = sceneFlowController;
    }

    public virtual void OnSceneExit()
    {
    }
}