using System;
using UnityEngine;

public class GameFlow : BaseSystem //todo 游戏流程调整 与事件重新绑定
{
    private CustomEvent ChangeGameState = new();

    // 记录触发 SomeOneAllIn 时的原始阶段，用于决定接下来应该发哪些公共牌
    private GameState _allInOriginState = GameState.NotStarted;
    private int       _phaseStamp;
    private int       _phaseCompletedStamp = -1;

    public void Init()
    {
        EventListener();
    }

    protected sealed override void EventListener()
    {
        ChangeGameState.RemoveListener(ChangeNextStep);
        ChangeGameState.AddListener(ChangeNextStep);
        GlobalEventCenter.GameStart.RemoveListener(StartGame);
        GlobalEventCenter.GameStart.AddListener(StartGame);
        GlobalEventCenter.OnPhaseCompleted.RemoveListener(HandlePhaseCompleted);
        GlobalEventCenter.OnPhaseCompleted.AddListener(HandlePhaseCompleted);
        GlobalEventCenter.AllIn.RemoveListener(SomeOneAllIn);
        GlobalEventCenter.AllIn.AddListener(SomeOneAllIn);
        GlobalEventCenter.TurnEnd.RemoveListener(TurnEnd);
        GlobalEventCenter.TurnEnd.AddListener(TurnEnd);
    }

    private void HandlePhaseCompleted()
    {
        if (IsTurnDrivenState(DataStream.I.CurrentState))
        {
            Debug.Log($"[GameFlow] Ignore OnPhaseCompleted during turn-driven state: {DataStream.I.CurrentState}");
            return;
        }

        CompleteCurrentPhase("OnPhaseCompleted");
    }

    private void TurnEnd(TurnPhaseExternal turnPhaseExternal)
    {
        switch (turnPhaseExternal)
        {
            case TurnPhaseExternal.Betting:
                CompleteCurrentPhase("TurnEnd.Betting");
                break;
            case TurnPhaseExternal.Dice:
                if (NeedsDiceSubPhase(DataStream.I.CurrentState))
                {
                    GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Betting);
                }
                else
                {
                    CompleteCurrentPhase("TurnEnd.Dice");
                }
                break;
            case TurnPhaseExternal.None:
            default:
                break;
        }
    }

    private void CompleteCurrentPhase(string source)
    {
        if (_phaseCompletedStamp == _phaseStamp)
        {
            Debug.Log($"[GameFlow] Duplicate phase completion ignored. state={DataStream.I.CurrentState}, source={source}, stamp={_phaseStamp}");
            return;
        }

        _phaseCompletedStamp = _phaseStamp;
        ChangeGameState.Invoke();
    }

    private static bool NeedsDiceSubPhase(GameState state)
    {
        return state is GameState.FlopBetting or GameState.TurnBetting or GameState.RiverBetting;
    }

    private static bool IsTurnDrivenState(GameState state)
    {
        return state is GameState.PreFlopBetting
            or GameState.FlopBetting
            or GameState.TurnBetting
            or GameState.RiverBetting;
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
        _phaseStamp          = 0;
        _phaseCompletedStamp = -1;
        ConnectCharacter();
        DataStream.I.CurrentState = GameState.NotStarted;
        OnPhaseStart();
    }

    private void ChangeNextStep()
    {
        var previous = DataStream.I.CurrentState;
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

        ValidateTransition(previous, DataStream.I.CurrentState);
        OnPhaseStart();
    }

    private static void ValidateTransition(GameState from, GameState to)
    {
        if (from == to) return;
        if (IsExpectedTransition(from, to)) return;
        Debug.LogWarning($"[FlowInvariant] Unexpected transition: {from} -> {to}");
    }

    private static bool IsExpectedTransition(GameState from, GameState to)
    {
        return from switch
        {
            GameState.NotStarted     => to == GameState.StartRound,
            GameState.StartRound     => to == GameState.DealHoleCards,
            GameState.DealHoleCards  => to == GameState.PreFlopBetting,
            GameState.PreFlopBetting => to == GameState.DealFlop,
            GameState.DealFlop       => to == GameState.FlopBetting,
            GameState.FlopBetting    => to == GameState.DealTurn,
            GameState.DealTurn       => to == GameState.TurnBetting,
            GameState.TurnBetting    => to == GameState.DealRiver,
            GameState.DealRiver      => to == GameState.RiverBetting,
            GameState.RiverBetting   => to == GameState.Showdown,
            GameState.Showdown       => to == GameState.EndRound,
            GameState.EndRound       => to == GameState.StartRound,
            GameState.SomeOneAllIn => to is GameState.DealFlop
                                           or GameState.DealTurn
                                           or GameState.DealRiver
                                           or GameState.Showdown,
            _ => false
        };
    }

    private void OnPhaseStart()
    {
        _phaseStamp++;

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

        GlobalUIManager.gamePanel_InGame?.RequestRefresh();
    }

    #endregion

    #region EventMethodImpl

    private void InitThisGame()
    {
        GlobalEventCenter.StartTableInit.Invoke();
    }

    private void StartRound()
    {
        EmitRoundSkillTiming(TriggerTiming.OnRoundStart);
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
        StartTurnDrivenPhase(DataStream.I.CurrentState);
    }

    private void DealFlop()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void FlopBetting()
    {
        StartTurnDrivenPhase(DataStream.I.CurrentState);
    }

    private void DealTurn()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void TurnBetting()
    {
        StartTurnDrivenPhase(DataStream.I.CurrentState);
    }

    private void DealRiver()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void RiverBetting()
    {
        StartTurnDrivenPhase(DataStream.I.CurrentState);
    }

    private void StartTurnDrivenPhase(GameState state)
    {
        var firstPhase = NeedsDiceSubPhase(state) ? TurnPhaseExternal.Dice : TurnPhaseExternal.Betting;
        GlobalEventCenter.TurnStart.Invoke(firstPhase);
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
            var player = DataStream.I.PlayerAtt;
            var npc    = DataStream.I.NpcAtt;
            if (player != null && npc != null)
            {
                var winner = player.Chips >= npc.Chips ? player.CharacterName : npc.CharacterName;
                Debug.Log($"Final Winner is {winner}");
            }
        }

        GlobalEventCenter.GameFlowEndRound.Invoke();
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke(); // 先重置基础存档数据
    }

    private void EmitRoundSkillTiming(TriggerTiming timing)
    {
        EmitSkillTiming(DataStream.I.PlayerAtt, timing);
        EmitSkillTiming(DataStream.I.NpcAtt, timing);
    }

    private void EmitSkillTiming(CharacterAttribute characterAttribute, TriggerTiming timing)
    {
        if (characterAttribute?.Self == null) return;
        var context = SkillTriggerContext.Create(timing, SkillSourceType.System, characterAttribute.Self);
        context.TargetCharacter = characterAttribute.Self.Enemy;
        context.GameState       = DataStream.I.CurrentState;
        GlobalEventCenter.OnSkillTrigger.Invoke(context);
    }

    #endregion
}
