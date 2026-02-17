using System;
using UnityEngine;

public class TurnFlow : BaseSystem
{
    private TurnPhaseExternal _turnPhaseExternal;
    private CharacterAttribute PlayerAtt => DataStream.I.PlayerAtt;
    private CharacterAttribute NpcAtt    => DataStream.I.NpcAtt;

    private CharacterAttribute curCharacterAtt;
    private bool               _firtBet;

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

            // Reset per-round passive status flags.
            PlayerAtt.IsFirstDiceInRound      = true;
            NpcAtt.IsFirstDiceInRound         = true;
            PlayerAtt.OpeningArcanaBonusGiven = false;
            NpcAtt.OpeningArcanaBonusGiven    = false;
            PlayerAtt.FutureGlimpseTriggered  = false;
            NpcAtt.FutureGlimpseTriggered     = false;

            // Trigger round-start passive timing for both sides.
            EmitSkillTiming(PlayerAtt, TriggerTiming.OnRoundStart);
            EmitSkillTiming(NpcAtt, TriggerTiming.OnRoundStart);
        }

        _turnPhaseExternal = turnPhaseExternal;
        curCharacterAtt    = GetCurCharacter(_turnPhaseExternal);
        StartTurn();
    }

    private void StartTurn()
    {
        GlobalEventCenter.OnTurnStart.Invoke();
        if (curCharacterAtt == null)
        {
            EndTurn();
            return;
        }

        EmitSkillTiming(curCharacterAtt, TriggerTiming.OnTurnStart);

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
            Debug.LogException(new Exception(
                $"Turn callback mismatch: expected={curCharacterAtt?.CharacterName}, actual={characterAttribute?.CharacterName}."));
        }

        EmitSkillTiming(characterAttribute, TriggerTiming.OnTurnEnd);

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
                        return PlayerAtt.SelfSaveData.IsDealer ? NpcAtt : PlayerAtt;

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

    protected override void EventListener()
    {
        GlobalEventCenter.TurnStart.AddListener(SetCurTurn);
        GlobalEventCenter.TurnActionCompleted.AddListener(OnActionCompleted);
    }

    private void EmitSkillTiming(CharacterAttribute characterAttribute, TriggerTiming timing)
    {
        if (characterAttribute?.Self == null) return;
        var context = SkillTriggerContext.Create(timing, SkillSourceType.System, characterAttribute.Self);
        GlobalEventCenter.OnSkillTrigger.Invoke(context);
    }
}
