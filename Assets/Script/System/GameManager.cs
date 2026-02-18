using Proxima;
using UnityEngine.Serialization;
using System.IO;
using UnityEngine;

public class GameManager : CustomSingleton<GameManager>
{
    public  AllGameUseDataSet   allGameUseDataSet;
    public  GameOperation       gameOperation;
    public  TestMono            debug;
    private bool                _hadInit;
    private AISystem            _ai;
    private BettingSystem       _bettingSystem;
    private GameRule            _gameRule;
    private CardSystem          _cardSystem;
    private DiceSystem          _diceSystem;
    private SkillVfxSystem      _skillVfxSystem;
    private BattleAnalyticsSystem _battleAnalyticsSystem;
    public  GameFlow            Game;
    private SceneFlowController _sceneFlowController;
    private TableSystem         _tableSystem;
    private TurnFlow            _turnFlow;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoBootstrapOnPlay()
    {
        // Allow entering Play from any scene (including empty Game_Start).
        _ = I;
    }

    private void Awake()
    {
        if (Application.isPlaying)
            DontDestroyOnLoad(gameObject);

        DebugMode();
        if (_hadInit == false) GameInit();
    }

    private void GameInit()
    {
        EnsureRuntimeReferences();
        EnsureMainCameraForBootstrap();

        if (allGameUseDataSet == null)
        {
            Debug.LogError("[GameManager] Missing AllGameUseDataSet. Bootstrap aborted.");
            return;
        }

        if (gameOperation == null)
        {
            Debug.LogError("[GameManager] Missing GameOperation. Bootstrap aborted.");
            return;
        }

        ExcelDataInit();
        CreateSystem();
        SaveSystemInit();
        SystemInit();
        UtilityInit();
        DataStreamInit();
        _hadInit = true;
    }

    private void ExcelDataInit()
    {
        DBTool.GetAllData();
    }

    private void CreateSystem()
    {
        _sceneFlowController = new SceneFlowController();
        _tableSystem         = new TableSystem();
        _ai                  = new AISystem();
        _bettingSystem       = new BettingSystem();
        _diceSystem          = new DiceSystem();
        _skillVfxSystem      = new SkillVfxSystem();
        _battleAnalyticsSystem = new BattleAnalyticsSystem();
        _gameRule            = new GameRule();
        _cardSystem          = new CardSystem();
        _turnFlow            = new TurnFlow();
        Game                 = new GameFlow();
    }

    private void SaveSystemInit()
    {
        SaveSystemSever.I.Connect(gameOperation);
        SaveSystemSever.I.Load();
        SaveSystemSever.I.Init();
    }

    private void SystemInit()
    {
        PoolManager.Prewarm(allGameUseDataSet.Card, 16);
        PoolManager.Prewarm(allGameUseDataSet.Dice, 8);
        PoolManager.Prewarm(allGameUseDataSet.FxCardPlayed, 8);
        PoolManager.Prewarm(allGameUseDataSet.FxMagicCardPlayed, 4);
        PoolManager.Prewarm(allGameUseDataSet.FxJokerCardPlayed, 4);
        PoolManager.Prewarm(allGameUseDataSet.FxDiceSkill, 6);
        PoolManager.Prewarm(allGameUseDataSet.FxBettingAction, 4);
        PoolManager.Prewarm(allGameUseDataSet.FxBurnCard, 2);

        GlobalUIManager.I.Init(_sceneFlowController, allGameUseDataSet);
        _sceneFlowController.Init();
        _tableSystem.Init(allGameUseDataSet);
        _ai.Init();
        _bettingSystem.Init();
        _gameRule.Init();
        _diceSystem.Init(gameOperation);
        _skillVfxSystem.Init(allGameUseDataSet);
        _battleAnalyticsSystem.Init();
        _cardSystem.Init(gameOperation, allGameUseDataSet);
        _turnFlow.Init();
        Game.Init();
        Input2DRaycastController.I.Init();
    }

    private void UtilityInit()
    {
        CharacterUtility.Init(allGameUseDataSet);
    }

    private void DataStreamInit()
    {
        DataStream.I.Init();
    }

    private void DebugMode()
    {
        var debugFilePath = Path.Combine(Application.dataPath, "Debug.txt");
        if (!File.Exists(debugFilePath)) return;
        if (debug != null)
        {
            debug.gameObject.SetActive(true);
        }
    }

    private void EnsureRuntimeReferences()
    {
        allGameUseDataSet ??= AllGameUseDataSet.I;
        gameOperation ??= GameOperation.I;
    }

    private static void EnsureMainCameraForBootstrap()
    {
        var cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Camera selected = null;

        foreach (var cam in cameras)
        {
            if (cam == null) continue;
            selected ??= cam;
            if (cam.CompareTag("MainCamera"))
            {
                selected = cam;
                break;
            }
        }

        if (selected == null)
        {
            var go = new GameObject("MainCamera");
            selected = go.AddComponent<Camera>();
            go.tag = "MainCamera";
            selected.clearFlags = CameraClearFlags.SolidColor;
            selected.backgroundColor = Color.black;
            Object.DontDestroyOnLoad(go);
            Debug.LogWarning("[GameManager] Auto-created fallback MainCamera for bootstrap scene.");
            return;
        }

        if (!selected.gameObject.activeSelf)
            selected.gameObject.SetActive(true);
        if (!selected.enabled)
            selected.enabled = true;
    }
}
