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
        SceneFlowController.Init();
        TableSystem.Init(AllGameUseDataSet, GameOperation);
        AI.Init(TableSystem);
        BettingRule.Init();
        BettingSystem.Init(BettingRule, TableSystem);
        DiceRule.Init(TableSystem, GameOperation);
        CardRule.Init(TableSystem);
        DiceSystem.Init(TableSystem, DiceRule);
        CardSystem.Init(TableSystem, CardRule, AllGameUseDataSet);
        AI.Connect(BettingSystem);
        GameController.Init(AI, CardRule, BettingRule, DiceSystem, CardSystem, TableSystem, BettingSystem,
                            AllGameUseDataSet, GameOperation);
        GlobalUIManager.I.Connect(BettingSystem, GameController);
        OBJAnimationUtil.Init(GameOperation);
        Input2DRaycastController.I.Init();
    }

    private void UtilityInit()
    {
        CharacterUtility.Init(AllGameUseDataSet, AI, TableSystem);
    }
}