using ExcleTool;

public class GameManager : CustomSingleton<GameManager>, IEventCenterProvider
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
        DiceRule            = new DiceRule(TableSystem);
        DiceSystem          = new DiceSystem(TableSystem, AI, EventCenter, DiceRule);
        CardRule            = new CardRule(TableSystem);
        CardSystem          = new CardSystem(TableSystem, EventCenter);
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
        _EventCenter = EventCenter;
    }

    public EventCenter _EventCenter { get; set; }
}