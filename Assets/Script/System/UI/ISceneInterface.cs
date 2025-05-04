public interface ISceneInterface
{
    void OnSceneEnter(); // 场景进入后调用（SceneFlowController 控制）
    void OnSceneExit(); // 场景离开时清理（可选）
}