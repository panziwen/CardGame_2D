public class BaseUI : Mono, IMainHandler
{
    private GameManager _gm;
    protected SceneInterface _sceneInterface;
    public bool IsOpen;

    public GameManager GM
    {
        get
        {
            if (_gm == null)
            {
                _gm = GameManager.I;
            }

            return _gm;
        }
        set => _gm = value;
    }

    public SceneInterface SceneInterface
    {
        get { return _sceneInterface ??= GM.SceneInterface; }
        set => _sceneInterface = value;
    }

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
}