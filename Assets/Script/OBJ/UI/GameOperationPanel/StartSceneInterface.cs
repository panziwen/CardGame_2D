using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class StartSceneInterface : BaseUI
{
    [Header("按钮引用")] [SerializeField] private TitleBtn      btnContinue; // 继续游戏
    [SerializeField]                  private TitleBtn      btnNewGame;  // 开始新游戏
    [SerializeField]                  private TitleBtn      btnSettings; // 设置
    [SerializeField]                  private TitleBtn      btnMetaUnlock; // 解锁场景
    [SerializeField]                  private TitleBtn      btnQuit;     // 退出
    [Header("布局策略")]
    [SerializeField]                  private bool          applyMainMenuRuntimeLayout     = false;
    [Header("设置文案")] [SerializeField] private string        settingsOnText  = "设置";
    [SerializeField]                  private string        settingsOffText = "关闭设置";
    [SerializeField]                  private string        metaUnlockText  = "Meta Unlock";
    [Header("调试入口")] [SerializeField] private RectTransform debugEntryPanelRoot;
    [SerializeField]                  private TMP_Text      debugStatusText;
    [SerializeField]                  private TitleBtn      btnDebugAutoPlay;
    [SerializeField]                  private TitleBtn      btnDebugAutoContinue;
    [SerializeField]                  private TitleBtn      btnDebugRoundPreset;
    [SerializeField]                  private TitleBtn      btnDebugMetaStats;
    [SerializeField]                  private bool          debugEntryVisible = true;
    [Header("Transition")] [SerializeField] private bool enableMainMenuIntroFx = true;
    [SerializeField]                   private float mainMenuIntroDuration = 0.20f;
    [SerializeField]                   private float mainMenuIntroStagger = 0.045f;
    [SerializeField]                   private float mainMenuIntroOffsetY = 14f;
    [SerializeField]                   private float mainMenuIntroStartScale = 0.92f;
    private                                   bool          _canContinue;
    private                                   bool          _debugButtonsBound;
    private                                   bool          _loggedMissingMainButtons;
    private                                   bool          _loggedMissingDebugBindings;
    private                                   bool          _lastSettingsPanelOpen;
    private readonly List<Tween> _mainMenuTweens = new();
    private readonly Dictionary<RectTransform, Vector2> _baseAnchoredPositionMap = new();
    private readonly Dictionary<Transform, Vector3> _baseScaleMap = new();
    private static readonly int[] DebugRoundPresets = { 100, 300, 1000 };

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        StopMainMenuTweens();
        ResetMainMenuTransformState();
        ClearMainMenuTransformCache();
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

        UIRuntimeTheme.ApplyPanelTheme(transform);

        // 绑定按钮事件
        BindButton(btnContinue, OnContinueClicked);
        BindButton(btnNewGame,  OnNewGameClicked);
        BindButton(btnSettings, OnSettingsClicked);
        BindButton(btnMetaUnlock, OnMetaUnlockClicked);
        BindButton(btnQuit,     OnQuitClicked);
        PlayMainMenuIntroTween();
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

        DataStream.I.BeginResumeFromSave();
        _flow.LoadScene(AppScene.Game);
    }

    private void OnNewGameClicked()
    {
        DataStream.I.EndResumeFromSave();
        DataStream.I.DestroyAllCharacterRuntimeObjects();
        SaveSystemSever.I?.InvalidateContinueSave("new_game", clearActiveChallenge: true, saveImmediately: false);
        DataStream.I.WorldProgress = new SaveSystemClass.WorldProgressSaveData();
        SaveSystemSever.I?.MarkDirty();
        SaveSystemSever.I?.Save(force: true);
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
                  $"[StartUI-Debug] chapter={Mathf.Max(1, ds.WorldProgress?.Chapter ?? 1)}, bossPoint={Mathf.Max(0, ds.WorldProgress?.BossPoint ?? 0)}, RP={Mathf.Max(0, ds.MetaProgress?.RP ?? 0)}, Token={Mathf.Max(0, ds.MetaProgress?.BossToken ?? 0)}");
        RefreshDebugEntryUi();
    }

    private void OnDebugRoundPresetClicked()
    {
        if (!GameManager.IsDebugMode) return;
        if (btnDebugRoundPreset == null) return;
        var op = ResolveGameOperation();
        if (op == null) return;

        var current = Mathf.Max(0, op.AutoContinueMaxRounds);
        var next = DebugRoundPresets[0];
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
        StopMainMenuTweens();
        ResetMainMenuTransformState();
        ClearMainMenuTransformCache();
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
        // 解绑事件
        UnbindButton(btnContinue, OnContinueClicked);
        UnbindButton(btnNewGame,  OnNewGameClicked);
        UnbindButton(btnSettings, OnSettingsClicked);
        UnbindButton(btnMetaUnlock, OnMetaUnlockClicked);
        UnbindButton(btnQuit,     OnQuitClicked);
        UnbindDebugButtons();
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
        return GameOperation.I;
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
            var chapter = Mathf.Max(1, ds?.WorldProgress?.Chapter  ?? 1);
            var rp      = Mathf.Max(0, ds?.MetaProgress?.RP        ?? 0);
            var token   = Mathf.Max(0, ds?.MetaProgress?.BossToken ?? 0);
            debugStatusText.text =
                $"Debug Entry | AutoPlay={autoPlay} | AutoRound={autoContinue}\nChapter={chapter} | RP={rp} | Token={token} | Delay={roundDelay:F2}s";
        }
    }

    private static void SetDebugButton(TitleBtn btn, string label)
    {
        if (btn      == null) return;
        if (btn.Text != null) btn.Text.text = label;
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
        var missing = debugEntryPanelRoot == null ||
                      debugStatusText == null ||
                      btnDebugAutoPlay == null ||
                      btnDebugAutoContinue == null ||
                      btnDebugMetaStats == null;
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
        btnSettings.Text.text = isOpen ? settingsOffText : settingsOnText;
    }

    private void RefreshMetaUnlockButton()
    {
        if (btnMetaUnlock?.Text != null)
            btnMetaUnlock.Text.text = metaUnlockText;
        if (btnMetaUnlock?.self != null)
        {
            btnMetaUnlock.self.enabled = true;
            btnMetaUnlock.self.interactable = true;
        }
    }

    private void ResolveStartSettingsPanel()
    {
        GlobalUIManager?.EnsureSettingsPanelRuntime();
    }

    private void NormalizeSettingsButtonTexts()
    {
        if (string.IsNullOrWhiteSpace(settingsOnText) || settingsOnText.Contains("自动保存"))
            settingsOnText = "设置";

        if (string.IsNullOrWhiteSpace(settingsOffText) || settingsOffText.Contains("自动保存"))
            settingsOffText = "关闭设置";
    }

    private void NormalizeMetaUnlockButtonText()
    {
        if (string.IsNullOrWhiteSpace(metaUnlockText))
            metaUnlockText = "Meta Unlock";
    }

    private void ValidateMainMenuBindings()
    {
        AutoResolveMainMenuBindings();
        var missing = btnContinue == null ||
                      btnNewGame == null ||
                      btnSettings == null ||
                      btnMetaUnlock == null ||
                      btnQuit == null;
        if (!missing)
        {
            _loggedMissingMainButtons = false;
            return;
        }

        if (_loggedMissingMainButtons) return;
        _loggedMissingMainButtons = true;
        Debug.LogError("[StartUI] Missing main menu button bindings. Runtime auto-binding/layout is disabled.");
    }

    private void PlayMainMenuIntroTween()
    {
        StopMainMenuTweens();
        ResetMainMenuTransformState();
        if (!enableMainMenuIntroFx || !FxSwitch.AllowTextFx())
            return;

        var buttons = BuildMainMenuButtonList();
        if (buttons.Count == 0) return;

        var duration = Mathf.Max(0.08f, mainMenuIntroDuration);
        var stagger = Mathf.Max(0f, mainMenuIntroStagger);
        var offset = Mathf.Max(0f, mainMenuIntroOffsetY);
        var startScale = Mathf.Clamp(mainMenuIntroStartScale, 0.7f, 1f);
        var animatePosition = applyMainMenuRuntimeLayout;

        for (var i = 0; i < buttons.Count; i++)
        {
            var button = buttons[i];
            if (button == null || !button.gameObject.activeInHierarchy) continue;
            if (!(button.transform is RectTransform rect)) continue;

            var basePos = CacheBaseAnchoredPos(rect);
            var baseScale = CacheBaseScale(button.transform);

            rect.anchoredPosition = animatePosition ? basePos + new Vector2(0f, offset) : basePos;
            button.transform.localScale = baseScale * startScale;

            var delay = i * stagger;
            var scaleTween = button.transform.DOScale(baseScale, duration).SetEase(Ease.OutBack).SetDelay(delay);
            if (animatePosition)
            {
                var moveTween = rect.DOAnchorPos(basePos, duration).SetEase(Ease.OutCubic).SetDelay(delay);
                _mainMenuTweens.Add(moveTween);
            }
            _mainMenuTweens.Add(scaleTween);
        }
    }

    private List<TitleBtn> BuildMainMenuButtonList()
    {
        return new List<TitleBtn>
        {
            btnContinue,
            btnNewGame,
            btnSettings,
            btnMetaUnlock,
            btnQuit
        };
    }

    private Vector2 CacheBaseAnchoredPos(RectTransform rect)
    {
        if (_baseAnchoredPositionMap.TryGetValue(rect, out var basePos))
            return basePos;
        basePos = rect.anchoredPosition;
        _baseAnchoredPositionMap[rect] = basePos;
        return basePos;
    }

    private Vector3 CacheBaseScale(Transform target)
    {
        if (_baseScaleMap.TryGetValue(target, out var scale))
            return scale;
        scale = target.localScale;
        _baseScaleMap[target] = scale;
        return scale;
    }

    private void StopMainMenuTweens()
    {
        for (var i = 0; i < _mainMenuTweens.Count; i++)
        {
            if (_mainMenuTweens[i] == null) continue;
            _mainMenuTweens[i].Kill();
        }
        _mainMenuTweens.Clear();
    }

    private void ResetMainMenuTransformState()
    {
        foreach (var item in _baseAnchoredPositionMap)
        {
            if (item.Key != null)
                item.Key.anchoredPosition = item.Value;
        }

        foreach (var item in _baseScaleMap)
        {
            if (item.Key != null)
                item.Key.localScale = item.Value;
        }
    }

    private void ClearMainMenuTransformCache()
    {
        _baseAnchoredPositionMap.Clear();
        _baseScaleMap.Clear();
    }

    private void AutoResolveMainMenuBindings()
    {
        btnContinue ??= FindByName<TitleBtn>("ContinueBtn");
        btnNewGame ??= FindByName<TitleBtn>("NewGameBtn");
        btnSettings ??= FindByName<TitleBtn>("SettingsBtn");
        btnMetaUnlock ??= FindByName<TitleBtn>("MetaUnlockBtn");
        btnQuit ??= FindByName<TitleBtn>("QuitBtn");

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
        debugStatusText ??= FindByName<TMP_Text>("DebugStatusText");

        btnDebugAutoPlay ??= FindByName<TitleBtn>("DebugAutoPlayBtn");
        btnDebugAutoContinue ??= FindByName<TitleBtn>("DebugAutoContinueBtn");
        btnDebugRoundPreset ??= FindByName<TitleBtn>("DebugRoundPresetBtn");
        btnDebugMetaStats ??= FindByName<TitleBtn>("DebugMetaStatsBtn");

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

            var name = btn.name.ToLowerInvariant();
            var label = (btn.Text != null ? btn.Text.text : string.Empty).ToLowerInvariant();
            var key = $"{name} {label}";

            if (btnContinue == null && (key.Contains("continue") || key.Contains("继续")))
            {
                btnContinue = btn;
                continue;
            }

            if (btnNewGame == null &&
                ((key.Contains("new") && key.Contains("game")) || key.Contains("开始")))
            {
                btnNewGame = btn;
                continue;
            }

            if (btnSettings == null && (key.Contains("setting") || key.Contains("设置")))
            {
                btnSettings = btn;
                continue;
            }

            if (btnMetaUnlock == null && (key.Contains("meta") || key.Contains("unlock")))
            {
                btnMetaUnlock = btn;
                continue;
            }

            if (btnQuit == null && (key.Contains("quit") || key.Contains("exit") || key.Contains("退出")))
            {
                btnQuit = btn;
            }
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
            if (!string.Equals(tr.name, objectName, System.StringComparison.Ordinal)) continue;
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
}
