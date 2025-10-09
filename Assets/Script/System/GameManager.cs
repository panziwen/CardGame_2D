public class GameManager : CustomSingleton<GameManager>
{
    public  AllGameUseDataSet   AllGameUseDataSet;
    public  GameOperation       GameOperation;
    private bool                _hadInit;
    public  AISystem            AI;
    public  BettingRule         BettingRule;
    public  BettingSystem       BettingSystem;
    public  CardRule            CardRule;
    public  CardSystem          CardSystem;
    public  DiceRule            DiceRule;
    public  DiceSystem          DiceSystem;
    public  EventCenter         EventCenter;
    public  GameFlowController  GameController;
    public  SceneFlowController SceneFlowController;
    public  TableSystem         TableSystem;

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
        _hadInit = true;
    }

    private void ExcelDataInit()
    {
        DBTool.GetAllData();
    }

    private void CreateSystem()
    {
        SceneFlowController = new SceneFlowController();
        EventCenter         = new EventCenter();
        TableSystem         = new TableSystem();
        AI                  = new AISystem();
        BettingRule         = new BettingRule();
        BettingSystem       = new BettingSystem();
        DiceRule            = new DiceRule();
        DiceSystem          = new DiceSystem();
        CardRule            = new CardRule();
        CardSystem          = new CardSystem();
        GameController      = new GameFlowController();
    }

    private void SaveSystemInit()
    {
        SaveSystemSever.I.Connect(GameOperation);
        SaveSystemSever.I.Init();
    }

    private void SystemInit()
    {
        GlobalUIManager.I.Init(SceneFlowController, AllGameUseDataSet);
        EventCenter.Init();
        SceneFlowController.Init();
        TableSystem.Init(AllGameUseDataSet, EventCenter, GameOperation);
        AI.Init(TableSystem, EventCenter);
        BettingRule.Init();
        BettingSystem.Init(BettingRule, EventCenter, TableSystem);
        DiceRule.Init(TableSystem, GameOperation);
        CardRule.Init(TableSystem);
        DiceSystem.Init(TableSystem, EventCenter, DiceRule);
        CardSystem.Init(TableSystem, EventCenter, CardRule, AllGameUseDataSet);
        AI.Connect(BettingSystem);
        GameController.Init(AI, CardRule, BettingRule, DiceSystem, CardSystem, TableSystem, BettingSystem, EventCenter,
                            AllGameUseDataSet, GameOperation);
        GlobalUIManager.I.Connect(BettingSystem, EventCenter, GameController);
        OBJAnimationUtil.Init(GameOperation);
        Input2DRaycastController.I.Init();
    }

    private void UtilityInit()
    {
        CharacterUtility.Init(AllGameUseDataSet, AI, TableSystem, EventCenter);
    }
}