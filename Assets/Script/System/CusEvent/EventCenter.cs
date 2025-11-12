public class EventCenter : BaseSystem
{
    public CustomEvent AllIn = new();

    //GameFlow
    public CustomEvent           OnPhaseCompleted = new CustomEvent();
    public CustomEvent<BelongTo> DrawCard         = new();
    public CustomEvent<BelongTo> DrawDice         = new();


    // GameState
    public CustomEvent NpcDrawCard        = new();
    public CustomEvent ChoseDealer        = new();
    public CustomEvent GetDiceToCharacter = new();
    public CustomEvent OnAnyCardPlayed    = new();
    public CustomEvent OnAnyCardPlayedEnd = new();

    // DiceSystem
    public CustomEvent Fold                 = new();
    public CustomEvent OnDicePlayed         = new();
    public CustomEvent OnDicePlayedEnd      = new();
    public CustomEvent OnJokerCardPlayed    = new();
    public CustomEvent OnJokerCardPlayedEnd = new();
    public CustomEvent OnMagicCardPlayed    = new();
    public CustomEvent OnMagicCardPlayedEnd = new();
    public CustomEvent OnNoneCardPlayed     = new();
    public CustomEvent OnNoneCardPlayedEnd  = new();

    public CustomEvent OnPokerCardPlayed    = new();
    public CustomEvent OnPokerCardPlayedEnd = new();
    public CustomEvent OnTurnStart          = new();

    public CustomEvent<bool> PlaceBet = new();

    public CustomEvent PlayerDrawCard   = new();
    public CustomEvent RefreshCharacter = new();
    public CustomEvent RotateAction     = new();
    public CustomEvent TableInit        = new();
    public CustomEvent UseDice          = new();

    public void Init()
    {
    }

    protected override void EventListener()
    {
    }
}