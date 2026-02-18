using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class GameFlow : BaseSystem //todo 游戏流程调整 与事件重新绑定
{
    private CustomEvent ChangeGameState = new();

    // 记录触发 SomeOneAllIn 时的原始阶段，用于决定接下来应该发哪些公共牌
    private GameState _allInOriginState = GameState.NotStarted;
    private int       _phaseStamp;
    private int       _phaseCompletedStamp = -1;
    private bool      _resumeDispatching;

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
        GlobalEventCenter.GameResume.RemoveListener(ResumeGame);
        GlobalEventCenter.GameResume.AddListener(ResumeGame);
        GlobalEventCenter.RestoreGameFromSave.RemoveListener(OnRestoreGameFromSave);
        GlobalEventCenter.RestoreGameFromSave.AddListener(OnRestoreGameFromSave);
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
                if (HasAnyFolded())
                {
                    ForceEndRoundByFold();
                    break;
                }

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

    private static bool HasAnyFolded()
    {
        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        return (player != null && player.ActionType == ActionType.Fold) ||
               (npc != null && npc.ActionType == ActionType.Fold);
    }

    private void ForceEndRoundByFold()
    {
        if (DataStream.I == null) return;
        var previous = DataStream.I.CurrentState;
        DataStream.I.CurrentState = GameState.EndRound;
        ValidateTransition(previous, DataStream.I.CurrentState);
        OnPhaseStart();
    }

    private void ConnectCharacter(bool resetTable = true)
    {
        if (DataStream.I.Player == null || DataStream.I.Npc == null)
        {
            Debug.LogException(new Exception("当前玩家或者敌人的数据为空,请检查具体数据"));
            return;
        }

        DataStream.I.Player.Event.CharacterConnectEnemy.Invoke(DataStream.I.Npc);
        DataStream.I.Npc.Event.CharacterConnectEnemy.Invoke(DataStream.I.Player);
        if (resetTable)
            GlobalEventCenter.TableNewGameInit.Invoke();
    }

    #region GameFlow

    private void StartGame()
    {
        _phaseStamp          = 0;
        _phaseCompletedStamp = -1;
        DataStream.I.EndResumeFromSave();
        ConnectCharacter();
        DataStream.I.CurrentState = GameState.NotStarted;
        OnPhaseStart();
    }

    private void ResumeGame()
    {
        _phaseStamp          = 0;
        _phaseCompletedStamp = -1;

        ConnectCharacter(resetTable: false);
        DataStream.I.CurrentState = ResolveResumeState();
        DataStream.I.CurGameSaveData.SetSavedGameState(DataStream.I.CurrentState);
        DataStream.I.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
        DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
        GlobalEventCenter.StartTableInit.Invoke();
    }

    private static GameState ResolveResumeState()
    {
        var saved = DataStream.I?.CurGameSaveData?.SavedGameState ?? GameState.NotStarted;
        var normalized = saved switch
        {
            GameState.NotStarted    => InferStateByPublicCardCount(),
            GameState.StartRound    => GameState.PreFlopBetting,
            GameState.DealHoleCards => GameState.PreFlopBetting,
            GameState.DealFlop      => GameState.FlopBetting,
            GameState.DealTurn      => GameState.TurnBetting,
            GameState.DealRiver     => GameState.RiverBetting,
            GameState.EndRound      => GameState.PreFlopBetting,
            GameState.SomeOneAllIn  => GameState.Showdown,
            _                       => saved
        };

        return NormalizeResumeState(normalized);
    }

    private static GameState NormalizeResumeState(GameState state)
    {
        var publicCount = DataStream.I?.CurGameSaveData?.PublicCard?.Count ?? 0;

        if (publicCount == 0 && state is GameState.FlopBetting or GameState.TurnBetting or GameState.RiverBetting or GameState.Showdown)
            return GameState.PreFlopBetting;
        if (publicCount <= 3 && state is GameState.TurnBetting or GameState.RiverBetting or GameState.Showdown)
            return GameState.FlopBetting;
        if (publicCount == 4 && state is GameState.RiverBetting or GameState.Showdown)
            return GameState.TurnBetting;
        if (publicCount >= 5 && state == GameState.PreFlopBetting)
            return GameState.RiverBetting;

        return state;
    }

    private static GameState InferStateByPublicCardCount()
    {
        var publicCount = DataStream.I?.CurGameSaveData?.PublicCard?.Count ?? 0;
        return publicCount switch
        {
            <= 0 => GameState.PreFlopBetting,
            <= 3 => GameState.FlopBetting,
            4    => GameState.TurnBetting,
            _    => GameState.RiverBetting
        };
    }

    private void OnRestoreGameFromSave()
    {
        if (DataStream.I == null || DataStream.I.IsResumingGame == false)
            return;
        if (_resumeDispatching) return;
        _resumeDispatching = true;
        CoroutineHost.I.Run(ResumeAfterRestoreRoutine());
    }

    private IEnumerator ResumeAfterRestoreRoutine()
    {
        yield return null;
        _resumeDispatching = false;

        if (DataStream.I == null || DataStream.I.IsResumingGame == false)
            yield break;

        if (DataStream.I.CurrentState == GameState.Showdown)
        {
            DataStream.I.EndResumeFromSave();
            Showdown();
            yield break;
        }

        var state = DataStream.I.CurrentState;
        if (IsTurnDrivenState(state))
        {
            var firstPhase = NeedsDiceSubPhase(state) ? TurnPhaseExternal.Dice : TurnPhaseExternal.Betting;
            DataStream.I.EndResumeFromSave();
            GlobalEventCenter.TurnStart.Invoke(firstPhase);
            GlobalUIManager.gamePanel_InGame?.RequestRefresh();
            yield break;
        }

        DataStream.I.EndResumeFromSave();
        ChangeGameState.Invoke();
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
            GameState.PreFlopBetting => to == GameState.DealFlop || to == GameState.EndRound,
            GameState.DealFlop       => to == GameState.FlopBetting,
            GameState.FlopBetting    => to == GameState.DealTurn || to == GameState.EndRound,
            GameState.DealTurn       => to == GameState.TurnBetting,
            GameState.TurnBetting    => to == GameState.DealRiver || to == GameState.EndRound,
            GameState.DealRiver      => to == GameState.RiverBetting,
            GameState.RiverBetting   => to == GameState.Showdown || to == GameState.EndRound,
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
        DataStream.I.CurGameSaveData.SetSavedGameState(DataStream.I.CurrentState);
        if (IsTurnDrivenState(DataStream.I.CurrentState) == false)
        {
            DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
            DataStream.I.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
        }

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
        SkillFlow.EmitSkillTiming(timing, SkillSourceType.System, characterAttribute.Self, characterAttribute.Self.Enemy);
    }

    #endregion
}


