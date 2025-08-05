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
            characterBtn.Connect(GameFlow);
            characterBtn.Init(data);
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
            Destroy(o.gameObject);
        }

        AllCharacter.Clear();
    }
}