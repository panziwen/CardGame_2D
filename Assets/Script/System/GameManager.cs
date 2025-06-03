using ExcleTool;

public class GameManager : CustomSingleton<GameManager>
{
    public GameFlowController  GameController;
    public AISystem            AI;
    public CardRule            CardRule;
    public BettingRule         BettingRule;
    public DiceSystem          DiceSystem;
    public CardSystem          CardSystem;
    public TableSystem         TableSystem;
    public BettingSystem       BettingSystem;
    public EventCenter         EventCenter;
    public AllGameUseDataSet   AllGameUseDataSet;
    public GameOperation       GameOperation;
    public SceneFlowController SceneFlowController;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        GameInit();
    }

    private void GameInit()
    {
        ExcelDataInit();
        SystemInit();
        SceneFlowController.LoadScene(AppScene.Title);
    }

    private void ExcelDataInit()
    {
        ExcleCenter.常规加载();
    }

    private void SystemInit()
    {
        SceneFlowController = new SceneFlowController();
        EventCenter         = new EventCenter();
        TableSystem         = new TableSystem(AllGameUseDataSet, EventCenter);
        AI                  = new AISystem(TableSystem, EventCenter);
        BettingRule         = new BettingRule();
        BettingSystem       = new BettingSystem(BettingRule, EventCenter, AI, TableSystem);
        DiceSystem          = new DiceSystem(TableSystem);
        CardRule            = new CardRule(TableSystem);
        CardSystem          = new CardSystem(TableSystem, AllGameUseDataSet, GameOperation, EventCenter);
        GameController = new GameFlowController
            (
             AI,
             CardRule,
             BettingRule,
             DiceSystem,
             CardSystem,
             TableSystem,
             BettingSystem,
             EventCenter,
             AllGameUseDataSet,
             GameOperation
            );
    }
}