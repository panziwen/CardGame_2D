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
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void PreFlopBetting()
    {
        // 下注阶段由 BettingSystem 完成后触发 OnPhaseCompleted
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void DealFlop()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void FlopBetting()
    {
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void DealTurn()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void TurnBetting()
    {
        GlobalEventCenter.PlaceBet.Invoke(false);
    }

    private void DealRiver()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void RiverBetting()
    {
        GlobalEventCenter.PlaceBet.Invoke(false);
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
        // 比牌阶段：先让玩家/AI决定是否使用骰子
        // 这里可以加入一个专门的阶段处理骰子
        GlobalEventCenter.CharacterUseDice.Invoke();

        // 延迟一点发剩余公共牌并翻开
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
        GlobalEventCenter.TableFlipAllCard.Invoke();

        // 如果有人弃牌了，结算逻辑可能需要区分
        // 这里触发结算事件（假设后面有系统处理结算）
        // GlobalEventCenter.DoSettlement.Invoke();
    }

    private void EndRound()
    {
        if (DataStream.I.CanContinueThisGame == false)
        {
            Debug.Log("Chips is not enough,GameEnd");
            Debug.Log($"Final Winner is {(DataStream.I.Player.Attribute.Chips > DataStream.I.Npc.Attribute.Chips ? DataStream.I.Player.Attribute.CharacterName : DataStream.I.Npc.Attribute.CharacterName)}");
            return;
        }

        GlobalEventCenter.GameFlowEndRound.Invoke();
        return;
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke(); // 先重置基础存档数据
        GlobalEventCenter.CharacterNewTurnReset.Invoke();   // 再重置角色属性（会用到存档数据引用）
        GlobalEventCenter.TableReTurn.Invoke();
        GlobalEventCenter.StartGameCardSystemInit.Invoke();
        GlobalEventCenter.BettingSystemNewGameInit.Invoke();
        ChangeGameState.Invoke();
    }

    #endregion
}