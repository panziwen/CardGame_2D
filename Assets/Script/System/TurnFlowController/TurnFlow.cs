using System;

public class TurnFlow : BaseSystem
{
    public TurnPhase Phase           { get; private set; } = TurnPhase.None;
    public int       CurrentPlayerId { get; private set; } = -1;


    public void Init()
    {
        Phase           = TurnPhase.None;
        CurrentPlayerId = -1;
    }

    public void StartTurn(int playerId)
    {
        CurrentPlayerId = playerId;
        ChangePhase(TurnPhase.StartTurn);
        GlobalEventCenter.OnTurnStart?.Invoke(playerId);
    }

    public void EndTurn()
    {
        GlobalEventCenter.OnTurnEnd?.Invoke(CurrentPlayerId);
        ChangePhase(TurnPhase.EndTurn);
        CurrentPlayerId = -1;
    }

    public void NextPhase()
    {
        switch (Phase)
        {
            case TurnPhase.None:
            case TurnPhase.EndTurn:
                ChangePhase(TurnPhase.StartTurn);
                break;
            case TurnPhase.StartTurn:
                ChangePhase(TurnPhase.Input);
                break;
            case TurnPhase.Input:
                ChangePhase(TurnPhase.Skill);
                break;
            case TurnPhase.Skill:
                ChangePhase(TurnPhase.Action);
                break;
            case TurnPhase.Action:
                ChangePhase(TurnPhase.EndTurn);
                break;
        }
    }

    public bool TryUseSkill(Action skillCallback)
    {
        if (Phase != TurnPhase.Skill) return false;
        skillCallback?.Invoke();
        NextPhase();
        return true;
    }

    public bool TryDoAction(Action actionCallback)
    {
        if (Phase != TurnPhase.Action) return false;
        actionCallback?.Invoke();
        NextPhase();
        return true;
    }

    public void ForcePhase(TurnPhase phase)
    {
        ChangePhase(phase);
    }

    private void ChangePhase(TurnPhase newPhase)
    {
        if (Phase == newPhase) return;
        GlobalEventCenter.OnPhaseExit?.Invoke(Phase);
        Phase = newPhase;
        GlobalEventCenter.OnPhaseEnter?.Invoke(Phase);
    }

    protected override void EventListener()
    {
    }
}