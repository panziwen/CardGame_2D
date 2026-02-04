using System;
using UnityEngine;

public class GameFlow : BaseSystem //todo 游戏流程调整 与事件重新绑定
{
    private CustomEvent ChangeGameState = new();

    // 记录触发 SomeOneAllIn 时的原始阶段，用于决定接下来应该发哪些公共牌
    private GameState _allInOriginState = GameState.NotStarted;

    public void Init()
    {
        EventListener();
    }

    protected sealed override void EventListener()
    {
        ChangeGameState.AddListener(ChangeNextStep);
        GlobalEventCenter.GameStart.AddListener(StartGame);
        GlobalEventCenter.OnPhaseCompleted.AddListener(() => { ChangeGameState.Invoke(); });
        GlobalEventCenter.AllIn.AddListener(SomeOneAllIn);
        GlobalEventCenter.TurnEnd.AddListener(TurnEnd);
    }

    private void TurnEnd(TurnPhaseExternal turnPhaseExternal)
    {
        switch (turnPhaseExternal)
        {
            case TurnPhaseExternal.Betting:
                ChangeGameState.Invoke();
                break;
            case TurnPhaseExternal.Dice:
                GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Betting); break;
            case TurnPhaseExternal.None:
            default:
                break;
        }
    }

    private void ConnectCharacter()
    {
        if (DataStream.I.Player == null || DataStream.I.Npc == null)
        {
            Debug.LogException(new Exception("当前玩家或者敌人的数据为空,请检查具体数据"));
            return;
        }

        DataStream.I.Player.Event.CharacterConnectEnemy.Invoke(DataStream.I.Npc);
        DataStream.I.Npc.Event.CharacterConnectEnemy.Invoke(DataStream.I.Player);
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
            case GameState.SomeOneAllIn:
                // 根据触发 AllIn 时的原始阶段决定下一步应该发哪一轮公共牌
                switch (_allInOriginState)
                {
                    case GameState.PreFlopBetting:
                        DataStream.I.CurrentState = GameState.DealFlop;
                        break;
                    case GameState.FlopBetting:
                        DataStream.I.CurrentState = GameState.DealTurn;
                        break;
                    case GameState.TurnBetting:
                        DataStream.I.CurrentState = GameState.DealRiver;
                        break;
                    case GameState.RiverBetting:
                        DataStream.I.CurrentState = GameState.Showdown;
                        break;
                    default:
                        DataStream.I.CurrentState = GameState.DealFlop;
                        break;
                }

                break;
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
            case GameState.SomeOneAllIn:   SomeOneAllIn(); break;
        }

        GlobalUIManager.gamePanel_InGame.BetDis.RefreshDice();
        GlobalUIManager.gamePanel_InGame.PlayerIcon.RefreshData();
        GlobalUIManager.gamePanel_InGame.NpcIcon.RefreshData();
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
        GlobalEventCenter.TableShow.Invoke();
        GlobalEventCenter.GetDiceToCharacter.Invoke();
    }

    private void DealHoleCards()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void PreFlopBetting()
    {
        GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Betting);
    }

    private void DealFlop()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void FlopBetting()
    {
        GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Dice);
    }

    private void DealTurn()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void TurnBetting()
    {
        GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Dice);
    }

    private void DealRiver()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void RiverBetting()
    {
        GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Dice);
    }

    private void SomeOneAllIn()
    {
        // 如果有人 All In，我们需要跳过剩余的投注阶段，直接发完所有的公共牌
        // 德州扑克中，如果 PreFlop 有人 All In，则发 Flop -> Turn -> River -> Showdown

        // 如果是在 RiverBetting 时 All In，后面没有发牌阶段了，直接进入 Showdown
        if (DataStream.I.CurrentState == GameState.RiverBetting)
        {
            DataStream.I.CurrentState = GameState.Showdown;
            OnPhaseStart();
            return;
        }

        // 标记处于 All In 状态流程
        // 记录触发 AllIn 时的原始阶段，以便后续正确推进发牌阶段
        _allInOriginState         = DataStream.I.CurrentState;
        DataStream.I.CurrentState = GameState.SomeOneAllIn;
        // ChangeGameState.Invoke();
    }

    private void Showdown()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
        GlobalEventCenter.TableFlipAllCard.Invoke();
    }

    private void EndRound()
    {
        if (DataStream.I.CanContinueThisGame == false)
        {
            Debug.Log("Chips is not enough,GameEnd");
            Debug.Log($"Final Winner is {(DataStream.I.Player.Attribute.Chips > DataStream.I.Npc.Attribute.Chips ? DataStream.I.Player.Attribute.CharacterName : DataStream.I.Npc.Attribute.CharacterName)}");
        }

        GlobalEventCenter.GameFlowEndRound.Invoke();
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke(); // 先重置基础存档数据
    }

    #endregion
}