using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CharacterSelectInterface : BaseUI
{
    [SerializeField] private List<CharacterData> AllCharacter = new();
    [SerializeField] private CharacterSelectBtn  Character;
    [SerializeField] private TitleBtn            previousBtn;
    [SerializeField] private TitleBtn            nextBtn;
    private                  int                 index = 0;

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
        foreach (var data in allPlayer.Where(data => data != null).Where(data => !AllCharacter.Contains(data)))
        {
            AllCharacter.Add(data);
        }
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        CleanupButtons();
    }

    private void CleanupButtons()
    {
        previousBtn.self.onClick.RemoveAllListeners();
        nextBtn.self.onClick.RemoveAllListeners();
        previousBtn.self.onClick.AddListener(PreviousBtnEvent);
        nextBtn.self.onClick.AddListener(NextBtnEvent);
        Character.RemoveAddListener();
        // foreach (var o in AllCharacter)
        // {
        //     if (o == null) continue;
        //     o.RemoveAddListener();
        //     Destroy(o.gameObject);
        // }
        AllCharacter.Clear();
    }

    /// <summary>
    /// Previous character button event - Switch to the previous character in the list
    /// </summary>
    private void PreviousBtnEvent()
    {
        // Already at the beginning of the list, cannot go further back
        if (index <= 0) return;
        index -= 1;
        var data = AllCharacter[index];
        if (data != null)
        {
            Character.Init(data);
        }
    }

    /// <summary>
    /// Next character button event - Switch to the next character in the list
    /// </summary>
    private void NextBtnEvent()
    {
        // Already at the end of the list, cannot go further forward
        if (index >= AllCharacter.Count || index + 1 >= AllCharacter.Count) return;
        index += 1;
        var data = AllCharacter[index];
        if (data != null)
        {
            Character.Init(data);
        }
    }

    // Character button layout is now prefab/layout-group driven only.
}
