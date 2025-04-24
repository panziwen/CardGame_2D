using System;
using ExcleTool;
using Sirenix.OdinInspector;
using UnityEngine;

public class GameManager : Mono, ISOBJHandler
{
    public static GameManager I;

    public AISystem AI = new();
    public GameRule Rule = new();
    public DiceSystem DiceSystem = new();
    public CardSystem CardSystem = new();

    public Table Table;

    public SceneInterface sceneInterface;

    private void Awake()
    {
        GameInit();
    }

    public void GameInit()
    {
        SingletonInit();
        AssetInit();
        ExcelDataInit();
        TableInit();
        SystemInit();
    }

    private void SingletonInit()
    {
        if (I == null)
        {
            I = this;
        }
        else
        {
            if (I != this) Destroy(gameObject);
        }

        DontDestroyOnLoad(gameObject);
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

    private void SystemInit()
    {
        Rule.Init();
    }

    private void TableInit()
    {
        if (Table == null)
        {
            Table = Instantiate(AllGameUseDataSet.Table, Vector3.zero, Quaternion.identity);
        }
    }

    [Button]
    public void StartGame(int __deck)
    {
        CardSystemInit(__deck);
        DiceSystemInit();
    }

    private void CardSystemInit(int __deck)
    {
        CardSystem.SetDeck(__deck);
        CardSystem.Init();
    }

    private void DiceSystemInit()
    {
        DiceSystem.Init();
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