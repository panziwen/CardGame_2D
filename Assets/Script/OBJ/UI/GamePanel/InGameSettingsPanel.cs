using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InGameSettingsPanel : BaseUI
{
    [Header("Layout")] [SerializeField] private Image         backdrop;
    [SerializeField]                    private RectTransform windowRoot;
    [SerializeField]                    private TMP_Text      titleText;
    [SerializeField]                    private TMP_Text      summaryText;

    [Header("Top Tabs")] [SerializeField] private TitleBtn resumeBtn; // Reused as "Game Settings" tab
    [SerializeField]                     private TitleBtn saveBtn;     // Reused as "System Settings" tab

    [Header("Game Settings Actions")] [SerializeField]
    private TitleBtn autoSaveBtn; // Reused as "resume game"

    [SerializeField] private TitleBtn muteBtn; // Reused as "exit to title"
    [SerializeField] private TitleBtn exitWorldBtn;

    [Header("System Settings Page")] [SerializeField]
    private StartSettingsPanel systemSettingsPanel;
    [SerializeField] private bool selectDefaultTabOnShow = true;

    private bool   _bound;
    private bool   _loggedMissingBindings;
    private bool   _showingSystemPage;
    [SerializeField] private bool showSummaryInGamePage;
    private bool   _windowStyleCached;
    private Color  _windowColor;
    private bool   _windowRaycastTarget;
    private string _lastAction = "Ready.";

    private void Awake()
    {
        Hide();
    }

    public override void Hide()
    {
        _showingSystemPage = false;
        ApplyWindowHostStyle(false);
        if (systemSettingsPanel != null && systemSettingsPanel.IsOpen)
            systemSettingsPanel.Hide();
        base.Hide();
    }

    public override void Show()
    {
        ShowWithDefaultPage(false);
    }

    public void ShowWithDefaultPage(bool showSystemPage)
    {
        if (!EnsureBindings()) return;

        base.Show();
        BindButtons();
        if (showSystemPage)
            OnOpenSystemClicked();
        else
            OnOpenGameSettingsClicked();
    }

    public void RefreshView()
    {
        if (!EnsureBindings()) return;

        SetButtonLabel(resumeBtn,    "Game Settings");
        SetButtonLabel(saveBtn,      "System Settings");
        SetButtonLabel(autoSaveBtn,  "Resume (Esc)");
        SetButtonLabel(exitWorldBtn, "Exit To World");
        SetButtonLabel(muteBtn,      "Exit To Title");

        if (titleText != null)
        {
            titleText.text          = "Game Settings";
            titleText.raycastTarget = false;
            titleText.gameObject.SetActive(!_showingSystemPage);
        }

        if (summaryText != null)
        {
            var state = DataStream.I                   != null ? DataStream.I.CurrentState.ToString() : "-";
            var phase = DataStream.I                   != null ? DataStream.I.CurrentTurnPhase.ToString() : "-";
            var actor = DataStream.I?.CurrentTurnActor != null ? DataStream.I.CurrentTurnActor.CharacterName : "-";

            summaryText.text = $"State: {state} | Phase: {phase} | Actor: {actor} | {_lastAction}";
            summaryText.raycastTarget = false;
            summaryText.gameObject.SetActive(showSummaryInGamePage && !_showingSystemPage);
        }
    }

    public bool TryHandleInnerEscape()
    {
        if (!_showingSystemPage) return false;
        OnOpenGameSettingsClicked();
        return true;
    }

    private void OnDestroy()
    {
        UnbindButtons();
    }

    private void Update()
    {
        if (!isActiveAndEnabled || !_showingSystemPage) return;

        if (systemSettingsPanel != null && systemSettingsPanel.IsOpen) return;
        ShowGameMenuPage();
    }

    private void OnResumeClicked()
    {
        _lastAction = "Resume.";
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
    }

    private void OnOpenGameSettingsClicked() => ShowGameMenuPage();

    private void OnOpenSystemClicked()
    {
        ShowSystemSettingsPage();
    }

    private void OnExitWorldClicked()
    {
        _lastAction = "Return to world.";
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
        GlobalEventCenter?.DS_BackToWorld?.Invoke();
        GlobalUIManager?.SceneFlow?.LoadScene(AppScene.World);
    }

    private void OnExitTitleClicked()
    {
        _lastAction = "Return to title.";
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
        DataStream.I?.EndResumeFromSave();
        GlobalUIManager?.SceneFlow?.LoadScene(AppScene.Start);
    }

    private void ShowGameMenuPage()
    {
        _showingSystemPage = false;
        ApplyWindowHostStyle(false);
        SetTabsActive(true);
        SetGameActionButtonsActive(true);

        if (systemSettingsPanel != null && systemSettingsPanel.IsOpen)
            systemSettingsPanel.Hide();

        RefreshView();
        SelectTabButton(resumeBtn);
    }

    private void ShowSystemSettingsPage()
    {
        if (systemSettingsPanel == null)
        {
            _lastAction = "System settings panel missing.";
            RefreshView();
            return;
        }

        _showingSystemPage = true;
        ApplyWindowHostStyle(true);
        SetTabsActive(true);
        SetGameActionButtonsActive(false);
        systemSettingsPanel.ApplySavedSettingsToRuntime();
        systemSettingsPanel.Show();
        RefreshView();
        SelectTabButton(saveBtn);
    }

    private void SetTabsActive(bool active)
    {
        if (resumeBtn != null) resumeBtn.gameObject.SetActive(active);
        if (saveBtn   != null) saveBtn.gameObject.SetActive(active);
    }

    private void SetGameActionButtonsActive(bool active)
    {
        if (autoSaveBtn  != null) autoSaveBtn.gameObject.SetActive(active);
        if (exitWorldBtn != null) exitWorldBtn.gameObject.SetActive(active);
        if (muteBtn      != null) muteBtn.gameObject.SetActive(active);
    }

    private void BindButtons()
    {
        if (_bound) return;
        _bound = true;

        Bind(resumeBtn,    OnOpenGameSettingsClicked);
        Bind(saveBtn,      OnOpenSystemClicked);
        Bind(autoSaveBtn,  OnResumeClicked);
        Bind(exitWorldBtn, OnExitWorldClicked);
        Bind(muteBtn,      OnExitTitleClicked);
    }

    private void UnbindButtons()
    {
        if (!_bound) return;
        _bound = false;

        Unbind(resumeBtn,    OnOpenGameSettingsClicked);
        Unbind(saveBtn,      OnOpenSystemClicked);
        Unbind(autoSaveBtn,  OnResumeClicked);
        Unbind(exitWorldBtn, OnExitWorldClicked);
        Unbind(muteBtn,      OnExitTitleClicked);
    }

    private bool EnsureBindings()
    {
        if (backdrop   == null) backdrop   = GetComponent<Image>();
        if (windowRoot == null) windowRoot = transform as RectTransform;

        if (titleText == null || summaryText == null)
        {
            var texts                                                = GetComponentsInChildren<TMP_Text>(true);
            if (titleText   == null && texts.Length > 0) titleText   = texts[0];
            if (summaryText == null && texts.Length > 1) summaryText = texts[1];
        }

        AutoResolveButtons();

        var ok = backdrop     != null &&
                 windowRoot   != null &&
                 titleText    != null &&
                 summaryText  != null &&
                 resumeBtn    != null &&
                 saveBtn      != null &&
                 autoSaveBtn  != null &&
                 muteBtn      != null &&
                 exitWorldBtn != null;

        if (ok)
        {
            _loggedMissingBindings = false;
            return true;
        }

        if (_loggedMissingBindings) return false;
        _loggedMissingBindings = true;

        Debug.LogError("[InGameSettingsPanel] Missing bindings. Check InGameSettingsPanel prefab references.");
        return false;
    }

    private void ApplyWindowHostStyle(bool systemPageMode)
    {
        if (windowRoot == null) return;
        var windowImage = windowRoot.GetComponent<Image>();
        if (windowImage == null) return;

        if (!_windowStyleCached)
        {
            _windowStyleCached  = true;
            _windowColor        = windowImage.color;
            _windowRaycastTarget = windowImage.raycastTarget;
        }

        if (!systemPageMode)
        {
            windowImage.color         = _windowColor;
            windowImage.raycastTarget = _windowRaycastTarget;
            return;
        }

        windowImage.color         = new Color(_windowColor.r, _windowColor.g, _windowColor.b, 0f);
        windowImage.raycastTarget = false;
    }

    private void SelectTabButton(TitleBtn button)
    {
        if (!selectDefaultTabOnShow) return;
        if (button?.self == null) return;

        button.self.Select();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button.self.gameObject);
    }

    private void AutoResolveButtons()
    {
        if (resumeBtn != null && saveBtn != null && autoSaveBtn != null && muteBtn != null && exitWorldBtn != null)
            return;

        var allButtons = GetComponentsInChildren<TitleBtn>(true);
        foreach (var btn in allButtons)
        {
            var key = GetButtonKey(btn);

            if (resumeBtn == null && (key.Contains("resume") || key.Contains("continue")))
            {
                resumeBtn = btn;
                continue;
            }

            if (saveBtn == null && key.Contains("save"))
            {
                saveBtn = btn;
                continue;
            }

            if (autoSaveBtn == null && (key.Contains("system") || key.Contains("setting")))
            {
                autoSaveBtn = btn;
                continue;
            }

            if (exitWorldBtn == null &&
                (key.Contains("exit world") || key.Contains("world") || key.Contains("exitworld")))
            {
                exitWorldBtn = btn;
                continue;
            }

            if (muteBtn == null && (key.Contains("exit title") || key.Contains("title") || key.Contains("exittitle")))
            {
                muteBtn = btn;
            }
        }
    }

    private static string GetButtonKey(TitleBtn btn)
    {
        var name = btn       != null ? btn.name : string.Empty;
        var text = btn?.Text != null ? btn.Text.text : string.Empty;
        return $"{name} {text}".ToLowerInvariant();
    }

    private static void Bind(TitleBtn button, UnityAction action)
    {
        if (button?.self == null) return;
        button.self.onClick.RemoveListener(action);
        button.self.onClick.AddListener(action);
    }

    private static void Unbind(TitleBtn button, UnityAction action)
    {
        if (button?.self == null) return;
        button.self.onClick.RemoveListener(action);
    }

    private static void SetButtonLabel(TitleBtn btn, string text)
    {
        if (btn?.Text == null) return;
        btn.Text.text = text;
    }
}
