using UnityEngine;

public class BaseUI : MonoBase, ISceneInterface
{
    public           bool                IsOpen;
    private readonly EventCenter         _localEventCenter = new();
    protected        Coroutine           _coroutine;
    protected        SceneFlowController _flow;
    protected        GlobalUIManager     GlobalUIManager => GlobalUIManager.I;

    protected EventCenter GlobalEventCenter
    {
        get
        {
            if (DataStream.TryGetExisting(out var ds) && ds?.EventCenter != null)
                return ds.EventCenter;
            return _localEventCenter;
        }
    }

    public GameFlow GameFlow { get; set; }


    public virtual void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        Show();
        _flow    =   sceneFlowController;
        GameFlow ??= GameManager.I.Game;
    }

    public virtual void OnSceneExit()
    {
        Hide();
    }

    public virtual void Show()
    {
        IsOpen = true;
        gameObject.SetActive(true);
        transform.ApplyTransToChildren(true);
    }

    public virtual void Hide()
    {
        IsOpen = false;
        gameObject.SetActive(false);
    }
}
