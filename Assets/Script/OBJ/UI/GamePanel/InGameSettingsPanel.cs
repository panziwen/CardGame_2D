using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class InGameSettingsPanel : BaseUI
{
    [Header("Layout")] [SerializeField] private Image         backdrop;
    [SerializeField]                    private RectTransform windowRoot;
    [SerializeField]                    private TMP_Text      titleText;
    [SerializeField]                    private TMP_Text      summaryText;

    [Header("Game Menu Buttons")] [SerializeField]
    private TitleBtn resumeBtn;

    [SerializeField] private TitleBtn saveBtn;
    [SerializeField] private TitleBtn autoSaveBtn; // Reused as "open system settings"
    [SerializeField] private TitleBtn muteBtn;     // Reused as "exit to title"
    [SerializeField] private TitleBtn exitWorldBtn;

    [Header("System Settings Page")] [SerializeField]
    private StartSettingsPanel systemSettingsPanel;

    private bool   _bound;
    private bool   _loggedMissingBindings;
    private bool   _showingSystemPage;
    private string _lastAction = "Ready.";

    private void Awake()
    {
        Hide();
    }

    public override void Show()
    {
        if (!EnsureBindings()) return;

        base.Show();
        BindButtons();

        if (ShouldShowSystemPageByDefault())
            ShowSystemSettingsPage();
        else
            ShowGameMenuPage();
    }

    public void RefreshView()
    {
        if (!EnsureBindings()) return;

        SetButtonLabel(resumeBtn,    "Resume (Esc)");
        SetButtonLabel(saveBtn,      "Save Now");
        SetButtonLabel(autoSaveBtn,  "System Settings");
        SetButtonLabel(exitWorldBtn, "Exit To World");
        SetButtonLabel(muteBtn,      "Exit To Title");

        if (titleText != null)
        {
            titleText.text          = _showingSystemPage ? "System Settings" : "Pause Menu";
            titleText.raycastTarget = false;
        }

        if (summaryText != null)
        {
            var state = DataStream.I                   != null ? DataStream.I.CurrentState.ToString() : "-";
            var phase = DataStream.I                   != null ? DataStream.I.CurrentTurnPhase.ToString() : "-";
            var actor = DataStream.I?.CurrentTurnActor != null ? DataStream.I.CurrentTurnActor.CharacterName : "-";

            summaryText.text = _showingSystemPage
                                   ? "Audio / language / resolution settings are here."
                                   : $"State: {state} | Phase: {phase} | Actor: {actor} | {_lastAction}";
            summaryText.raycastTarget = false;
        }
    }

    public bool TryHandleInnerEscape()
    {
        if (!_showingSystemPage) return false;

        if (ShouldShowSystemPageByDefault())
            return false;

        ShowGameMenuPage();
        return true;
    }

    private void OnDestroy()
    {
        UnbindButtons();
    }

    private void Update()
    {
        if (!isActiveAndEnabled || !_showingSystemPage) return;

        if (systemSettingsPanel != null && systemSettingsPanel.IsOpen)
            return;

        if (ShouldShowSystemPageByDefault())
        {
            _showingSystemPage = false;
            Hide();
            return;
        }

        ShowGameMenuPage();
    }

    private void OnResumeClicked()
    {
        _lastAction = "Resume.";
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
    }

    private void OnSaveClicked()
    {
        SaveSystemSever.I?.Save(force: true);
        _lastAction = "Manual save completed.";
        RefreshView();
    }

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
        SetGameMenuButtonsActive(true);

        if (systemSettingsPanel != null && systemSettingsPanel.IsOpen)
            systemSettingsPanel.Hide();

        RefreshView();
    }

    private void ShowSystemSettingsPage()
    {
        EnsureSystemSettingsPanel();
        if (systemSettingsPanel == null)
        {
            _lastAction = "System settings panel missing.";
            RefreshView();
            return;
        }

        _showingSystemPage = true;
        SetGameMenuButtonsActive(false);
        systemSettingsPanel.ApplySavedSettingsToRuntime();
        systemSettingsPanel.Show();
        RefreshView();
    }

    private bool ShouldShowSystemPageByDefault()
    {
        var flow = GlobalUIManager?.SceneFlow;
        if (flow == null) return false;

        return flow.CurrentScene != AppScene.Game;
    }

    private void SetGameMenuButtonsActive(bool active)
    {
        if (resumeBtn    != null) resumeBtn.gameObject.SetActive(active);
        if (saveBtn      != null) saveBtn.gameObject.SetActive(active);
        if (autoSaveBtn  != null) autoSaveBtn.gameObject.SetActive(active);
        if (exitWorldBtn != null) exitWorldBtn.gameObject.SetActive(active);
        if (muteBtn      != null) muteBtn.gameObject.SetActive(active);
    }

    private void EnsureSystemSettingsPanel()
    {
        if (systemSettingsPanel != null) return;

        systemSettingsPanel = GetComponentInChildren<StartSettingsPanel>(true);
        if (systemSettingsPanel != null) return;

        var template = GetComponentInChildren<TMP_Text>(true);
        systemSettingsPanel = StartSettingsPanel.EnsureRuntimePanel(transform, template);
    }

    private void BindButtons()
    {
        if (_bound) return;
        _bound = true;

        Bind(resumeBtn,    OnResumeClicked);
        Bind(saveBtn,      OnSaveClicked);
        Bind(autoSaveBtn,  OnOpenSystemClicked);
        Bind(exitWorldBtn, OnExitWorldClicked);
        Bind(muteBtn,      OnExitTitleClicked);
    }

    private void UnbindButtons()
    {
        if (!_bound) return;
        _bound = false;

        Unbind(resumeBtn,    OnResumeClicked);
        Unbind(saveBtn,      OnSaveClicked);
        Unbind(autoSaveBtn,  OnOpenSystemClicked);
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
