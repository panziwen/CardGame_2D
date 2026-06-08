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
    [SerializeField]                      private TitleBtn saveBtn;   // Reused as "System Settings" tab

    [Header("Game Settings Actions")] [SerializeField]
    private TitleBtn autoSaveBtn; // Reused as "resume game"

    [SerializeField] private TitleBtn muteBtn; // Reused as "exit to title"
    [SerializeField] private TitleBtn exitWorldBtn;
#if DEMO_BUILD
    [SerializeField] private TitleBtn wishlistBtn;
#endif

    [Header("System Settings Page")] [SerializeField]
    private StartSettingsPanel systemSettingsPanel;

    [SerializeField] private bool selectDefaultTabOnShow = true;
    [SerializeField] private bool showSummaryInGamePage;

    private bool   _bound;
    private string _lastAction = "Ready.";
    private bool   _loggedMissingBindings;
    private bool   _showingSystemPage;
    private bool   _windowImageEnabled;
    private bool   _windowRaycastTarget;
    private bool   _windowStyleCached;

    private void Awake()
    {
        Hide();
    }

    private void Update()
    {
        if (!isActiveAndEnabled || !_showingSystemPage) return;

        if (systemSettingsPanel != null && systemSettingsPanel.IsOpen) return;
        ShowGameMenuPage();
    }

    private void OnDestroy()
    {
        UnbindButtons();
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
#if DEMO_BUILD
        SetButtonLabel(wishlistBtn,  "加入愿望单");
#endif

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

            summaryText.text          = $"State: {state} | Phase: {phase} | Actor: {actor} | {_lastAction}";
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

    private void OnResumeClicked()
    {
        _lastAction = "Resume.";
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
    }

    private void OnOpenGameSettingsClicked()
    {
        ShowGameMenuPage();
    }

    private void OnOpenSystemClicked()
    {
        ShowSystemSettingsPage();
    }

    private void OnExitWorldClicked()
    {
        _lastAction = "Return to world.";
        SaveSystemSever.I?.AbandonActiveChallenge("settings_exit_to_world", false);
        SaveSystemSever.I?.Save(true);
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
        GlobalEventCenter?.GameBackToWorld?.Invoke();
        GlobalUIManager?.SceneFlow?.LoadScene(AppScene.World);
    }

#if DEMO_BUILD
    private static readonly string SteamWishlistUrl = "https://store.steampowered.com/app/xxxxx"; // TODO: 替换为实际 Steam App ID

    private void OnAddToWishlistClicked()
    {
        _lastAction = "Opening wishlist URL.";
        Application.OpenURL(SteamWishlistUrl);
    }
#endif

    private void OnExitTitleClicked()
    {
        _lastAction = "Return to title.";
        SaveSystemSever.I?.AbandonActiveChallenge("settings_exit_to_title", false);
        SaveSystemSever.I?.Save(true);
        GlobalUIManager?.Close(SceneInterfacePanel.SettingsPanel);
        GlobalEventCenter?.GameBackToWorld?.Invoke();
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
#if DEMO_BUILD
        if (wishlistBtn  != null) wishlistBtn.gameObject.SetActive(active);
#endif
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
#if DEMO_BUILD
        Bind(wishlistBtn,  OnAddToWishlistClicked);
#endif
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
#if DEMO_BUILD
        Unbind(wishlistBtn,  OnAddToWishlistClicked);
#endif
    }

    private bool EnsureBindings()
    {
        if (backdrop   == null) backdrop   = GetComponent<Image>();
        if (windowRoot == null) windowRoot = transform as RectTransform;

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
            _windowStyleCached   = true;
            _windowImageEnabled  = windowImage.enabled;
            _windowRaycastTarget = windowImage.raycastTarget;
        }

        if (!systemPageMode)
        {
            windowImage.enabled       = _windowImageEnabled;
            windowImage.raycastTarget = _windowRaycastTarget;
            return;
        }

        windowImage.enabled       = false;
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
