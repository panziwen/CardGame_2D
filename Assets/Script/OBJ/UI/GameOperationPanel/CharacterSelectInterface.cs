using System.Collections.Generic;
using UnityEngine;

public class CharacterSelectInterface : BaseUI
{
    [SerializeField] private List<CharacterSelectBtn> AllCharacter = new();

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        AllCharacter.Clear();
        var allPlayer = DBTool.AllUnlockedPlayerData;
        if (allPlayer.Count <= 0) return;
        foreach (var data in allPlayer)
        {
            if (data == null) continue;
            var characterBtn =
                Instantiate(GlobalUIManager.allGameUseDataSet.CharacterSelectBase, transform, true);
            characterBtn.Init(data);
            characterBtn.AddListener(EnterGame);
            if (AllCharacter.Contains(characterBtn) == false)
            {
                AllCharacter.Add(characterBtn);
            }
        }
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        foreach (var o in AllCharacter)
        {
            o.RemoveAddListener();
        }

        AllCharacter.Clear();
    }

    private void EnterGame()
    {
        //todo  这里优先级高
        var playerBoard = GameFlow.CreateCharacter();
        GlobalUIManager.I.SetCharacter(playerBoard);
        _flow.LoadScene(AppScene.Game);
    }
}