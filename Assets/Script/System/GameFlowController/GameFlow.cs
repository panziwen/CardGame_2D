using System;
using Org.BouncyCastle.Asn1.Crmf;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public class GameFlow : BaseSystem //todo 游戏流程调整 与事件重新绑定
{
    private CustomEvent ChangeGameState = new();

    public void Init()
    {
        EventListener();
    }

    protected sealed override void EventListener()
    {
        ChangeGameState.AddListener(ChangeNextStep);
        GlobalEventCenter.GameStart.AddListener(StartGame);
        GlobalEventCenter.OnPhaseCompleted.AddListener(() => { ChangeGameState.Invoke(); });
    }

    private void ConnectCharacter()
    {
        if (DataStream.I.Player == null || DataStream.I.Npc == null)
        {
            Debug.LogException(new Exception("当前玩家或者敌人的数据为空,请检查具体数据"));
            return;
        }

        DataStream.I.Player.ConnectEnemy(DataStream.I.Npc);
        DataStream.I.Npc.ConnectEnemy(DataStream.I.Player);
        GlobalEventCenter.TableNewGameInit.Invoke();
    }

    #region GameFlow

    private void StartGame()
    {
        ConnectCharacter();
        DataStream.I.CurrentState = GameState.NotStarted;
        OnPhaseStart();
    }

    private void ChangeNextStep()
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

    #endregion

    #region EventMethodImpl

    private void InitThisGame()
    {
        GlobalEventCenter.StartTableInit.Invoke();
    }

    private void StartRound()
    {
        GlobalEventCenter.ChoseDealer.Invoke();
        GlobalEventCenter.GetDiceToCharacter.Invoke();
    }

    private void DealHoleCards()
    {
        GlobalEventCenter.TableCallCard.Invoke();
    }

    private void PreFlopBetting()
    {
        // 下注阶段由 BettingSystem 完成后触发 OnPhaseCompleted
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void DealFlop()
    {
        GlobalEventCenter.TableCallCard.Invoke();
    }

    private void FlopBetting()
    {
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void DealTurn()
    {
        GlobalEventCenter.TableCallCard.Invoke();
    }

    private void TurnBetting()
    {
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void DealRiver()
    {
        GlobalEventCenter.TableCallCard.Invoke();
    }

    private void RiverBetting()
    {
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void Showdown()
    {
        //bug 结束和翻牌之间动画有问题
        GlobalEventCenter.CharacterUseDice.Invoke(); // node 非强制
        DataStream.I.CurrentState = GameState.Showdown;
        GlobalEventCenter.TableCallCard.Invoke();
        GlobalEventCenter.TableFlipAllCard.Invoke();

        //bug 由结算完成推进
        GlobalEventCenter.EndRound.Invoke();
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void EndRound()
    {
        if (DataStream.I.CanContinueThisGame == false)
        {
            Debug.Log("Chips is not enough,GameEnd");
            Debug.Log($"Final Winner is {(DataStream.I.Player.Attribute.Chips > DataStream.I.Npc.Attribute.Chips ? DataStream.I.Player.Attribute.CharacterName : DataStream.I.Npc.Attribute.CharacterName)}");
            return;
        }

        ClearCardsInHand();
        GlobalEventCenter.TableReTurn.Invoke();
        GlobalEventCenter.StartGameCardSystemInit.Invoke();
        GlobalEventCenter.OnPhaseCompleted.Invoke();

        void ClearCardsInHand()
        {
            DataStream.I.Player.Attribute.HandCards.Clear();
            DataStream.I.Npc.Attribute.HandCards.Clear();
        }
    }

    #endregion
}