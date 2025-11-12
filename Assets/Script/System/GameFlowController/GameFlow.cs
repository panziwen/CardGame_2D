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
    private CustomEvent   ChangeGameState = new();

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
        GlobalEventCenter.DrawCard.AddListener(DrawCard);
        GlobalEventCenter.DrawDice.AddListener(DrawDice);
        GlobalEventCenter.OnPhaseCompleted.AddListener(() => { ChangeGameState.Invoke(); });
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

        // 防止重复绑定：一次性回调包装
        void OnTableInitedOnce()
        {
            GlobalEventCenter.TableInit.RemoveListener(OnTableInitedOnce);
            CardAndDiceInit();
            ChangeGameState.Invoke();
        }

        GlobalEventCenter.TableInit.AddListener(OnTableInitedOnce);
    }

    private void StartRound()
    {
        GlobalEventCenter.ChoseDealer.Invoke();
        GlobalEventCenter.GetDiceToCharacter.Invoke();
        // 回合开始后交由 DealHoleCards 阶段推进，不在此直接推进多次
        ChangeGameState.Invoke();
    }

    private void DealHoleCards()
    {
        _tableSystem.SetBelongTo(DataStream.I.CurrentState);
        // 发底牌，完成后由 TableSystem 触发 OnPhaseCompleted
        _tableSystem.DrawCard();
    }

    private void PreFlopBetting()
    {
        // 下注阶段由 BettingSystem 完成后触发 OnPhaseCompleted
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void DealFlop()
    {
        _tableSystem.SetBelongTo(DataStream.I.CurrentState);
        _tableSystem.DrawCard();
    }

    private void FlopBetting()
    {
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void DealTurn()
    {
        _tableSystem.SetBelongTo(DataStream.I.CurrentState);
        _tableSystem.DrawCard();
    }

    private void TurnBetting()
    {
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void DealRiver()
    {
        _tableSystem.SetBelongTo(DataStream.I.CurrentState);
        _tableSystem.DrawCard();
    }

    private void RiverBetting()
    {
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void Showdown()
    {
        GlobalEventCenter.UseDice.Invoke(); // node 非强制
        DataStream.I.CurrentState = GameState.Showdown;
        _tableSystem.SetBelongTo(DataStream.I.CurrentState);
        _tableSystem.FlipAllCard();
        _cardSystem.EndRound();

        // 由结算完成事件推进，而不是硬编码延时
        GlobalEventCenter.OnPhaseCompleted.Invoke();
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
        // 统一使用 OnPhaseCompleted 通知推进到 StartRound
        GlobalEventCenter.OnPhaseCompleted.Invoke();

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

    private void DrawCard(BelongTo belongTo)
    {
    }

    private void DrawDice(BelongTo belongTo)
    {
    }

    #endregion
}