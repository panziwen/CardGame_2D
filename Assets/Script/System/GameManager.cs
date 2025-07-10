public class GameManager : CustomSingleton<GameManager>
{
    public AllGameUseDataSet   AllGameUseDataSet;
    public GameOperation       GameOperation;
    public AISystem            AI;
    public BettingRule         BettingRule;
    public BettingSystem       BettingSystem;
    public CardRule            CardRule;
    public CardSystem          CardSystem;
    public DiceSystem          DiceSystem;
    public DiceRule            DiceRule;
    public EventCenter         EventCenter;
    public GameFlowController  GameController;
    public SceneFlowController SceneFlowController;
    public TableSystem         TableSystem;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        GameInit();
    }

    private void GameInit()
    {
        ExcelDataInit();
        CreateSystem();
        SystemInit();
        SceneFlowController.LoadScene(AppScene.Title);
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

    private void SystemInit()
    {
        SceneFlowController.Init();
        GlobalUIManager.I.Init(SceneFlowController);
        EventCenter.Init();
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
    }
}