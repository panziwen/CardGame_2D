using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CharacterSelectInterface : BaseUI
{
    private                  List<CharacterData> AllCharacter = new();
    [SerializeField] private CharacterSelectBtn  Character;
    [SerializeField] private TitleBtn            previousBtn;
    [SerializeField] private TitleBtn            nextBtn;
    private                  int                 index = 0;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        PlayRandomBgm();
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

#if DEMO_BUILD
        // Demo：3 角色逐步解锁。每次进入角色选择时根据 BossWinCount 重新计算 f_Unlocked，
        // 避免持久化字段被存档污染。
        var bossDefeated = DataStream.I?.WorldProgress?.BossWinCount ?? 0;
        foreach (var c in DBTool.AllPlayerData)
        {
            if (c == null) continue;
            c.f_Unlocked = c.f_CID switch
            {
                "CID_1" => true,                              // Lucky Girl 初始可用
                "CID_2" => bossDefeated >= 1,                 // Magician 打完 1 个 Boss 解锁
                "CID_3" => bossDefeated >= 2,                 // Gambler 打完 2 个 Boss 解锁
                _ => false
            };
        }
#endif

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

        if (AllCharacter.Count > 0)
        {
            Character.Init(AllCharacter.FirstOrDefault());
        }
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        CleanupButtons();
    }

    /// <summary>
    /// 从可用 BGM 列表中随机选一首播放。Demo 阶段仅 HighStakes 有资源，其余查不到时 AudioSystem 静默跳过。
    /// </summary>
    private void PlayRandomBgm()
    {
        var bgmList = new[]
        {
            "Audio/BGM/CharacterSelect/HighStakes",
            "Audio/BGM/CharacterSelect/DarkPokerTable",
            "Audio/BGM/CharacterSelect/Midnight",
            "Audio/BGM/CharacterSelect/SecretLounge"
        };
        var path = bgmList[UnityEngine.Random.Range(0, bgmList.Length)];
        AudioSystem.Instance.PlayMusic(path);
    }

    private void CleanupButtons()
    {
        previousBtn.self.onClick.RemoveAllListeners();
        nextBtn.self.onClick.RemoveAllListeners();
        previousBtn.self.onClick.AddListener(PreviousBtnEvent);
        nextBtn.self.onClick.AddListener(NextBtnEvent);
        Character.RemoveAddListener();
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
