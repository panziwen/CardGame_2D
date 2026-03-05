using System;
using System.Collections;
using UnityEngine;

public class TurnFlow : BaseSystem
{
    private static TurnFlow      _active;
    private        bool          _firtBet;
    private        GameOperation _gameOperation;

    private TurnPhaseExternal _turnPhaseExternal;
    private Coroutine         _turnTimeoutCoroutine;
    private bool              _turnTimeoutPaused;
    private float             _turnTimeoutRemainingSeconds = -1f;
    private int               _turnTimeoutStamp;
    private float             _turnTimeoutTotalSeconds;
    private bool              _turnTimeoutUiActive;

    private CharacterAttribute curCharacterAtt;
    private CharacterAttribute PlayerAtt => DataStream.I.PlayerAtt;
    private CharacterAttribute NpcAtt    => DataStream.I.NpcAtt;

    public static bool TryGetTurnTimeoutUiState(out float remainingSeconds, out float totalSeconds, out bool paused)
    {
        remainingSeconds = 0f;
        totalSeconds     = 0f;
        paused           = false;

        if (_active == null || !_active._turnTimeoutUiActive)
            return false;
        if (!DataStream.TryGetExisting(out var ds) || ds == null)
            return false;
        var actor = ds.CurrentTurnActor;
        var phase = ds.CurrentTurnPhase;
        if (actor == null || !actor.IsPlayer)
            return false;
        if (phase is not (TurnPhaseExternal.Betting or TurnPhaseExternal.Dice))
            return false;
        if (phase == TurnPhaseExternal.Betting && actor.HasActed)
            return false;
        if (phase == TurnPhaseExternal.Dice && actor.HasUsedDice)
            return false;

        remainingSeconds = Mathf.Max(0f, _active._turnTimeoutRemainingSeconds);
        totalSeconds     = Mathf.Max(0f, _active._turnTimeoutTotalSeconds);
        paused           = _active._turnTimeoutPaused;
        return totalSeconds > 0f;
    }

    private static void MarkSaveDirty()
    {
        if (SaveSystemSever.I == null) return;
        SaveSystemSever.I.MarkDirty();
    }

    public void Init(GameOperation gameOperation = null)
    {
        _active        = this;
        _gameOperation = gameOperation;
        EventListener();
    }

    private void SetCurTurn(TurnPhaseExternal turnPhaseExternal)
    {
        if (turnPhaseExternal is TurnPhaseExternal.Betting &&
            PlayerAtt != null                              &&
            NpcAtt    != null                              &&
            PlayerAtt.HasActed                             &&
            NpcAtt.HasActed                                &&
            !_firtBet)
        {
            _firtBet = true;
            DataStream.I.CurGameSaveData.ResetBettingRound();
            PlayerAtt.Event.CharacterResetForNewRound.Invoke();
            NpcAtt.Event.CharacterResetForNewRound.Invoke();
        }

        _turnPhaseExternal = turnPhaseExternal;
        DataStream.I.SetCurrentTurnPhase(_turnPhaseExternal);
        DataStream.I.CurGameSaveData.SetSavedTurnPhase(_turnPhaseExternal);
        MarkSaveDirty();
        StopTurnTimeout();

        if (_turnPhaseExternal is TurnPhaseExternal.Betting or TurnPhaseExternal.Dice &&
            (PlayerAtt == null || NpcAtt == null))
        {
            Debug.LogWarning(
                             $"[TurnFlow] Missing participant before phase {_turnPhaseExternal}. playerReady={PlayerAtt != null}, npcReady={NpcAtt != null}. Redirecting scene flow.");
            DataStream.I.SetCurrentTurnActor(null);
            DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
            DataStream.I.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
            MarkSaveDirty();

            var fallbackScene = PlayerAtt == null ? AppScene.CharacterSelect : AppScene.World;
            GlobalUIManager.SceneFlow?.LoadScene(fallbackScene);
            return;
        }

        var resolvedByRules  = GetCurCharacter(_turnPhaseExternal);
        var resolvedByResume = ResolveResumeTurnActor(_turnPhaseExternal);
        curCharacterAtt = resolvedByResume ?? resolvedByRules;
        if (resolvedByResume != null && resolvedByRules != null && resolvedByResume != resolvedByRules)
            Debug.LogWarning(
                             $"[TurnFlow] Resume actor override applied: saved={resolvedByResume.CharacterName}, rules={resolvedByRules.CharacterName}, phase={_turnPhaseExternal}");

        StartTurn();
    }

