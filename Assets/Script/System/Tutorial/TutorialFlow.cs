using System;
using UnityEngine;

public class TutorialFlow : BaseSystem
{
    private bool _active;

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
        GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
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
        if (TutorialGuideProfile.TryGetNextStageByAction(_stage, phase, out var nextStage))
            AdvanceStage(nextStage, "action-completed");
    }

    private void OnGameFlowEndRound()
    {
        if (!_active) return;
        CompleteTutorial("round-end");
    }

    private void OnSkillTrigger(SkillTriggerContext context)
    {
        if (!_active || context     == null) return;
        if (context.SourceCharacter == null || !context.SourceCharacter.IsPlayer) return;

        if (_stage <= TutorialGuideProfile.StageDiceDone &&
            (context.SourceType == SkillSourceType.MagicCard || context.SourceType == SkillSourceType.Joker))
            AdvanceStage(TutorialGuideProfile.StageMagicJoker, "magic-joker");

        if (_stage <= TutorialGuideProfile.StageMagicJoker && context.LinkageTriggered)
            AdvanceStage(TutorialGuideProfile.StageLinkage, "linkage");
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
        _stage  = TutorialGuideProfile.ClampStage(ds.GetTutorialStage());
        if (_stage <= TutorialGuideProfile.StageNone)
        {
            _stage = TutorialGuideProfile.StageIntro;
            ds.SetTutorialProgress(_stage, false);
        }

        if (TutorialGuideProfile.IsCompleted(_stage))
        {
            ds.SetTutorialProgress(TutorialGuideProfile.StageCompleted, true);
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

        _stage = TutorialGuideProfile.ClampStage(nextStage);
        DataStream.I?.SetTutorialProgress(_stage, false);
        RefreshHint(true);
    }

    private void CompleteTutorial(string reason)
    {
        var ds = DataStream.I;
        if (ds == null) return;

        _stage = TutorialGuideProfile.StageCompleted;
        ds.SetTutorialProgress(TutorialGuideProfile.StageCompleted, true, true);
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
        return TutorialGuideProfile.BuildHint(_gameOperation, _stage, IsPlayerBettingTurn(), IsPlayerDiceTurn());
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

public static class TutorialGuideProfile
{
    public const int StageNone        = 0;
    public const int StageIntro       = 1;
    public const int StageBettingDone = 2;
    public const int StageDiceDone    = 3;
    public const int StageMagicJoker  = 4;
    public const int StageLinkage     = 5;
    public const int StageCompleted   = 6;

    public static int ClampStage(int stage)
    {
        return Mathf.Clamp(stage, StageNone, StageCompleted);
    }

    public static bool IsCompleted(int stage)
    {
        return ClampStage(stage) >= StageCompleted;
    }

    public static bool TryGetNextStageByAction(int currentStage, TurnPhaseExternal phase, out int nextStage)
    {
        var stage = ClampStage(currentStage);
        nextStage = stage;

        if (stage <= StageIntro && phase == TurnPhaseExternal.Betting)
        {
            nextStage = StageBettingDone;
            return true;
        }

        if (stage <= StageBettingDone && phase == TurnPhaseExternal.Dice)
        {
            nextStage = StageDiceDone;
            return true;
        }

        return false;
    }

    public static string BuildHint(GameOperation gameOperation, int stage, bool isPlayerBettingTurn,
                                   bool          isPlayerDiceTurn)
    {
        return ClampStage(stage) switch
        {
            StageIntro => isPlayerBettingTurn
                              ? Resolve(gameOperation?.TutorialHintIntroOnTurn,
                                        "T1/5: Open Betting, then choose Check or Call.")
                              : Resolve(gameOperation?.TutorialHintIntroWait,
                                        "T1/5: Wait until betting turn comes to you."),
            StageBettingDone => isPlayerDiceTurn
                                    ? Resolve(gameOperation?.TutorialHintBettingDoneOnTurn,
                                              "T2/5: Open Dice, pick one, then press Use or Cancel.")
                                    : Resolve(gameOperation?.TutorialHintBettingDoneWait,
                                              "T2/5: Betting done. Wait for your dice phase."),
            StageDiceDone => Resolve(gameOperation?.TutorialHintDiceDone,
                                     "T3/5: Try using a Magic or Joker card when available."),
            StageMagicJoker => Resolve(gameOperation?.TutorialHintMagicOrJoker,
                                       "T4/5: Trigger a linkage combo by producing or consuming a tag."),
            StageLinkage => Resolve(gameOperation?.TutorialHintLinkage,
                                    "T5/5: Round ending soon. Press Continue after result."),
            _ => string.Empty
        };
    }

    private static string Resolve(string value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }
}