public class BattleAnalyticsSystem : BaseSystem
{
    private readonly Dictionary<TriggerTiming, int> _triggerCount = new();
    private int  _sessionRoundCount;
    private int  _playerRoundWinCount;
    private int  _npcRoundWinCount;
    private int  _drawRoundCount;
    private int  _roundStartPlayerChips;
    private int  _roundStartNpcChips;
    private int  _currentRoundTurnActions;
    private int  _currentRoundSkillTriggers;
    private int  _sumRoundTurnActions;
    private int  _sumRoundSkillTriggers;
    private int  _sumRoundMainPot;
    private bool _autoContinueQueued;

    private const int TriggerTopCount = 8;

    public void Init()
    {
        EventListener();
    }

    protected override void EventListener()
    {
        GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        GlobalEventCenter.TurnActionCompleted.RemoveListener(OnTurnActionCompleted);
        GlobalEventCenter.TurnActionCompleted.AddListener(OnTurnActionCompleted);
        GlobalEventCenter.GameFlowEndRound.RemoveListener(OnGameFlowEndRound);
        GlobalEventCenter.GameFlowEndRound.AddListener(OnGameFlowEndRound);
        GlobalEventCenter.DS_BackToWorld.RemoveListener(OnBackToWorld);
        GlobalEventCenter.DS_BackToWorld.AddListener(OnBackToWorld);
    }

    private void OnSkillTrigger(SkillTriggerContext context)
    {
        if (context == null) return;

        if (_triggerCount.TryGetValue(context.Timing, out var count))
            _triggerCount[context.Timing] = count + 1;
        else
            _triggerCount[context.Timing] = 1;

        _currentRoundSkillTriggers++;

        if (context.Timing == TriggerTiming.OnRoundStart && context.SourceCharacter != null && context.SourceCharacter.IsPlayer)
        {
            _sessionRoundCount++;
            _roundStartPlayerChips = DataStream.I?.PlayerAtt?.Chips ?? 0;
            _roundStartNpcChips    = DataStream.I?.NpcAtt?.Chips ?? 0;
            _currentRoundTurnActions   = 0;
            _currentRoundSkillTriggers = 1;
        }
    }

    private void OnTurnActionCompleted(CharacterAttribute _)
    {
        _currentRoundTurnActions++;
    }

