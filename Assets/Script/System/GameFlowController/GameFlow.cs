using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

public class GameFlow : BaseSystem
{
    private readonly CustomEvent ChangeGameState = new();

    // 记录触发 SomeOneAllIn 时的原始阶段，用于决定接下来应该发哪些公共牌
    private GameState     _allInOriginState = GameState.NotStarted;
    private bool          _endRoundFailSafeAllowAutoAdvance;
    private Coroutine     _endRoundFailSafeCoroutine;
    private GameOperation _gameOperation;
    private bool          _hasRoundStartSnapshot;
    private BossPhase     _lastBossPhase;
    private int           _phaseCompletedStamp = -1;
    private int           _phaseStamp;
    private bool          _resumeDispatching;
    private int           _roundSequence;
    private int           _roundStartNpcChips;
    private int           _roundStartPlayerChips;
    private bool          _trophyOpeningApplied;

    public void Init(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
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
                    GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Betting);
                else
                    CompleteCurrentPhase("TurnEnd.Dice");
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

    private static bool EarlyEndActive()
    {
        return RuleModifierManager.I != null && RuleModifierManager.I.HasRule("Proc_EarlyEnd");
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
               (npc    != null && npc.ActionType    == ActionType.Fold);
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
            Debug.LogException(new Exception("Current player or enemy data is null. Please check the data."));
            return;
        }

