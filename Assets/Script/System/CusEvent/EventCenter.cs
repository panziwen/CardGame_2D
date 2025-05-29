public class EventCenter : BaseSystem
{
    public CustomEvent       OnMagicCardPlayed = new();
    public CustomEvent       OnTurnStart       = new();
    public CustomEvent       TableInit         = new();
    public CustomEvent       ChangeGameState   = new();
    public CustomEvent       ChoseDealer       = new();
    public CustomEvent       RefreshCharacter  = new();
    public CustomEvent       Fold              = new();
    public CustomEvent<bool> PlaceBet          = new();

    protected override void EventListener()
    {
        throw new System.NotImplementedException();
    }
}