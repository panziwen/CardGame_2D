using System;

public class EventCenter : BaseSystem
{
    public CustomEvent       AllIn                = new();
    public CustomEvent       ChangeGameState      = new();
    public CustomEvent       ChoseDealer          = new();
    public CustomEvent       Fold                 = new();
    public CustomEvent       GetDiceToCharacter   = new();
    public CustomEvent       OnMagicCardPlayed    = new();
    public CustomEvent       OnMagicCardPlayedEnd = new();
    public CustomEvent       OnTurnStart          = new();
    public CustomEvent<bool> PlaceBet             = new();
    public CustomEvent       RefreshCharacter     = new();
    public CustomEvent       RotateAction         = new();
    public CustomEvent       TableInit            = new();
    public CustomEvent       UseDice              = new();

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}