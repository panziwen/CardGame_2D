using System.Collections.Generic;
using UnityEngine;

public class CharacterSelectInterface : BaseUI
{
    [SerializeField] private List<CharacterSelectBtn> AllCharacter = new();

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        CleanupButtons();

        var dataSet = GlobalUIManager?.allGameUseDataSet;
        if (dataSet == null && GameManager.TryGetExisting(out var manager) && manager != null)
            dataSet = manager.allGameUseDataSet;
        if (dataSet == null || dataSet.CharacterSelectBase == null)
        {
            Debug.LogError("[CharacterSelectInterface] Missing AllGameUseDataSet or CharacterSelectBase prefab.");
            return;
        }

        if (GlobalUIManager != null && GlobalUIManager.allGameUseDataSet == null)
            GlobalUIManager.allGameUseDataSet = dataSet;

        var allPlayer = DBTool.AllUnlockedPlayerData;
        if (allPlayer == null || allPlayer.Count <= 0)
        {
            Debug.LogWarning("[CharacterSelectInterface] No unlocked player character data.");
            return;
        }

        if (GlobalUIManager != null)
            GlobalUIManager.gamePanel_NotInGame.preBattleLoadoutPanelRoot.gameObject.SetActive(false);
        foreach (var data in allPlayer)
        {
            if (data == null) continue;
            var characterBtn = Instantiate(dataSet.CharacterSelectBase, transform, false);
            if (characterBtn == null) continue;
            characterBtn.Connect(GameFlow);
            characterBtn.Init(data);
            characterBtn.transform.localPosition = new Vector3(0, -170, 0);
            if (!AllCharacter.Contains(characterBtn))
                AllCharacter.Add(characterBtn);
        }
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        CleanupButtons();
    }

    private void CleanupButtons()
    {
        foreach (var o in AllCharacter)
        {
            if (o == null) continue;
            o.RemoveAddListener();
            Destroy(o.gameObject);
        }

        AllCharacter.Clear();
    }

    // Character button layout is now prefab/layout-group driven only.
}
