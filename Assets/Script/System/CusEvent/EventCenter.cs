public class EventCenter : BaseSystem
{
    public CustomEvent       OnMagicCardPlayed  = new();
    public CustomEvent       OnTurnStart        = new();
    public CustomEvent       TableInit          = new();
    public CustomEvent       ChangeGameState    = new();
    public CustomEvent       ChoseDealer        = new();
    public CustomEvent       GetDiceToCharacter = new();
    public CustomEvent       UseDice            = new();
    public CustomEvent       RefreshCharacter   = new();
    public CustomEvent<bool> PlaceBet           = new();
    public CustomEvent       RotateAction       = new();
    public CustomEvent       Fold               = new CustomEvent();
    public CustomEvent       AllIn              = new CustomEvent();

    protected override void EventListener()
    {
        throw new System.NotImplementedException();
    }
}