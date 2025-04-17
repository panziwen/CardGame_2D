public class SceneInterface : BaseUI
{
    public GamePanel gamePanel;

    public void _Init()
    {
        CloseAll();
        gamePanel.Show();
    }

    private void CloseAll()
    {
        gamePanel.Hide();
    }
}