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
    public  GameFlow  Game;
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
        Game      = new GameFlow();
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
        Game.Init(DiceSystem, CardSystem, TableSystem, BettingSystem);
        GlobalUIManager.I.Connect(BettingSystem, Game);
        OBJAnimationUtil.Init(GameOperation);
        Input2DRaycastController.I.Init();
    }

    private void UtilityInit()
    {
        CharacterUtility.Init(AllGameUseDataSet, AI, TableSystem);
    }
}