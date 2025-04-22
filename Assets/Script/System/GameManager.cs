using System;
using ExcleTool;
using UnityEngine;

public class GameManager : Mono, ISOBJHandler
{
    public static GameManager I;

    public GameRule Rule = new();
    public DiceSystem DiceSystem = new();
    public CardSystem CardSystem = new();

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