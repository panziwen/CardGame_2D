using UnityEngine;

public class StartSceneInterface : BaseUI
{
    [Header("按钮引用")] [SerializeField] private TitleBtn btnContinue; // 继续游戏
    [SerializeField]                  private TitleBtn btnNewGame;  // 开始新游戏
    [SerializeField]                  private TitleBtn btnSettings; // 设置
    [SerializeField]                  private TitleBtn btnQuit;     // 退出
    private bool _canContinue;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        CheckContinueGame();
        // 绑定按钮事件
        btnContinue.self.onClick.AddListener(OnContinueClicked);
        btnNewGame.self.onClick.AddListener(OnNewGameClicked);
        btnSettings.self.onClick.AddListener(OnSettingsClicked);
        btnQuit.self.onClick.AddListener(OnQuitClicked);
    }

    private void CheckContinueGame()
    {
        _canContinue = CanContinueGame();
        if (btnContinue == null) return;

        if (_canContinue)
            btnContinue.Show();
        else
            btnContinue.Hide();
    }

    #region 按钮回调

    private void OnContinueClicked()
    {
        CheckContinueGame();
        if (!_canContinue)
        {
            OnNewGameClicked();
            return;
        }

        if (!TryRestoreCharactersFromSave())
        {
            Debug.LogWarning("Continue game failed: save is invalid. Fallback to new game.");
            OnNewGameClicked();
            return;
        }

        DataStream.I.EndResumeFromSave();
        _flow.LoadScene(AppScene.Game);
    }

    private void OnNewGameClicked()
    {
        DataStream.I.EndResumeFromSave();
        // 重置游戏数据
        // GameManager.I.AllGameUseDataSet.ResetToDefault();
        // 进入选角流程
        _flow.LoadScene(AppScene.CharacterSelect);
    }

    private void OnSettingsClicked()
    {
        // 显示设置面板
        // SettingsPanel.I.Open();
    }

    private void OnQuitClicked()
    {
        // 退出应用
        Application.Quit();
    }

    private static bool IsValidCharacterSave(SaveSystemClass.CharacterSaveData saveData)
    {
        if (saveData == null) return false;
        return !string.IsNullOrWhiteSpace(saveData.CID) || !string.IsNullOrWhiteSpace(saveData.CharacterName);
    }

    private static bool CanContinueGame()
    {
        if (SaveSystemSever.I == null || DataStream.I == null) return false;
        if (!SaveSystemSever.I.HasAnySaveData()) return false;
        if (!IsValidCharacterSave(DataStream.I.PlayerSaveData)) return false;
        if (!IsValidCharacterSave(DataStream.I.NpcSaveData)) return false;
        return true;
    }

    private bool TryRestoreCharactersFromSave()
    {
        var playerSave = DataStream.I?.PlayerSaveData;
        var npcSave    = DataStream.I?.NpcSaveData;
        if (!IsValidCharacterSave(playerSave) || !IsValidCharacterSave(npcSave))
            return false;

        GlobalEventCenter.DS_BackToWorld.Invoke();
        CharacterUtility.CreateCharacterDataBySaveData(playerSave);
        CharacterUtility.CreateCharacterDataBySaveData(npcSave);
        return DataStream.I?.Player != null && DataStream.I?.Npc != null;
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        // 解绑事件
        btnContinue.self.onClick.RemoveListener(OnContinueClicked);
        btnNewGame.self.onClick.RemoveListener(OnNewGameClicked);
        btnSettings.self.onClick.RemoveListener(OnSettingsClicked);
        btnQuit.self.onClick.RemoveListener(OnQuitClicked);
    }

    #endregion
}
