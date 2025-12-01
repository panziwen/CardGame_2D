public class EventCenter : BaseSystem
{
    public CustomEvent AllIn = new();

    #region GameFlow

    public CustomEvent GameStart = new();

    //GameFlow-Father
    public CustomEvent OnPhaseCompleted = new();

    //GameFlow-Child
    public CustomEvent           StartTableInit = new();
    public CustomEvent           EndTableInit   = new();
    public CustomEvent           StartCardInit  = new();
    public CustomEvent           StartDiceInit  = new();
    public CustomEvent           TableCallCard  = new();
    public CustomEvent<CardCell> TableGetCard   = new();
    public CustomEvent           DrawCard       = new();
    public CustomEvent<int>      SetDeck        = new();
    public CustomEvent           EndRound       = new();
    public CustomEvent           TableCallDice  = new();
    public CustomEvent           DrawDice       = new();

    #endregion


    #region OBJEvent

    public CustomEvent FlopCard     = new();
    public CustomEvent FlopCardUp   = new();
    public CustomEvent FlopCardDown = new();

    #endregion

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
    public CustomEvent UseDice          = new();

    public void Init()
    {
    }

    protected override void EventListener()
    {
    }
}