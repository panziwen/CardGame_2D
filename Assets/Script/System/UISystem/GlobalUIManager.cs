using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GlobalUIManager : CustomSingleton<GlobalUIManager>
{
    [SerializeField]  private Image                       BG;
    [SerializeField]  private bool                        unifyUiToSettingsStyle = true;
    [SerializeField]  private bool                        removeLegacyBackgroundSprites = true;
    [SerializeField]  public  TitleSceneInterface         titlePanel;
    [SerializeField]  public  StartSceneInterface         startPanel;
    [SerializeField]  public  CharacterSelectInterface    characterSelectPanel;
    [SerializeField]  public  TableSceneInterface         npcTablePanel;
    [SerializeField]  public  GameSceneInterfaceInGame    gamePanel_InGame;
    [SerializeField]  public  GameSceneInterfaceNotInGame gamePanel_NotInGame;
    [SerializeField]  public  ContinuePanel               continuePanel;
    [SerializeField]  public  BettingPanel                bettingPanel;
    [SerializeField]  public  BettingRaise                bettingRaise;
    [SerializeField]  public  UITransition                transition;
    [SerializeField]  public  DicePanel                   dicePanel;
    [SerializeField]  public  MagicJokerPanel             magicJokerPanel;
    [SerializeField]  public  InGameSettingsPanel         settingsPanel;
    [SerializeField]  public  StartSettingsPanel          startSettingsPanel;
    [Header("Meta Currency HUD")]
    [SerializeField]  private bool                        enableMetaCurrencyHud = true;
    [SerializeField]  private RectTransform               metaCurrencyHudRoot;
    [SerializeField]  private TMP_Text                    metaCurrencyHudText;
    [SerializeField]  private Vector2                     metaCurrencyHudAnchoredPosition = new(-16f, -16f);
    [SerializeField]  private Vector2                     metaCurrencyHudSize = new(280f, 52f);
    [SerializeField]  private Color                       metaCurrencyHudBackgroundColor = new(0.08f, 0.11f, 0.16f, 0.86f);
    [HideInInspector] public  AllGameUseDataSet           allGameUseDataSet;
    [HideInInspector] public  GameOperation               gameOperation;
    public                    SceneFlowController         SceneFlow;
    private                   bool                        _isTearingDown;
    private                   int                         _lastMetaHudRp = int.MinValue;
    private                   int                         _lastMetaHudToken = int.MinValue;
    private                   AppScene                    _lastMetaHudScene = (AppScene)(-1);
    protected override        bool                        ShouldUseDontDestroyOnLoad => true;

    public void Init(SceneFlowController _sceneFlow, AllGameUseDataSet _allGameUseDataSet, GameOperation _gameOperation)
    {
        SceneFlow         = _sceneFlow;
        allGameUseDataSet = _allGameUseDataSet;
        gameOperation     = _gameOperation;
        EnsureBindings();
        ApplyUnifiedUiTheme();
        RefreshMetaCurrencyHud(force: true);
    }

    /// <summary>
    ///     直接隐藏所有 UI（可在切出后用）
    /// </summary>
    public void HideAllPanel()
    {
        EnsureBindings();
        titlePanel?.Hide();
        startPanel?.Hide();
        characterSelectPanel?.Hide();
        npcTablePanel?.Hide();
        gamePanel_InGame?.Hide();
        gamePanel_NotInGame?.Hide();
        continuePanel?.Hide();
        bettingPanel?.Hide();
        bettingRaise?.Hide();
        dicePanel?.Hide();
        magicJokerPanel?.Hide();
        settingsPanel?.Hide();
        startSettingsPanel?.Hide();
        SetMetaCurrencyHudActive(false);
    }

    public void HideBG()
    {
        EnsureBindings();
        ApplyGlobalBackgroundTheme();
        if (BG != null) BG.gameObject.SetActive(false);
    }

    public void ShowBG()
    {
        EnsureBindings();
        ApplyGlobalBackgroundTheme();
        if (BG != null) BG.gameObject.SetActive(true);
    }

    public void ShowOnly(AppScene scene)
    {
        EnsureBindings();

        // 隐藏所有场景Panel
        HideAllPanel();

        // 显示对应场景Panel
        switch (scene)
        {
            case AppScene.Title:           titlePanel?.Show(); break;
            case AppScene.Start:           startPanel?.Show(); break;
            case AppScene.CharacterSelect:
                characterSelectPanel?.Show();
                gamePanel_NotInGame?.Show();
                break;
            case AppScene.Game:            gamePanel_InGame?.Show(); break;
            case AppScene.World:
                npcTablePanel?.Show();
                gamePanel_NotInGame?.Show();
                break;
            case AppScene.MetaUnlock:
                gamePanel_NotInGame?.Show();
                break;
        }

        ApplyUnifiedUiTheme();
        RefreshMetaCurrencyHud(force: true);

        // 隐藏过渡面板
        // transition.HideInstant();
    }

    public void ShowPanel(SceneInterfacePanel panel)
    {
        EnsureBindings();

        switch (panel)
        {
            case SceneInterfacePanel.BettingPanel:
                Close(SceneInterfacePanel.MagicJokerPanel);
                bettingPanel?.Show();
                ApplyThemeToPanel(bettingPanel);
                break;
            case SceneInterfacePanel.BettingRaise:
                Close(SceneInterfacePanel.MagicJokerPanel);
                bettingRaise?.Show();
                bettingRaise?.SetBet();
                ApplyThemeToPanel(bettingRaise);
                break;
            case SceneInterfacePanel.DicePanel:
                Close(SceneInterfacePanel.BettingPanel);
                Close(SceneInterfacePanel.MagicJokerPanel);
                var player = DataStream.I?.PlayerAtt;
                dicePanel?.SetDice(player?.dicePackger);
                dicePanel?.Show();
                ApplyThemeToPanel(dicePanel);
                break;
            case SceneInterfacePanel.MagicJokerPanel:
                Close(SceneInterfacePanel.BettingPanel);
                Close(SceneInterfacePanel.BettingRaise);
                Close(SceneInterfacePanel.DicePanel);
                EnsureMagicJokerPanelRuntime()?.Show();
                magicJokerPanel?.RefreshView();
                ApplyThemeToPanel(magicJokerPanel);
                break;
            case SceneInterfacePanel.SettingsPanel:
                Close(SceneInterfacePanel.BettingPanel);
                Close(SceneInterfacePanel.BettingRaise);
                Close(SceneInterfacePanel.DicePanel);
                Close(SceneInterfacePanel.MagicJokerPanel);
                EnsureSettingsPanelRuntime()?.Show();
                settingsPanel?.RefreshView();
                ApplyThemeToPanel(settingsPanel);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(panel), panel, null);
        }
    }

    public void Close(SceneInterfacePanel panel)
    {
        EnsureBindings();

        switch (panel)
        {
            case SceneInterfacePanel.BettingPanel:
                bettingPanel?.Hide();
                break;
            case SceneInterfacePanel.BettingRaise:
                bettingRaise?.Hide();
                break;
            case SceneInterfacePanel.DicePanel:
                dicePanel?.Hide();
                break;
            case SceneInterfacePanel.MagicJokerPanel:
                magicJokerPanel?.Hide();
                break;
            case SceneInterfacePanel.SettingsPanel:
                settingsPanel?.Hide();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(panel), panel, null);
        }
    }

    private void EnsureBindings()
    {
        if (_isTearingDown) return;

        if (allGameUseDataSet == null)
        {
            if (GameManager.TryGetExisting(out var manager) && manager != null && manager.allGameUseDataSet != null)
                allGameUseDataSet = manager.allGameUseDataSet;
        }

        if (gameOperation == null)
        {
            if (GameManager.TryGetExisting(out var manager) && manager != null && manager.gameOperation != null)
                gameOperation = manager.gameOperation;
        }
    }

    public MagicJokerPanel EnsureMagicJokerPanelRuntime()
    {
        EnsureBindings();
        if (magicJokerPanel  != null) return magicJokerPanel;
        if (gamePanel_InGame == null) return null;

        magicJokerPanel = gamePanel_InGame.GetComponentInChildren<MagicJokerPanel>(true);
        if (magicJokerPanel == null)
            Debug.LogError("[GlobalUIManager] MagicJokerPanel prefab instance is missing under GameSceneInterfaceInGame.");
        return magicJokerPanel;
    }

    public InGameSettingsPanel EnsureSettingsPanelRuntime()
    {
        EnsureBindings();
        if (settingsPanel != null) return settingsPanel;
        if (gamePanel_InGame == null)
        {
            Debug.LogWarning("[GlobalUIManager] InGameSettingsPanel missing: GameSceneInterfaceInGame not found.");
            return null;
        }

        settingsPanel = gamePanel_InGame.GetComponentInChildren<InGameSettingsPanel>(true);
        if (settingsPanel != null) return settingsPanel;

        Debug.LogError("[GlobalUIManager] InGameSettingsPanel prefab instance is missing under GameSceneInterfaceInGame.");
        return settingsPanel;
    }

    public StartSettingsPanel EnsureStartSettingsPanelRuntime()
    {
        EnsureBindings();
        if (startSettingsPanel != null) return startSettingsPanel;

        if (startPanel != null)
        {
            startSettingsPanel = startPanel.GetComponentInChildren<StartSettingsPanel>(true);
            if (startSettingsPanel != null) return startSettingsPanel;
        }

        var candidates = UnityEngine.Object.FindObjectsByType<StartSettingsPanel>(FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        for (var i = 0; i < candidates.Length; i++)
        {
            var candidate = candidates[i];
            if (candidate == null) continue;
            if (candidate.name.Contains("SystemSettingsPanel", StringComparison.OrdinalIgnoreCase)) continue;
            startSettingsPanel = candidate;
            return startSettingsPanel;
        }

        if (candidates.Length > 0)
            startSettingsPanel = candidates[0];

        if (startSettingsPanel == null)
            Debug.LogWarning("[GlobalUIManager] StartSettingsPanel is missing in current UI hierarchy.");
        return startSettingsPanel;
    }

    protected override void OnApplicationQuit()
    {
        _isTearingDown = true;
        base.OnApplicationQuit();
    }

    protected override void OnDestroy()
    {
        _isTearingDown = true;
        base.OnDestroy();
    }

    private void Update()
    {
        if (_isTearingDown || !Application.isPlaying) return;

        RefreshMetaCurrencyHud();
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        HandleEscapeShortcut();
    }

    private void HandleEscapeShortcut()
    {
        EnsureBindings();
        var scene = ResolveSceneForEscapeShortcut();
        if (scene == AppScene.Game)
        {
            HandleEscapeInGame();
            return;
        }

        HandleEscapeOutsideGame();
    }

    private void HandleEscapeInGame()
    {
        EnsureSettingsPanelRuntime();
        if (IsPanelActuallyOpen(continuePanel)) return;

        if (IsPanelActuallyOpen(settingsPanel))
        {
            if (settingsPanel.TryHandleInnerEscape())
                return;
            Close(SceneInterfacePanel.SettingsPanel);
            return;
        }

        if (IsPanelActuallyOpen(startSettingsPanel))
            startSettingsPanel.Hide();
        ShowPanel(SceneInterfacePanel.SettingsPanel);
    }

    private void HandleEscapeOutsideGame()
    {
        var startSettings = EnsureStartSettingsPanelRuntime();

        if (IsPanelActuallyOpen(settingsPanel))
            Close(SceneInterfacePanel.SettingsPanel);

        if (IsPanelActuallyOpen(startSettings))
        {
            startSettings.Hide();
            return;
        }

        if (startSettings == null)
            return;

        startSettings.ApplySavedSettingsToRuntime();
        startSettings.Show();
        ApplyThemeToPanel(startSettings);
    }

    private AppScene ResolveSceneForEscapeShortcut()
    {
        if (SceneFlow != null)
            return SceneFlow.CurrentScene;

        if (gamePanel_InGame != null && gamePanel_InGame.gameObject.activeInHierarchy)
            return AppScene.Game;
        if (characterSelectPanel != null && characterSelectPanel.gameObject.activeInHierarchy)
            return AppScene.CharacterSelect;
        if (gamePanel_NotInGame != null && gamePanel_NotInGame.gameObject.activeInHierarchy)
        {
            if (npcTablePanel == null || !npcTablePanel.gameObject.activeInHierarchy)
                return AppScene.MetaUnlock;
            return AppScene.World;
        }
        if (startPanel != null && startPanel.gameObject.activeInHierarchy)
            return AppScene.Start;
        if (titlePanel != null && titlePanel.gameObject.activeInHierarchy)
            return AppScene.Title;

        return AppScene.Start;
    }

    private static bool IsPanelActuallyOpen(BaseUI panel)
    {
        return panel != null && panel.IsOpen && panel.gameObject.activeInHierarchy;
    }

    private void ApplyUnifiedUiTheme()
    {
        if (!unifyUiToSettingsStyle) return;

        ApplyGlobalBackgroundTheme();
        // Keep title scene panel in original authored style.
        ApplyThemeToPanel(startPanel);
        ApplyThemeToPanel(characterSelectPanel);
        ApplyThemeToPanel(npcTablePanel);
        ApplyThemeToPanel(gamePanel_InGame);
        ApplyThemeToPanel(gamePanel_NotInGame);
        ApplyThemeToPanel(continuePanel);
        ApplyThemeToPanel(bettingPanel);
        ApplyThemeToPanel(bettingRaise);
        ApplyThemeToPanel(dicePanel);
        ApplyThemeToPanel(magicJokerPanel);
        ApplyThemeToPanel(settingsPanel);
        ApplyThemeToPanel(startSettingsPanel);
    }

    private void ApplyGlobalBackgroundTheme()
    {
        if (!unifyUiToSettingsStyle) return;
        UIRuntimeTheme.ApplyGlobalBackground(BG, removeLegacyBackgroundSprites);
    }

    private void ApplyThemeToPanel(BaseUI panel)
    {
        if (!unifyUiToSettingsStyle || panel == null) return;
        UIRuntimeTheme.ApplyPanelTheme(panel.transform, removeLegacyBackgroundSprites);
    }

    private void RefreshMetaCurrencyHud(bool force = false)
    {
        if (!enableMetaCurrencyHud)
        {
            SetMetaCurrencyHudActive(false);
            return;
        }

        if (!HasVisibleScenePanel())
        {
            SetMetaCurrencyHudActive(false);
            return;
        }

        var scene = ResolveSceneForEscapeShortcut();
        if (!ShouldShowMetaCurrencyHud(scene))
        {
            SetMetaCurrencyHudActive(false);
            return;
        }

        EnsureMetaCurrencyHudRuntime();
        if (metaCurrencyHudRoot == null || metaCurrencyHudText == null)
            return;

        ApplyMetaCurrencyHudLayout();
        metaCurrencyHudRoot.SetAsLastSibling();
        SetMetaCurrencyHudActive(true);

        var rp = Mathf.Max(0, DataStream.I?.MetaProgress?.RP ?? 0);
        var token = Mathf.Max(0, DataStream.I?.MetaProgress?.BossToken ?? 0);
        if (!force && rp == _lastMetaHudRp && token == _lastMetaHudToken && scene == _lastMetaHudScene)
            return;

        _lastMetaHudRp = rp;
        _lastMetaHudToken = token;
        _lastMetaHudScene = scene;
        metaCurrencyHudText.text = $"RP {rp} | BossToken {token}";
    }

    private static bool ShouldShowMetaCurrencyHud(AppScene scene)
    {
        return scene != AppScene.Title;
    }

    private bool HasVisibleScenePanel()
    {
        if (IsScenePanelVisible(titlePanel)) return true;
        if (IsScenePanelVisible(startPanel)) return true;
        if (IsScenePanelVisible(characterSelectPanel)) return true;
        if (IsScenePanelVisible(npcTablePanel)) return true;
        if (IsScenePanelVisible(gamePanel_InGame)) return true;
        if (IsScenePanelVisible(gamePanel_NotInGame)) return true;
        return false;
    }

    private static bool IsScenePanelVisible(BaseUI panel)
    {
        return panel != null && panel.gameObject.activeInHierarchy;
    }

    private void SetMetaCurrencyHudActive(bool active)
    {
        if (metaCurrencyHudRoot == null) return;
        if (metaCurrencyHudRoot.gameObject.activeSelf == active) return;
        metaCurrencyHudRoot.gameObject.SetActive(active);
    }

    private void EnsureMetaCurrencyHudRuntime()
    {
        if (metaCurrencyHudRoot == null)
        {
            var rootGo = new GameObject("MetaCurrencyHUD_Auto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootGo.transform.SetParent(transform, false);
            metaCurrencyHudRoot = (RectTransform)rootGo.transform;
        }

        var rootImage = metaCurrencyHudRoot.GetComponent<Image>();
        if (rootImage == null)
            rootImage = metaCurrencyHudRoot.gameObject.AddComponent<Image>();
        rootImage.color = metaCurrencyHudBackgroundColor;
        rootImage.raycastTarget = false;

        var canvas = metaCurrencyHudRoot.GetComponent<Canvas>();
        if (canvas == null)
            canvas = metaCurrencyHudRoot.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 260;

        var raycaster = metaCurrencyHudRoot.GetComponent<GraphicRaycaster>();
        if (raycaster == null)
            raycaster = metaCurrencyHudRoot.gameObject.AddComponent<GraphicRaycaster>();
        raycaster.enabled = false;

        if (metaCurrencyHudText == null)
        {
            var textRect = metaCurrencyHudRoot.Find("Text") as RectTransform;
            if (textRect == null)
            {
                var textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                textRect = (RectTransform)textGo.transform;
                textRect.SetParent(metaCurrencyHudRoot, false);
            }

            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 6f);
            textRect.offsetMax = new Vector2(-12f, -6f);

            var text = textRect.GetComponent<TextMeshProUGUI>();
            if (text == null)
                text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.fontSize = 20f;
            text.enableWordWrapping = false;
            text.raycastTarget = false;

            var template = GetComponentInChildren<TextMeshProUGUI>(true);
            if (template != null)
            {
                text.font = template.font;
                text.fontSharedMaterial = template.fontSharedMaterial;
                text.color = template.color;
            }
            else
            {
                text.color = Color.white;
            }

            metaCurrencyHudText = text;
        }
    }

    private void ApplyMetaCurrencyHudLayout()
    {
        if (metaCurrencyHudRoot == null) return;
        metaCurrencyHudRoot.anchorMin = new Vector2(1f, 1f);
        metaCurrencyHudRoot.anchorMax = new Vector2(1f, 1f);
        metaCurrencyHudRoot.pivot = new Vector2(1f, 1f);
        metaCurrencyHudRoot.anchoredPosition = metaCurrencyHudAnchoredPosition;
        metaCurrencyHudRoot.sizeDelta = metaCurrencyHudSize;
    }
}
