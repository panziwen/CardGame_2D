using System.Collections.Generic;

public class EventCenter : BaseSystem
{
    public CustomEvent                      AfterDiceSkillEff = new();
    public CustomEvent<SkillTriggerContext> AfterSkillEffect  = new();

    // AI system
    public CustomEvent<Character> AIBet     = new();
    public CustomEvent<Character> AIUseDice = new();
    public CustomEvent            AllIn     = new();

    public CustomEvent                      BeforeDiceSkillEff        = new();
    public CustomEvent<SkillTriggerContext> BeforeSkillEffect         = new();
    public CustomEvent<Character>           BettingSystemAllIn        = new();
    public CustomEvent<Character>           BettingSystemCall         = new();
    public CustomEvent<Character>           BettingSystemCheck        = new();
    public CustomEvent<Character>           BettingSystemFold         = new();
    public CustomEvent                      BettingSystemNewGameInit  = new();
    public CustomEvent<Character>           BettingSystemRaise        = new();
    public CustomEvent                      BornCard                  = new();
    public CustomEvent                      CardSystemBurnCard        = new();
    public CustomEvent                      CardSystemDrawCard        = new();
    public CustomEvent<BelongTo>            CardSystemDrawCardToOwner = new();

    // Card system
    public CustomEvent<int>       CardSystemSetDeck          = new();
    public CustomEvent<CardCell>  CharacterAddCardToHand     = new();
    public CustomEvent<int>       CharacterAddChips          = new();
    public CustomEvent            CharacterAfterNewTurnReset = new();
    public CustomEvent            CharacterBet               = new();
    public CustomEvent<Character> CharacterConnectEnemy      = new();
    public CustomEvent            CharacterFold              = new();
    public CustomEvent<int>       CharacterModifyChips       = new();

    // Character
    public CustomEvent                      CharacterNewTurnReset     = new();
    public CustomEvent                      CharacterResetForNewRound = new();
    public CustomEvent<List<DiceAttribute>> CharacterSetCurrentDice   = new();
    public CustomEvent                      CharacterUseDice          = new();
    public CustomEvent                      ChoseDealer               = new();
    public CustomEvent<DiceSkill>           DiceSkillEffect           = new();
    public CustomEvent<CharacterAttribute>  DiceTurn                  = new();

    // Dice system
    public CustomEvent DrawDice       = new();
    public CustomEvent DS_BackToWorld = new();

    // Data stream
    public CustomEvent DS_CurGameSaveDataReset = new();
    public CustomEvent EndTableInit            = new();
    public CustomEvent FlopCardDownOne         = new();

    // Object events
    public CustomEvent FlopCardOne        = new();
    public CustomEvent FlopCardUpOne      = new();
    public CustomEvent GameFlowEndRound   = new();
    public CustomEvent GameResume         = new();
    public CustomEvent GameStart          = new();
    public CustomEvent GetDiceToCharacter = new();

    // Game state / notifications
    public CustomEvent NpcDrawCard                 = new();
    public CustomEvent OnAnyCardPlayed             = new();
    public CustomEvent OnAnyCardPlayedEnd          = new();
    public CustomEvent OnCharacterSkillEffect      = new();
    public CustomEvent OnCharacterSkillEffectAfter = new();
    public CustomEvent OnDiceSkillEff              = new();

    public CustomEvent OnJokerCardPlayed    = new();
    public CustomEvent OnJokerCardPlayedEnd = new();
    public CustomEvent OnMagicCardPlayed    = new();
    public CustomEvent OnMagicCardPlayedEnd = new();
    public CustomEvent OnNoneCardPlayed     = new();
    public CustomEvent OnNoneCardPlayedEnd  = new();

    // Flow control
    public CustomEvent                      OnPhaseCompleted       = new();
    public CustomEvent                      OnPokerCardPlayed      = new();
    public CustomEvent                      OnPokerCardPlayedEnd   = new();
    public CustomEvent<JokerKind>           OnPublicJokerTriggered = new();
    public CustomEvent<SkillTriggerContext> OnSkillEffect          = new();
    public CustomEvent<SkillTriggerContext> OnSkillTrigger         = new();
    public CustomEvent                      OnTurnEnd              = new();
    public CustomEvent                      OnTurnStart            = new();
    public CustomEvent<CharacterAttribute>  PlaceBet               = new();
    public CustomEvent                      PlayerDrawCard         = new();

    // Betting system
    public CustomEvent RefreshCharacter    = new();
    public CustomEvent RestoreGameFromSave = new();

    // RuleModifier
    public CustomEvent RulesChanged = new();
    public CustomEvent SendCardUI   = new();

    //SkillSystem
    public CustomEvent SkillEff                = new();
    public CustomEvent SkillEffEnd             = new();
    public CustomEvent StartGameCardSystemInit = new();
    public CustomEvent StartGameDiceSystemInit = new();

    // Init / Game start
    public CustomEvent                      StartTableInit      = new();
    public CustomEvent                      TableAfterDealCheck = new();
    public CustomEvent<GameState>           TableCallCard       = new();
    public CustomEvent                      TableCallDice       = new();
    public CustomEvent                      TableFlipAllCard    = new();
    public CustomEvent<CardCell>            TableGetCard        = new();
    public CustomEvent<List<DiceAttribute>> TableGetUsedDice    = new();
    public CustomEvent                      TableNewGameInit    = new();
    public CustomEvent                      TableReTurn         = new();
    public CustomEvent<List<DiceAttribute>> TableSetAllDice     = new();

    // Table system
    public CustomEvent                     TableShow           = new();
    public CustomEvent<CharacterAttribute> TurnActionCompleted = new();
    public CustomEvent<TurnPhaseExternal>  TurnEnd             = new();

    //TurnFlow
    public CustomEvent<TurnPhaseExternal> TurnStart = new();

    public void Init()
    {
    }

    protected override void EventListener()
    {
    }
}
