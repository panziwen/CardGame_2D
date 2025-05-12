public class BaseUI : Mono, ISceneInterface
{
    public bool IsOpen;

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
    }

    public virtual void OnSceneExit()
    {
    }
}