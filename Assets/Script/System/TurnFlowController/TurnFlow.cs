using System;
using UnityEngine;

public class TurnFlow : BaseSystem
{
    private TurnPhaseExternal _turnPhaseExternal;
    private CharacterAttribute PlayerAtt => DataStream.I.PlayerAtt;
    private CharacterAttribute NpcAtt    => DataStream.I.NpcAtt;

    private CharacterAttribute curCharacterAtt;
    private bool               _firtBet;

    private static void MarkSaveDirty()
    {
        if (SaveSystemSever.I == null) return;
        SaveSystemSever.I.MarkDirty();
    }

    public void Init()
    {
        EventListener();
    }

    private void SetCurTurn(TurnPhaseExternal turnPhaseExternal)
    {
        if (turnPhaseExternal is TurnPhaseExternal.Betting &&
            PlayerAtt != null &&
            NpcAtt != null &&
            PlayerAtt.HasActed &&
            NpcAtt.HasActed &&
            _firtBet == false)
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
        var resolvedByRules  = GetCurCharacter(_turnPhaseExternal);
        var resolvedByResume = ResolveResumeTurnActor(_turnPhaseExternal);
        curCharacterAtt      = resolvedByResume ?? resolvedByRules;
        if (resolvedByResume != null && resolvedByRules != null && resolvedByResume != resolvedByRules)
        {
            Debug.LogWarning(
                $"[TurnFlow] Resume actor override applied: saved={resolvedByResume.CharacterName}, rules={resolvedByRules.CharacterName}, phase={_turnPhaseExternal}");
        }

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

        TryDoAction();
    }

    private void EndTurn()
    {
        DataStream.I.SetCurrentTurnActor(null);
        DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
        DataStream.I.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
        MarkSaveDirty();
        GlobalUIManager.gamePanel_InGame?.RequestRefresh();
        GlobalEventCenter.OnTurnEnd.Invoke();
        GlobalEventCenter.TurnEnd.Invoke(_turnPhaseExternal);
        if (_turnPhaseExternal is TurnPhaseExternal.Betting && _firtBet)
        {
            _firtBet = false;
        }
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

    private void OnActionCompleted(CharacterAttribute characterAttribute)
    {
        if (curCharacterAtt != characterAttribute)
        {
            Debug.LogWarning(
                $"Turn callback mismatch: expected={curCharacterAtt?.CharacterName}, actual={characterAttribute?.CharacterName}.");
        }

        EmitSkillTiming(characterAttribute, TriggerTiming.OnTurnEnd);
        MarkSaveDirty();

        curCharacterAtt = GetCurCharacter(_turnPhaseExternal);

        if (curCharacterAtt == null)
        {
            EndTurn();
        }
        else
        {
            StartTurn();
        }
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
                {
                    return null;
                }

                if (PlayerAtt.ActionType == ActionType.AllIn)
                {
                    return NpcAtt.HasActed ? null : NpcAtt;
                }

                if (NpcAtt.ActionType == ActionType.AllIn)
                {
                    return PlayerAtt.HasActed ? null : PlayerAtt;
                }

                var maxBet = Math.Max(PlayerAtt.CurrentBet, NpcAtt.CurrentBet);

                if (PlayerAtt.HasActed && NpcAtt.HasActed && PlayerAtt.CurrentBet == NpcAtt.CurrentBet)
                {
                    Debug.Log(
                        $"Betting completed: PlayerActed={PlayerAtt.HasActed}, NpcActed={NpcAtt.HasActed}, PlayerBet={PlayerAtt.CurrentBet}, NpcBet={NpcAtt.CurrentBet}");
                    return null;
                }

                if (PlayerAtt.CurrentBet < maxBet) return PlayerAtt;
                if (NpcAtt.CurrentBet < maxBet) return NpcAtt;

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
                        return PlayerAtt.SelfSaveData.IsDealer ? NpcAtt : PlayerAtt;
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

        var isPlayerDealer = PlayerAtt.SelfSaveData.IsDealer;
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
        if (ds.CurGameSaveData == null) return null;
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
        SkillFlow.EmitSkillTiming(timing, SkillSourceType.System, characterAttribute.Self, characterAttribute.Self.Enemy);
    }
}
