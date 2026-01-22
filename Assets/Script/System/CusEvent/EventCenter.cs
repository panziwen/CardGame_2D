using System.Collections.Generic;

public class EventCenter : BaseSystem
{
    public CustomEvent AllIn     = new();
    public CustomEvent GameStart = new();

    //GameFlow-Father
    public CustomEvent OnPhaseCompleted = new();

    //GameFlow-Child
    public CustomEvent StartTableInit   = new();
    public CustomEvent GameFlowEndRound = new();
    public CustomEvent DrawDice         = new();

    //TableSystem
    public CustomEvent<CardCell>            TableGetCard        = new();
    public CustomEvent<List<DiceAttribute>> TableGetUsedDice    = new();
    public CustomEvent<List<DiceAttribute>> TableSetAllDice     = new();
    public CustomEvent                      TableFlipAllCard    = new();
    public CustomEvent                      TableReTurn         = new();
    public CustomEvent<GameState>           TableCallCard       = new();
    public CustomEvent                      TableAfterDealCheck = new();
    public CustomEvent                      TableNewGameInit    = new();
    public CustomEvent                      EndTableInit        = new();
    public CustomEvent                      TableShow           = new();
    public CustomEvent                      TableCallDice       = new();

    //CardSystem
    public CustomEvent<int> CardSystemSetDeck       = new();
    public CustomEvent      CardSystemBurnCard      = new();
    public CustomEvent      StartGameCardSystemInit = new();
    public CustomEvent      CardSystemDrawCard      = new();
    public CustomEvent      BornCard                = new();

    //BettingSystem
    public CustomEvent            RefreshCharacter         = new();
    public CustomEvent            BettingSystemNewGameInit = new();
    public CustomEvent            PlaceBet                 = new();
    public CustomEvent<Character> BettingSystemCheck       = new();
    public CustomEvent<Character> BettingSystemFold        = new();
    public CustomEvent<Character> BettingSystemCall        = new();
    public CustomEvent<Character> BettingSystemRaise       = new();
    public CustomEvent<Character> BettingSystemAllIn       = new();

    // DiceSystem
    public CustomEvent StartGameDiceSystemInit = new();
    public CustomEvent GetDiceToCharacter      = new();
    public CustomEvent DiceTurn                = new();
    public CustomEvent CharacterUseDice        = new();

    //AISystem
    public CustomEvent<Character> AIBet     = new();
    public CustomEvent<Character> AIUseDice = new();

    //Character
    public CustomEvent                      CharacterNewTurnReset     = new();
    public CustomEvent<Character>           CharacterConnectEnemy     = new();
    public CustomEvent                      CharacterResetForNewRound = new();
    public CustomEvent<List<DiceAttribute>> CharacterSetCurrentDice   = new();
    public CustomEvent                      CharacterBet              = new();
    public CustomEvent<CardCell>            CharacterAddCardToHand    = new();
    public CustomEvent<int>                 CharacterAddChips         = new();
    public CustomEvent<int>                 CharacterModifyChips      = new();
    public CustomEvent                      CharacterFold             = new();

    //DataStream
    public CustomEvent DS_CurGameSaveDataReset = new();
    public CustomEvent DS_BackToWorld          = new();

    //OBJEvent
    public CustomEvent FlopCardOne     = new();
    public CustomEvent FlopCardUpOne   = new();
    public CustomEvent FlopCardDownOne = new();

    public CustomEvent SendCardUI = new CustomEvent();

    // GameState
    public CustomEvent NpcDrawCard        = new();
    public CustomEvent ChoseDealer        = new();
    public CustomEvent OnAnyCardPlayed    = new();
    public CustomEvent OnAnyCardPlayedEnd = new();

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
    public CustomEvent PlayerDrawCard       = new();
    public CustomEvent RotateAction         = new();


    public void Init()
    {
    }

    protected override void EventListener()
    {
    }
}