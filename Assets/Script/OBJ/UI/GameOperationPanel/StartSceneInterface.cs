using UnityEngine;

public class StartSceneInterface : BaseUI
{
    [Header("按钮引用")] [SerializeField] private TitleBtn btnContinue; // 继续游戏
    [SerializeField]                  private TitleBtn btnNewGame;  // 开始新游戏
    [SerializeField]                  private TitleBtn btnSettings; // 设置
    [SerializeField]                  private TitleBtn btnQuit;     // 退出
    [Header("设置文案")] [SerializeField] private string settingsOnText = "设置(自动保存:开)";
    [SerializeField] private string settingsOffText = "设置(自动保存:关)";
    private bool _canContinue;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        AutoResolveButtons();
        CheckContinueGame();
        RefreshSettingsButton();
        // 绑定按钮事件
        BindButton(btnContinue, OnContinueClicked);
        BindButton(btnNewGame, OnNewGameClicked);
        BindButton(btnSettings, OnSettingsClicked);
        BindButton(btnQuit, OnQuitClicked);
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
        DataStream.I.DestroyAllCharacterRuntimeObjects();
        DataStream.I.WorldProgress = new SaveSystemClass.WorldProgressSaveData();
        SaveSystemSever.I?.MarkDirty();
        // 重置游戏数据
        // GameManager.I.AllGameUseDataSet.ResetToDefault();
        // 进入选角流程
        _flow.LoadScene(AppScene.CharacterSelect);
    }

    private void OnSettingsClicked()
    {
        if (DataStream.I == null)
            return;

        DataStream.I.GameSetting ??= new SaveSystemClass.GameSettingSaveData();
        DataStream.I.GameSetting.AutoSave = !DataStream.I.GameSetting.AutoSave;
        SaveSystemSever.I?.ApplyAutoSaveSetting();
        SaveSystemSever.I?.MarkDirty();
        RefreshSettingsButton();

        var state = DataStream.I.GameSetting.AutoSave ? "ON" : "OFF";
        Debug.Log($"[StartUI] AutoSave toggled: {state}");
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
        if (!SaveSystemSever.I.HasValidContinueSave()) return false;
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

        DataStream.I.DestroyAllCharacterRuntimeObjects();
        CharacterUtility.CreateCharacterDataBySaveData(playerSave);
        CharacterUtility.CreateCharacterDataBySaveData(npcSave);
        return DataStream.I?.Player != null && DataStream.I?.Npc != null;
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        // 解绑事件
        UnbindButton(btnContinue, OnContinueClicked);
        UnbindButton(btnNewGame, OnNewGameClicked);
        UnbindButton(btnSettings, OnSettingsClicked);
        UnbindButton(btnQuit, OnQuitClicked);
    }

    #endregion

    private static void BindButton(TitleBtn button, UnityEngine.Events.UnityAction action)
    {
        if (button?.self == null) return;
        button.self.onClick.RemoveListener(action);
        button.self.onClick.AddListener(action);
    }

    private static void UnbindButton(TitleBtn button, UnityEngine.Events.UnityAction action)
    {
        if (button?.self == null) return;
        button.self.onClick.RemoveListener(action);
    }

    private void AutoResolveButtons()
    {
        if (btnContinue != null && btnNewGame != null && btnSettings != null && btnQuit != null)
            return;

        var allButtons = GetComponentsInChildren<TitleBtn>(true);
        foreach (var btn in allButtons)
        {
            var key = GetButtonKey(btn);
            if (btnContinue == null && IsContinueKey(key))
            {
                btnContinue = btn;
                continue;
            }

            if (btnNewGame == null && IsNewGameKey(key))
            {
                btnNewGame = btn;
                continue;
            }

            if (btnSettings == null && IsSettingsKey(key))
            {
                btnSettings = btn;
                continue;
            }

            if (btnQuit == null && IsQuitKey(key))
            {
                btnQuit = btn;
                continue;
            }
        }

        foreach (var btn in allButtons)
        {
            if (btnContinue == null)
            {
                btnContinue = btn;
                continue;
            }

            if (btnNewGame == null)
            {
                btnNewGame = btn;
                continue;
            }

            if (btnSettings == null)
            {
                btnSettings = btn;
                continue;
            }

            if (btnQuit == null)
            {
                btnQuit = btn;
                continue;
            }
        }
    }

    private void RefreshSettingsButton()
    {
        if (btnSettings?.Text == null) return;

        var autoSave = DataStream.I?.GameSetting?.AutoSave ?? true;
        btnSettings.Text.text = autoSave ? settingsOnText : settingsOffText;
    }

    private static string GetButtonKey(TitleBtn btn)
    {
        var name = btn != null ? btn.name : string.Empty;
        var text = btn?.Text != null ? btn.Text.text : string.Empty;
        return $"{name} {text}".ToLowerInvariant();
    }

    private static bool IsContinueKey(string key)
    {
        return key.Contains("continue") || key.Contains("继");
    }

    private static bool IsNewGameKey(string key)
    {
        return key.Contains("new") || key.Contains("start") || key.Contains("开");
    }

    private static bool IsSettingsKey(string key)
    {
        return key.Contains("setting") || key.Contains("option") || key.Contains("设");
    }

    private static bool IsQuitKey(string key)
    {
        return key.Contains("quit") || key.Contains("exit") || key.Contains("退");
    }
}
