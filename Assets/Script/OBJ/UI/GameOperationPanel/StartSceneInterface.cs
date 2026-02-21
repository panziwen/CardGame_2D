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
    [Header("布局策略")] [SerializeField] private bool      autoNormalizeMainMenuBindings = false;
    [SerializeField]                  private bool          applyMainMenuRuntimeLayout     = false;
    [Header("设置文案")] [SerializeField] private string        settingsOnText  = "设置";
    [SerializeField]                  private string        settingsOffText = "关闭设置";
    [SerializeField]                  private string        metaUnlockText  = "Meta Unlock";
    [Header("调试入口")] [SerializeField] private RectTransform debugEntryPanelRoot;
    [SerializeField]                  private TMP_Text      debugStatusText;
    [SerializeField]                  private TitleBtn      btnDebugAutoPlay;
    [SerializeField]                  private TitleBtn      btnDebugAutoContinue;
    [SerializeField]                  private TitleBtn      btnDebugMetaStats;
    [SerializeField]                  private bool          debugEntryVisible = true;
    private                                   bool          _canContinue;
    private                                   bool          _debugButtonsBound;
    private                                   bool          _lastSettingsPanelOpen;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        AutoResolveButtons();
        EnsureMetaUnlockButton();
        if (autoNormalizeMainMenuBindings)
            NormalizeMainMenuRoleBindings();
        if (applyMainMenuRuntimeLayout)
            ApplyMainMenuButtonLayout();
        ResolveStartSettingsPanel();
        NormalizeSettingsButtonTexts();
        NormalizeMetaUnlockButtonText();
        GlobalUIManager.startSettingsPanel?.ApplySavedSettingsToRuntime();
        GlobalUIManager.startSettingsPanel?.Hide();
        CheckContinueGame();
        RefreshSettingsButton();
        RefreshMetaUnlockButton();
        _lastSettingsPanelOpen =
            GlobalUIManager.startSettingsPanel != null && GlobalUIManager.startSettingsPanel.IsOpen;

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
        ResolveStartSettingsPanel();
        if (GlobalUIManager.startSettingsPanel == null)
        {
            Debug.LogError("[StartUI] StartSettingsPanel is missing. Run Tools/CardGame/UI/Apply Production UI Wiring.");
            return;
        }

        if (GlobalUIManager.startSettingsPanel.IsOpen)
            GlobalUIManager.startSettingsPanel.Hide();
        else
            GlobalUIManager.startSettingsPanel.Show();

        RefreshSettingsButton();
    }

    private void OnQuitClicked()
    {
        // 退出应用
        Application.Quit();
    }

    private void OnMetaUnlockClicked()
    {
        GlobalUIManager.startSettingsPanel?.Hide();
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
        GlobalUIManager.startSettingsPanel?.Hide();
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
        BindButton(btnDebugMetaStats,    OnDebugMetaStatsClicked);
    }

    private void UnbindDebugButtons()
    {
        if (!_debugButtonsBound) return;
        _debugButtonsBound = false;
        UnbindButton(btnDebugAutoPlay,     OnDebugAutoPlayClicked);
        UnbindButton(btnDebugAutoContinue, OnDebugAutoContinueClicked);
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

        if (debugEntryPanelRoot == null)
        {
            var rootGo = new GameObject("DebugEntryPanel_Auto", typeof(RectTransform), typeof(CanvasRenderer),
                                        typeof(Image));
            rootGo.transform.SetParent(transform, false);
            debugEntryPanelRoot                  = (RectTransform)rootGo.transform;
            debugEntryPanelRoot.anchorMin        = new Vector2(1f,   1f);
            debugEntryPanelRoot.anchorMax        = new Vector2(1f,   1f);
            debugEntryPanelRoot.pivot            = new Vector2(1f,   1f);
            debugEntryPanelRoot.anchoredPosition = new Vector2(-16f, -16f);
            debugEntryPanelRoot.sizeDelta        = new Vector2(540f, 170f);
            var image = rootGo.GetComponent<Image>();
            image.color         = new Color(0f, 0f, 0f, 0.55f);
            image.raycastTarget = false;
        }

        var template = GetComponentInChildren<TextMeshProUGUI>(true);
        debugStatusText ??= EnsureDebugText(debugEntryPanelRoot, "DebugStatusText", template, 18f,
                                            TextAlignmentOptions.TopLeft,
                                            new Vector2(0f, 0.44f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                                            new Vector2(12f, -8f), new Vector2(-12f, 0f), "Debug Entry");
        btnDebugAutoPlay ??= EnsureDebugButton(debugEntryPanelRoot, "DebugAutoPlayBtn", template, "AutoPlay",
                                               new Vector2(0f, 0f), new Vector2(0.33f, 0.34f),
                                               new Color(0.24f, 0.36f, 0.50f, 0.92f));
        btnDebugAutoContinue ??= EnsureDebugButton(debugEntryPanelRoot, "DebugAutoContinueBtn", template, "AutoRound",
                                                   new Vector2(0.34f, 0f), new Vector2(0.67f, 0.34f),
                                                   new Color(0.34f, 0.28f, 0.52f, 0.92f));
        btnDebugMetaStats ??= EnsureDebugButton(debugEntryPanelRoot,    "DebugMetaStatsBtn", template, "Log Stats",
                                                new Vector2(0.68f, 0f), new Vector2(1f, 0.34f),
                                                new Color(0.24f, 0.40f, 0.34f, 0.92f));
    }

    private void HideDebugEntryUi()
    {
        if (debugEntryPanelRoot != null)
            debugEntryPanelRoot.gameObject.SetActive(false);
    }

    private static TMP_Text EnsureDebugText(Transform parent, string name, TMP_Text template, float fontSize,
                                            TextAlignmentOptions alignment,
                                            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 offsetMin,
                                            Vector2 offsetMax,
                                            string defaultText)
    {
        var rect = EnsureDebugRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot     = pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var text               = rect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize           = fontSize;
        text.alignment          = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget      = false;
        if (template != null)
        {
            text.font               = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
            text.color              = template.color;
        }
        else
        {
            text.color = Color.white;
        }

        if (string.IsNullOrWhiteSpace(text.text))
            text.text = defaultText;
        return text;
    }

    private static TitleBtn EnsureDebugButton(Transform parent,    string  name, TMP_Text template, string label,
                                              Vector2   anchorMin, Vector2 anchorMax,
                                              Color     color)
    {
        var rect = EnsureDebugRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot     = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var image                = rect.GetComponent<Image>();
        if (image == null) image = rect.gameObject.AddComponent<Image>();
        image.color = color;

        var button                 = rect.GetComponent<Button>();
        if (button == null) button = rect.gameObject.AddComponent<Button>();

        var titleBtn                   = rect.GetComponent<TitleBtn>();
        if (titleBtn == null) titleBtn = rect.gameObject.AddComponent<TitleBtn>();
        titleBtn.self = button;
        titleBtn.Text = EnsureDebugButtonText(rect, template, label);
        return titleBtn;
    }

    private static TMP_Text EnsureDebugButtonText(RectTransform buttonRect, TMP_Text template, string label)
    {
        var textRect = buttonRect.Find("Text") as RectTransform;
        if (textRect == null)
        {
            var textGo = new GameObject("Text", typeof(RectTransform));
            textRect = textGo.GetComponent<RectTransform>();
            textRect.SetParent(buttonRect, false);
        }

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(4f,  2f);
        textRect.offsetMax = new Vector2(-4f, -2f);

        if (textRect.GetComponent<CanvasRenderer>() == null)
            textRect.gameObject.AddComponent<CanvasRenderer>();
        var text               = textRect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text               = label;
        text.alignment          = TextAlignmentOptions.Midline;
        text.enableWordWrapping = false;
        text.raycastTarget      = false;
        text.fontSize           = 18f;
        if (template != null)
        {
            text.font               = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
            text.color              = template.color;
        }
        else
        {
            text.color = Color.white;
        }

        return text;
    }

    private static RectTransform EnsureDebugRect(Transform parent, string name)
    {
        var existing = parent.Find(name) as RectTransform;
        if (existing != null) return existing;
        var go   = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    private void AutoResolveButtons()
    {
        if (btnContinue != null && btnNewGame != null && btnSettings != null && btnMetaUnlock != null && btnQuit != null)
            return;

        var allButtons = GetComponentsInChildren<TitleBtn>(true);
        foreach (var btn in allButtons)
        {
            var key = GetButtonKey(btn);
            if (ShouldSkipMainButtonCandidate(btn, key))
                continue;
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

            if (btnMetaUnlock == null && IsMetaUnlockKey(key))
            {
                btnMetaUnlock = btn;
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
            var key = GetButtonKey(btn);
            if (ShouldSkipMainButtonCandidate(btn, key))
                continue;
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

        var isOpen = GlobalUIManager.startSettingsPanel != null && GlobalUIManager.startSettingsPanel.IsOpen;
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
        if (GlobalUIManager.startSettingsPanel != null) return;

        GlobalUIManager.startSettingsPanel = GetComponentInChildren<StartSettingsPanel>(true);
        if (GlobalUIManager.startSettingsPanel != null) return;

        var template = GetComponentInChildren<TMP_Text>(true);
        GlobalUIManager.startSettingsPanel = StartSettingsPanel.EnsureRuntimePanel(transform, template);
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

    private static string GetButtonKey(TitleBtn btn)
    {
        var name = btn       != null ? btn.name : string.Empty;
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

    private static bool IsMetaUnlockKey(string key)
    {
        return key.Contains("metaunlock") || key.Contains("meta unlock") || key.Contains("unlock") || key.Contains("解锁");
    }

    private static bool IsDebugKey(string key)
    {
        return key.Contains("debug") || key.Contains("autoplay") || key.Contains("autoround") ||
               key.Contains("log stats");
    }

    private static bool ShouldSkipMainButtonCandidate(TitleBtn btn, string key)
    {
        if (btn == null) return true;
        if (IsDebugKey(key)) return true;
        return IsUnderStartSettingsPanel(btn.transform);
    }

    private static bool IsUnderStartSettingsPanel(Transform tr)
    {
        var current = tr;
        while (current != null)
        {
            if (current.GetComponent<StartSettingsPanel>() != null)
                return true;
            current = current.parent;
        }

        return false;
    }

    private void EnsureMetaUnlockButton()
    {
        if (btnMetaUnlock == null) return;
        if (btnMetaUnlock.self == null)
            btnMetaUnlock.self = btnMetaUnlock.GetComponent<Button>();
        if (btnMetaUnlock.Text == null)
            btnMetaUnlock.Text = btnMetaUnlock.GetComponentInChildren<TMP_Text>(true);
    }

    private void NormalizeMainMenuRoleBindings()
    {
        var allButtons = GetComponentsInChildren<TitleBtn>(true);
        if (allButtons == null || allButtons.Length == 0)
            return;

        TitleBtn resolvedMeta = null;
        TitleBtn resolvedQuit = null;

        // First pass: strict match by common naming conventions.
        for (var i = 0; i < allButtons.Length; i++)
        {
            var btn = allButtons[i];
            if (btn == null) continue;
            var key = GetButtonKey(btn);
            if (ShouldSkipMainButtonCandidate(btn, key)) continue;

            if (resolvedMeta == null && (key.Contains("metaunlock") || key.Contains("meta unlock")))
                resolvedMeta = btn;
            if (resolvedQuit == null && IsQuitKey(key))
                resolvedQuit = btn;
        }

        // Second pass: fallback to broad matching.
        for (var i = 0; i < allButtons.Length; i++)
        {
            var btn = allButtons[i];
            if (btn == null) continue;
            var key = GetButtonKey(btn);
            if (ShouldSkipMainButtonCandidate(btn, key)) continue;

            if (resolvedMeta == null && IsMetaUnlockKey(key) && !IsQuitKey(key))
                resolvedMeta = btn;
        }

        for (var i = 0; i < allButtons.Length; i++)
        {
            var btn = allButtons[i];
            if (btn == null || btn == resolvedMeta) continue;
            var key = GetButtonKey(btn);
            if (ShouldSkipMainButtonCandidate(btn, key)) continue;

            if (resolvedQuit == null && IsQuitKey(key))
            {
                resolvedQuit = btn;
                break;
            }
        }

        if (resolvedMeta != null)
            btnMetaUnlock = resolvedMeta;
        if (resolvedQuit != null && resolvedQuit != btnMetaUnlock)
            btnQuit = resolvedQuit;

        // Last safety fallback: if references are still ambiguous, force by current vertical order.
        if (btnMetaUnlock != null && btnQuit != null && btnMetaUnlock == btnQuit)
        {
            if (TryGetRect(btnMetaUnlock, out var metaRect) && TryGetRect(btnQuit, out var quitRect))
            {
                if (quitRect.anchoredPosition.y < metaRect.anchoredPosition.y)
                    (btnMetaUnlock, btnQuit) = (btnQuit, btnMetaUnlock);
            }
        }
    }

    private void ApplyMainMenuButtonLayout()
    {
        if (btnContinue == null || btnNewGame == null || btnSettings == null || btnMetaUnlock == null || btnQuit == null)
            return;

        if (btnContinue.transform is not RectTransform continueRect) return;
        if (continueRect.parent is not RectTransform parentRect) return;

        var rects = new RectTransform[5];
        if (!TryGetRect(btnContinue, out rects[0])) return;
        if (!TryGetRect(btnNewGame, out rects[1])) return;
        if (!TryGetRect(btnSettings, out rects[2])) return;
        if (!TryGetRect(btnMetaUnlock, out rects[3])) return;
        if (!TryGetRect(btnQuit, out rects[4])) return;

        for (var i = 0; i < rects.Length; i++)
        {
            if (rects[i].parent != parentRect)
                return;
        }

        const float preferredTopMargin = -20f;
        const float bottomSafeMargin = 24f;
        const float buttonHeight = 70f;
        const float gap = 6f;
        var x = continueRect.anchoredPosition.x;
        var width = continueRect.sizeDelta.x;
        var topMargin = preferredTopMargin;
        var requiredHeight = rects.Length * buttonHeight + (rects.Length - 1) * gap;
        var availableDepth = Mathf.Max(0f, parentRect.rect.height - bottomSafeMargin);
        var depth = topMargin + requiredHeight;
        if (depth > availableDepth)
            topMargin -= depth - availableDepth;

        for (var i = 0; i < rects.Length; i++)
        {
            var rect = rects[i];
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, buttonHeight);
            var y = -(topMargin + buttonHeight * 0.5f + i * (buttonHeight + gap));
            rect.anchoredPosition = new Vector2(x, y);
        }
    }

    private static bool TryGetRect(TitleBtn btn, out RectTransform rect)
    {
        rect = null;
        if (btn == null) return false;
        rect = btn.transform as RectTransform;
        return rect != null;
    }

    private void Update()
    {
        if (!isActiveAndEnabled) return;
        var isOpen = GlobalUIManager.startSettingsPanel != null && GlobalUIManager.startSettingsPanel.IsOpen;
        if (isOpen != _lastSettingsPanelOpen)
        {
            _lastSettingsPanelOpen = isOpen;
            RefreshSettingsButton();
        }
    }
}
