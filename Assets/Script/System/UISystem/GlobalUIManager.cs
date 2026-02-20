using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class GlobalUIManager : CustomSingleton<GlobalUIManager>
{
    [SerializeField]  private Image                       BG;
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
    [HideInInspector] public  AllGameUseDataSet           allGameUseDataSet;
    [HideInInspector] public  GameOperation               gameOperation;
    public                    SceneFlowController         SceneFlow;
    private                   bool                        _triedBootstrapFromPrefab;
    private                   bool                        _isTearingDown;
    protected override        bool                        ShouldUseDontDestroyOnLoad => false;

    public void Init(SceneFlowController _sceneFlow, AllGameUseDataSet _allGameUseDataSet, GameOperation _gameOperation)
    {
        SceneFlow         = _sceneFlow;
        allGameUseDataSet = _allGameUseDataSet;
        gameOperation     = _gameOperation;
        EnsureBindings();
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
            case AppScene.Title:           titlePanel?.Show(); break;
            case AppScene.Start:           startPanel?.Show(); break;
            case AppScene.CharacterSelect: characterSelectPanel?.Show(); break;
            case AppScene.Game:            gamePanel_InGame?.Show(); break;
            case AppScene.World:
                npcTablePanel?.Show();
                gamePanel_NotInGame?.Show();
                break;
        }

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

        titlePanel           ??= FindAny<TitleSceneInterface>();
        startPanel           ??= FindAny<StartSceneInterface>();
        characterSelectPanel ??= FindAny<CharacterSelectInterface>();
        npcTablePanel        ??= FindAny<TableSceneInterface>();
        gamePanel_InGame     ??= FindAny<GameSceneInterfaceInGame>();
        gamePanel_NotInGame  ??= FindAny<GameSceneInterfaceNotInGame>();
        continuePanel        ??= FindAny<ContinuePanel>();
        bettingPanel         ??= FindAny<BettingPanel>();
        bettingRaise         ??= FindAny<BettingRaise>();
        transition           ??= FindAny<UITransition>();
        dicePanel            ??= FindAny<DicePanel>();
        magicJokerPanel      ??= FindAny<MagicJokerPanel>();

        if (NeedBootstrapUI() && !_triedBootstrapFromPrefab)
        {
            TryBootstrapFromPrefab();

            // Re-scan once after bootstrap.
            titlePanel           ??= FindAny<TitleSceneInterface>();
            startPanel           ??= FindAny<StartSceneInterface>();
            characterSelectPanel ??= FindAny<CharacterSelectInterface>();
            npcTablePanel        ??= FindAny<TableSceneInterface>();
            gamePanel_InGame     ??= FindAny<GameSceneInterfaceInGame>();
            gamePanel_NotInGame  ??= FindAny<GameSceneInterfaceNotInGame>();
            continuePanel        ??= FindAny<ContinuePanel>();
            bettingPanel         ??= FindAny<BettingPanel>();
            bettingRaise         ??= FindAny<BettingRaise>();
            transition           ??= FindAny<UITransition>();
            dicePanel            ??= FindAny<DicePanel>();
            magicJokerPanel      ??= FindAny<MagicJokerPanel>();
        }

        if (BG == null)
        {
            var allImages = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var image in allImages)
            {
                if (image != null && image.name == "BG")
                {
                    BG = image;
                    break;
                }
            }
        }
    }

    private static TUI FindAny<TUI>() where TUI : UnityEngine.Object
    {
        return FindFirstObjectByType<TUI>(FindObjectsInactive.Include);
    }

    private bool NeedBootstrapUI()
    {
        return titlePanel          == null ||
               startPanel          == null ||
               gamePanel_InGame    == null ||
               gamePanel_NotInGame == null ||
               transition          == null;
    }

    public MagicJokerPanel EnsureMagicJokerPanelRuntime()
    {
        EnsureBindings();
        if (magicJokerPanel != null) return magicJokerPanel;
        if (gamePanel_InGame == null) return null;

        magicJokerPanel = gamePanel_InGame.GetComponentInChildren<MagicJokerPanel>(true);
        if (magicJokerPanel != null) return magicJokerPanel;

        var go = new GameObject("MagicJokerPanel_Auto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
                                typeof(MagicJokerPanel));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(gamePanel_InGame.transform, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -10f);
        rect.sizeDelta = new Vector2(980f, 360f);

        var image = go.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.74f);

        magicJokerPanel = go.GetComponent<MagicJokerPanel>();
        magicJokerPanel.Hide();
        return magicJokerPanel;
    }

    private void TryBootstrapFromPrefab()
    {
        if (_isTearingDown) return;

        _triedBootstrapFromPrefab = true;
        var prefab = Resources.Load<GameObject>("Prefab/UI/GameSceneInterface");
        if (prefab == null)
        {
            Debug.LogError("[GlobalUIManager] Missing Resources prefab: Prefab/UI/GameSceneInterface");
            return;
        }

        var instance = Instantiate(prefab);
        instance.name = prefab.name;
        // Keep bootstrapped UI in the active scene instead of moving it to DontDestroyOnLoad.

        var spawnedManager = instance.GetComponent<GlobalUIManager>();
        if (spawnedManager != null && spawnedManager != this)
        {
            CopyRefsFrom(spawnedManager);
            Destroy(spawnedManager);
        }

        Debug.LogWarning("[GlobalUIManager] Bootstrapped UI from prefab (GameSceneInterface).");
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

    private void CopyRefsFrom(GlobalUIManager other)
    {
        if (other == null) return;
        BG                   = other.BG;
        titlePanel           = other.titlePanel;
        startPanel           = other.startPanel;
        characterSelectPanel = other.characterSelectPanel;
        npcTablePanel        = other.npcTablePanel;
        gamePanel_InGame     = other.gamePanel_InGame;
        gamePanel_NotInGame  = other.gamePanel_NotInGame;
        continuePanel        = other.continuePanel;
        bettingPanel         = other.bettingPanel;
        bettingRaise         = other.bettingRaise;
        transition           = other.transition;
        dicePanel            = other.dicePanel;
        magicJokerPanel      = other.magicJokerPanel;
    }
}
