using System;
using System.Collections;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class StartSceneInterface : BaseUI
{
    private static readonly                   int[]         DebugRoundPresets = { 100, 300, 1000 };
    [Header("Button References")] [SerializeField] private TitleBtn      btnContinue;   // 继续游戏
    [SerializeField]                  private TitleBtn      btnNewGame;    // 开始新游戏
    [SerializeField]                  private TitleBtn      btnSettings;   // 设置
    [SerializeField]                  private TitleBtn      btnMetaUnlock; // 解锁场景
    [SerializeField]                  private TitleBtn      btnQuit;       // 退出
    [Header("Settings Labels")] [SerializeField] private string        settingsOnText  = "Settings";
    [SerializeField]                  private string        settingsOffText = "Close Settings";
    [SerializeField]                  private string        metaUnlockText  = "Meta Unlock";
    [Header("Debug Entry")] [SerializeField] private RectTransform debugEntryPanelRoot;
    [SerializeField]                  private TMP_Text      debugStatusText;
    [SerializeField]                  private TitleBtn      btnDebugAutoPlay;
    [SerializeField]                  private TitleBtn      btnDebugAutoContinue;
    [SerializeField]                  private TitleBtn      btnDebugRoundPreset;
    [SerializeField]                  private TitleBtn      btnDebugMetaStats;
    [SerializeField]                  private bool          debugEntryVisible = true;

    [FoldoutGroup("TXT")] [SerializeField] private TextMeshProUGUI title;
    private                                        bool            _batchRegressionAutoStartQueued;
    private                                        Coroutine       _batchRegressionAutoStartRoutine;
    private                                        bool            _batchRegressionSceneLoadIssued;
    private                                        bool            _canContinue;
    private                                        bool            _debugButtonsBound;
    private                                        bool            _lastSettingsPanelOpen;
    private                                        bool            _loggedMissingDebugBindings;
    private                                        bool            _loggedMissingMainButtons;

    private void Update()
    {
        if (!isActiveAndEnabled) return;
        var isOpen = GlobalUIManager?.settingsPanel != null && GlobalUIManager.settingsPanel.IsOpen;
        if (isOpen != _lastSettingsPanelOpen)
        {
            _lastSettingsPanelOpen = isOpen;
            RefreshSettingsButton();
        }
    }

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        title.text = "DicePokerSaga".Trans();

        ValidateMainMenuBindings();
        ResolveStartSettingsPanel();
        NormalizeSettingsButtonTexts();
        NormalizeMetaUnlockButtonText();
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
        CheckContinueGame();
        RefreshSettingsButton();
        RefreshMetaUnlockButton();
        _lastSettingsPanelOpen =
            GlobalUIManager?.settingsPanel != null && GlobalUIManager.settingsPanel.IsOpen;

        if (GameManager.IsDebugMode)
        {
            EnsureDebugEntryUi();
            RefreshDebugEntryUi();
            BindDebugButtons();
        }
        else
        {
            HideDebugEntryUi();
            UnbindDebugButtons();
        }

        // 绑定按钮事件
        BindButton(btnContinue,   OnContinueClicked);
        BindButton(btnNewGame,    OnNewGameClicked);
        BindButton(btnSettings,   OnSettingsClicked);
        BindButton(btnMetaUnlock, OnMetaUnlockClicked);
        BindButton(btnQuit,       OnQuitClicked);
        TryStartBatchRegressionAutoFlow();
    }

    private void CheckContinueGame()
    {
        AutoResolveMainMenuBindings();
        _canContinue = CanContinueGame();
        if (btnContinue == null) return;
        if (_canContinue)
            btnContinue.Show();
        else
            btnContinue.Hide();
    }

    private static void BindButton(TitleBtn button, UnityAction action)
    {
        if (button?.self == null) return;
        button.self.onClick.RemoveListener(action);
        button.self.onClick.AddListener(action);
    }

    private static void UnbindButton(TitleBtn button, UnityAction action)
    {
        if (button?.self == null) return;
        button.self.onClick.RemoveListener(action);
    }

    private void BindDebugButtons()
    {
        if (_debugButtonsBound) return;
        _debugButtonsBound = true;
        BindButton(btnDebugAutoPlay,     OnDebugAutoPlayClicked);
        BindButton(btnDebugAutoContinue, OnDebugAutoContinueClicked);
        BindButton(btnDebugRoundPreset,  OnDebugRoundPresetClicked);
        BindButton(btnDebugMetaStats,    OnDebugMetaStatsClicked);
    }

    private void UnbindDebugButtons()
    {
        if (!_debugButtonsBound) return;
        _debugButtonsBound = false;
        UnbindButton(btnDebugAutoPlay,     OnDebugAutoPlayClicked);
        UnbindButton(btnDebugAutoContinue, OnDebugAutoContinueClicked);
        UnbindButton(btnDebugRoundPreset,  OnDebugRoundPresetClicked);
        UnbindButton(btnDebugMetaStats,    OnDebugMetaStatsClicked);
    }

    private GameOperation ResolveGameOperation()
    {
        var manager = GlobalUIManager;
        if (manager != null && manager.gameOperation != null) return manager.gameOperation;

        if (GameManager.TryGetExisting(out var gameManager) && gameManager != null && gameManager.gameOperation != null)
            return gameManager.gameOperation;
        return null;
    }

    private bool IsBatchRegressionAutoFlowEnabled(GameOperation op)
    {
        if (!Application.isBatchMode) return false;
        return op != null && op.EnableAutoPlayForPlayer && op.AutoContinueNextRound;
    }

    private void TryStartBatchRegressionAutoFlow()
    {
        var op = ResolveGameOperation();
        if (!IsBatchRegressionAutoFlowEnabled(op)) return;
        ApplyBatchRuntimeSpeed(op);
        if (_batchRegressionAutoStartQueued) return;
        _batchRegressionAutoStartQueued = true;
        if (_batchRegressionAutoStartRoutine != null)
            StopCoroutine(_batchRegressionAutoStartRoutine);
        _batchRegressionAutoStartRoutine = StartCoroutine(BatchRegressionAutoStartRoutine());
    }

    private IEnumerator BatchRegressionAutoStartRoutine()
    {
        yield return null;
        _batchRegressionAutoStartRoutine = null;

        if (!this || !isActiveAndEnabled) yield break;
        if (!IsBatchRegressionAutoFlowEnabled(ResolveGameOperation())) yield break;
        if (_batchRegressionSceneLoadIssued) yield break;
        if (_flow == null || DataStream.I == null)
        {
            Debug.LogError("[StartUI-Batch] Missing SceneFlow/DataStream, cannot auto-start regression run.");
            yield break;
        }

        if (DataStream.I.PlayerAtt == null)
        {
            var selectedPlayer = DBTool.AllUnlockedPlayerData?.Find(d => d != null && d.IsPlayer());
            selectedPlayer ??= DBTool.AllCharacterData?.Find(d => d != null && d.IsPlayer());
            if (selectedPlayer == null)
            {
                Debug.LogError("[StartUI-Batch] No unlocked player character found for regression auto-start.");
                yield break;
            }

            DataStream.I.EndResumeFromSave();
            DataStream.I.DestroyAllCharacterRuntimeObjects();
            DataStream.I.WorldProgress = new SaveSystemClass.WorldProgressSaveData();
            CharacterUtility.CreateCharacter(selectedPlayer, true);
        }

        if (DataStream.I.PlayerAtt == null)
        {
            Debug.LogError("[StartUI-Batch] Player runtime creation failed for regression auto-start.");
            yield break;
        }

        _batchRegressionSceneLoadIssued = true;
        Debug.Log("[StartUI-Batch] Auto-enter world for regression run.");
        _flow.LoadScene(AppScene.World);
    }

    private static void ApplyBatchRuntimeSpeed(GameOperation op)
    {
        if (!Application.isBatchMode || op == null) return;

        var scale = Mathf.Clamp(op.BatchTimeScale, 1f, 32f);
        if (scale          <= 1.01f) return;
        if (Time.timeScale >= scale - 0.01f) return;

        Time.timeScale      = scale;
        Time.fixedDeltaTime = 0.02f / scale;
        Debug.Log(
                  $"[StartUI-Batch] Apply timeScale={Time.timeScale:F1}, fixedDeltaTime={Time.fixedDeltaTime:F4}");
    }

    private void RefreshDebugEntryUi()
    {
        if (!GameManager.IsDebugMode)
        {
            HideDebugEntryUi();
            return;
        }

        EnsureDebugEntryUi();
        if (debugEntryPanelRoot == null) return;

        debugEntryPanelRoot.gameObject.SetActive(debugEntryVisible);
        if (!debugEntryVisible) return;

        var op           = ResolveGameOperation();
        var autoPlay     = op != null && op.EnableAutoPlayForPlayer;
        var autoContinue = op != null && op.AutoContinueNextRound;
        var roundLimit   = op != null ? Mathf.Max(0,  op.AutoContinueMaxRounds) : 0;
        var roundDelay   = op != null ? Mathf.Max(0f, op.AutoContinueDelay) : 0f;

        SetDebugButton(btnDebugAutoPlay, autoPlay ? "AutoPlay: ON" : "AutoPlay: OFF");
        SetDebugButton(btnDebugAutoContinue,
                       autoContinue ? $"AutoRound: ON ({roundLimit})" : "AutoRound: OFF");
        if (btnDebugRoundPreset != null)
            SetDebugButton(btnDebugRoundPreset, $"Rounds: {roundLimit}");
        SetDebugButton(btnDebugMetaStats, "Log Stats");

        if (debugStatusText != null)
        {
            var ds      = DataStream.I;
            var chapter = Mathf.Max(1, ds?.WorldProgress?.Chapter         ?? 1);
            var fate    = Mathf.Max(0, ds?.MetaProgress?.FatePointBalance ?? 0);
            var trophy  = Mathf.Max(0, ds?.MetaProgress?.Trophies?.Count  ?? 0);
            debugStatusText.text =
                $"Debug Entry | AutoPlay={autoPlay} | AutoRound={autoContinue}\nChapter={chapter} | Fate={fate} | Trophy={trophy} | Delay={roundDelay:F2}s";
        }
    }

    private static void SetDebugButton(TitleBtn btn, string label)
    {
        if (btn      == null) return;
        if (btn.Text != null) btn.Text.text = label.Trans();
        if (btn.self != null)
        {
            btn.self.enabled      = true;
            btn.self.interactable = true;
        }
    }

    private void EnsureDebugEntryUi()
    {
        if (!GameManager.IsDebugMode) return;
        AutoResolveDebugBindings();
        var missing = debugEntryPanelRoot  == null ||
                      debugStatusText      == null ||
                      btnDebugAutoPlay     == null ||
                      btnDebugAutoContinue == null ||
                      btnDebugMetaStats    == null;
        if (!missing)
        {
            _loggedMissingDebugBindings = false;
            return;
        }

        if (_loggedMissingDebugBindings) return;
        _loggedMissingDebugBindings = true;
        Debug.LogWarning("[StartUI] Missing debug entry bindings. Optional debug controls will be partially disabled.");
    }

    private void HideDebugEntryUi()
    {
        if (debugEntryPanelRoot != null)
            debugEntryPanelRoot.gameObject.SetActive(false);
    }

    private void RefreshSettingsButton()
    {
        if (btnSettings?.Text == null) return;

        var isOpen = GlobalUIManager?.settingsPanel != null && GlobalUIManager.settingsPanel.IsOpen;
        btnSettings.Text.text = isOpen ? settingsOffText.Trans() : settingsOnText.Trans();
    }

    private void RefreshMetaUnlockButton()
    {
        if (btnMetaUnlock?.Text != null)
            btnMetaUnlock.Text.text = metaUnlockText.Trans();
        if (btnMetaUnlock?.self != null)
        {
            btnMetaUnlock.self.enabled      = true;
            btnMetaUnlock.self.interactable = true;
        }
    }

    private void ResolveStartSettingsPanel()
    {
        GlobalUIManager?.EnsureSettingsPanelRuntime();
    }

    private void NormalizeSettingsButtonTexts()
    {
        if (string.IsNullOrWhiteSpace(settingsOnText) || settingsOnText.Contains("auto-save"))
            settingsOnText = "Settings";

        if (string.IsNullOrWhiteSpace(settingsOffText) || settingsOffText.Contains("auto-save"))
            settingsOffText = "Close Settings";
    }

    private void NormalizeMetaUnlockButtonText()
    {
        if (string.IsNullOrWhiteSpace(metaUnlockText))
            metaUnlockText = "Meta Unlock";
    }

    private void ValidateMainMenuBindings()
    {
        AutoResolveMainMenuBindings();
        var missing = btnContinue   == null ||
                      btnNewGame    == null ||
                      btnSettings   == null ||
                      btnMetaUnlock == null ||
                      btnQuit       == null;
        if (!missing)
        {
            _loggedMissingMainButtons = false;
            return;
        }

        if (_loggedMissingMainButtons) return;
        _loggedMissingMainButtons = true;
        Debug.LogError("[StartUI] Missing main menu button bindings. Runtime auto-binding/layout is disabled.");
    }

    private void AutoResolveMainMenuBindings()
    {
        btnContinue   ??= FindByName<TitleBtn>("ContinueBtn");
        btnNewGame    ??= FindByName<TitleBtn>("NewGameBtn");
        btnSettings   ??= FindByName<TitleBtn>("SettingsBtn");
        btnMetaUnlock ??= FindByName<TitleBtn>("MetaUnlockBtn");
        btnQuit       ??= FindByName<TitleBtn>("QuitBtn");

        AutoResolveMainMenuButtonsByHints();

        NormalizeTitleBtn(btnContinue);
        NormalizeTitleBtn(btnNewGame);
        NormalizeTitleBtn(btnSettings);
        NormalizeTitleBtn(btnMetaUnlock);
        NormalizeTitleBtn(btnQuit);
    }

    private void AutoResolveDebugBindings()
    {
        debugEntryPanelRoot ??= FindByName<RectTransform>("DebugEntryPanel");
        debugStatusText     ??= FindByName<TMP_Text>("DebugStatusText");

        btnDebugAutoPlay     ??= FindByName<TitleBtn>("DebugAutoPlayBtn");
        btnDebugAutoContinue ??= FindByName<TitleBtn>("DebugAutoContinueBtn");
        btnDebugRoundPreset  ??= FindByName<TitleBtn>("DebugRoundPresetBtn");
        btnDebugMetaStats    ??= FindByName<TitleBtn>("DebugMetaStatsBtn");

        NormalizeTitleBtn(btnDebugAutoPlay);
        NormalizeTitleBtn(btnDebugAutoContinue);
        NormalizeTitleBtn(btnDebugRoundPreset);
        NormalizeTitleBtn(btnDebugMetaStats);
    }

    private void AutoResolveMainMenuButtonsByHints()
    {
        var buttons = GetComponentsInChildren<TitleBtn>(true);
        for (var i = 0; i < buttons.Length; i++)
        {
            var btn = buttons[i];
            if (btn == null) continue;
            NormalizeTitleBtn(btn);

            var name  = btn.name.ToLowerInvariant();
            var label = (btn.Text != null ? btn.Text.text : string.Empty).ToLowerInvariant();
            var key   = $"{name} {label}";

            if (btnContinue == null && (key.Contains("continue") || key.Contains("resume")))
            {
                btnContinue = btn;
                continue;
            }

            if (btnNewGame == null &&
                ((key.Contains("new") && key.Contains("game")) || key.Contains("start")))
            {
                btnNewGame = btn;
                continue;
            }

            if (btnSettings == null && (key.Contains("setting") || key.Contains("options")))
            {
                btnSettings = btn;
                continue;
            }

            if (btnMetaUnlock == null && (key.Contains("meta") || key.Contains("unlock")))
            {
                btnMetaUnlock = btn;
                continue;
            }

            if (btnQuit == null && (key.Contains("quit") || key.Contains("exit") || key.Contains("exit"))) btnQuit = btn;
        }
    }

    private T FindByName<T>(string objectName) where T : Component
    {
        if (string.IsNullOrWhiteSpace(objectName)) return null;
        var all = GetComponentsInChildren<Transform>(true);
        for (var i = 0; i < all.Length; i++)
        {
            var tr = all[i];
            if (tr == null) continue;
            if (!string.Equals(tr.name, objectName, StringComparison.Ordinal)) continue;
            return tr.GetComponent<T>();
        }

        return null;
    }

    private static void NormalizeTitleBtn(TitleBtn btn)
    {
        if (btn == null) return;
        btn.self ??= btn.GetComponent<Button>();
        btn.Text ??= btn.GetComponentInChildren<TMP_Text>(true);
    }

