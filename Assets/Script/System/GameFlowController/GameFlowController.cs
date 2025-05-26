using System;
using UnityEngine;

public class GameFlowController : BaseSystem
{
    private readonly AISystem          _aiSystem;
    private readonly CardRule          _cardRule;
    private readonly BettingRule       _bettingRule;
    private readonly DiceSystem        _diceSystem;
    private readonly CardSystem        _cardSystem;
    private readonly TableSystem       _tableSystem;
    private readonly BettingSystem     _bettingSystem;
    private readonly EventCenter       _eventCenter;
    private readonly AllGameUseDataSet _allGameUseDataSet;
    private readonly GameOperation     _gameOperation;
    private          CharacterPackage  _player;
    private          CharacterPackage  _npc;

    public GameState currentState = GameState.NotStarted;

    private bool        playerActed = false;
    private CustomEvent ChangeGameState => _eventCenter.ChangeGameState;

    public GameFlowController(AISystem aISystem, CardRule cardRule, BettingRule bettingRule, DiceSystem diceSystem,
                              CardSystem cardSystem,
                              TableSystem tableSystem, BettingSystem bettingSystem, EventCenter eventCenter,
                              AllGameUseDataSet allGameUseDataSet, GameOperation gameOperation)
    {
        _aiSystem          = aISystem;
        _cardRule          = cardRule;
        _bettingRule       = bettingRule;
        _diceSystem        = diceSystem;
        _cardSystem        = cardSystem;
        _tableSystem       = tableSystem;
        _bettingSystem     = bettingSystem;
        _eventCenter       = eventCenter;
        _allGameUseDataSet = allGameUseDataSet;
        _gameOperation     = gameOperation;
        ChangeGameState.AddListener(ChangeNextSteep);
    }

    #region GameFlow

    public void StartGame()
    {
        currentState = GameState.NotStarted;
        OnPhaseStart(currentState);
    }

    private void ChangeNextSteep()
    {
        switch (currentState)
        {
            case GameState.NotStarted:
                currentState = GameState.StartRound;
                break;
            case GameState.StartRound:
                currentState = GameState.PreFlopBetting;
                break;
            case GameState.PreFlopBetting:
                currentState = GameState.DealHoleCards;
                break;
            case GameState.DealHoleCards:
                currentState = GameState.DealFlop;
                break;
            case GameState.DealFlop:
                currentState = GameState.FlopBetting;
                break;
            case GameState.FlopBetting:
                currentState = GameState.DealTurn;
                break;
            case GameState.DealTurn:
                currentState = GameState.TurnBetting;
                break;
            case GameState.TurnBetting:
                currentState = GameState.DealRiver;
                break;
            case GameState.DealRiver:
                currentState = GameState.RiverBetting;
                break;
            case GameState.RiverBetting:
                currentState = GameState.Showdown;
                break;
            case GameState.Showdown:
                currentState = GameState.EndRound;
                break;
            case GameState.EndRound:
            default: break;
        }

        OnPhaseStart(currentState);
    }

    private void OnPhaseStart(GameState state)
    {
        switch (currentState)
        {
            case GameState.NotStarted:     InitThisGame(); break;
            case GameState.StartRound:     GameStart(); break;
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
            default:                       break;
        }

        ResetActors();
    }

    private void InitThisGame()
    {
        _tableSystem.CreateTable();
        _eventCenter.TableInit.AddListener(() =>
        {
            CardAndDiceInit();
            ChangeGameState.Invoke();
        });
    }

    private void GameStart()
    {
        ChangeGameState.Invoke();
    }


    private void PreFlopBetting()
    {
        _eventCenter.PlaceBet.Invoke(true);
        // ChangeGameState.Invoke();
    }
    private void DealHoleCards()
    {
        while (true)
        {
            var canBreak = SetCard();
            if (!canBreak) continue;
            ChangeGameState.Invoke();
            break;
        }
    }

    private void DealFlop()
    {
        while (true)
        {
            var canBreak = SetCard();
            if (!canBreak) continue;
            ChangeGameState.Invoke();
            break;
        }
    }

    private void FlopBetting()
    {
        // _bettingSystem.PlaceBet();
        ChangeGameState.Invoke();
    }

    private void DealTurn()
    {
        while (true)
        {
            var canBreak = SetCard();
            if (!canBreak) continue;
            ChangeGameState.Invoke();
            break;
        }
    }

    private void TurnBetting()
    {
        // _bettingSystem.PlaceBet();
        ChangeGameState.Invoke();
    }

    private void DealRiver()
    {
        while (true)
        {
            var canBreak = SetCard();
            if (!canBreak) continue;
            ChangeGameState.Invoke();
            break;
        }
    }

    private void RiverBetting()
    {
        // _bettingSystem.PlaceBet();
        ChangeGameState.Invoke();
    }

    private void Showdown()
    {
        _tableSystem.FlipCard();
        _cardRule.EndRound();
    }

    private void EndRound()
    {
    }

    private void CardAndDiceInit()
    {
        _cardSystem.SetDeck();
        _cardSystem.Init();
        _diceSystem.Init();
    }

    private bool SetCard()
    {
        var next = _tableSystem.SetBelongTo(currentState);
        if (next == BelongTo.No) return true;
        var card = _cardSystem.DrawCards(1);
        _tableSystem.SetCards(card);
        return false;
    }

    #endregion

    public void CreateCharacter()
    {
        _player = new CharacterPackage();
        _npc    = new CharacterPackage();
        _bettingSystem.Init(_player, _npc, _eventCenter);
    }

    private void ResetActors()
    {
        playerActed = false;
        // aiSystem.Reset();
    }

    //////
    private bool HaveAllActorsActed()
    {
        // return playerActed && aiSystem.HasActed;
        return false;
    }

    // 手动调用此方法表示玩家完成了行动
    public void PlayerAct()
    {
        playerActed = true;
    }
}