using UnityEngine.Serialization;

public class GameManager : CustomSingleton<GameManager>
{
    public  AllGameUseDataSet   allGameUseDataSet;
    public  GameOperation       gameOperation;
    private bool                _hadInit;
    private AISystem            _ai;
    private BettingRule         _bettingRule;
    private BettingSystem       _bettingSystem;
    private CardRule            _cardRule;
    private CardSystem          _cardSystem;
    private DiceRule            _diceRule;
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
        _bettingRule         = new BettingRule();
        _bettingSystem       = new BettingSystem();
        _diceRule            = new DiceRule();
        _diceSystem          = new DiceSystem();
        _cardRule            = new CardRule();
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
        _ai.Init(_tableSystem);
        _bettingRule.Init();
        _bettingSystem.Init(_bettingRule);
        _diceRule.Init(_tableSystem, gameOperation);
        _cardRule.Init(_tableSystem);
        _diceSystem.Init(_tableSystem, _diceRule);
        _cardSystem.Init(gameOperation, allGameUseDataSet);
        _ai.Connect(_bettingSystem);
        Game.Init();
        GlobalUIManager.I.Connect(_bettingSystem, Game);
        OBJAnimationUtil.Init(gameOperation);
        Input2DRaycastController.I.Init();
    }

    private void UtilityInit()
    {
        CharacterUtility.Init(allGameUseDataSet, _ai, _tableSystem);
    }

    private void DataStreamInit()
    {
        DataStream.I.Init();
    }
}