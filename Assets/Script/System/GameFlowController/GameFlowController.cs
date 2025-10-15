using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public class GameFlowController : BaseSystem //todo 游戏流程调整
{
    private AISystem          _aiSystem;
    private AllGameUseDataSet _allGameUseDataSet;
    private BettingRule       _bettingRule;
    private BettingSystem     _bettingSystem;
    private CardRule          _cardRule;
    private CardSystem        _cardSystem;
    private GameState         _currentState = GameState.NotStarted;
    private DiceSystem        _diceSystem;
    private GameOperation     _gameOperation;
    private TableSystem       _tableSystem;

    private CustomEvent ChangeGameState    => DataStream.I.EventCenter.ChangeGameState;
    private CustomEvent ChoseDealer        => DataStream.I.EventCenter.ChoseDealer;
    private CustomEvent UseDice            => DataStream.I.EventCenter.UseDice;
    private CustomEvent GetDiceToCharacter => DataStream.I.EventCenter.GetDiceToCharacter;
    private CustomEvent AllIn              => DataStream.I.EventCenter.AllIn;
    private CustomEvent Fold               => DataStream.I.EventCenter.Fold;


    public void Init(AISystem          aISystem, CardRule cardRule, BettingRule bettingRule, DiceSystem diceSystem,
                     CardSystem        cardSystem, TableSystem tableSystem, BettingSystem bettingSystem,
                     AllGameUseDataSet allGameUseDataSet, GameOperation gameOperation)
    {
        _aiSystem          = aISystem;
        _cardRule          = cardRule;
        _bettingRule       = bettingRule;
        _diceSystem        = diceSystem;
        _cardSystem        = cardSystem;
        _tableSystem       = tableSystem;
        _bettingSystem     = bettingSystem;
        _allGameUseDataSet = allGameUseDataSet;
        _gameOperation     = gameOperation;
        EventListener();
        Connect();
    }

    protected sealed override void EventListener()
    {
        ChangeGameState.AddListener(ChangeNextSteep);
        AllIn.AddListener(AllInEvent);
        Fold.AddListener(FoldEvent);
    }

    private void AllInEvent()
    {
        // 玩家或NPC选择All-In，将自己的所有筹码推入底池
        // 确认当前为可下注阶段
        if (_currentState != GameState.PreFlopBetting &&
            _currentState != GameState.FlopBetting    &&
            _currentState != GameState.TurnBetting    &&
            _currentState != GameState.RiverBetting)
            return;

        _currentState = GameState.SomeOneAllIn;
    }

    private void FoldEvent()
    {
        // 玩家弃牌后，直接进入本轮结算
        _currentState = GameState.SomeOneAllIn;
    }

    private void Connect()
    {
        _tableSystem.Connect(_bettingSystem, _cardSystem, _diceSystem);
    }

    #region GameState

    public void ConnectCharacter()
    {
        if (DataStream.I.Player == null || DataStream.I.Npc == null)
        {
            Debug.LogException(new Exception("当前玩家或者敌人的数据为空,请检查具体数据"));
            return;
        }

        DataStream.I.Player.ConnectEnemy(DataStream.I.Npc);
        DataStream.I.Npc.ConnectEnemy(DataStream.I.Player);
        _tableSystem.SetCharacter();
    }

    #endregion

    #region GameFlow

    public void StartGame()
    {
        _currentState = GameState.NotStarted;
        OnPhaseStart();
    }

    private void ChangeNextSteep()
    {
        switch (_currentState)
        {
            case GameState.NotStarted:     _currentState = GameState.StartRound; break;
            case GameState.StartRound:     _currentState = GameState.DealHoleCards; break;
            case GameState.DealHoleCards:  _currentState = GameState.PreFlopBetting; break;
            case GameState.PreFlopBetting: _currentState = GameState.DealFlop; break;
            case GameState.DealFlop:       _currentState = GameState.FlopBetting; break;
            case GameState.FlopBetting:    _currentState = GameState.DealTurn; break;
            case GameState.DealTurn:       _currentState = GameState.TurnBetting; break;
            case GameState.TurnBetting:    _currentState = GameState.DealRiver; break;
            case GameState.DealRiver:      _currentState = GameState.RiverBetting; break;
            case GameState.RiverBetting:   _currentState = GameState.Showdown; break;
            case GameState.Showdown:       _currentState = GameState.EndRound; break;
            case GameState.EndRound:       _currentState = GameState.StartRound; break;
            case GameState.SomeOneAllIn:   _currentState = GameState.Showdown; break;
        }

        OnPhaseStart();
    }

    private void OnPhaseStart()
    {
        switch (_currentState)
        {
            case GameState.NotStarted:     InitThisGame(); break;
            case GameState.StartRound:     StartRound(); break;
            case GameState.DealHoleCards:  DealHoleCards(); break;
            case GameState.PreFlopBetting: PreFlopBetting(); break;
            case GameState.DealFlop:       DealFlop(); break;
            case GameState.FlopBetting:    FlopBetting(); break;
            case GameState.DealTurn:       DealTurn(); break;
            case GameState.TurnBetting:    TurnBetting(); break;
            case GameState.DealRiver:      DealRiver(); break;
            case GameState.RiverBetting:   RiverBetting(); break;
            case GameState.Showdown:       Showdown(); break;
            case GameState.EndRound:       EndRound(); break;
        }
    }

    private void InitThisGame()
    {
        _tableSystem.CreateTable();
        DataStream.I.EventCenter.TableInit.AddListener(() =>
        {
            CardAndDiceInit();
            ChangeGameState.Invoke();
        });
    }

    private void StartRound()
    {
        ChoseDealer.Invoke();
        GetDiceToCharacter.Invoke();
        ChangeGameState.Invoke();
    }

    private void DealHoleCards()
    {
        _tableSystem.SetBelongTo(_currentState);
        _tableSystem.DrawCard();
    }

    private void PreFlopBetting()
    {
        DataStream.I.EventCenter.PlaceBet.Invoke(false);
    }

    private void DealFlop()
    {
        _tableSystem.SetBelongTo(_currentState);
        _tableSystem.DrawCard();
    }

    private void FlopBetting()
    {
        DataStream.I.EventCenter.PlaceBet.Invoke(false);
    }

    private void DealTurn()
    {
        _tableSystem.SetBelongTo(_currentState);
        _tableSystem.DrawCard();
    }

    private void TurnBetting()
    {
        DataStream.I.EventCenter.PlaceBet.Invoke(false);
    }

    private void DealRiver()
    {
        _tableSystem.SetBelongTo(_currentState);
        _tableSystem.DrawCard();
    }

    private void RiverBetting()
    {
        DataStream.I.EventCenter.PlaceBet.Invoke(false);
    }

    private void Showdown()
    {
        UseDice.Invoke(); //node 初步设计非强制
        _currentState = GameState.Showdown;
        _tableSystem.SetBelongTo(_currentState);
        _tableSystem.FlipAllCard();
        _cardSystem.EndRound();
        CoroutineHost.I.Run(ChangeGameState.Invoke, 5);
    }

    private void EndRound()
    {
        if (_tableSystem.CanContinueThisGame == false)
        {
            Debug.Log("Chips is not enough,GameEnd");
            Debug.Log($"Final Winner is {(DataStream.I.Player.Attribute.Chips > DataStream.I.Npc.Attribute.Chips ? DataStream.I.Player.Attribute.CharacterName : DataStream.I.Npc.Attribute.CharacterName)}");
            return;
        }

        ClearCardsInHand();
        _tableSystem.ReTurn();
        _cardSystem.ReTurn();
        ChangeGameState.Invoke();

        void ClearCardsInHand()
        {
            DataStream.I.Player.Attribute.HandCards.Clear();
            DataStream.I.Npc.Attribute.HandCards.Clear();
        }
    }

    private void CardAndDiceInit()
    {
        _cardSystem.SetDeck();
        _cardSystem.NewGameInit();
        _diceSystem.NewGameInit();
    }

    #endregion
}