using UnityEngine;
using UnityEngine.UI;

public class CharacterSelectInterface : BaseUI
{
    [SerializeField] private BaseBtn Character1;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        Character1.self.onClick.AddListener(EnterGame);


        //node 测试用
        Character1.self.onClick.Invoke();
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        Character1.self.onClick.RemoveListener(EnterGame);
    }

    private void EnterGame()
    {
        GameFlow.CreateCharacter();
        _flow.LoadScene(AppScene.Game);
    }
}