    private void StartTurn()
    {
        DataStream.I.SetCurrentTurnActor(curCharacterAtt);
        MarkSaveDirty();
        GlobalEventCenter.OnTurnStart.Invoke();
        GlobalUIManager.gamePanel_InGame?.RequestRefresh();
        if (curCharacterAtt == null)
        {
            EndTurn();
            return;
        }

        curCharacterAtt.OnTurnStart(_turnPhaseExternal);

        if (curCharacterAtt.SkipNextTurnPending)
        {
            curCharacterAtt.SkipNextTurnPending = false;
            curCharacterAtt.IsSkipNextTurn      = true;
        }

        EmitSkillTiming(curCharacterAtt, TriggerTiming.OnTurnStart);

        if (_turnPhaseExternal == TurnPhaseExternal.Betting && curCharacterAtt.LockedGame)
        {
            Debug.Log($"{curCharacterAtt.CharacterName} is forced to fold by LockedGame.");
            curCharacterAtt.LockedGame = false;
            if (curCharacterAtt.Self != null)
            {
                GlobalEventCenter.BettingSystemFold.Invoke(curCharacterAtt.Self);
                return;
            }

            curCharacterAtt.HasActed = true;
            OnActionCompleted(curCharacterAtt);
            return;
        }

        // Handle "skip next turn" effects.
        if (curCharacterAtt.IsSkipNextTurn)
        {
            Debug.Log($"{curCharacterAtt.CharacterName} skips this turn.");
            curCharacterAtt.IsSkipNextTurn = false;
            curCharacterAtt.HasActed       = true;
            if (_turnPhaseExternal == TurnPhaseExternal.Dice)
                curCharacterAtt.HasUsedDice = true;

            OnActionCompleted(curCharacterAtt);
            return;
        }

        if (_turnPhaseExternal == TurnPhaseExternal.Dice && TryAutoCompleteUnavailableDiceTurn(curCharacterAtt))
            return;

        StartTurnTimeoutIfNeeded(curCharacterAtt, _turnPhaseExternal);
        TryDoAction();
    }

    private void EndTurn()
    {
        StopTurnTimeout();
        DataStream.I.SetCurrentTurnActor(null);
        DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
        DataStream.I.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
        MarkSaveDirty();
        GlobalUIManager.gamePanel_InGame?.RequestRefresh();
        GlobalEventCenter.OnTurnEnd.Invoke();
        GlobalEventCenter.TurnEnd.Invoke(_turnPhaseExternal);
        if (_turnPhaseExternal is TurnPhaseExternal.Betting && _firtBet)
            _firtBet = false;
    }

    private bool TryDoAction()
    {
        if (curCharacterAtt == null) return false;
        switch (_turnPhaseExternal)
        {
            case TurnPhaseExternal.Betting:
                GlobalEventCenter.PlaceBet.Invoke(curCharacterAtt);
                break;
            case TurnPhaseExternal.Dice:
                GlobalEventCenter.DiceTurn.Invoke(curCharacterAtt);
                break;
            case TurnPhaseExternal.None:
            default:
                break;
        }

        return true;
    }

