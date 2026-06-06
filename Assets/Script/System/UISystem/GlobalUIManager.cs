using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GlobalUIManager : CustomSingleton<GlobalUIManager>
{
    [SerializeField] private Image                       BG;
    [SerializeField] public  TitleSceneInterface         titlePanel;
    [SerializeField] public  StartSceneInterface         startPanel;
    [SerializeField] public  CharacterSelectInterface    characterSelectPanel;
    [SerializeField] public  TableSceneInterface         npcTablePanel;
    [SerializeField] public  GameSceneInterfaceInGame    gamePanel_InGame;
    [SerializeField] public  GameSceneInterfaceNotInGame gamePanel_NotInGame;
    [SerializeField] public  ContinuePanel               continuePanel;
    [SerializeField] public  BettingPanel                bettingPanel;
    [SerializeField] public  BettingRaise                bettingRaise;
    [SerializeField] public  UITransition                transition;
    [SerializeField] public  DicePanel                   dicePanel;
    [SerializeField] public  MagicJokerPanel             magicJokerPanel;
    [SerializeField] public  InGameSettingsPanel         settingsPanel;
    [SerializeField] public  StartSettingsPanel          startSettingsPanel;
    [SerializeField] public  DemoEndPanel                demoEndPanel;

    [Header("Meta Currency HUD")] [SerializeField]
    private bool enableMetaCurrencyHud = true;

    [SerializeField]  private RectTransform       metaCurrencyHudRoot;
    [SerializeField]  private TMP_Text            metaCurrencyHudText;
    [HideInInspector] public  AllGameUseDataSet   allGameUseDataSet;
    [HideInInspector] public  GameOperation       gameOperation;
    private                   bool                _isTearingDown;
    private                   int                 _lastMetaHudFate   = int.MinValue;
    private                   AppScene            _lastMetaHudScene  = (AppScene)(-1);
    private                   int                 _lastMetaHudTrophy = int.MinValue;
    private                   bool                _loggedMissingMetaHudBindings;
    public                    SceneFlowController SceneFlow;
    protected override        bool                ShouldUseDontDestroyOnLoad => true;

    private void Update()
    {
        if (_isTearingDown || !Application.isPlaying) return;

        RefreshMetaCurrencyHud();
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        HandleEscapeShortcut();
    }

    protected override void OnDestroy()
    {
        _isTearingDown = true;
        base.OnDestroy();
    }

    protected override void OnApplicationQuit()
    {
        _isTearingDown = true;
        base.OnApplicationQuit();
    }

    public void Init(SceneFlowController _sceneFlow, AllGameUseDataSet _allGameUseDataSet, GameOperation _gameOperation)
    {
        SceneFlow         = _sceneFlow;
        allGameUseDataSet = _allGameUseDataSet;
        gameOperation     = _gameOperation;
        EnsureBindings();
        RefreshMetaCurrencyHud(true);
        DontDestroyOnLoad(gameObject);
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
        if (BG != null) BG.gameObject.SetActive(false);
    }

    public void ShowBG()
    {
        EnsureBindings();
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
            case AppScene.Title: titlePanel?.Show(); break;
            case AppScene.Start: startPanel?.Show(); break;
            case AppScene.CharacterSelect:
                characterSelectPanel?.Show();
                gamePanel_NotInGame?.Show();
                break;
            case AppScene.Game: gamePanel_InGame?.Show(); break;
            case AppScene.World:
                npcTablePanel?.Show();
                gamePanel_NotInGame?.Show();
                break;
            case AppScene.MetaUnlock:
                gamePanel_NotInGame?.Show();
                break;
        }

        RefreshMetaCurrencyHud(true);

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
                break;
            case SceneInterfacePanel.BettingRaise:
                Close(SceneInterfacePanel.MagicJokerPanel);
                bettingRaise?.Show();
                bettingRaise?.SetBet();
                break;
            case SceneInterfacePanel.DicePanel:
                Close(SceneInterfacePanel.BettingPanel);
                Close(SceneInterfacePanel.MagicJokerPanel);
                var player = DataStream.I?.PlayerAtt;
                dicePanel?.SetDice(player?.dicePackger);
                dicePanel?.Show();
                break;
            case SceneInterfacePanel.MagicJokerPanel:
                Close(SceneInterfacePanel.BettingPanel);
                Close(SceneInterfacePanel.BettingRaise);
                Close(SceneInterfacePanel.DicePanel);
                EnsureMagicJokerPanelRuntime()?.Show();
                magicJokerPanel?.RefreshView();
                break;
            case SceneInterfacePanel.SettingsPanel:
                Close(SceneInterfacePanel.BettingPanel);
                Close(SceneInterfacePanel.BettingRaise);
                Close(SceneInterfacePanel.DicePanel);
                Close(SceneInterfacePanel.MagicJokerPanel);
                var scene                   = ResolveSceneForEscapeShortcut();
                var openSystemPageByDefault = scene != AppScene.Game;
                EnsureSettingsPanelRuntime()?.ShowWithDefaultPage(openSystemPageByDefault);
                settingsPanel?.RefreshView();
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
            if (GameManager.TryGetExisting(out var manager) && manager != null && manager.allGameUseDataSet != null)
                allGameUseDataSet = manager.allGameUseDataSet;

        if (gameOperation == null)
            if (GameManager.TryGetExisting(out var manager) && manager != null && manager.gameOperation != null)
                gameOperation = manager.gameOperation;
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

        var candidates = FindObjectsByType<StartSettingsPanel>(FindObjectsInactive.Include,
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
        if (IsPanelActuallyOpen(settingsPanel))
        {
            Close(SceneInterfacePanel.SettingsPanel);
            return;
        }

        ShowPanel(SceneInterfacePanel.SettingsPanel);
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

        metaCurrencyHudRoot.SetAsLastSibling();
        SetMetaCurrencyHudActive(true);

        var fate   = Mathf.Max(0, DataStream.I?.MetaProgress?.FatePointBalance ?? 0);
        var trophy = Mathf.Max(0, DataStream.I?.MetaProgress?.Trophies?.Count  ?? 0);
        if (!force && fate == _lastMetaHudFate && trophy == _lastMetaHudTrophy && scene == _lastMetaHudScene)
            return;

        _lastMetaHudFate         = fate;
        _lastMetaHudTrophy       = trophy;
        _lastMetaHudScene        = scene;
        metaCurrencyHudText.text = $"Fate {fate} | Trophy {trophy}";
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
        if (metaCurrencyHudRoot                       == null) return;
        if (metaCurrencyHudRoot.gameObject.activeSelf == active) return;
        metaCurrencyHudRoot.gameObject.SetActive(active);
    }

    private void EnsureMetaCurrencyHudRuntime()
    {
        AutoResolveMetaCurrencyHudBindings();
        if (metaCurrencyHudRoot != null && metaCurrencyHudText != null)
        {
            _loggedMissingMetaHudBindings = false;
            return;
        }

        if (_loggedMissingMetaHudBindings) return;
        _loggedMissingMetaHudBindings = true;
        Debug.LogWarning("[GlobalUIManager] Missing MetaCurrencyHUD bindings. HUD feature will stay disabled.");
    }

    private void AutoResolveMetaCurrencyHudBindings()
    {
        if (metaCurrencyHudRoot == null)
        {
            metaCurrencyHudRoot =   FindRectByName(transform, "MetaCurrencyHUD");
            metaCurrencyHudRoot ??= FindRectByName(transform, "MetaCurrencyHUD_Auto");
            metaCurrencyHudRoot ??= FindRectByName(transform, "MetaCurrencyHud");
            metaCurrencyHudRoot ??= FindRectByName(transform, "MetaCurrencyHUDRoot");
        }

        if (metaCurrencyHudText == null && metaCurrencyHudRoot != null)
            metaCurrencyHudText = metaCurrencyHudRoot.GetComponentInChildren<TMP_Text>(true);
    }

    private static RectTransform FindRectByName(Transform root, string name)
    {
        if (root == null || string.IsNullOrWhiteSpace(name))
            return null;

        var all = root.GetComponentsInChildren<RectTransform>(true);
        for (var i = 0; i < all.Length; i++)
        {
            var rect = all[i];
            if (rect == null) continue;
            if (!string.Equals(rect.name, name, StringComparison.Ordinal)) continue;
            return rect;
        }

        return null;
    }
}
