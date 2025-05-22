public class EventCenter : BaseSystem
{
    public CustomEvent OnMagicCardPlayed = new();
    public CustomEvent OnTurnStart       = new();
    public CustomEvent TableInit         = new();
    public CustomEvent CreateACardStart  = new();
    public CustomEvent CreateACardEnd    = new();
}