    private bool TryAutoCompleteUnavailableDiceTurn(CharacterAttribute actor)
    {
        if (actor              == null) return false;
        if (_turnPhaseExternal != TurnPhaseExternal.Dice) return false;

        if (actor.HasUsedDice || actor.ActionType is ActionType.Fold or ActionType.AllIn)
        {
            actor.HasUsedDice = true;
            OnActionCompleted(actor);
            return true;
        }

        var dicePack = actor.dicePackger;
        if (dicePack == null || dicePack.Count == 0)
        {
            actor.HasUsedDice = true;
            OnActionCompleted(actor);
            return true;
        }

        var hasValidDice = false;
        for (var i = 0; i < dicePack.Count; i++)
        {
            if (dicePack[i] == null) continue;
            hasValidDice = true;
            break;
        }

        if (hasValidDice) return false;

        dicePack.Clear();
        actor.HasUsedDice = true;
        OnActionCompleted(actor);
        return true;
    }

    private void OnActionCompleted(CharacterAttribute characterAttribute)
    {
        StopTurnTimeout();
        if (curCharacterAtt != characterAttribute)
            Debug.LogWarning(
                             $"Turn callback mismatch: expected={curCharacterAtt?.CharacterName}, actual={characterAttribute?.CharacterName}.");

        EmitSkillTiming(characterAttribute, TriggerTiming.OnTurnEnd);
        MarkSaveDirty();

        curCharacterAtt = GetCurCharacter(_turnPhaseExternal);

        if (curCharacterAtt == null)
            EndTurn();
        else
            StartTurn();
    }

    private void StartTurnTimeoutIfNeeded(CharacterAttribute actor, TurnPhaseExternal phase)
    {
        StopTurnTimeout();
        var op = ResolveGameOperation();
        if (op    == null || !op.EnableTurnTimeoutAutoAction) return;
        if (actor == null || !actor.IsPlayer) return;
        if (phase is not (TurnPhaseExternal.Betting or TurnPhaseExternal.Dice)) return;
        if (op.EnableAutoPlayForPlayer) return;
        if (CoroutineHost.I == null) return;

        var timeout = Mathf.Max(0.5f, op.TurnTimeoutSeconds);
        _turnTimeoutUiActive         = true;
        _turnTimeoutPaused           = false;
        _turnTimeoutTotalSeconds     = timeout;
        _turnTimeoutRemainingSeconds = timeout;
        _turnTimeoutStamp++;
        _turnTimeoutCoroutine = CoroutineHost.I.Run(TurnTimeoutRoutine(actor, phase, _turnTimeoutStamp, timeout));
    }

    private void StopTurnTimeout()
    {
        _turnTimeoutStamp++;
        ResetTurnTimeoutUiState();
        if (_turnTimeoutCoroutine == null) return;
        if (CoroutineHost.I != null)
            CoroutineHost.I.StopRunning(_turnTimeoutCoroutine);
        _turnTimeoutCoroutine = null;
    }

    private IEnumerator TurnTimeoutRoutine(CharacterAttribute actor, TurnPhaseExternal phase, int stamp, float timeout)
    {
        var op      = ResolveGameOperation();
        var elapsed = 0f;

        while (elapsed < timeout)
        {
            if (!IsTurnTimeoutStillValid(actor, phase, stamp))
                yield break;
            if (TryFastForwardLockedTurn(actor, phase, stamp))
                yield break;

            if (ShouldPauseTurnTimeout(op))
            {
                _turnTimeoutPaused = true;
                yield return null;
                continue;
            }

            _turnTimeoutPaused           =  false;
            elapsed                      += Time.unscaledDeltaTime;
            _turnTimeoutRemainingSeconds =  Mathf.Max(0f, timeout - elapsed);
            yield return null;
        }

        if (!IsTurnTimeoutStillValid(actor, phase, stamp))
            yield break;

        _turnTimeoutRemainingSeconds = 0f;
        _turnTimeoutPaused           = false;
        _turnTimeoutCoroutine        = null;
        ExecuteTimeoutAction(actor, phase, op);
    }

    private void ResetTurnTimeoutUiState()
    {
        _turnTimeoutUiActive         = false;
        _turnTimeoutPaused           = false;
        _turnTimeoutTotalSeconds     = 0f;
        _turnTimeoutRemainingSeconds = -1f;
    }

