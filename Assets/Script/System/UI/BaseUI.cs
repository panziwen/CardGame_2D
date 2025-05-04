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

    public virtual void OnSceneEnter()
    {
        throw new System.NotImplementedException();
    }

    public virtual void OnSceneExit()
    {
        throw new System.NotImplementedException();
    }
}