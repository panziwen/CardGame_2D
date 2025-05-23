using UnityEngine;
using UnityEngine.UI;

public class CharacterSelectInterface : BaseUI
{
    [SerializeField] private BaseBtn Character1;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        Character1.self.onClick.AddListener(EnterGame);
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