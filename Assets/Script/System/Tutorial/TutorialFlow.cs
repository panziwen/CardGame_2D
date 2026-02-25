using System;
using UnityEngine;

public class TutorialFlow : BaseSystem
{
    private const int  StageNone        = 0;
    private const int  StageIntro       = 1;
    private const int  StageBettingDone = 2;
    private const int  StageDiceDone    = 3;
    private const int  StageCompleted   = 4;
    private       bool _active;

    private GameOperation _gameOperation;
    private string        _lastHint = string.Empty;
    private int           _stage;

    public void Init(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
        EventListener();
    }

    protected override void EventListener()
    {
        GlobalEventCenter.GameStart.RemoveListener(OnGameStart);
        GlobalEventCenter.GameStart.AddListener(OnGameStart);
        GlobalEventCenter.GameResume.RemoveListener(OnGameResume);
        GlobalEventCenter.GameResume.AddListener(OnGameResume);
        GlobalEventCenter.TurnStart.RemoveListener(OnTurnStart);
        GlobalEventCenter.TurnStart.AddListener(OnTurnStart);
        GlobalEventCenter.TurnActionCompleted.RemoveListener(OnTurnActionCompleted);
        GlobalEventCenter.TurnActionCompleted.AddListener(OnTurnActionCompleted);
        GlobalEventCenter.GameFlowEndRound.RemoveListener(OnGameFlowEndRound);
        GlobalEventCenter.GameFlowEndRound.AddListener(OnGameFlowEndRound);
        GlobalEventCenter.DS_BackToWorld.RemoveListener(OnBackToWorld);
        GlobalEventCenter.DS_BackToWorld.AddListener(OnBackToWorld);
    }

    private void OnGameStart()
    {
        TryActivate("GameStart");
    }

    private void OnGameResume()
    {
        TryActivate("GameResume");
    }

    private void OnTurnStart(TurnPhaseExternal _)
    {
        if (!_active) return;
        RefreshHint(false);
    }

    private void OnTurnActionCompleted(CharacterAttribute actor)
    {
        if (!_active || !IsPlayerActor(actor)) return;
        var ds = DataStream.I;
        if (ds == null) return;

        var phase = ds.CurrentTurnPhase;
        if (_stage <= StageIntro && phase == TurnPhaseExternal.Betting)
        {
            AdvanceStage(StageBettingDone, "completed-betting-action");
            return;
        }

        if (_stage <= StageBettingDone && phase == TurnPhaseExternal.Dice)
            AdvanceStage(StageDiceDone, "completed-dice-action");
    }

    private void OnGameFlowEndRound()
    {
        if (!_active) return;
        CompleteTutorial("round-end");
    }

    private void OnBackToWorld()
    {
        _active = false;
        ClearHint();
    }

    private void TryActivate(string _)
    {
        var ds = DataStream.I;
        if (ds == null) return;

        if (!IsTutorialEnabled())
        {
            _active = false;
            ClearHint();
            return;
        }

        if (ds.IsTutorialCompleted())
        {
            _active = false;
            ClearHint();
            return;
        }

        _active = true;
        _stage  = Mathf.Clamp(ds.GetTutorialStage(), StageNone, StageCompleted);
        if (_stage <= StageNone)
        {
            _stage = StageIntro;
            ds.SetTutorialProgress(_stage, false, false);
        }

        if (_stage >= StageCompleted)
        {
            ds.SetTutorialProgress(StageCompleted, true, false);
            _active = false;
            ClearHint();
            return;
        }

        RefreshHint(true);
    }

    private void AdvanceStage(int nextStage, string _)
    {
        if (!_active) return;
        if (nextStage <= _stage) return;

        _stage = Mathf.Clamp(nextStage, StageNone, StageCompleted);
        DataStream.I?.SetTutorialProgress(_stage, false, false);
        RefreshHint(true);
    }

    private void CompleteTutorial(string reason)
    {
        var ds = DataStream.I;
        if (ds == null) return;

        _stage = StageCompleted;
        ds.SetTutorialProgress(StageCompleted, true, true);
        _active = false;
        ClearHint();

        var gameUi = GlobalUIManager?.gamePanel_InGame;
        if (gameUi?.BetDis != null)
            gameUi.BetDis.PushExternalToast($"Tutorial completed ({reason}).");
    }

    private void RefreshHint(bool showToast)
    {
        if (!_active) return;

        var hint = BuildCurrentHint();
        if (string.IsNullOrWhiteSpace(hint))
            return;

        if (string.Equals(hint, _lastHint, StringComparison.Ordinal))
            return;

        _lastHint = hint;
        var gameUi = GlobalUIManager?.gamePanel_InGame;
        if (gameUi == null) return;

        gameUi.SetExternalTurnHint(hint);
        if (gameUi.BetDis != null)
        {
            gameUi.BetDis.AppendExternalTrace($"TUT: {hint}");
            if (showToast)
                gameUi.BetDis.PushExternalToast($"Tutorial: {hint}");
        }
    }

    private void ClearHint()
    {
        _lastHint = string.Empty;
        var gameUi = GlobalUIManager?.gamePanel_InGame;
        gameUi?.ClearExternalTurnHint();
    }

    private string BuildCurrentHint()
    {
        return _stage switch
        {
            StageIntro => IsPlayerBettingTurn()
                              ? "T1/3: Open Betting, then choose Check or Call."
                              : "T1/3: Wait until betting turn comes to you.",
            StageBettingDone => IsPlayerDiceTurn()
                                    ? "T2/3: Open Dice, pick one, then press Use or Cancel."
                                    : "T2/3: Betting done. Wait for your dice phase.",
            StageDiceDone => "T3/3: Round ending soon. Press Continue after result.",
            _             => string.Empty
        };
    }

    private bool IsTutorialEnabled()
    {
        return _gameOperation == null || _gameOperation.EnableTutorialGuide;
    }

    private static bool IsPlayerActor(CharacterAttribute actor)
    {
        if (actor == null) return false;
        var ds     = DataStream.I;
        var player = ds?.PlayerAtt;
        if (player        != null && actor == player) return true;
        return actor.Self != null && actor.Self.IsPlayer;
    }

    private static bool IsPlayerBettingTurn()
    {
        var ds     = DataStream.I;
        var player = ds?.PlayerAtt;
        if (ds                     == null || player == null) return false;
        return ds.CurrentTurnPhase == TurnPhaseExternal.Betting && ds.IsCurrentTurnActor(player);
    }

    private static bool IsPlayerDiceTurn()
    {
        var ds     = DataStream.I;
        var player = ds?.PlayerAtt;
        if (ds                     == null || player == null) return false;
        return ds.CurrentTurnPhase == TurnPhaseExternal.Dice && ds.IsCurrentTurnActor(player);
    }
}
