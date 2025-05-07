public interface ISceneInterface
{
    /// <summary>
    /// 场景进入时由 SceneFlowController 调用
    /// </summary>
    /// <param name="sceneFlow">流程控制器引用</param>
    void OnSceneEnter(SceneFlowController sceneFlow);

    /// <summary>
    /// 场景退出时（可选）由 SceneFlowController 调用
    /// </summary>
    void OnSceneExit();
}