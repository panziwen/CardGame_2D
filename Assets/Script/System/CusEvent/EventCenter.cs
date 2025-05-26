public class EventCenter : BaseSystem
{
    public CustomEvent       OnMagicCardPlayed = new();
    public CustomEvent       OnTurnStart       = new();
    public CustomEvent       TableInit         = new();
    public CustomEvent       ChangeGameState   = new();
    public CustomEvent       BettingRuleInit   = new();
    public CustomEvent<bool> PlaceBet          = new();
}