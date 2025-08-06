public class GameSceneInterface : BaseUI
{
    private int _totalOperation;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        GameFlow.StartGame();
    }
}