    private void OnGameFlowEndRound()
    {
        ResolveRoundWinner();
        _sumRoundTurnActions   += _currentRoundTurnActions;
        _sumRoundSkillTriggers += _currentRoundSkillTriggers;
        _sumRoundMainPot       += Mathf.Max(0, DataStream.I?.CurGameSaveData?.MainPot ?? 0);

        if (GameOperation.I != null && GameOperation.I.EnableRoundMetricsLog)
            Debug.Log(BuildRoundSummary());

        TryAutoContinue();
    }

    private void ResolveRoundWinner()
    {
        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        if (player == null || npc == null) return;

        var playerDelta = player.Chips - _roundStartPlayerChips;
        var npcDelta    = npc.Chips - _roundStartNpcChips;

        if (playerDelta > npcDelta)
            _playerRoundWinCount++;
        else if (npcDelta > playerDelta)
            _npcRoundWinCount++;
        else
            _drawRoundCount++;
    }

    private string BuildRoundSummary()
    {
        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        var playerChips = player?.Chips ?? 0;
        var npcChips    = npc?.Chips ?? 0;
        var pot         = Mathf.Max(0, DataStream.I?.CurGameSaveData?.MainPot ?? 0);

        var sb = new StringBuilder();
        sb.Append("[RoundMetrics] ");
        sb.Append($"round={_sessionRoundCount}, ");
        sb.Append($"wins(Player/Npc/Draw)={_playerRoundWinCount}/{_npcRoundWinCount}/{_drawRoundCount}, ");
        sb.Append($"chips(Player/Npc)={playerChips}/{npcChips}, ");
        sb.Append($"pot={pot}, ");
        sb.Append($"turnActions={_currentRoundTurnActions}, ");
        sb.Append($"skillTriggers={_currentRoundSkillTriggers}");
        return sb.ToString();
    }

    private void TryAutoContinue()
    {
        var op = GameOperation.I;
        if (op == null || !op.AutoContinueNextRound) return;
        if (_autoContinueQueued) return;

        var maxRounds = Mathf.Max(0, op.AutoContinueMaxRounds);
        if (maxRounds > 0 && _sessionRoundCount >= maxRounds)
        {
            if (op.EnableRoundMetricsLog)
                Debug.Log(BuildSessionSummary());
            return;
        }

        _autoContinueQueued = true;
        CoroutineHost.I.Run(AutoContinueRoutine(Mathf.Max(0f, op.AutoContinueDelay)));
    }

    private IEnumerator AutoContinueRoutine(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        _autoContinueQueued = false;
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke();
        GlobalEventCenter.TableReTurn.Invoke();
        GlobalEventCenter.StartGameCardSystemInit.Invoke();
        GlobalEventCenter.BettingSystemNewGameInit.Invoke();
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void OnBackToWorld()
    {
        if (GameOperation.I != null && GameOperation.I.EnableRoundMetricsLog)
            Debug.Log(BuildSessionSummary());
    }

    private string BuildSessionSummary()
    {
        var rounds = Mathf.Max(1, _sessionRoundCount);
        var playerWinRate = _playerRoundWinCount * 100f / rounds;
        var npcWinRate    = _npcRoundWinCount * 100f / rounds;
        var drawRate      = _drawRoundCount * 100f / rounds;
        var avgActions    = _sumRoundTurnActions   / (float)rounds;
        var avgTriggers   = _sumRoundSkillTriggers / (float)rounds;
        var avgPot        = _sumRoundMainPot       / (float)rounds;

        var sb = new StringBuilder();
        sb.Append("[SessionMetrics] ");
        sb.Append($"rounds={_sessionRoundCount}, ");
        sb.Append($"wins(Player/Npc/Draw)={_playerRoundWinCount}/{_npcRoundWinCount}/{_drawRoundCount}, ");
        sb.Append($"winRate(Player/Npc/Draw)={playerWinRate:F1}%/{npcWinRate:F1}%/{drawRate:F1}%, ");
        sb.Append($"avgTurnActions={avgActions:F2}, ");
        sb.Append($"avgSkillTriggers={avgTriggers:F2}, ");
        sb.Append($"avgMainPot={avgPot:F1}");

        if (_triggerCount.Count > 0)
        {
            sb.Append(", triggerTop=");
            var first = true;
            foreach (var pair in _triggerCount.OrderByDescending(p => p.Value).Take(TriggerTopCount))
            {
                if (!first) sb.Append("|");
                sb.Append(pair.Key).Append(":").Append(pair.Value);
                first = false;
            }
        }

        return sb.ToString();
    }
}

