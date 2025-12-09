using UnityEngine.Serialization;

public class GameManager : CustomSingleton<GameManager>
{
    public  AllGameUseDataSet   allGameUseDataSet;
    public  GameOperation       gameOperation;
    private bool                _hadInit;
    private AISystem            _ai;
    private BettingSystem       _bettingSystem;
    private GameRule            _gameRule;
    private CardSystem          _cardSystem;
    private DiceSystem          _diceSystem;
    public  GameFlow            Game;
    private SceneFlowController _sceneFlowController;
    private TableSystem         _tableSystem;

    private void Awake()
    {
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
        _tableSystem.Init(allGameUseDataSet, gameOperation);
        _ai.Init();
        _bettingSystem.Init();
        _gameRule.Init();
        _diceSystem.Init(gameOperation);
        _cardSystem.Init(gameOperation, allGameUseDataSet);
        Game.Init();
        OBJAnimationUtil.Init(gameOperation);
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
}