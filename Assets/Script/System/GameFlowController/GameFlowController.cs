using UnityEngine;

public class GameFlowController : BaseSystem
{
    private readonly AISystem          _aiSystem;
    private readonly AllGameUseDataSet _allGameUseDataSet;
    private readonly BettingRule       _bettingRule;
    private readonly BettingSystem     _bettingSystem;
    private readonly CardRule          _cardRule;
    private readonly CardSystem        _cardSystem;
    private readonly DiceSystem        _diceSystem;
    private readonly EventCenter       _eventCenter;
    private readonly GameOperation     _gameOperation;
    private readonly TableSystem       _tableSystem;
    private          CharacterPackage  _npc;
    private          CharacterPackage  _player;

    public GameState currentState = GameState.NotStarted;

    private bool playerActed;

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
        EventListener();
    }

    private CustomEvent ChangeGameState => _eventCenter.ChangeGameState;
    private CustomEvent AllIn           => _eventCenter.AllIn;
    private CustomEvent Fold            => _eventCenter.Fold;

    public void CreateCharacter()
    {
        _player = new CharacterPackage(_aiSystem);
        _npc    = new CharacterPackage(_aiSystem);
        _player.Init("player", 1000, _npc);
        _npc.Init("npc", 1000, _player);
        _bettingSystem.Init(_player, _npc);
    }

    private void ResetActors()
    {
        playerActed = false;
        // aiSystem.Reset();
    }

    protected sealed override void EventListener()
    {
        ChangeGameState.AddListener(ChangeNextSteep);
        AllIn.AddListener(AllInEvent);
        Fold.AddListener(FoldEvent);
    }

    private void AllInEvent()
    {
    }

    private void FoldEvent()
    {
    }

    #region GameFlow

    public void StartGame()
    {
        currentState = GameState.NotStarted;
        OnPhaseStart();
    }

    private void ChangeNextSteep()
    {
        switch (currentState)
        {
            case GameState.NotStarted:     currentState = GameState.StartRound; break;
            case GameState.StartRound:     currentState = GameState.DealHoleCards; break;
            case GameState.DealHoleCards:  currentState = GameState.PreFlopBetting; break;
            case GameState.PreFlopBetting: currentState = GameState.DealFlop; break;
            case GameState.DealFlop:       currentState = GameState.FlopBetting; break;
            case GameState.FlopBetting:    currentState = GameState.DealTurn; break;
            case GameState.DealTurn:       currentState = GameState.TurnBetting; break;
            case GameState.TurnBetting:    currentState = GameState.DealRiver; break;
            case GameState.DealRiver:      currentState = GameState.RiverBetting; break;
            case GameState.RiverBetting:   currentState = GameState.Showdown; break;
            case GameState.Showdown:       currentState = GameState.EndRound; break;
            case GameState.EndRound:       currentState = GameState.StartRound; break;
        }

        OnPhaseStart();
    }

    private void OnPhaseStart()
    {
        switch (currentState)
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

    private void StartRound()
    {
        _eventCenter.ChoseDealer.Invoke();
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

    private void PreFlopBetting()
    {
        _eventCenter.PlaceBet.Invoke(false);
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
        _eventCenter.PlaceBet.Invoke(false);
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
        _eventCenter.PlaceBet.Invoke(false);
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
        _eventCenter.PlaceBet.Invoke(false);
    }

    private void Showdown()
    {
        _tableSystem.FlipCard();
        _cardRule.EndRound();
        CoroutineHost.I.Run(ChangeGameState.Invoke, 5);
    }

    private void EndRound()
    {
        _tableSystem.ReTurn();
        _cardSystem.ReTurn();
        Debug.Log("当前游戏已经End了");
        // ChangeGameState.Invoke();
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
}