        DataStream.I.Player.Event.CharacterConnectEnemy.Invoke(DataStream.I.Npc);
        DataStream.I.Npc.Event.CharacterConnectEnemy.Invoke(DataStream.I.Player);
        if (resetTable)
            GlobalEventCenter.TableNewGameInit.Invoke();
    }

    private enum BossPhase
    {
        None,
        Opening,
        Midfight,
        Finisher
    }

    #region GameFlow

    private void StartGame()
    {
        StopEndRoundFailSafe();
        _phaseStamp            = 0;
        _phaseCompletedStamp   = -1;
        _roundStartPlayerChips = 0;
        _roundStartNpcChips    = 0;
        _roundSequence         = Mathf.Max(0, DataStream.I?.WorldProgress?.LastRoundIndex ?? 0);
        _hasRoundStartSnapshot = false;
        _lastBossPhase         = BossPhase.None;
        _trophyOpeningApplied  = false;
        DataStream.I.EndResumeFromSave();
        ConnectCharacter();
        DataStream.I.CurrentState = GameState.NotStarted;
        PlayGameBgm();
        OnPhaseStart();
    }

    private void PlayGameBgm()
    {
        var isBoss = DataStream.I?.WorldProgress?.CurrentIsBoss ?? false;
        if (isBoss)
            AudioSystem.Instance.PlayMusic("Audio/BGM/BossBattle/LastStand");
        else
            AudioSystem.Instance.PlayMusic("Audio/BGM/NpcBattle/DiceShuffle");
    }

    private void ResumeGame()
    {
        StopEndRoundFailSafe();
        _phaseStamp            = 0;
        _phaseCompletedStamp   = -1;
        _roundStartPlayerChips = 0;
        _roundStartNpcChips    = 0;
        _roundSequence         = Mathf.Max(0, DataStream.I?.WorldProgress?.LastRoundIndex ?? 0);
        _hasRoundStartSnapshot = false;
        _lastBossPhase         = BossPhase.None;
        _trophyOpeningApplied  = false;

        ConnectCharacter(false);
        PrepareResumeAsNewRound();
        DataStream.I.CurrentState = GameState.NotStarted;
        DataStream.I.CurGameSaveData.SetSavedGameState(GameState.NotStarted);
        DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
        DataStream.I.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
        DataStream.I.SetCurrentTurnActor(null);
        Debug.Log("[GameFlow] Resume mode: ignore intra-round phase and restart from new round.");
        GlobalEventCenter.StartTableInit.Invoke();
    }

    private static void PrepareResumeAsNewRound()
    {
        var ds = DataStream.I;
        if (ds == null) return;
        var game = ds.CurGameSaveData;
        if (game == null) return;

        game.PublicCard?.Clear();
        game.MainPot       = 0;
        game.CurrentBet    = 0;
        game.LastBet       = 0;
        game.LastRaiseSize = 0;
        game.SetSavedTurnPhase(TurnPhaseExternal.None);
        game.SetSavedTurnActorRole(SaveSystemClass.CurGameSaveData.TurnActorRoleNone);

        var playerSave = ds.PlayerSaveData;
        var npcSave    = ds.NpcSaveData;
        if (playerSave != null)
        {
            playerSave.CardInHand?.Clear();
            playerSave.SetRoundRuntimeState(ActionType.None, false, false, 0, 0, 0);
        }

        if (npcSave != null)
        {
            npcSave.CardInHand?.Clear();
            npcSave.SetRoundRuntimeState(ActionType.None, false, false, 0, 0, 0);
        }

        if (game.SidePot != null)
        {
            var keys = game.SidePot.Keys.ToList();
            foreach (var key in keys)
                game.SidePot[key] = 0;
        }
    }

    private void OnRestoreGameFromSave()
    {
        if (DataStream.I == null || !DataStream.I.IsResumingGame)
            return;
        if (_resumeDispatching) return;
        _resumeDispatching = true;
        CoroutineHost.I.Run(ResumeAfterRestoreRoutine());
    }

    private IEnumerator ResumeAfterRestoreRoutine()
    {
        yield return null;
        _resumeDispatching = false;

        if (DataStream.I == null || !DataStream.I.IsResumingGame)
            yield break;
        GlobalEventCenter.BettingSystemNewGameInit.Invoke();
        DataStream.I.EndResumeFromSave();
        ChangeGameState.Invoke();
        GlobalUIManager.gamePanel_InGame?.RequestRefresh();
    }

    private void ChangeNextStep()
    {
        var previous = DataStream.I.CurrentState;
        switch (DataStream.I.CurrentState)
        {
            case GameState.NotStarted:     DataStream.I.CurrentState = GameState.StartRound; break;
            case GameState.StartRound:     DataStream.I.CurrentState = GameState.DealHoleCards; break;
            case GameState.DealHoleCards:  DataStream.I.CurrentState = GameState.PreFlopDice; break;
            case GameState.PreFlopDice:    DataStream.I.CurrentState = GameState.PreFlopBetting; break;
            case GameState.PreFlopBetting: DataStream.I.CurrentState = GameState.DealFlop; break;
            case GameState.DealFlop:       DataStream.I.CurrentState = GameState.FlopBetting; break;
            case GameState.FlopBetting:
                DataStream.I.CurrentState = EarlyEndActive()
                    ? GameState.Showdown
                    : GameState.DealTurn;
                break;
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
                        DataStream.I.CurrentState = EarlyEndActive()
                            ? GameState.Showdown
                            : GameState.DealTurn;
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
            GameState.DealHoleCards  => to == GameState.PreFlopDice,
            GameState.PreFlopDice    => to == GameState.PreFlopBetting,
            GameState.PreFlopBetting => to == GameState.DealFlop || to == GameState.EndRound,
            GameState.DealFlop       => to == GameState.FlopBetting,
            GameState.FlopBetting    => to == GameState.DealTurn || to == GameState.EndRound || to == GameState.Showdown,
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
        if (!IsTurnDrivenState(DataStream.I.CurrentState))
        {
            DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
            DataStream.I.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
            DataStream.I.SetCurrentTurnActor(null);
        }

        switch (DataStream.I.CurrentState)
        {
            case GameState.NotStarted:     InitThisGame(); break;
            case GameState.StartRound:     StartRound(); break;
            case GameState.DealHoleCards:  DealHoleCards(); break;
            case GameState.PreFlopDice:    PreFlopDice(); break;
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
        if (RuleModifierManager.I != null && !DataStream.I.IsResumingGame)
        {
            // 获取当前Act与是否是Boss
            var act        = 1;
            var isBoss     = false;
            var destinyTag = string.Empty;
            if (DataStream.I.WorldProgress != null)
            {
                act    = DataStream.I.WorldProgress.Chapter;
                isBoss = DataStream.I.WorldProgress.CurrentIsBoss;
                if (DataStream.I.WorldProgress.CurrentIsDestiny)
                    destinyTag = DataStream.I.WorldProgress.CurrentDestinyTag;
            }

            RuleModifierManager.I.GenerateRules(act, isBoss, destinyTag);
        }

        if (!EnsureRoundParticipantsReady())
            return;

        BattleAnalyticsSystem.I?.EnsureRoundMetricsStarted();
        ResetRoundLinkageState();
        ApplyTrophyOpeningState();
        ApplyDestinyOpeningState();
        ApplyBossOpeningState();
        ApplyRoundLinkagePrimer();
        CaptureRoundStartSnapshot();
        UpdateBossPhaseForRound();
        ApplyDestinyRoundEvent();
        EmitRoundSkillTiming(TriggerTiming.OnRoundStart);
        GlobalEventCenter.ChoseDealer.Invoke();
        GlobalEventCenter.TableShow.Invoke();
        GlobalEventCenter.GetDiceToCharacter.Invoke();
    }

    // Prevent round flow from starting when runtime participants are missing.
    private bool EnsureRoundParticipantsReady()
    {
        var ds = DataStream.I;
        if (ds == null)
        {
            Debug.LogWarning("[GameFlow] StartRound aborted: DataStream is null.");
            return false;
        }

        var hasPlayer = ds.PlayerAtt != null;
        var hasNpc    = ds.NpcAtt    != null;
        if (hasPlayer && hasNpc)
            return true;

        Debug.LogWarning(
                         $"[GameFlow] StartRound aborted: missing participant(s). playerReady={hasPlayer}, npcReady={hasNpc}");

        if (!hasPlayer)
        {
            GlobalUIManager.SceneFlow?.LoadScene(AppScene.CharacterSelect);
            return false;
        }

        if (!hasNpc)
        {
            GlobalUIManager.SceneFlow?.LoadScene(AppScene.World);
            return false;
        }

        return false;
    }

    private void DealHoleCards()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
    }

    private void PreFlopDice()
    {
        // PreFlop 骰子阶段：发完手牌后的可选掷骰时机（与 Flop/Turn/River 行为一致）
        GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Dice);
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
        PrepareStreetLinkageState();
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

    private void ApplyTrophyOpeningState()
    {
        if (_trophyOpeningApplied) return;

        var ds     = DataStream.I;
        var meta   = ds?.MetaProgress;
        var player = ds?.PlayerAtt;
        if (ds == null || meta == null || player == null) return;

        var trophyCount = Mathf.Max(0, meta.Trophies?.Count ?? 0);
        if (trophyCount <= 0) return;

        _trophyOpeningApplied = true;

        var logParts = new List<string>();
        if (trophyCount >= 1 && player.TryGainMomentum(1, "TrophyOpening:Momentum", true))
            logParts.Add("+1M");

        if (trophyCount >= 3)
        {
            player.AddJokerCharge(JokerKind.Small);
            logParts.Add("+SmallJoker");
        }

        if (trophyCount >= 5)
        {
            player.NextDiceBonus += 1;
            logParts.Add("Dice+1");
        }

        if (logParts.Count > 0)
            Debug.Log($"[Trophy] Opening bonus applied (trophies={trophyCount}): {string.Join(", ", logParts)}");
    }

    private void Showdown()
    {
        GlobalEventCenter.TableCallCard.Invoke(DataStream.I.CurrentState);
        GlobalEventCenter.TableFlipAllCard.Invoke();
    }

    private void EndRound()
    {
        StopEndRoundFailSafe();
        CaptureRoundEndSnapshot();
        GlobalEventCenter.GameFlowEndRound.Invoke();

        var shouldBackToWorld = DataStream.I != null && !DataStream.I.CanContinueThisGame;
        if (shouldBackToWorld)
        {
            HandleBattleFinishedAndProgress();
            GlobalEventCenter.DS_CurGameSaveDataReset.Invoke();
            DataStream.I.SetCurrentTurnActor(null);
            DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
            GlobalEventCenter.DS_BackToWorld.Invoke();
            var progress                    = DataStream.I?.WorldProgress;
            var chapterTerminalReached      = progress       != null && progress.ChapterTerminalReached;
            var chapterTerminalPopupPending = progress       != null && progress.ChapterTerminalPendingPopup;
            var jumpToStartOnTerminal       = _gameOperation == null || _gameOperation.ReturnToStartOnChapterTerminal;
            var targetScene = chapterTerminalReached && jumpToStartOnTerminal && !chapterTerminalPopupPending
                                  ? AppScene.Start
                                  : AppScene.World;
            SaveSystemSever.I?.Save(true);
            GlobalUIManager.SceneFlow.LoadScene(targetScene);
            return;
        }

        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke(); // 先重置基础存档数据

        // Fail-safe: keep manual flow deterministic; only auto-advance when auto-continue mode is enabled.
        var autoContinue = _gameOperation != null && _gameOperation.AutoContinueNextRound;
        if (!autoContinue)
            GlobalUIManager.I?.continuePanel?.Show();

        StartEndRoundFailSafe(autoContinue);
    }

    private static void HandleBattleFinishedAndProgress()
    {
        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        if (player == null || npc == null) return;

        var compare   = player.Chips.CompareTo(npc.Chips);
        var playerWin = compare > 0;
        var draw      = compare == 0;
        DataStream.I.CompleteTableChallenge(playerWin, draw);

        var progress = DataStream.I.WorldProgress;
        var winner   = draw ? "Draw" : playerWin ? player.CharacterName : npc.CharacterName;
        Debug.Log(
                  $"[Progress] BattleEnd winner={winner}, chips={player.Chips}/{npc.Chips}, bossPoint={progress.BossPoint}/{progress.BossPointThreshold}, chapter={progress.Chapter}, lowSecPenalty={progress.LowSecurityPenaltyMatches}, bossPause={progress.BossUnlockPauseMatches}");
        if (progress.ChapterTerminalReached)
            Debug.Log($"[Progress] Chapter terminal reached at chapter {Mathf.Max(1, progress.ChapterTerminalAt)}.");

#if DEMO_BUILD
        // Demo：始终停留在第 1 章，不推进章节
        progress.Chapter = 1;
        progress.ChapterTerminalReached = false;

        // Demo 结束弹窗：打赢 Boss 时触发
        if (progress.CurrentIsBoss && playerWin && !draw)
        {
            GlobalUIManager.I?.demoEndPanel?.RequestShow();
        }
#endif

        if (SaveSystemSever.I != null)
            SaveSystemSever.I.Save(true);
    }

    private void EmitRoundSkillTiming(TriggerTiming timing)
    {
        EmitSkillTiming(DataStream.I.PlayerAtt, timing);
        EmitSkillTiming(DataStream.I.NpcAtt,    timing);
    }

    private static void ResetRoundLinkageState()
    {
        var ds = DataStream.I;
        ds?.PlayerAtt?.ResetLinkageForNewRound();
        ds?.NpcAtt?.ResetLinkageForNewRound();
    }

    private static void PrepareStreetLinkageState()
    {
        var ds     = DataStream.I;
        var player = ds?.PlayerAtt;
        var npc    = ds?.NpcAtt;
        player?.ResetLinkageForNewStreet();
        npc?.ResetLinkageForNewStreet();
        ValidateStreetLinkageReset(player);
        ValidateStreetLinkageReset(npc);
        TryGrantAntiSnowballGuard(player, npc);
    }

    private static void ValidateStreetLinkageReset(CharacterAttribute actor)
    {
        if (actor == null) return;

        var momentumResetOk = actor.RoundMomentumGain == 0;
        var tagsCleared     = actor.LinkageTags == null || actor.LinkageTags.Count == 0;
        BattleAnalyticsSystem.I?.ReportStreetResetValidation(actor, momentumResetOk, tagsCleared);

        if (momentumResetOk && tagsCleared) return;

        var issue = new StringBuilder(64);
        if (!momentumResetOk)
            issue.Append("RoundMomentumGain not reset");
        if (!tagsCleared)
        {
            if (issue.Length > 0) issue.Append("; ");
            issue.Append("LinkageTags not cleared");
        }

        Debug.LogWarning($"[Linkage] Street reset violation for {actor.CharacterName}: {issue}");
    }

    private static void TryGrantAntiSnowballGuard(CharacterAttribute player, CharacterAttribute npc)
    {
        if (player == null || npc == null) return;

        var playerChips = Mathf.Max(0, player.Chips);
        var npcChips    = Mathf.Max(0, npc.Chips);
        if (playerChips == npcChips) return;

        var leader = playerChips > npcChips ? player : npc;
        var lagger = leader      == player ? npc : player;

        var leaderChips = Mathf.Max(1, leader.Chips);
        var gapRatio    = (leaderChips - Mathf.Max(0, lagger.Chips)) / (float)leaderChips;
        if (gapRatio <= 0.30f) return;

        var ctx = SkillFlow.EmitSkillTiming(TriggerTiming.OnRoundStart, SkillSourceType.System, lagger?.Self,
                                            lagger?.Self?.Enemy);
        if (ctx != null)
        {
            if (!ctx.AddLinkageTag(LinkageTagType.Guard)) return;
            ctx.LinkageTriggered   = true;
            ctx.ProducedLinkageTag = LinkageTagType.Guard;
        }
        else
        {
            if (!lagger.TryAddLinkageTag(LinkageTagType.Guard)) return;
        }

        Debug.Log($"[Linkage] AntiSnowball guard -> {lagger.CharacterName} (gap={gapRatio:P0})");
    }

    private static void ApplyDestinyOpeningState()
    {
        var wp = DataStream.I?.WorldProgress;
        if (wp == null || !wp.CurrentIsDestiny) return;

        var destinyTag = NormalizeDestinyTag(wp.CurrentDestinyTag);
        if (string.IsNullOrWhiteSpace(destinyTag)) return;

        var openingTag = ResolveDestinyOpeningTag(destinyTag);
        if (openingTag == LinkageTagType.None) return;

        var player        = DataStream.I?.PlayerAtt;
        var npc           = DataStream.I?.NpcAtt;
        var playerApplied = player != null && player.TryAddLinkageTag(openingTag);
        var npcApplied    = npc    != null && npc.TryAddLinkageTag(openingTag);

        var playerMomentum = ResolveDestinyOpeningMomentum(destinyTag, true);
        var npcMomentum    = ResolveDestinyOpeningMomentum(destinyTag, false);
        var playerMomentumApplied = playerMomentum > 0 && player != null &&
                                    player.TryGainMomentum(playerMomentum, $"DestinyOpen:{destinyTag}", true);
        var npcMomentumApplied = npcMomentum > 0 && npc != null &&
                                 npc.TryGainMomentum(npcMomentum, $"DestinyOpen:{destinyTag}", true);

        var cheatVisionDebuffApplied = false;
        if (IsCheaterDestinyTag(destinyTag) && npc != null)
        {
            npc.ApplyLoseVision();
            cheatVisionDebuffApplied = true;
        }

        var debtJokerGrantApplied = false;
        if (IsDebtDestinyTag(destinyTag) && player != null)
        {
            player.AddJokerCharge(JokerKind.Small);
            debtJokerGrantApplied = true;
        }

        var fateDiceBonusApplied = false;
        if (IsFateDestinyTag(destinyTag))
        {
            if (player != null) player.NextDiceBonus += 1;
            if (npc    != null) npc.NextDiceBonus    += 1;
            fateDiceBonusApplied = true;
        }

        if (!playerApplied            && !npcApplied            &&
            !playerMomentumApplied    && !npcMomentumApplied    &&
            !cheatVisionDebuffApplied && !debtJokerGrantApplied && !fateDiceBonusApplied)
            return;

        Debug.Log(
                  $"[Destiny] Opening state applied. destiny={destinyTag}, linkage={openingTag}, playerTag={playerApplied}, npcTag={npcApplied}, playerM={playerMomentumApplied}, npcM={npcMomentumApplied}, cheatDebuff={cheatVisionDebuffApplied}, debtJoker={debtJokerGrantApplied}, fateDiceBonus={fateDiceBonusApplied}");
    }

    private void ApplyRoundLinkagePrimer()
    {
        var ds     = DataStream.I;
        var player = ds?.PlayerAtt?.Self;
        var npc    = ds?.NpcAtt?.Self;
        if (player == null || npc == null) return;

        var ec = BattleAnalyticsSystem.I?.MetricsEventCenter ?? GlobalEventCenter;

        ApplyPrimerForActor(ec, player, npc,    ResolvePrimerTag(player.Attribute), 1, "RoundPrimer");
        ApplyPrimerForActor(ec, npc,    player, ResolvePrimerTag(npc.Attribute),    1, "RoundPrimer");

        if (player.Attribute.Chips != npc.Attribute.Chips)
        {
            var lagger = player.Attribute.Chips < npc.Attribute.Chips ? player : npc;
            ApplyPrimerForActor(ec, lagger, lagger.Enemy, ResolvePrimerTag(lagger.Attribute, true), 0,
                                "RoundPrimerLagger");
        }

        // Provide a second lightweight linkage seed per side to keep linkage density stable in batch runs.
        ApplyPrimerForActor(ec, player, npc,    ResolvePrimerTag(player.Attribute), 0, "RoundPrimerBoost");
        ApplyPrimerForActor(ec, npc,    player, ResolvePrimerTag(npc.Attribute),    0, "RoundPrimerBoost");
    }

    private static LinkageTagType ResolvePrimerTag(CharacterAttribute attr, bool preferGuard = false)
    {
        if (attr == null) return LinkageTagType.None;

        var preferred = preferGuard
                            ? LinkageTagType.Guard
                            : attr.LinkageArchetype switch
                            {
                                LinkageArchetypeType.Control  => LinkageTagType.Insight,
                                LinkageArchetypeType.Burst    => LinkageTagType.Pressure,
                                LinkageArchetypeType.Comeback => LinkageTagType.Guard,
                                _                             => LinkageTagType.Chaos
                            };

        var candidates = new[]
        {
            preferred,
            LinkageTagType.Insight,
            LinkageTagType.Pressure,
            LinkageTagType.Guard,
            LinkageTagType.Chaos
        };

        for (var i = 0; i < candidates.Length; i++)
        {
            var tag = candidates[i];
            if (tag == LinkageTagType.None) continue;
            if (!attr.HasLinkageTag(tag)) return tag;
        }

        return LinkageTagType.None;
    }

    private static void ApplyPrimerForActor(EventCenter ec, Character actor, Character target, LinkageTagType tag,
                                            int         momentum,
                                            string      reason)
    {
        if (ec == null || actor?.Attribute == null) return;

        var ctx = SkillTriggerContext.Create(TriggerTiming.OnRoundStart, SkillSourceType.System, actor);
        ctx.TargetCharacter = target;
        if (tag != LinkageTagType.None)
            ctx.AddLinkageTag(tag, actor);
        if (momentum != 0)
            ctx.TryGainMomentum(momentum, reason, actor, true);

        var analytics = BattleAnalyticsSystem.I;
        var syntheticMetrics = analytics      != null && analytics.IsMetricsActive &&
                               ctx.SourceType == SkillSourceType.System;
        if (syntheticMetrics)
            analytics.AddSyntheticLinkage(ctx.SourceType, ctx.ProducedLinkageTag,
                                          ctx.ConsumedLinkageTag, ctx.MomentumDelta, ctx.LinkageNote);

        ec.OnSkillTrigger.Invoke(ctx);

        if (ctx.EffectDispatchCount == 0 && HasLinkagePayload(ctx))
        {
            ctx.EffectDispatchCount++;
            if (!syntheticMetrics)
                ec.OnSkillEffect.Invoke(ctx);
        }
    }

    private static bool HasLinkagePayload(SkillTriggerContext context)
    {
        if (context == null) return false;
        return context.LinkageTriggered                          ||
               context.ProducedLinkageTag != LinkageTagType.None ||
               context.ConsumedLinkageTag != LinkageTagType.None ||
               context.MomentumDelta      != 0                   ||
               !string.IsNullOrWhiteSpace(context.LinkageNote);
    }

    private void ApplyDestinyRoundEvent()
    {
        var wp = DataStream.I?.WorldProgress;
        if (wp == null || !wp.CurrentIsDestiny) return;

        var destinyTag = NormalizeDestinyTag(wp.CurrentDestinyTag);
        if (string.IsNullOrWhiteSpace(destinyTag)) return;

        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        if (player == null || npc == null) return;

        var roundIndex = Mathf.Max(1, _roundSequence);
        var slot       = (roundIndex - 1) % 4;

        var playerTagApplied      = false;
        var npcTagApplied         = false;
        var playerMomentumApplied = false;
        var npcMomentumApplied    = false;
        var playerDiceBonus       = false;
        var npcDiceBonus          = false;
        var playerJokerApplied    = false;
        var npcJokerApplied       = false;
        var npcMomentumSpent      = false;
        var playerStatusApplied   = false;
        var npcStatusApplied      = false;

        if (IsMadDestinyTag(destinyTag))
        {
            switch (slot)
            {
                case 0:
                    npcTagApplied      = npc.TryAddLinkageTag(LinkageTagType.Chaos);
                    npcMomentumApplied = npc.TryGainMomentum(1, "DestinyMad:Chaos", true);
                    playerTagApplied   = player.TryAddLinkageTag(LinkageTagType.Guard);
                    break;
                case 1:
                    playerTagApplied      = player.TryAddLinkageTag(LinkageTagType.Chaos);
                    playerMomentumApplied = player.TryGainMomentum(1, "DestinyMad:Chaos", true);
                    npcTagApplied         = npc.TryAddLinkageTag(LinkageTagType.Pressure);
                    break;
                case 2:
                    player.NextDiceBonus += 1;
                    npc.NextDiceBonus    += 1;
                    playerDiceBonus      =  true;
                    npcDiceBonus         =  true;
                    break;
                case 3:
                    playerStatusApplied = true;
                    npcStatusApplied    = true;
                    player.ApplyForceNextDiceBad();
                    npc.ApplyForceNextDiceBad();
                    playerMomentumApplied = player.TryGainMomentum(1, "DestinyMad:Surge", true);
                    npcMomentumApplied    = npc.TryGainMomentum(1, "DestinyMad:Surge", true);
                    break;
            }
        }
        else if (IsCheaterDestinyTag(destinyTag))
        {
            switch (slot)
            {
                case 0:
                    playerTagApplied      = player.TryAddLinkageTag(LinkageTagType.Insight);
                    playerMomentumApplied = player.TryGainMomentum(1, "DestinyCheat:Insight", true);
                    break;
                case 1:
                    npcMomentumSpent = npc.TrySpendMomentum(1, "DestinyCheat:Leak");
                    break;
                case 2:
                    player.NextDiceBonus += 1;
                    playerDiceBonus      =  true;
                    break;
                case 3:
                    npcTagApplied      = npc.TryAddLinkageTag(LinkageTagType.Insight);
                    npcMomentumApplied = npc.TryGainMomentum(1, "DestinyCheat:Setup", true);
                    player.ApplyLoseVision();
                    playerStatusApplied = true;
                    break;
            }
        }
        else if (IsDebtDestinyTag(destinyTag))
        {
            var playerBehind = player.Chips < npc.Chips;
            if (playerBehind)
            {
                playerTagApplied      = player.TryAddLinkageTag(LinkageTagType.Guard);
                playerMomentumApplied = player.TryGainMomentum(1, "DestinyDebt:Guard", true);
                if (slot == 0)
                {
                    player.AddJokerCharge(JokerKind.Small);
                    playerJokerApplied = true;
                }
                else if (slot == 3)
                {
                    player.AddJokerCharge(JokerKind.Small);
                    playerJokerApplied    =  true;
                    playerMomentumApplied |= player.TryGainMomentum(1, "DestinyDebt:Relief", true);
                }
            }
            else
            {
                npcTagApplied      = npc.TryAddLinkageTag(LinkageTagType.Pressure);
                npcMomentumApplied = npc.TryGainMomentum(1, "DestinyDebt:Pressure", true);
                if (slot == 2)
                {
                    npc.AddJokerCharge(JokerKind.Small);
                    npcJokerApplied = true;
                }
                else if (slot == 3)
                {
                    npc.AddJokerCharge(JokerKind.Small);
                    npcJokerApplied    =  true;
                    npcMomentumApplied |= npc.TryGainMomentum(1, "DestinyDebt:Pressure", true);
                }
            }
        }
        else if (IsFateDestinyTag(destinyTag))
        {
            switch (slot)
            {
                case 0:
                    player.NextDiceBonus += 1;
                    npc.NextDiceBonus    += 1;
                    playerDiceBonus      =  true;
                    npcDiceBonus         =  true;
                    break;
                case 1:
                    playerTagApplied      = player.TryAddLinkageTag(LinkageTagType.Pressure);
                    playerMomentumApplied = player.TryGainMomentum(1, "DestinyFate:Pressure", true);
                    break;
                case 2:
                    npcTagApplied      = npc.TryAddLinkageTag(LinkageTagType.Pressure);
                    npcMomentumApplied = npc.TryGainMomentum(1, "DestinyFate:Pressure", true);
                    break;
                case 3:
                    player.NextDiceBonus += 1;
                    npc.NextDiceBonus    += 1;
                    playerDiceBonus      =  true;
                    npcDiceBonus         =  true;
                    if (player.Chips < npc.Chips)
                        playerMomentumApplied = player.TryGainMomentum(1, "DestinyFate:Swing", true);
                    else if (npc.Chips < player.Chips)
                        npcMomentumApplied = npc.TryGainMomentum(1, "DestinyFate:Swing", true);
                    break;
            }
        }
        else
        {
            return;
        }

        if (!playerTagApplied    && !npcTagApplied && !playerMomentumApplied && !npcMomentumApplied &&
            !playerDiceBonus     && !npcDiceBonus  && !playerJokerApplied    && !npcJokerApplied && !npcMomentumSpent &&
            !playerStatusApplied && !npcStatusApplied)
            return;

        Debug.Log(
                  $"[Destiny] Round event applied. destiny={destinyTag}, round={roundIndex}, slot={slot}, "       +
                  $"playerTag={playerTagApplied}, npcTag={npcTagApplied}, playerM={playerMomentumApplied}, "      +
                  $"npcM={npcMomentumApplied}, playerDice={playerDiceBonus}, npcDice={npcDiceBonus}, "            +
                  $"playerJoker={playerJokerApplied}, npcJoker={npcJokerApplied}, npcSpendM={npcMomentumSpent}, " +
                  $"playerStatus={playerStatusApplied}, npcStatus={npcStatusApplied}");
    }

    private static string NormalizeDestinyTag(string raw)
    {
        return string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim();
    }

    private static LinkageTagType ResolveDestinyOpeningTag(string destinyTag)
    {
        if (string.IsNullOrWhiteSpace(destinyTag))
            return LinkageTagType.None;

        if (ContainsAnyDestinyKeyword(destinyTag, "mad", "chaos", "crazy"))
            return LinkageTagType.Chaos;
        if (ContainsAnyDestinyKeyword(destinyTag, "cheat", "insight", "trick"))
            return LinkageTagType.Insight;
        if (ContainsAnyDestinyKeyword(destinyTag, "debt", "greed", "loan"))
            return LinkageTagType.Guard;
        if (ContainsAnyDestinyKeyword(destinyTag, "fate", "destiny", "oracle"))
            return LinkageTagType.Pressure;

        return LinkageTagType.None;
    }

    private static int ResolveDestinyOpeningMomentum(string destinyTag, bool isPlayer)
    {
        if (string.IsNullOrWhiteSpace(destinyTag))
            return 0;

        if (IsMadDestinyTag(destinyTag))
            return 1;
        if (IsCheaterDestinyTag(destinyTag))
            return isPlayer ? 1 : 0;
        if (IsDebtDestinyTag(destinyTag))
            return isPlayer ? 2 : 1;
        if (IsFateDestinyTag(destinyTag))
            return 1;

        return 0;
    }

    private static bool IsMadDestinyTag(string destinyTag)
    {
        return ContainsAnyDestinyKeyword(destinyTag, "mad", "chaos", "crazy");
    }

    private static bool IsCheaterDestinyTag(string destinyTag)
    {
        return ContainsAnyDestinyKeyword(destinyTag, "cheat", "insight", "trick");
    }

    private static bool IsDebtDestinyTag(string destinyTag)
    {
        return ContainsAnyDestinyKeyword(destinyTag, "debt", "greed", "loan");
    }

    private static bool IsFateDestinyTag(string destinyTag)
    {
        return ContainsAnyDestinyKeyword(destinyTag, "fate", "destiny", "oracle");
    }

    private static bool ContainsAnyDestinyKeyword(string source, params string[] keywords)
    {
        if (string.IsNullOrWhiteSpace(source) || keywords == null || keywords.Length == 0)
            return false;

        for (var i = 0; i < keywords.Length; i++)
        {
            var key = keywords[i];
            if (string.IsNullOrWhiteSpace(key)) continue;
            if (source.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    private static void ApplyBossOpeningState()
    {
        var wp = DataStream.I?.WorldProgress;
        if (wp == null || !wp.CurrentIsBoss)
            return;

        var chapter = Mathf.Max(1, wp.Chapter);
        var player  = DataStream.I?.PlayerAtt;
        var npc     = DataStream.I?.NpcAtt;
        if (player == null || npc == null)
            return;

        var npcPressure    = npc.TryAddLinkageTag(LinkageTagType.Pressure);
        var npcMomentum    = npc.TryGainMomentum(chapter >= 3 ? 2 : 1, "BossOpening", true);
        var playerGuard    = player.TryAddLinkageTag(LinkageTagType.Guard);
        var playerMomentum = player.TryGainMomentum(1, "BossOpeningCounter", true);

        if (chapter >= 3)
            npc.AddJokerCharge(JokerKind.Big);
        else
            npc.AddJokerCharge(JokerKind.Small);

        Debug.Log(
                  $"[Boss] Opening state applied. chapter={chapter}, npcPressure={npcPressure}, npcMomentum={npcMomentum}, playerGuard={playerGuard}, playerMomentum={playerMomentum}");
    }

    private void UpdateBossPhaseForRound()
    {
        var wp = DataStream.I?.WorldProgress;
        if (wp == null || !wp.CurrentIsBoss) return;

        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        if (player == null || npc == null)
            return;

        var roundIndex = Mathf.Max(1, _roundSequence);
        var phase      = ResolveBossPhase(roundIndex, player.Chips, npc.Chips);
        if (phase == BossPhase.None)
            return;
        if (phase == BossPhase.Opening)
        {
            _lastBossPhase = phase;
            ApplyBossPhaseAura(phase, roundIndex, player, npc, Mathf.Max(1, wp.Chapter));
            return;
        }

        if (phase != _lastBossPhase)
        {
            ApplyBossPhaseShift(phase, roundIndex, player, npc, Mathf.Max(1, wp.Chapter));
            _lastBossPhase = phase;
        }

        ApplyBossPhaseAura(phase, roundIndex, player, npc, Mathf.Max(1, wp.Chapter));
    }

    private static BossPhase ResolveBossPhase(int roundIndex, int playerChips, int npcChips)
    {
        var safeRound  = Mathf.Max(1, roundIndex);
        var safePlayer = Mathf.Max(0, playerChips);
        var safeNpc    = Mathf.Max(0, npcChips);
        var total      = Mathf.Max(1, safePlayer + safeNpc);
        var npcShare   = safeNpc / (float)total;

        if (safeRound <= 2 && npcShare >= 0.48f)
            return BossPhase.Opening;

        if (safeRound >= 5 || npcShare < 0.42f)
            return BossPhase.Finisher;

        return BossPhase.Midfight;
    }

    private static void ApplyBossPhaseShift(BossPhase          phase, int roundIndex, CharacterAttribute player,
                                            CharacterAttribute npc,   int chapter)
    {
        if (player == null || npc == null) return;

        var npcTagApplied          = false;
        var npcSecondaryTagApplied = false;
        var playerTagApplied       = false;
        var npcMomentumApplied     = false;
        var playerMomentumApplied  = false;
        var npcJokerApplied        = false;
        var npcDiceBonusApplied    = false;

        switch (phase)
        {
            case BossPhase.Midfight:
                npcTagApplied = npc.TryAddLinkageTag(LinkageTagType.Pressure);
                if (chapter >= 3)
                    npcSecondaryTagApplied = npc.TryAddLinkageTag(LinkageTagType.Insight);
                npcMomentumApplied    = npc.TryGainMomentum(chapter >= 3 ? 2 : 1, "BossMidfight", true);
                playerTagApplied      = player.TryAddLinkageTag(LinkageTagType.Guard);
                playerMomentumApplied = player.TryGainMomentum(1, "BossMidfightCounter", true);
                if (chapter >= 2)
                {
                    npc.AddJokerCharge(JokerKind.Small);
                    npcJokerApplied = true;
                }

                if (chapter >= 3)
                {
                    npc.NextDiceBonus   += 1;
                    npcDiceBonusApplied =  true;
                }

                break;
            case BossPhase.Finisher:
                npcTagApplied          = npc.TryAddLinkageTag(LinkageTagType.Chaos);
                npcSecondaryTagApplied = npc.TryAddLinkageTag(LinkageTagType.Pressure);
                npcMomentumApplied     = npc.TryGainMomentum(chapter >= 3 ? 3 : 2, "BossFinisher", true);
                playerTagApplied       = player.TryAddLinkageTag(LinkageTagType.Guard);
                playerMomentumApplied  = player.TryGainMomentum(1, "BossFinisherCounter", true);
                npc.AddJokerCharge(JokerKind.Big);
                npcJokerApplied     =  true;
                npc.NextDiceBonus   += chapter >= 3 ? 2 : 1;
                npcDiceBonusApplied =  true;
                break;
        }

        Debug.Log(
                  $"[Boss] Phase shift -> {phase} (round={roundIndex}, chapter={chapter}) npcTag={npcTagApplied}, npcTag2={npcSecondaryTagApplied}, npcM={npcMomentumApplied}, npcJoker={npcJokerApplied}, npcDiceBonus={npcDiceBonusApplied}, playerTag={playerTagApplied}, playerM={playerMomentumApplied}");
    }

    private static void ApplyBossPhaseAura(BossPhase          phase, int roundIndex, CharacterAttribute player,
                                           CharacterAttribute npc,   int chapter)
    {
        if (player == null || npc == null) return;

        var npcTagApplied          = false;
        var npcSecondaryTagApplied = false;
        var playerTagApplied       = false;
        var npcMomentumApplied     = false;
        var playerMomentumApplied  = false;
        var npcDiceBonusApplied    = false;

        switch (phase)
        {
            case BossPhase.Opening:
                npcTagApplied = npc.TryAddLinkageTag(LinkageTagType.Insight);
                if (chapter >= 2)
                    npcSecondaryTagApplied = npc.TryAddLinkageTag(LinkageTagType.Pressure);
                npcMomentumApplied = npc.TryGainMomentum(chapter >= 3 ? 2 : 1, "BossOpeningAura", true);
                if (chapter >= 3)
                {
                    npc.NextDiceBonus   = Mathf.Max(npc.NextDiceBonus, 1);
                    npcDiceBonusApplied = true;
                }

                break;
            case BossPhase.Midfight:
                if (npc.Chips >= player.Chips)
                {
                    npcTagApplied = npc.TryAddLinkageTag(LinkageTagType.Pressure);
                    if (chapter >= 3)
                        npcSecondaryTagApplied = npc.TryAddLinkageTag(LinkageTagType.Insight);
                    npcMomentumApplied = npc.TryGainMomentum(1, "BossMidfightAura", true);
                }
                else
                {
                    playerTagApplied       = player.TryAddLinkageTag(LinkageTagType.Guard);
                    playerMomentumApplied  = player.TryGainMomentum(1, "BossMidfightCounterAura", true);
                    npcSecondaryTagApplied = npc.TryAddLinkageTag(LinkageTagType.Chaos);
                }

                if (chapter >= 2 && roundIndex % 2 == 0)
                {
                    npc.NextDiceBonus   = Mathf.Max(npc.NextDiceBonus, 1);
                    npcDiceBonusApplied = true;
                }

                break;
            case BossPhase.Finisher:
                npcTagApplied = npc.TryAddLinkageTag(LinkageTagType.Chaos);
                if (chapter >= 2)
                    npcSecondaryTagApplied = npc.TryAddLinkageTag(LinkageTagType.Pressure);
                npcMomentumApplied  = npc.TryGainMomentum(chapter          >= 3 ? 2 : 1, "BossFinisherAura", true);
                npc.NextDiceBonus   = Mathf.Max(npc.NextDiceBonus, chapter >= 3 ? 2 : 1);
                npcDiceBonusApplied = true;
                break;
        }

        if (!npcTagApplied       && !playerTagApplied && !npcMomentumApplied && !playerMomentumApplied &&
            !npcDiceBonusApplied && !npcSecondaryTagApplied)
            return;

        Debug.Log(
                  $"[Boss] Phase aura -> {phase} (round={roundIndex}, chapter={chapter}) npcTag={npcTagApplied}, " +
                  $"npcTag2={npcSecondaryTagApplied}, npcM={npcMomentumApplied}, npcDice={npcDiceBonusApplied}, "  +
                  $"playerTag={playerTagApplied}, playerM={playerMomentumApplied}");
    }

    private void EmitSkillTiming(CharacterAttribute characterAttribute, TriggerTiming timing)
    {
        if (characterAttribute?.Self == null) return;
        SkillFlow.EmitSkillTiming(timing, SkillSourceType.System, characterAttribute.Self,
                                  characterAttribute.Self.Enemy);
    }

    private void StartEndRoundFailSafe(bool allowAutoAdvance)
    {
        StopEndRoundFailSafe();
        _endRoundFailSafeAllowAutoAdvance = allowAutoAdvance;
        if (CoroutineHost.I == null) return;
        _endRoundFailSafeCoroutine = CoroutineHost.I.Run(EndRoundFailSafeRoutine());
    }

    private void StopEndRoundFailSafe()
    {
        if (_endRoundFailSafeCoroutine == null) return;
        if (CoroutineHost.I != null)
            CoroutineHost.I.StopRunning(_endRoundFailSafeCoroutine);
        _endRoundFailSafeCoroutine        = null;
        _endRoundFailSafeAllowAutoAdvance = false;
    }

    private IEnumerator EndRoundFailSafeRoutine()
    {
        yield return new WaitForSeconds(1.2f);
        _endRoundFailSafeCoroutine = null;

        if (DataStream.I              == null) yield break;
        if (DataStream.I.CurrentState != GameState.EndRound) yield break;
        if (!DataStream.I.CanContinueThisGame) yield break;

        var panel = GlobalUIManager.I?.continuePanel;
        if (panel != null)
        {
            if (panel.IsOpen) yield break;
            panel.Show();
            if (panel.IsOpen) yield break;
        }

        if (!_endRoundFailSafeAllowAutoAdvance)
        {
            Debug.LogError("[GameFlow] ContinuePanel missing or failed to open in manual flow. Auto-advance disabled.");
            yield break;
        }

        Debug.LogWarning("[GameFlow] EndRound stalled without continue panel, auto-advance round (auto-continue mode).");
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke();
        GlobalEventCenter.TableReTurn.Invoke();
        GlobalEventCenter.StartGameCardSystemInit.Invoke();
        GlobalEventCenter.BettingSystemNewGameInit.Invoke();
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void CaptureRoundStartSnapshot()
    {
        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        if (player == null || npc == null)
            return;

        _roundStartPlayerChips = player.Chips;
        _roundStartNpcChips    = npc.Chips;
        _roundSequence         = Mathf.Max(1, _roundSequence + 1);
        _hasRoundStartSnapshot = true;
    }

    private void CaptureRoundEndSnapshot()
    {
        var ds     = DataStream.I;
        var player = ds?.PlayerAtt;
        var npc    = ds?.NpcAtt;
        var wp     = ds?.WorldProgress;
        if (player == null || npc == null || wp == null)
            return;

        if (!_hasRoundStartSnapshot)
        {
            _roundStartPlayerChips = player.Chips;
            _roundStartNpcChips    = npc.Chips;
            _roundSequence         = Mathf.Max(_roundSequence, wp.LastRoundIndex);
        }

        var playerDelta = player.Chips - _roundStartPlayerChips;
        var npcDelta    = npc.Chips    - _roundStartNpcChips;

        wp.LastRoundPlayerChipDelta = playerDelta;
        wp.LastRoundNpcChipDelta    = npcDelta;
        wp.LastRoundIndex           = Mathf.Max(1, _roundSequence);

        var draw = playerDelta == npcDelta;
        wp.LastBattleDraw      = draw;
        wp.LastBattlePlayerWin = !draw && playerDelta > npcDelta;
        wp.LastBattleWasBoss   = wp.CurrentIsBoss;
        wp.LastBattleStake     = wp.CurrentStake;
        wp.LastBattlePower     = wp.CurrentPower;

        _hasRoundStartSnapshot = false;
        SaveSystemSever.I?.MarkDirty();
    }

    #endregion
}


public class BattleAnalyticsSystem : BaseSystem
{
    private const    int TriggerTopCount = 8;
    private const    int ActionTopCount = 8;
    private const    int LongRoundTurnActionThreshold = 24;
    private readonly Dictionary<ActionType, int> _currentRoundActionCount = new();
    private readonly Dictionary<string, int> _currentRoundFailureReasonCount = new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, string>
        _currentRoundLinkageNoteBySource = new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, int>        _currentRoundLinkageSourceCount = new();
    private readonly Dictionary<string, int>        _currentRoundSyntheticLinkageSourceCount = new();
    private readonly Dictionary<TriggerTiming, int> _currentRoundTriggerCount = new();
    private readonly List<string>                   _lastRoundFailureReasons = new();
    private readonly List<string>                   _lastRoundKeyLinkages = new();
    private readonly List<string>                   _lastRoundRecapLines = new();
    private readonly Dictionary<string, int>        _npcBetActionCount = new();
    private readonly Dictionary<AILevel, int>       _npcDiceTurnByLevel = new();
    private readonly Dictionary<AILevel, int>       _npcDiceUseByLevel = new();
    private readonly Dictionary<string, int>        _roundStartSessionLinkageSourceCount = new();
    private readonly Dictionary<string, int>        _sessionFailureReasonCount = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int>        _sessionLinkageSourceCount = new();
    private readonly Dictionary<TriggerTiming, int> _triggerCount = new();
    private          bool                           _autoContinueQueued;
    private          bool                           _csvReady;
    private          int                            _currentRoundBigJokerCount;
    private          bool                           _currentRoundBigJokerOverLimitMarked;
    private          int                            _currentRoundLinkageCount;
    private          int                            _currentRoundNpcDelta;
    private          int                            _currentRoundPlayerDelta;
    private          int                            _currentRoundSkillTriggers;
    private          int                            _currentRoundStreetResetViolationCount;
    private          int                            _currentRoundTurnActions;
    private          int                            _drawRoundCount;

    private       GameOperation _gameOperation;
    private       EventCenter _metricsEventCenter;
    private       int _npcRoundWinCount;
    private       int _playerRoundWinCount;
    private       string _roundMetricsCsvPath = string.Empty;
    private       bool _roundMetricsInitialized;
    private       bool _roundMetricsPrimed;
    private       int _roundStartNpcChips;
    private       int _roundStartPlayerChips;
    private       int _roundStartSessionLinkageTotal;
    private       int _sessionBigJokerOverLimitRoundCount;
    private       int _sessionBigJokerUseCount;
    private       int _sessionLinkageTotalCount;
    private       int _sessionLongRoundCount;
    private       string _sessionMetricsCsvPath = string.Empty;
    private       int _sessionRoundCount;
    private       int _sessionStreetResetViolationCount;
    private       int _sumRoundLinkageCount;
    private       int _sumRoundMainPot;
    private       int _sumRoundSkillTriggers;
    private       int _sumRoundTurnActions;
    public static BattleAnalyticsSystem I { get; private set; }
    public        bool IsMetricsActive => _gameOperation != null && _gameOperation.EnableMetricsCsvExport;

    public EventCenter MetricsEventCenter => _metricsEventCenter ?? GlobalEventCenter;

    public void Init(GameOperation gameOperation)
    {
        I              = this;
        _gameOperation = gameOperation;
        ConfigureCsvExport();
        EventListener();
    }

    public void EnsureRoundMetricsStarted()
    {
        _roundMetricsPrimed = true;
        if (!_roundMetricsInitialized)
            BeginRoundMetrics();
        SnapshotSessionLinkage();
    }

    public void RecordLinkageFromContext(SkillTriggerContext context)
    {
        if (context == null) return;
        OnSkillEffect(context);
    }

    public void AddSyntheticLinkage(SkillSourceType sourceType, LinkageTagType producedTag, LinkageTagType consumedTag,
                                    int             momentumDelta, string note = "")
    {
        if (sourceType    == SkillSourceType.None &&
            producedTag   == LinkageTagType.None  &&
            consumedTag   == LinkageTagType.None  &&
            momentumDelta == 0)
            return;

        if (!_roundMetricsInitialized)
        {
            _roundMetricsPrimed = true;
            BeginRoundMetrics();
            SnapshotSessionLinkage();
        }

        var source = BuildLinkageSourceKey(sourceType, producedTag, consumedTag, momentumDelta);
        if (string.IsNullOrWhiteSpace(source)) return;
        IncrementCounter(_currentRoundSyntheticLinkageSourceCount, source);
        IncrementCounter(_sessionLinkageSourceCount,               source);
        _sessionLinkageTotalCount++;

        if (!_currentRoundLinkageNoteBySource.ContainsKey(source))
        {
            var normalized = NormalizeRecapNote(note);
            if (!string.IsNullOrWhiteSpace(normalized))
                _currentRoundLinkageNoteBySource[source] = normalized;
        }
    }

    public IReadOnlyList<string> GetLastRoundKeyLinkages(int take = 3)
    {
        if (take <= 0 || _lastRoundKeyLinkages.Count == 0)
            return Array.Empty<string>();

        var count = Mathf.Min(take, _lastRoundKeyLinkages.Count);
        var copy  = new string[count];
        for (var i = 0; i < count; i++)
            copy[i] = _lastRoundKeyLinkages[i];
        return copy;
    }

    public IReadOnlyList<string> GetLastRoundRecapLines(int take = 3)
    {
        if (take <= 0 || _lastRoundRecapLines.Count == 0)
            return Array.Empty<string>();

        var count = Mathf.Min(take, _lastRoundRecapLines.Count);
        var copy  = new string[count];
        for (var i = 0; i < count; i++)
            copy[i] = _lastRoundRecapLines[i];
        return copy;
    }

    public IReadOnlyList<string> GetLastRoundFailureReasons(int take = 2)
    {
        if (take <= 0 || _lastRoundFailureReasons.Count == 0)
            return Array.Empty<string>();

        var count = Mathf.Min(take, _lastRoundFailureReasons.Count);
        var copy  = new string[count];
        for (var i = 0; i < count; i++)
            copy[i] = _lastRoundFailureReasons[i];
        return copy;
    }

    public void ReportActionReject(string source, string reasonCode)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(reasonCode))
            return;
        if (_sessionRoundCount <= 0)
            return;

        IncrementCounter(_currentRoundFailureReasonCount, $"{source}:{reasonCode}");
    }

    protected override void EventListener()
    {
        _metricsEventCenter = GlobalEventCenter;
        _metricsEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        _metricsEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        _metricsEventCenter.OnSkillEffect.RemoveListener(OnSkillEffect);
        _metricsEventCenter.OnSkillEffect.AddListener(OnSkillEffect);
        _metricsEventCenter.TableShow.RemoveListener(OnTableShow);
        _metricsEventCenter.TableShow.AddListener(OnTableShow);
        _metricsEventCenter.TurnStart.RemoveListener(OnTurnPhaseStart);
        _metricsEventCenter.TurnStart.AddListener(OnTurnPhaseStart);
        _metricsEventCenter.TurnActionCompleted.RemoveListener(OnTurnActionCompleted);
        _metricsEventCenter.TurnActionCompleted.AddListener(OnTurnActionCompleted);
        _metricsEventCenter.TableGetUsedDice.RemoveListener(OnTableGetUsedDice);
        _metricsEventCenter.TableGetUsedDice.AddListener(OnTableGetUsedDice);
        _metricsEventCenter.GameFlowEndRound.RemoveListener(OnGameFlowEndRound);
        _metricsEventCenter.GameFlowEndRound.AddListener(OnGameFlowEndRound);
        _metricsEventCenter.DS_BackToWorld.RemoveListener(OnBackToWorld);
        _metricsEventCenter.DS_BackToWorld.AddListener(OnBackToWorld);
    }

    private void OnSkillTrigger(SkillTriggerContext context)
    {
        if (context == null) return;

        var isPlayerRoundStart = context.Timing          == TriggerTiming.OnRoundStart &&
                                 context.SourceCharacter != null                       &&
                                 context.SourceCharacter.IsPlayer;
        if (isPlayerRoundStart && !_roundMetricsInitialized)
        {
            _roundMetricsPrimed = true;
            BeginRoundMetrics();
        }

        if (_triggerCount.TryGetValue(context.Timing, out var count))
            _triggerCount[context.Timing] = count + 1;
        else
            _triggerCount[context.Timing] = 1;

        _currentRoundSkillTriggers++;
        IncrementCounter(_currentRoundTriggerCount, context.Timing);

        TrackBigJokerUsage(context);
    }

    private void OnTableShow()
    {
        if (!_roundMetricsInitialized && !_roundMetricsPrimed)
            BeginRoundMetrics();
    }

    private void OnTurnPhaseStart(TurnPhaseExternal phase)
    {
        if (!_roundMetricsInitialized && !_roundMetricsPrimed)
            BeginRoundMetrics();
    }

    private void BeginRoundMetrics()
    {
        _roundMetricsInitialized               = true;
        _roundStartPlayerChips                 = DataStream.I?.PlayerAtt?.Chips ?? 0;
        _roundStartNpcChips                    = DataStream.I?.NpcAtt?.Chips    ?? 0;
        _currentRoundTurnActions               = 0;
        _currentRoundSkillTriggers             = 0;
        _currentRoundLinkageCount              = 0;
        _currentRoundPlayerDelta               = 0;
        _currentRoundNpcDelta                  = 0;
        _currentRoundBigJokerCount             = 0;
        _currentRoundStreetResetViolationCount = 0;
        _currentRoundBigJokerOverLimitMarked   = false;
        _currentRoundTriggerCount.Clear();
        _currentRoundActionCount.Clear();
        _currentRoundLinkageSourceCount.Clear();
        _currentRoundSyntheticLinkageSourceCount.Clear();
        _currentRoundLinkageNoteBySource.Clear();
        _currentRoundFailureReasonCount.Clear();
    }

    private void SnapshotSessionLinkage()
    {
        _roundStartSessionLinkageTotal = _sessionLinkageTotalCount;
        _roundStartSessionLinkageSourceCount.Clear();
        foreach (var pair in _sessionLinkageSourceCount)
            _roundStartSessionLinkageSourceCount[pair.Key] = pair.Value;
    }

    private void RecalculateRoundLinkageFromSession()
    {
        _currentRoundLinkageCount = Mathf.Max(0, _sessionLinkageTotalCount - _roundStartSessionLinkageTotal);
        _currentRoundLinkageSourceCount.Clear();
        foreach (var pair in _sessionLinkageSourceCount)
        {
            var prev  = _roundStartSessionLinkageSourceCount.TryGetValue(pair.Key, out var value) ? value : 0;
            var delta = pair.Value - prev;
            if (delta > 0)
                _currentRoundLinkageSourceCount[pair.Key] = delta;
        }
    }

    private void OnSkillEffect(SkillTriggerContext context)
    {
        if (context == null) return;

        var linkageObserved = context.LinkageTriggered                          ||
                              context.ProducedLinkageTag != LinkageTagType.None ||
                              context.ConsumedLinkageTag != LinkageTagType.None ||
                              context.MomentumDelta      != 0;
        if (!linkageObserved)
        {
            TrackLinkageFailureReason(context);
            return;
        }

        _currentRoundLinkageCount++;

        var source = BuildLinkageSourceKey(context);
        if (string.IsNullOrWhiteSpace(source)) return;
        IncrementCounter(_currentRoundLinkageSourceCount, source);
        IncrementCounter(_sessionLinkageSourceCount,      source);
        _sessionLinkageTotalCount++;
        if (!_currentRoundLinkageNoteBySource.ContainsKey(source))
        {
            var note = NormalizeRecapNote(context.LinkageNote);
            if (!string.IsNullOrWhiteSpace(note))
                _currentRoundLinkageNoteBySource[source] = note;
        }
    }

    private static string BuildLinkageSourceKey(SkillTriggerContext context)
    {
        if (context == null) return string.Empty;

        return BuildLinkageSourceKey(context.SourceType, context.ProducedLinkageTag, context.ConsumedLinkageTag,
                                     context.MomentumDelta);
    }

    private static string BuildLinkageSourceKey(SkillSourceType sourceType,  LinkageTagType producedTag,
                                                LinkageTagType  consumedTag, int            momentumDelta)
    {
        var segments = new List<string>(3);
        if (producedTag != LinkageTagType.None)
            segments.Add($"+{ShortTag(producedTag)}");
        if (consumedTag != LinkageTagType.None)
            segments.Add($"-{ShortTag(consumedTag)}");
        if (momentumDelta != 0)
        {
            var sign = momentumDelta > 0 ? "+" : string.Empty;
            segments.Add($"M{sign}{momentumDelta}");
        }

        if (segments.Count == 0)
            return sourceType.ToString();

        return $"{sourceType}:{string.Join("/", segments)}";
    }

    private void OnTurnActionCompleted(CharacterAttribute actor)
    {
        _currentRoundTurnActions++;
        if (actor != null && actor.ActionType != ActionType.None)
            IncrementCounter(_currentRoundActionCount, actor.ActionType);
        if (actor?.Self == null || !actor.Self.IsNpc) return;

        var phase = DataStream.I?.CurrentTurnPhase ?? TurnPhaseExternal.None;
        if (phase == TurnPhaseExternal.Betting)
            IncrementCounter(_npcBetActionCount, $"{actor.Self.AILevel}:{actor.ActionType}");
        else if (phase == TurnPhaseExternal.Dice) IncrementCounter(_npcDiceTurnByLevel, actor.Self.AILevel);
    }

    private void OnTableGetUsedDice(List<DiceAttribute> diceList)
    {
        if (diceList == null || diceList.Count == 0) return;

        foreach (var dice in diceList)
        {
            var owner = dice?.Owner;
            if (owner == null || !owner.IsNpc) continue;
            IncrementCounter(_npcDiceUseByLevel, owner.AILevel);
        }
    }

    public void ReportStreetResetValidation(CharacterAttribute actor, bool momentumResetOk, bool tagsCleared)
    {
        if (actor == null) return;
        if (momentumResetOk && tagsCleared) return;

        _currentRoundStreetResetViolationCount++;
        _sessionStreetResetViolationCount++;
    }

    private void TrackBigJokerUsage(SkillTriggerContext context)
    {
        if (context            == null) return;
        if (context.SourceType != SkillSourceType.Joker) return;
        if (context.JokerKind  != JokerKind.Big) return;
        if (context.Timing     != TriggerTiming.OnJokerCardPlayed) return;

        _currentRoundBigJokerCount++;
        _sessionBigJokerUseCount++;

        if (_currentRoundBigJokerCount <= 1 || _currentRoundBigJokerOverLimitMarked) return;

        _currentRoundBigJokerOverLimitMarked = true;
        _sessionBigJokerOverLimitRoundCount++;
        Debug.LogWarning(
                         $"[RoundMetrics] Big joker over-limit detected: count={_currentRoundBigJokerCount}, round={_sessionRoundCount}");
    }

    private static void IncrementCounter<T>(Dictionary<T, int> map, T key)
    {
        if (map == null) return;
        if (key is null) return;

        if (map.TryGetValue(key, out var current))
            map[key] = current + 1;
        else
            map[key] = 1;
    }

    private static void MergeCounter(Dictionary<string, int> source, Dictionary<string, int> target)
    {
        if (source == null || target == null || source.Count <= 0)
            return;

        foreach (var pair in source)
        {
            if (pair.Value <= 0 || string.IsNullOrWhiteSpace(pair.Key))
                continue;

            if (target.TryGetValue(pair.Key, out var current))
                target[pair.Key] = current + pair.Value;
            else
                target[pair.Key] = pair.Value;
        }
    }

    private static string BuildTopCounterSummary<T>(Dictionary<T, int> map, int take)
    {
        if (map == null || map.Count == 0 || take <= 0)
            return string.Empty;

        var top = map.Where(p => p.Value > 0 && p.Key is not null)
                     .OrderByDescending(p => p.Value)
                     .ThenBy(p => p.Key.ToString())
                     .Take(take)
                     .Select(p => $"{p.Key}:{p.Value}");
        return string.Join("|", top);
    }

    private void ConfigureCsvExport()
    {
        _csvReady              = false;
        _roundMetricsCsvPath   = string.Empty;
        _sessionMetricsCsvPath = string.Empty;

        var op = _gameOperation;
        if (op == null || !op.EnableMetricsCsvExport)
            return;

        var dirName = string.IsNullOrWhiteSpace(op.MetricsCsvDirectoryName)
                          ? "BattleMetrics"
                          : op.MetricsCsvDirectoryName.Trim();
        var prefix = string.IsNullOrWhiteSpace(op.MetricsCsvFilePrefix)
                         ? "battle_metrics"
                         : op.MetricsCsvFilePrefix.Trim();

        var folder = Path.Combine(Application.persistentDataPath, dirName);
        Directory.CreateDirectory(folder);
        _roundMetricsCsvPath   = Path.Combine(folder, $"{prefix}_round.csv");
        _sessionMetricsCsvPath = Path.Combine(folder, $"{prefix}_session.csv");
        _csvReady              = true;
    }

    private void ExportRoundMetricsCsv()
    {
        if (!_csvReady) return;

        var ds     = DataStream.I;
        var player = ds?.PlayerAtt;
        var npc    = ds?.NpcAtt;
        var wp     = ds?.WorldProgress;

        var winner = "draw";
        if (_currentRoundPlayerDelta   > _currentRoundNpcDelta) winner    = "player";
        else if (_currentRoundNpcDelta > _currentRoundPlayerDelta) winner = "npc";

        var isLongRound = _currentRoundTurnActions > LongRoundTurnActionThreshold ? 1 : 0;

        const string header =
            "time,round,winner,chapter,stake,power,is_boss,ai_level,player_chips,npc_chips,player_delta,npc_delta,pot,turn_actions,skill_triggers,linkage_count,is_long_round,big_joker_count,street_reset_violation,linkage_sources,failure_reasons";
        var line = string.Join(",",
                               Csv(DateTime.Now.ToString("O")),
                               _sessionRoundCount.ToString(),
                               Csv(winner),
                               Mathf.Max(1, wp?.Chapter      ?? 1).ToString(),
                               Mathf.Max(0, wp?.CurrentStake ?? 0).ToString(),
                               Mathf.Clamp(wp?.CurrentPower  ?? 1, 1, 5).ToString(),
                               wp != null && wp.CurrentIsBoss ? "1" : "0",
                               Csv(wp?.CurrentAiLevel.ToString() ?? string.Empty),
                               Mathf.Max(0, player?.Chips        ?? 0).ToString(),
                               Mathf.Max(0, npc?.Chips           ?? 0).ToString(),
                               _currentRoundPlayerDelta.ToString(),
                               _currentRoundNpcDelta.ToString(),
                               Mathf.Max(0, ds?.CurGameSaveData?.MainPot ?? 0).ToString(),
                               Mathf.Max(0, _currentRoundTurnActions).ToString(),
                               Mathf.Max(0, _currentRoundSkillTriggers).ToString(),
                               Mathf.Max(0, _currentRoundLinkageCount).ToString(),
                               isLongRound.ToString(),
                               Mathf.Max(0, _currentRoundBigJokerCount).ToString(),
                               Mathf.Max(0, _currentRoundStreetResetViolationCount).ToString(),
                               Csv(BuildTopCounterSummary(_currentRoundLinkageSourceCount, 3)),
                               Csv(BuildTopCounterSummary(_currentRoundFailureReasonCount, 2)));

        AppendCsvLine(_roundMetricsCsvPath, header, line, _gameOperation?.MetricsCsvAppend ?? true);
    }

    private void ExportSessionMetricsCsv(string reason)
    {
        if (!_csvReady) return;

        var rounds        = Mathf.Max(1, _sessionRoundCount);
        var playerWinRate = _playerRoundWinCount * 100f   / rounds;
        var npcWinRate    = _npcRoundWinCount    * 100f   / rounds;
        var drawRate      = _drawRoundCount      * 100f   / rounds;
        var avgActions    = _sumRoundTurnActions          / (float)rounds;
        var avgTriggers   = _sumRoundSkillTriggers        / (float)rounds;
        var avgLinkage    = _sumRoundLinkageCount         / (float)rounds;
        var avgPot        = _sumRoundMainPot              / (float)rounds;
        var longRoundRate = _sessionLongRoundCount * 100f / rounds;

        var mp = DataStream.I?.MetaProgress;
        const string header =
            "time,reason,rounds,player_win,npc_win,draw,player_win_rate,npc_win_rate,draw_rate,avg_actions,avg_triggers,avg_linkage,avg_pot,long_round_count,long_round_rate,big_joker_total,big_joker_over_limit_rounds,street_reset_violation_total,linkage_sources,failure_reasons,meta_selected,meta_settled,meta_win,meta_lose,meta_draw";
        var line = string.Join(",",
                               Csv(DateTime.Now.ToString("O")),
                               Csv(reason),
                               _sessionRoundCount.ToString(),
                               _playerRoundWinCount.ToString(),
                               _npcRoundWinCount.ToString(),
                               _drawRoundCount.ToString(),
                               playerWinRate.ToString("F2"),
                               npcWinRate.ToString("F2"),
                               drawRate.ToString("F2"),
                               avgActions.ToString("F3"),
                               avgTriggers.ToString("F3"),
                               avgLinkage.ToString("F3"),
                               avgPot.ToString("F3"),
                               _sessionLongRoundCount.ToString(),
                               longRoundRate.ToString("F2"),
                               _sessionBigJokerUseCount.ToString(),
                               _sessionBigJokerOverLimitRoundCount.ToString(),
                               _sessionStreetResetViolationCount.ToString(),
                               Csv(BuildTopCounterSummary(_sessionLinkageSourceCount, 6)),
                               Csv(BuildTopCounterSummary(_sessionFailureReasonCount, 6)),
                               Mathf.Max(0, mp?.TotalTableSelected ?? 0).ToString(),
                               Mathf.Max(0, mp?.TotalTableSettled  ?? 0).ToString(),
                               Mathf.Max(0, mp?.TotalTableWin      ?? 0).ToString(),
                               Mathf.Max(0, mp?.TotalTableLose     ?? 0).ToString(),
                               Mathf.Max(0, mp?.TotalTableDraw     ?? 0).ToString());

        AppendCsvLine(_sessionMetricsCsvPath, header, line, _gameOperation?.MetricsCsvAppend ?? true);
    }

    private static string Csv(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var escaped = value.Replace("\"", "\"\"");
        var hasSpecial = escaped.Contains(",") || escaped.Contains("\"") || escaped.Contains("\n") ||
                         escaped.Contains("\r");
        return hasSpecial ? $"\"{escaped}\"" : escaped;
    }

    private static void AppendCsvLine(string path, string header, string line, bool append)
    {
        if (string.IsNullOrWhiteSpace(path)) return;

        try
        {
            var exists = File.Exists(path);
            if (!append || !exists)
            {
                File.WriteAllText(path, header + "\n" + line + "\n");
                return;
            }

            File.AppendAllText(path, line + "\n");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[BattleAnalytics] CSV export failed ({path}): {e.Message}");
        }
    }

    private void OnGameFlowEndRound()
    {
        if (!_roundMetricsInitialized)
            BeginRoundMetrics();

        _sessionRoundCount++;
        ResolveRoundWinner();
        TrackLongRoundRisk();
        RecalculateRoundLinkageFromSession();
        CacheRoundKeyLinkages();
        MergeCounter(_currentRoundFailureReasonCount, _sessionFailureReasonCount);
        _sumRoundTurnActions   += _currentRoundTurnActions;
        _sumRoundSkillTriggers += _currentRoundSkillTriggers;
        _sumRoundLinkageCount  += _currentRoundLinkageCount;
        _sumRoundMainPot       += Mathf.Max(0, DataStream.I?.CurGameSaveData?.MainPot ?? 0);
        ExportRoundMetricsCsv();

        if (_gameOperation != null && _gameOperation.EnableRoundMetricsLog)
            Debug.Log(BuildRoundSummary());

        TryAutoContinue();
        _roundMetricsInitialized = false;
        _roundMetricsPrimed      = false;
    }

    private void CacheRoundKeyLinkages()
    {
        _lastRoundKeyLinkages.Clear();
        _lastRoundRecapLines.Clear();
        _lastRoundFailureReasons.Clear();

        if (_currentRoundLinkageSourceCount.Count <= 0)
        {
            CacheRoundFailureReasons();
            return;
        }

        var topLinkages = _currentRoundLinkageSourceCount.Where(p => p.Value > 0)
                                                         .OrderByDescending(p => p.Value)
                                                         .ThenBy(p => p.Key)
                                                         .Take(3)
                                                         .ToList();
        foreach (var pair in topLinkages)
        {
            var source = FormatLinkageSourceForUi(pair.Key);
            _lastRoundKeyLinkages.Add($"{source} x{pair.Value}");

            _currentRoundLinkageNoteBySource.TryGetValue(pair.Key, out var note);
            var recap = string.IsNullOrWhiteSpace(note)
                            ? $"{source} x{pair.Value} | gain: none"
                            : $"{source} x{pair.Value} | gain: {note}";
            _lastRoundRecapLines.Add(recap);
        }

        CacheRoundFailureReasons();
        if (_lastRoundFailureReasons.Count > 0)
        {
            var failHint = _lastRoundFailureReasons[0];
            for (var i = 0; i < _lastRoundRecapLines.Count; i++)
                _lastRoundRecapLines[i] += $" | fail: {failHint}";
        }
    }

    private static string FormatLinkageSourceForUi(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return "Unknown";

        return raw.Replace("MagicCard", "Magic")
                  .Replace("DiceSkill",        "Dice")
                  .Replace("CharacterAbility", "Character");
    }

    private static string ShortTag(LinkageTagType tag)
    {
        return tag switch
        {
            LinkageTagType.Insight  => "INS",
            LinkageTagType.Pressure => "PRS",
            LinkageTagType.Chaos    => "CHS",
            LinkageTagType.Guard    => "GRD",
            _                       => "UNK"
        };
    }

    private static string NormalizeRecapNote(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;
        var compact = raw.Replace('\n', ' ').Replace('\r', ' ').Trim();
        if (compact.Length <= 52)
            return compact;
        return compact.Substring(0, 49) + "...";
    }

    private void TrackLinkageFailureReason(SkillTriggerContext context)
    {
        var reason = BuildLinkageFailureReason(context);
        if (string.IsNullOrWhiteSpace(reason))
            return;
        IncrementCounter(_currentRoundFailureReasonCount, reason);
    }

    private static string BuildLinkageFailureReason(SkillTriggerContext context)
    {
        if (context == null) return string.Empty;

        var note = NormalizeRecapNote(context.LinkageNote);
        if (!string.IsNullOrWhiteSpace(note) &&
            (note.IndexOf("miss",         StringComparison.OrdinalIgnoreCase) >= 0 ||
             note.IndexOf("need",         StringComparison.OrdinalIgnoreCase) >= 0 ||
             note.IndexOf("fail",         StringComparison.OrdinalIgnoreCase) >= 0 ||
             note.IndexOf("insufficient", StringComparison.OrdinalIgnoreCase) >= 0 ||
             note.IndexOf("not enough",   StringComparison.OrdinalIgnoreCase) >= 0))
            return $"{context.SourceType}:{note}";

        if (context.SourceType         == SkillSourceType.MagicCard &&
            context.ConsumedLinkageTag == LinkageTagType.None       &&
            context.ProducedLinkageTag == LinkageTagType.None)
            return "MagicCard:no matching linkage tag.";

        return string.Empty;
    }

    private void CacheRoundFailureReasons()
    {
        _lastRoundFailureReasons.Clear();
        if (_currentRoundFailureReasonCount.Count <= 0)
            return;

        var topFailure = _currentRoundFailureReasonCount.Where(p => p.Value > 0)
                                                        .OrderByDescending(p => p.Value)
                                                        .ThenBy(p => p.Key)
                                                        .Take(2);
        foreach (var pair in topFailure)
            _lastRoundFailureReasons.Add($"{pair.Key} x{pair.Value}");
    }

    private void ResolveRoundWinner()
    {
        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        if (player == null || npc == null) return;

        var playerDelta = player.Chips - _roundStartPlayerChips;
        var npcDelta    = npc.Chips    - _roundStartNpcChips;
        _currentRoundPlayerDelta = playerDelta;
        _currentRoundNpcDelta    = npcDelta;

        if (playerDelta > npcDelta)
            _playerRoundWinCount++;
        else if (npcDelta > playerDelta)
            _npcRoundWinCount++;
        else
            _drawRoundCount++;
    }

    private string BuildRoundSummary()
    {
        var player      = DataStream.I?.PlayerAtt;
        var npc         = DataStream.I?.NpcAtt;
        var playerChips = player?.Chips ?? 0;
        var npcChips    = npc?.Chips    ?? 0;
        var pot         = Mathf.Max(0, DataStream.I?.CurGameSaveData?.MainPot ?? 0);

        var sb = new StringBuilder();
        sb.Append("[RoundMetrics] ");
        sb.Append($"round={_sessionRoundCount}, ");
        sb.Append($"wins(Player/Npc/Draw)={_playerRoundWinCount}/{_npcRoundWinCount}/{_drawRoundCount}, ");
        sb.Append($"chips(Player/Npc)={playerChips}/{npcChips}, ");
        sb.Append($"pot={pot}, ");
        sb.Append($"turnActions={_currentRoundTurnActions}, ");
        sb.Append($"skillTriggers={_currentRoundSkillTriggers}, ");
        sb.Append($"linkage={_currentRoundLinkageCount}, ");
        sb.Append($"longRound={(IsCurrentRoundLong() ? "Y" : "N")}, ");
        sb.Append($"bigJoker={_currentRoundBigJokerCount}, ");
        sb.Append($"streetResetViolation={_currentRoundStreetResetViolationCount}");
        var roundFailureTop = BuildTopCounterSummary(_currentRoundFailureReasonCount, 2);
        if (!string.IsNullOrWhiteSpace(roundFailureTop))
            sb.Append($", failureTop={roundFailureTop}");
        sb.Append(", ");
        sb.Append($"impact={BuildRoundImpactSummary()}");
        return sb.ToString();
    }

    private bool IsCurrentRoundLong()
    {
        return _currentRoundTurnActions > LongRoundTurnActionThreshold;
    }

    private void TrackLongRoundRisk()
    {
        if (!IsCurrentRoundLong()) return;
        _sessionLongRoundCount++;
        Debug.LogWarning(
                         $"[RoundMetrics] Long round risk detected: turnActions={_currentRoundTurnActions}, threshold={LongRoundTurnActionThreshold}");
    }

    private string BuildRoundImpactSummary()
    {
        var parts = new List<string>();
        var swing = Mathf.Abs(_currentRoundPlayerDelta);
        if (swing > 0)
        {
            if (_currentRoundPlayerDelta > 0)
                parts.Add($"swing=Player+{swing}");
            else if (_currentRoundPlayerDelta < 0)
                parts.Add($"swing=Npc+{swing}");
        }

        var keyActions = _currentRoundActionCount.Where(p => p.Value > 0)
                                                 .OrderByDescending(p => p.Value)
                                                 .ThenBy(p => p.Key.ToString())
                                                 .Take(2)
                                                 .Select(p => $"{p.Key}:{p.Value}");
        var actionText = string.Join("|", keyActions);
        if (!string.IsNullOrWhiteSpace(actionText))
            parts.Add($"actions={actionText}");

        var keyTriggers = _currentRoundTriggerCount.Where(p => p.Value > 0)
                                                   .OrderByDescending(p => p.Value)
                                                   .ThenBy(p => p.Key.ToString())
                                                   .Take(2)
                                                   .Select(p => $"{p.Key}:{p.Value}");
        var triggerText = string.Join("|", keyTriggers);
        if (!string.IsNullOrWhiteSpace(triggerText))
            parts.Add($"timing={triggerText}");

        var linkageText = BuildTopCounterSummary(_currentRoundLinkageSourceCount, 2);
        if (!string.IsNullOrWhiteSpace(linkageText))
            parts.Add($"linkage={linkageText}");

        return parts.Count > 0 ? string.Join(", ", parts) : "none";
    }

    private void TryAutoContinue()
    {
        var op = _gameOperation;
        if (op == null || !op.AutoContinueNextRound) return;
        if (_autoContinueQueued) return;

        var maxRounds = Mathf.Max(0, op.AutoContinueMaxRounds);
        if (maxRounds > 0 && _sessionRoundCount >= maxRounds)
        {
            if (op.EnableRoundMetricsLog)
                Debug.Log(BuildSessionSummary());
            ExportSessionMetricsCsv("max_rounds_reached");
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
        if (_gameOperation != null && _gameOperation.EnableRoundMetricsLog)
            Debug.Log(BuildSessionSummary());
        ExportSessionMetricsCsv("back_to_world");
    }

    private string BuildSessionSummary()
    {
        var rounds        = Mathf.Max(1, _sessionRoundCount);
        var playerWinRate = _playerRoundWinCount * 100f   / rounds;
        var npcWinRate    = _npcRoundWinCount    * 100f   / rounds;
        var drawRate      = _drawRoundCount      * 100f   / rounds;
        var avgActions    = _sumRoundTurnActions          / (float)rounds;
        var avgTriggers   = _sumRoundSkillTriggers        / (float)rounds;
        var avgLinkage    = _sumRoundLinkageCount         / (float)rounds;
        var avgPot        = _sumRoundMainPot              / (float)rounds;
        var longRoundRate = _sessionLongRoundCount * 100f / rounds;

        var sb = new StringBuilder();
        sb.Append("[SessionMetrics] ");
        sb.Append($"rounds={_sessionRoundCount}, ");
        sb.Append($"wins(Player/Npc/Draw)={_playerRoundWinCount}/{_npcRoundWinCount}/{_drawRoundCount}, ");
        sb.Append($"winRate(Player/Npc/Draw)={playerWinRate:F1}%/{npcWinRate:F1}%/{drawRate:F1}%, ");
        sb.Append($"avgTurnActions={avgActions:F2}, ");
        sb.Append($"avgSkillTriggers={avgTriggers:F2}, ");
        sb.Append($"avgLinkage={avgLinkage:F2}, ");
        sb.Append($"avgMainPot={avgPot:F1}, ");
        sb.Append($"longRound={_sessionLongRoundCount}/{_sessionRoundCount}({longRoundRate:F1}%), ");
        sb.Append($"bigJoker={_sessionBigJokerUseCount}, ");
        sb.Append($"bigJokerOverLimitRounds={_sessionBigJokerOverLimitRoundCount}, ");
        sb.Append($"streetResetViolation={_sessionStreetResetViolationCount}");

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

        if (_npcBetActionCount.Count > 0)
        {
            sb.Append(", npcBetTop=");
            var first = true;
            foreach (var pair in _npcBetActionCount.OrderByDescending(p => p.Value).Take(ActionTopCount))
            {
                if (!first) sb.Append("|");
                sb.Append(pair.Key).Append(":").Append(pair.Value);
                first = false;
            }
        }

        if (_npcDiceTurnByLevel.Count > 0)
        {
            sb.Append(", npcDiceUseRate=");
            var first = true;
            foreach (AILevel level in Enum.GetValues(typeof(AILevel)))
            {
                _npcDiceTurnByLevel.TryGetValue(level, out var turns);
                _npcDiceUseByLevel.TryGetValue(level, out var used);
                if (turns <= 0 && used <= 0) continue;

                var rate = turns > 0 ? used * 100f / turns : 0f;
                if (!first) sb.Append("|");
                sb.Append(level).Append(":").Append(used).Append("/").Append(turns).Append("(")
                  .Append(rate.ToString("F1")).Append("%)");
                first = false;
            }
        }

        var linkageTop = BuildTopCounterSummary(_sessionLinkageSourceCount, TriggerTopCount);
        if (!string.IsNullOrWhiteSpace(linkageTop))
            sb.Append(", linkageTop=").Append(linkageTop);

        var failureTop = BuildTopCounterSummary(_sessionFailureReasonCount, 6);
        if (!string.IsNullOrWhiteSpace(failureTop))
            sb.Append(", failureTop=").Append(failureTop);

        var metaSummary = DataStream.I?.BuildMetaStatsSummary();
        if (!string.IsNullOrWhiteSpace(metaSummary))
            sb.Append(", ").Append(metaSummary);

        return sb.ToString();
    }
}
