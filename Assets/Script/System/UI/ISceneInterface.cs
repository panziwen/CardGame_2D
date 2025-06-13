public interface ISceneInterface
{
    public GameFlowController GameFlow { get; set; }

    /// <summary>
    ///     场景进入时由 SceneFlowController 调用
    /// </summary>
    void OnSceneEnter(SceneFlowController sceneFlowController);

    /// <summary>
    ///     场景退出时（可选）由 SceneFlowController 调用
    /// </summary>
    void OnSceneExit();
}