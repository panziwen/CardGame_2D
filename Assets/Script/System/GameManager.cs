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
    public  GameFlow            Game;
    private SceneFlowController _sceneFlowController;
    private TableSystem         _tableSystem;
    private TurnFlow            _turnFlow;

    private void Awake()
    {
        DebugMode();
        if (_hadInit == false) GameInit();
    }

    private void GameInit()
    {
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
        _gameRule            = new GameRule();
        _cardSystem          = new CardSystem();
        _turnFlow            = new TurnFlow();
        Game                 = new GameFlow();
    }

    private void SaveSystemInit()
    {
        SaveSystemSever.I.Connect(gameOperation);
        SaveSystemSever.I.Init();
    }

    private void SystemInit()
    {
        GlobalUIManager.I.Init(_sceneFlowController, allGameUseDataSet);
        _sceneFlowController.Init();
        _tableSystem.Init(allGameUseDataSet);
        _ai.Init();
        _bettingSystem.Init();
        _gameRule.Init();
        _diceSystem.Init(gameOperation);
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
        string debugFilePath = Path.Combine(Application.dataPath, "Debug.txt");
        if (File.Exists(debugFilePath))
        {
            if (debug != null)
            {
                debug.gameObject.SetActive(true);
            }
        }
    }
}