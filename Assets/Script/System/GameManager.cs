using ExcleTool;
using UnityEngine;
using UnityEngine.Serialization;

public class GameManager : CustomSingleton<GameManager>, ISOBJHandler
{
    public GameFlowController GameController { get; }
    public AISystem AI { get; }
    public GameRule Rule { get; }
    public DiceSystem DiceSystem { get; }
    public CardSystem CardSystem { get; }
    public TableSystem TableSystem { get; }
    public BettingSystem BettingSystem { get; } 
    public EventCenter EventCenter { get; }


    public SceneInterface sceneInterface;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        AssetInit();
        GameInit();
    }

    private GameManager()
    {
        EventCenter = new EventCenter();
        AI = new();
        TableSystem = new();
        BettingSystem = new();
        DiceSystem = new(TableSystem);
        Rule = new(TableSystem);
        CardSystem = new(TableSystem, AllGameUseDataSet, GameOperation);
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

    private void GameInit()
    {
        ExcelDataInit();
    }

    private void AssetInit()
    {
        _allGameUseDataSet = AllGameUseDataSet.I;
        _gameOperation = GameOperation.I;
    }

    private void ExcelDataInit()
    {
        ExcleCenter.常规加载();
    }


    #region Asset

    private AllGameUseDataSet _allGameUseDataSet;
    private GameOperation _gameOperation;

    public AllGameUseDataSet AllGameUseDataSet
    {
        get
        {
            if (_allGameUseDataSet == null)
            {
                _allGameUseDataSet = AllGameUseDataSet.I;
            }

            return _allGameUseDataSet;
        }
        set => _allGameUseDataSet = value;
    }

    public GameOperation GameOperation
    {
        get
        {
            if (_gameOperation == null)
            {
                _gameOperation = GameOperation.I;
            }

            return _gameOperation;
        }
        set => _gameOperation = value;
    }

    #endregion
}