#if UNITY_EDITOR
    public void EditorEnsureBindingsWired()
    {
        AutoResolveMainMenuBindings();
        AutoResolveDebugBindings();
    }
#endif

    #region Button Callbacks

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

        DataStream.I.BeginResumeFromSave();
        _flow.LoadScene(AppScene.Game);
    }

    private void OnNewGameClicked()
    {
        DataStream.I.EndResumeFromSave();
        DataStream.I.DestroyAllCharacterRuntimeObjects();
        SaveSystemSever.I?.InvalidateContinueSave("new_game", true, false);
        DataStream.I.WorldProgress = new SaveSystemClass.WorldProgressSaveData();
        SaveSystemSever.I?.MarkDirty();
        SaveSystemSever.I?.Save(true);
        // 重置游戏数据
        // GameManager.I.AllGameUseDataSet.ResetToDefault();
        // 进入选角流程
        _flow.LoadScene(AppScene.CharacterSelect);
    }

    private void OnSettingsClicked()
    {
        var manager = GlobalUIManager;
        if (manager == null)
        {
            Debug.LogError("[StartUI] GlobalUIManager is missing.");
            return;
        }

        manager.EnsureSettingsPanelRuntime();
        if (manager.settingsPanel == null)
        {
            Debug.LogError("[StartUI] InGameSettingsPanel is missing. Check GameSceneInterface prefab wiring.");
            return;
        }

        if (manager.settingsPanel.IsOpen)
            manager.Close(SceneInterfacePanel.SettingsPanel);
        else
            manager.ShowPanel(SceneInterfacePanel.SettingsPanel);

        RefreshSettingsButton();
    }

    private void OnQuitClicked()
    {
        // 退出应用
        Application.Quit();
    }

    private void OnMetaUnlockClicked()
    {
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
        if (_flow == null)
        {
            Debug.LogError("[StartUI] SceneFlow is null, cannot open MetaUnlock scene.");
            return;
        }

        _flow.LoadScene(AppScene.MetaUnlock);
    }

    private void OnDebugAutoPlayClicked()
    {
        if (!GameManager.IsDebugMode) return;
        var op = ResolveGameOperation();
        if (op == null) return;
        op.EnableAutoPlayForPlayer = !op.EnableAutoPlayForPlayer;
        RefreshDebugEntryUi();
        Debug.Log($"[StartUI-Debug] AutoPlayForPlayer = {op.EnableAutoPlayForPlayer}");
    }

    private void OnDebugAutoContinueClicked()
    {
        if (!GameManager.IsDebugMode) return;
        var op = ResolveGameOperation();
        if (op == null) return;
        op.AutoContinueNextRound = !op.AutoContinueNextRound;
        RefreshDebugEntryUi();
        Debug.Log($"[StartUI-Debug] AutoContinueNextRound = {op.AutoContinueNextRound}");
    }

    private void OnDebugMetaStatsClicked()
    {
        if (!GameManager.IsDebugMode) return;
        var ds = DataStream.I;
        if (ds == null) return;
        Debug.Log(ds.BuildMetaStatsSummary());
        Debug.Log(
                  $"[StartUI-Debug] chapter={Mathf.Max(1, ds.WorldProgress?.Chapter ?? 1)}, bossPoint={Mathf.Max(0, ds.WorldProgress?.BossPoint ?? 0)}, fate={Mathf.Max(0, ds.MetaProgress?.FatePointBalance ?? 0)}, trophy={Mathf.Max(0, ds.MetaProgress?.Trophies?.Count ?? 0)}");
        RefreshDebugEntryUi();
    }

    private void OnDebugRoundPresetClicked()
    {
        if (!GameManager.IsDebugMode) return;
        if (btnDebugRoundPreset == null) return;
        var op = ResolveGameOperation();
        if (op == null) return;

        var current = Mathf.Max(0, op.AutoContinueMaxRounds);
        var next    = DebugRoundPresets[0];
        for (var i = 0; i < DebugRoundPresets.Length; i++)
        {
            if (current != DebugRoundPresets[i]) continue;
            next = DebugRoundPresets[(i + 1) % DebugRoundPresets.Length];
            break;
        }

        op.AutoContinueMaxRounds = next;
        RefreshDebugEntryUi();
        Debug.Log($"[StartUI-Debug] AutoContinueMaxRounds = {op.AutoContinueMaxRounds}");
    }

    private static bool IsValidCharacterSave(SaveSystemClass.CharacterSaveData saveData)
    {
        if (saveData == null) return false;
        return !string.IsNullOrWhiteSpace(saveData.CID) || !string.IsNullOrWhiteSpace(saveData.CharacterName);
    }

    private static bool CanContinueGame()
    {
        if (SaveSystemSever.I == null) return false;
        return SaveSystemSever.I.HasContinueEntryFlag() && SaveSystemSever.I.HasValidContinueSave();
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
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
        if (_batchRegressionAutoStartRoutine != null)
        {
            StopCoroutine(_batchRegressionAutoStartRoutine);
            _batchRegressionAutoStartRoutine = null;
        }

        _batchRegressionAutoStartQueued = false;
        _batchRegressionSceneLoadIssued = false;
        // 解绑事件
        UnbindButton(btnContinue,   OnContinueClicked);
        UnbindButton(btnNewGame,    OnNewGameClicked);
        UnbindButton(btnSettings,   OnSettingsClicked);
        UnbindButton(btnMetaUnlock, OnMetaUnlockClicked);
        UnbindButton(btnQuit,       OnQuitClicked);
        UnbindDebugButtons();
    }

    #endregion
}


