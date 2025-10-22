using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public class GameFlow : BaseSystem //todo 游戏流程调整 与事件重新绑定
{
    private BettingSystem _bettingSystem;
    private CardSystem    _cardSystem;
    private DiceSystem    _diceSystem;
    private TableSystem   _tableSystem;
    private CustomEvent   ChangeGameState    => DataStream.I.EventCenter.ChangeGameState;
    private CustomEvent   ChoseDealer        => DataStream.I.EventCenter.ChoseDealer;
    private CustomEvent   UseDice            => DataStream.I.EventCenter.UseDice;
    private CustomEvent   GetDiceToCharacter => DataStream.I.EventCenter.GetDiceToCharacter;
    private CustomEvent   AllIn              => DataStream.I.EventCenter.AllIn;
    private CustomEvent   Fold               => DataStream.I.EventCenter.Fold;


    public void Init(DiceSystem diceSystem, CardSystem cardSystem, TableSystem tableSystem, BettingSystem bettingSystem)
    {
        _diceSystem    = diceSystem;
        _cardSystem    = cardSystem;
        _tableSystem   = tableSystem;
        _bettingSystem = bettingSystem;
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
        if (DataStream.I.CurrentState != GameState.PreFlopBetting &&
            DataStream.I.CurrentState != GameState.FlopBetting    &&
            DataStream.I.CurrentState != GameState.TurnBetting    &&
            DataStream.I.CurrentState != GameState.RiverBetting)
            return;

        DataStream.I.CurrentState = GameState.SomeOneAllIn;
    }

    private void FoldEvent()
    {
        // 玩家弃牌后，直接进入本轮结算
        DataStream.I.CurrentState = GameState.SomeOneAllIn;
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
        DataStream.I.CurrentState = GameState.NotStarted;
        OnPhaseStart();
    }

    private void ChangeNextSteep()
    {
        switch (DataStream.I.CurrentState)
        {
            case GameState.NotStarted:     DataStream.I.CurrentState = GameState.StartRound; break;
            case GameState.StartRound:     DataStream.I.CurrentState = GameState.DealHoleCards; break;
            case GameState.DealHoleCards:  DataStream.I.CurrentState = GameState.PreFlopBetting; break;
            case GameState.PreFlopBetting: DataStream.I.CurrentState = GameState.DealFlop; break;
            case GameState.DealFlop:       DataStream.I.CurrentState = GameState.FlopBetting; break;
            case GameState.FlopBetting:    DataStream.I.CurrentState = GameState.DealTurn; break;
            case GameState.DealTurn:       DataStream.I.CurrentState = GameState.TurnBetting; break;
            case GameState.TurnBetting:    DataStream.I.CurrentState = GameState.DealRiver; break;
            case GameState.DealRiver:      DataStream.I.CurrentState = GameState.RiverBetting; break;
            case GameState.RiverBetting:   DataStream.I.CurrentState = GameState.Showdown; break;
            case GameState.Showdown:       DataStream.I.CurrentState = GameState.EndRound; break;
            case GameState.EndRound:       DataStream.I.CurrentState = GameState.StartRound; break;
            case GameState.SomeOneAllIn:   DataStream.I.CurrentState = GameState.Showdown; break;
        }

        OnPhaseStart();
    }

    private void OnPhaseStart()
    {
        switch (DataStream.I.CurrentState)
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
        _tableSystem.SetBelongTo(DataStream.I.CurrentState);
        _tableSystem.DrawCard();
    }

    private void PreFlopBetting()
    {
        DataStream.I.EventCenter.PlaceBet.Invoke(false);
    }

    private void DealFlop()
    {
        _tableSystem.SetBelongTo(DataStream.I.CurrentState);
        _tableSystem.DrawCard();
    }

    private void FlopBetting()
    {
        DataStream.I.EventCenter.PlaceBet.Invoke(false);
    }

    private void DealTurn()
    {
        _tableSystem.SetBelongTo(DataStream.I.CurrentState);
        _tableSystem.DrawCard();
    }

    private void TurnBetting()
    {
        DataStream.I.EventCenter.PlaceBet.Invoke(false);
    }

    private void DealRiver()
    {
        _tableSystem.SetBelongTo(DataStream.I.CurrentState);
        _tableSystem.DrawCard();
    }

    private void RiverBetting()
    {
        DataStream.I.EventCenter.PlaceBet.Invoke(false);
    }

    private void Showdown()
    {
        UseDice.Invoke(); //node 初步设计非强制
        DataStream.I.CurrentState = GameState.Showdown;
        _tableSystem.SetBelongTo(DataStream.I.CurrentState);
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