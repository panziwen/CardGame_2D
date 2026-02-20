using System;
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
    [HideInInspector] public  AllGameUseDataSet           allGameUseDataSet;
    [HideInInspector] public  GameOperation               gameOperation;
    public                    SceneFlowController         SceneFlow;
    private                   bool                        _isTearingDown;
    protected override        bool                        ShouldUseDontDestroyOnLoad => true;

    public void Init(SceneFlowController _sceneFlow, AllGameUseDataSet _allGameUseDataSet, GameOperation _gameOperation)
    {
        SceneFlow         = _sceneFlow;
        allGameUseDataSet = _allGameUseDataSet;
        gameOperation     = _gameOperation;
        EnsureBindings();
        ApplyUnifiedUiTheme();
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
            case AppScene.CharacterSelect: characterSelectPanel?.Show(); break;
            case AppScene.Game:            gamePanel_InGame?.Show(); break;
            case AppScene.World:
                npcTablePanel?.Show();
                gamePanel_NotInGame?.Show();
                break;
        }

        ApplyUnifiedUiTheme();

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
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        HandleEscapeShortcut();
    }

    private void HandleEscapeShortcut()
    {
        EnsureBindings();
        if (gamePanel_InGame == null) return;
        if (IsPanelActuallyOpen(continuePanel)) return;

        if (IsPanelActuallyOpen(settingsPanel))
        {
            if (settingsPanel.TryHandleInnerEscape())
                return;
            Close(SceneInterfacePanel.SettingsPanel);
            return;
        }

        if (IsPanelActuallyOpen(bettingRaise))
        {
            Close(SceneInterfacePanel.BettingRaise);
            return;
        }

        if (IsPanelActuallyOpen(bettingPanel))
        {
            Close(SceneInterfacePanel.BettingPanel);
            return;
        }

        if (IsPanelActuallyOpen(dicePanel))
        {
            Close(SceneInterfacePanel.DicePanel);
            return;
        }

        if (IsPanelActuallyOpen(magicJokerPanel))
        {
            Close(SceneInterfacePanel.MagicJokerPanel);
            return;
        }

        ShowPanel(SceneInterfacePanel.SettingsPanel);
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
}