    private bool IsTurnTimeoutStillValid(CharacterAttribute actor, TurnPhaseExternal phase, int stamp)
    {
        if (stamp        != _turnTimeoutStamp) return false;
        if (DataStream.I == null) return false;
        if (curCharacterAtt == null || curCharacterAtt != actor) return false;
        if (!DataStream.I.IsCurrentTurnActor(actor)) return false;
        if (DataStream.I.CurrentTurnPhase != phase) return false;

        return phase switch
        {
            TurnPhaseExternal.Betting => !actor.HasActed,
            TurnPhaseExternal.Dice    => !actor.HasUsedDice,
            _                         => false
        };
    }

    private bool TryFastForwardLockedTurn(CharacterAttribute actor, TurnPhaseExternal phase, int stamp)
    {
        if (actor        == null) return false;
        if (stamp        != _turnTimeoutStamp) return false;
        if (DataStream.I == null) return false;
        if (!DataStream.I.IsCurrentTurnActor(actor)) return false;
        if (DataStream.I.CurrentTurnPhase != phase) return false;
        if (!IsTurnLockedForPlayerInput(actor, phase))
            return false;

        _turnTimeoutRemainingSeconds = 0f;
        _turnTimeoutPaused           = false;
        _turnTimeoutCoroutine        = null;

        if (phase == TurnPhaseExternal.Betting)
            actor.HasActed = true;
        else if (phase == TurnPhaseExternal.Dice)
            actor.HasUsedDice = true;

        Debug.LogWarning(
                         $"[TurnFlow] Fast-forward locked turn. actor={actor.CharacterName}, phase={phase}, action={actor.ActionType}");
        GlobalEventCenter.TurnActionCompleted.Invoke(actor);
        return true;
    }

    private static bool IsTurnLockedForPlayerInput(CharacterAttribute actor, TurnPhaseExternal phase)
    {
        if (actor == null) return true;
        switch (phase)
        {
            case TurnPhaseExternal.Betting:
                return actor.ActionType is ActionType.Fold or ActionType.AllIn ||
                       (actor.Enemy != null && actor.Enemy.ActionType == ActionType.Fold);
            case TurnPhaseExternal.Dice:
                if (actor.ActionType is ActionType.Fold or ActionType.AllIn)
                    return true;

                var dicePack = actor.dicePackger;
                if (dicePack == null || dicePack.Count == 0)
                    return true;

                for (var i = 0; i < dicePack.Count; i++)
                    if (dicePack[i] != null)
                        return false;

                return true;
            default:
                return true;
        }
    }

    private static bool ShouldPauseTurnTimeout(GameOperation op)
    {
        if (op == null                                  || !op.PauseTurnTimeoutWhileSettingsOpen) return false;
        if (!GlobalUIManager.TryGetExisting(out var ui) || ui == null) return false;
        if (ui.settingsPanel                                  != null && ui.settingsPanel.IsOpen) return true;
        return ui.continuePanel                               != null && ui.continuePanel.IsOpen;
    }

    private void ExecuteTimeoutAction(CharacterAttribute actor, TurnPhaseExternal phase, GameOperation op)
    {
        if (actor == null) return;
        if (DataStream.I == null || !DataStream.I.IsCurrentTurnActor(actor)) return;

        var useAi = op == null || op.TurnTimeoutControlPlayerByAI;
        Debug.LogWarning($"[TurnFlow] Turn timeout. actor={actor.CharacterName}, phase={phase}, useAI={useAi}");

        if (GlobalUIManager.TryGetExisting(out var ui) && ui != null)
        {
            ui.Close(SceneInterfacePanel.BettingPanel);
            ui.Close(SceneInterfacePanel.BettingRaise);
            ui.Close(SceneInterfacePanel.DicePanel);
        }

        if (phase == TurnPhaseExternal.Betting)
        {
            if (useAi && actor.Self != null)
            {
                GlobalEventCenter.AIBet.Invoke(actor.Self);
                if (!DataStream.I.IsCurrentTurnActor(actor) || actor.HasActed) return;
            }

            if (actor.Self != null)
            {
                var enemyBet = actor.Enemy != null ? actor.Enemy.CurrentBet : 0;
                var toCall   = Mathf.Max(0, enemyBet - actor.CurrentBet);
                if (toCall > 0)
                    GlobalEventCenter.BettingSystemFold.Invoke(actor.Self);
                else
                    GlobalEventCenter.BettingSystemCheck.Invoke(actor.Self);
            }
            else
            {
                actor.HasActed = true;
                GlobalEventCenter.TurnActionCompleted.Invoke(actor);
            }

            return;
        }

        if (phase == TurnPhaseExternal.Dice)
        {
            if (useAi && actor.Self != null)
            {
                GlobalEventCenter.AIUseDice.Invoke(actor.Self);
                if (!DataStream.I.IsCurrentTurnActor(actor) || actor.HasUsedDice) return;
            }

            actor.HasUsedDice = true;
            GlobalEventCenter.TurnActionCompleted.Invoke(actor);
        }
    }

