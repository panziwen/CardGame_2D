using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class GameManager : CustomSingleton<GameManager>
{
    private const string AllGameUseDataSetResourcePath = "DataSet/AllGameUseDataSet";
    private const string GameOperationResourcePath     = "DataSet/GameOperation";

    public        AllGameUseDataSet     allGameUseDataSet;
    public        GameOperation         gameOperation;
    public        TestMono              debug;
    private       AISystem              _ai;
    private       BattleAnalyticsSystem _battleAnalyticsSystem;
    private       BettingSystem         _bettingSystem;
    private       CardSystem            _cardSystem;
    private       DiceSystem            _diceSystem;
    private       GameRule              _gameRule;
    private       bool                  _hadInit;
    private       SceneFlowController   _sceneFlowController;
    private       SkillVfxSystem        _skillVfxSystem;
    private       TableSystem           _tableSystem;
    private       TurnFlow              _turnFlow;
    private       TutorialFlow          _tutorialFlow;
    public        GameFlow              Game;
    public static bool                  IsDebugMode { get; private set; }

    private void Awake()
    {
        if (Application.isPlaying)
        {
            KeepEventSystemSceneScoped();
            DontDestroyOnLoad(gameObject);
        }

        DebugMode();
        if (!_hadInit) GameInit();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrapOnPlay()
    {
        // Allow entering Play from any scene (including empty bootstrap scenes),
        // without pre-creating a duplicate singleton before scene objects exist.
        if (!TryGetExisting(out _))
            _ = I;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetDebugModeFlag()
    {
        IsDebugMode = false;
    }

    private void KeepEventSystemSceneScoped()
    {
        if (Application.isBatchMode) return;

        var targetScene = SceneManager.GetActiveScene();
        if (!targetScene.IsValid() || !targetScene.isLoaded)
            targetScene = gameObject.scene;

        if (!targetScene.IsValid()) return;

        var childEventSystems = GetComponentsInChildren<EventSystem>(true);
        for (var i = 0; i < childEventSystems.Length; i++)
        {
            var eventSystem = childEventSystems[i];
            if (eventSystem == null) continue;

            if (HasOtherEventSystemInScene(targetScene, eventSystem))
            {
                if (eventSystem.gameObject.activeSelf)
                    eventSystem.gameObject.SetActive(false);
                continue;
            }

            var tr = eventSystem.transform;
            if (tr.parent != null)
                tr.SetParent(null, false);

            if (targetScene.isLoaded && eventSystem.gameObject.scene != targetScene)
                SceneManager.MoveGameObjectToScene(eventSystem.gameObject, targetScene);
        }
    }

    private static bool HasOtherEventSystemInScene(Scene scene, EventSystem except)
    {
        if (!scene.IsValid() || !scene.isLoaded) return false;

        var roots = scene.GetRootGameObjects();
        for (var i = 0; i < roots.Length; i++)
        {
            if (roots[i] == null) continue;
            var systems = roots[i].GetComponentsInChildren<EventSystem>(true);
            for (var j = 0; j < systems.Length; j++)
            {
                var system = systems[j];
                if (system == null || system == except) continue;
                return true;
            }
        }

        return false;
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

        ConfigureSharedDependencies();
        ExcelDataInit();
        CreateSystem();
        SaveSystemInit();
        SystemInit();
        UtilityInit();
        RuleModifierInit();
        DataStreamInit();
        _hadInit = true;
    }

    private void ConfigureSharedDependencies()
    {
        ToolBag.Configure(allGameUseDataSet);
        FxSwitch.Configure(gameOperation);
    }

    private void RuleModifierInit()
    {
        var ruleObj = new GameObject("RuleModifierManager");
        ruleObj.transform.SetParent(transform);
        ruleObj.AddComponent<RuleModifierManager>();
    }

    private void ExcelDataInit()
    {
        DBTool.GetAllData();
        SkillContentBootstrap.InjectChapterContent();
    }

    private void CreateSystem()
    {
        _sceneFlowController   = new SceneFlowController();
        _tableSystem           = new TableSystem();
        _ai                    = new AISystem();
        _bettingSystem         = new BettingSystem();
        _diceSystem            = new DiceSystem();
        _skillVfxSystem        = new SkillVfxSystem();
        _battleAnalyticsSystem = new BattleAnalyticsSystem();
        _gameRule              = new GameRule();
        _cardSystem            = new CardSystem();
        _turnFlow              = new TurnFlow();
        _tutorialFlow          = new TutorialFlow();
        Game                   = new GameFlow();
    }

    private void SaveSystemInit()
    {
        SaveSystemSever.I.Connect(gameOperation);
        SaveSystemSever.I.Load();
        SaveSystemSever.I.Init();
    }

    private void SystemInit()
    {
        PoolManager.Prewarm(allGameUseDataSet.Card,                        16);
        PoolManager.Prewarm(allGameUseDataSet.Dice,                        8);
        PoolManager.Prewarm(allGameUseDataSet.FxCardPlayed,                8);
        PoolManager.Prewarm(allGameUseDataSet.FxMagicCardPlayed,           4);
        PoolManager.Prewarm(allGameUseDataSet.FxJokerCardPlayed,           4);
        PoolManager.Prewarm(allGameUseDataSet.FxDiceSkill,                 6);
        PoolManager.Prewarm(allGameUseDataSet.FxBettingAction,             4);
        PoolManager.Prewarm(allGameUseDataSet.FxBettingAllIn,              2);
        PoolManager.Prewarm(allGameUseDataSet.FxBettingFold,               2);
        PoolManager.Prewarm(allGameUseDataSet.FxBurnCard,                  2);
        PoolManager.Prewarm(allGameUseDataSet.FxTurnPhaseChange,           4);
        PoolManager.Prewarm(allGameUseDataSet.FxTurnTimeoutWarning,        2);
        PoolManager.Prewarm(allGameUseDataSet.FxRoundVictory,              2);
        PoolManager.Prewarm(allGameUseDataSet.FxRoundDefeat,               2);
        PoolManager.Prewarm(allGameUseDataSet.FxRoundDraw,                 2);
        PoolManager.Prewarm(allGameUseDataSet.FxCardDealTrail,             8);
        PoolManager.Prewarm(allGameUseDataSet.FxCardFlipFlash,             8);
        PoolManager.Prewarm(allGameUseDataSet.FxDiceSettle,                8);
        PoolManager.Prewarm(allGameUseDataSet.FxStreetStamp,               4);
        PoolManager.Prewarm(allGameUseDataSet.FxWorldHudGain,              4);
        PoolManager.Prewarm(allGameUseDataSet.FxWorldRewardPopup,          3);
        PoolManager.Prewarm(allGameUseDataSet.FxWorldBankruptcyPopup,      3);
        PoolManager.Prewarm(allGameUseDataSet.FxCharacterTableHover,       4);
        PoolManager.Prewarm(allGameUseDataSet.FxCharacterTableBossAmbient, 3);

        var globalUiManager = FindFirstObjectByType<GlobalUIManager>(FindObjectsInactive.Include);
        if (globalUiManager == null)
        {
            Debug.LogError("[GameManager] Missing GlobalUIManager in scene. Please keep one GameSceneInterface prefab instance.");
            return;
        }

        globalUiManager.Init(_sceneFlowController, allGameUseDataSet, gameOperation);
        _sceneFlowController.Init();
        _tableSystem.Init(allGameUseDataSet, gameOperation);
        _ai.Init(gameOperation);
        _bettingSystem.Init();
        _gameRule.Init();
        _diceSystem.Init(gameOperation);
        _skillVfxSystem.Init(allGameUseDataSet);
        _battleAnalyticsSystem.Init(gameOperation);
        _cardSystem.Init(gameOperation, allGameUseDataSet);
        _turnFlow.Init(gameOperation);
        Game.Init(gameOperation);
        _tutorialFlow.Init(gameOperation);
        AudioSystem.Instance.Init();
        Input2DRaycastController.I.Init();
    }

    private void UtilityInit()
    {
        CharacterUtility.Init(allGameUseDataSet, gameOperation);
        OBJAnimationUtil.Configure(gameOperation);
    }

    private void DataStreamInit()
    {
        DataStream.I.Init(gameOperation);
    }

    private void DebugMode()
    {
        var debugFilePath = Path.Combine(Application.dataPath, "Debug.txt");
        IsDebugMode = File.Exists(debugFilePath);
        if (debug != null) debug.gameObject.SetActive(IsDebugMode);
    }

    private void EnsureRuntimeReferences()
    {
        allGameUseDataSet ??= Resources.Load<AllGameUseDataSet>(AllGameUseDataSetResourcePath);
        gameOperation     ??= Resources.Load<GameOperation>(GameOperationResourcePath);
    }

    private static void EnsureMainCameraForBootstrap()
    {
        var    cameras  = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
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
            selected                 = go.AddComponent<Camera>();
            go.tag                   = "MainCamera";
            selected.clearFlags      = CameraClearFlags.SolidColor;
            selected.backgroundColor = Color.black;
            DontDestroyOnLoad(go);
            Debug.LogWarning("[GameManager] Auto-created fallback MainCamera for bootstrap scene.");
            return;
        }

        if (!selected.gameObject.activeSelf)
            selected.gameObject.SetActive(true);
        if (!selected.enabled)
            selected.enabled = true;
    }
}
