using ExcleTool;

public class GameManager : CustomSingleton<GameManager>
{
    public GameFlowController GameController;
    public AISystem AI;
    public GameRule Rule;
    public DiceSystem DiceSystem;
    public CardSystem CardSystem;
    public TableSystem TableSystem;
    public BettingSystem BettingSystem;
    public EventCenter EventCenter;
    public AllGameUseDataSet AllGameUseDataSet;
    public GameOperation GameOperation;
    public SceneInterface SceneInterface;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        GameInit();
    }

    private void GameInit()
    {
        ExcelDataInit();
        SceneInterface = new SceneInterface();
        EventCenter = new EventCenter();
        AI = new AISystem();
        TableSystem = new TableSystem();
        BettingSystem = new BettingSystem();
        DiceSystem = new DiceSystem(TableSystem);
        Rule = new GameRule(TableSystem);
        CardSystem = new CardSystem(TableSystem, AllGameUseDataSet, GameOperation);
        GameController = new GameFlowController
        (
            AI
            , Rule
            , DiceSystem
            , CardSystem
            , TableSystem
            , BettingSystem
            , EventCenter
            , AllGameUseDataSet
            , GameOperation
        );
    }

    private void ExcelDataInit()
    {
        ExcleCenter.常规加载();
    }
}