    private GameOperation ResolveGameOperation()
    {
        if (_gameOperation != null) return _gameOperation;

        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.gameOperation != null)
        {
            _gameOperation = manager.gameOperation;
            return _gameOperation;
        }

        return _gameOperation;
    }

    private CharacterAttribute GetCurCharacter(TurnPhaseExternal turnPhaseExternal)
    {
        switch (turnPhaseExternal)
        {
            case TurnPhaseExternal.Betting:
                if (PlayerAtt == null || NpcAtt == null)
                {
                    Debug.LogError("GetCurBetCharacter failed: player or npc is null.");
                    return null;
                }

                if (PlayerAtt.ActionType == ActionType.Fold || NpcAtt.ActionType == ActionType.Fold)
                {
                    Debug.Log("GetCurBetCharacter: someone folded, end betting phase.");
                    return null;
                }

                if (PlayerAtt.ActionType == ActionType.AllIn && NpcAtt.ActionType == ActionType.AllIn)
                    return null;

                if (PlayerAtt.ActionType == ActionType.AllIn)
                    return NpcAtt.HasActed ? null : NpcAtt;

                if (NpcAtt.ActionType == ActionType.AllIn)
                    return PlayerAtt.HasActed ? null : PlayerAtt;

                var maxBet = Math.Max(PlayerAtt.CurrentBet, NpcAtt.CurrentBet);

                if (PlayerAtt.HasActed && NpcAtt.HasActed && PlayerAtt.CurrentBet == NpcAtt.CurrentBet)
                {
                    Debug.Log(
                              $"Betting completed: PlayerActed={PlayerAtt.HasActed}, NpcActed={NpcAtt.HasActed}, PlayerBet={PlayerAtt.CurrentBet}, NpcBet={NpcAtt.CurrentBet}");
                    return null;
                }

                if (PlayerAtt.CurrentBet < maxBet) return PlayerAtt;
                if (NpcAtt.CurrentBet    < maxBet) return NpcAtt;

                if (!PlayerAtt.HasActed || !NpcAtt.HasActed)
                {
                    if (!PlayerAtt.HasActed && NpcAtt.HasActed && NpcAtt.ActionType == ActionType.Check)
                        return PlayerAtt;

                    if (!NpcAtt.HasActed && PlayerAtt.HasActed && PlayerAtt.ActionType == ActionType.Check)
                        return NpcAtt;

                    if (!PlayerAtt.HasActed && !NpcAtt.HasActed)
                        return GetFirstBetActorForStreet();

                    if (!PlayerAtt.HasActed) return PlayerAtt;
                    if (!NpcAtt.HasActed) return NpcAtt;
                }

                if (PlayerAtt.CurrentBet != NpcAtt.CurrentBet)
                    return PlayerAtt.CurrentBet < NpcAtt.CurrentBet ? PlayerAtt : NpcAtt;

                break;
            case TurnPhaseExternal.Dice:
                if (PlayerAtt == null || NpcAtt == null)
                {
                    Debug.LogWarning("GetCurDiceCharacter failed: player or npc is null.");
                    return null;
                }

                if (PlayerAtt.ActionType == ActionType.Fold || NpcAtt.ActionType == ActionType.Fold)
                {
                    Debug.Log("GetCurDiceCharacter: someone folded, skip dice phase.");
                    return null;
                }

                if (PlayerAtt.HasUsedDice && NpcAtt.HasUsedDice)
                    return null;

                if (!PlayerAtt.HasUsedDice || !NpcAtt.HasUsedDice)
                {
                    if (!PlayerAtt.HasUsedDice && !NpcAtt.HasUsedDice)
                    {
                        var playerIsDealer = PlayerAtt.SelfSaveData != null && PlayerAtt.SelfSaveData.IsDealer;
                        return playerIsDealer ? NpcAtt : PlayerAtt;
                    }

                    if (!PlayerAtt.HasUsedDice) return PlayerAtt;
                    if (!NpcAtt.HasUsedDice) return NpcAtt;
                }

                return null;
            case TurnPhaseExternal.None:
            default:
                return null;
        }

        return null;
    }

    private CharacterAttribute GetFirstBetActorForStreet()
    {
        if (PlayerAtt == null || NpcAtt == null) return null;

        var isPlayerDealer = PlayerAtt.SelfSaveData != null && PlayerAtt.SelfSaveData.IsDealer;
        var isPreFlop      = DataStream.I.CurrentState == GameState.PreFlopBetting;

        // Heads-up hold'em:
        // Preflop: dealer(small blind) acts first.
        // Postflop: non-dealer(big blind) acts first.
        var playerActsFirst = isPreFlop ? isPlayerDealer : !isPlayerDealer;
        return playerActsFirst ? PlayerAtt : NpcAtt;
    }

    private CharacterAttribute ResolveResumeTurnActor(TurnPhaseExternal phase)
    {
        var ds = DataStream.I;
        if (ds == null || !ds.IsResumingGame) return null;
        if (ds.CurGameSaveData                == null) return null;
        if (ds.CurGameSaveData.SavedTurnPhase != phase) return null;

        var role = SaveSystemClass.CurGameSaveData.NormalizeTurnActorRole(ds.CurGameSaveData.SavedTurnActorRole);
        if (role == SaveSystemClass.CurGameSaveData.TurnActorRoleNone)
            return null;

        var actor = role == SaveSystemClass.CurGameSaveData.TurnActorRolePlayer ? PlayerAtt : NpcAtt;
        if (!CanUseAsCurrentTurnActor(actor, phase))
            return null;
        return actor;
    }

    private static bool CanUseAsCurrentTurnActor(CharacterAttribute actor, TurnPhaseExternal phase)
    {
        if (actor == null) return false;
        if (phase == TurnPhaseExternal.Betting)
        {
            if (actor.HasActed) return false;
            if (actor.ActionType is ActionType.Fold or ActionType.AllIn) return false;
            if (actor.Enemy != null && actor.Enemy.ActionType == ActionType.Fold) return false;
            return true;
        }

        if (phase == TurnPhaseExternal.Dice)
        {
            if (actor.HasUsedDice) return false;
            if (actor.ActionType is ActionType.Fold or ActionType.AllIn) return false;
            return true;
        }

        return false;
    }

    protected override void EventListener()
    {
        GlobalEventCenter.TurnStart.RemoveListener(SetCurTurn);
        GlobalEventCenter.TurnStart.AddListener(SetCurTurn);
        GlobalEventCenter.TurnActionCompleted.RemoveListener(OnActionCompleted);
        GlobalEventCenter.TurnActionCompleted.AddListener(OnActionCompleted);
    }

    private void EmitSkillTiming(CharacterAttribute characterAttribute, TriggerTiming timing)
    {
        if (characterAttribute?.Self == null) return;
        SkillFlow.EmitSkillTiming(timing, SkillSourceType.System, characterAttribute.Self,
                                  characterAttribute.Self.Enemy);
    }
}
