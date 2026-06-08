using System.Collections.Generic;

public class EventCenter : BaseSystem
{
    // ═══════════════ AI ═══════════════
    public CustomEvent<Character> AIBet     = new();
    public CustomEvent<Character> AIUseDice = new();

    // ═══════════════ Betting ═══════════════
    // [冗余] 与 SkillTrigger(BeforeBettingAction) 功能重叠，后续可淘汰
    public CustomEvent<Character> BettingAllIn       = new();
    // [冗余] 与 SkillTrigger(BeforeBettingAction) 功能重叠，后续可淘汰
    public CustomEvent<Character> BettingCall        = new();
    // [冗余] 与 SkillTrigger(BeforeBettingAction) 功能重叠，后续可淘汰
    public CustomEvent<Character> BettingCheck       = new();
    // [冗余] 与 SkillTrigger(BeforeBettingAction) 功能重叠，后续可淘汰
    public CustomEvent<Character> BettingFold        = new();
    public CustomEvent            BettingNewGameInit = new();
    // [冗余] 与 SkillTrigger(BeforeBettingAction) 功能重叠，后续可淘汰
    public CustomEvent<Character> BettingRaise       = new();
    public CustomEvent<CharacterAttribute> BettingPlace              = new();
    public CustomEvent            BettingRefreshCharacter           = new();

    // ═══════════════ Card ═══════════════
    public CustomEvent            CardBurn             = new();
    public CustomEvent            CardDraw             = new();
    public CustomEvent<BelongTo>  CardDrawToOwner      = new();
    public CustomEvent            CardInit             = new();
    public CustomEvent<JokerKind> CardJokerTriggered   = new();
    public CustomEvent            CardPlayAny          = new();
    public CustomEvent            CardPlayAnyEnd       = new();
    public CustomEvent            CardPlayJoker        = new();
    public CustomEvent            CardPlayJokerEnd     = new();
    public CustomEvent            CardPlayMagic        = new();
    public CustomEvent            CardPlayMagicEnd     = new();
    public CustomEvent            CardPlayNone         = new();
    public CustomEvent            CardPlayNoneEnd      = new();
    public CustomEvent            CardPlayPoker        = new();
    public CustomEvent            CardPlayPokerEnd     = new();
    public CustomEvent            CardSendUI           = new();
    public CustomEvent<int>       CardSetDeck          = new();

    // ═══════════════ Character ═══════════════
    public CustomEvent<CardCell>  CharacterAddCardToHand     = new();
    public CustomEvent<int>       CharacterAddChips          = new();
    public CustomEvent            CharacterAfterNewTurnReset = new();
    public CustomEvent<Character> CharacterConnectEnemy      = new();
    public CustomEvent            CharacterFoldHand          = new();
    public CustomEvent<int>       CharacterModifyChips       = new();
    public CustomEvent            CharacterNewTurnReset      = new();
    public CustomEvent            CharacterPlaceBet          = new();
    public CustomEvent            CharacterResetForNewRound  = new();
    public CustomEvent<List<DiceAttribute>> CharacterSetCurrentDice = new();
    public CustomEvent            CharacterSkillEffect       = new();
    public CustomEvent            CharacterUseDice           = new();

    // ═══════════════ Dice ═══════════════
    public CustomEvent                      DiceAfterSkillEffect    = new();
    public CustomEvent                      DiceBeforeSkillEffect   = new();
    public CustomEvent                      DiceDraw                = new();
    public CustomEvent                      DiceGetToCharacter      = new();
    public CustomEvent                      DiceInit                = new();
    public CustomEvent<DiceSkill>           DiceSkillEffect         = new();
    public CustomEvent                      DiceSkillEffected       = new();
    public CustomEvent<CharacterAttribute>  DiceTurn                = new();

    // ═══════════════ Game ═══════════════
    public CustomEvent GameAllIn            = new();
    public CustomEvent GameBackToWorld      = new();
    public CustomEvent GameEndRound         = new();
    public CustomEvent GamePhaseCompleted   = new();
    public CustomEvent GameResume           = new();
    public CustomEvent GameRestoreFromSave  = new();
    public CustomEvent GameSaveDataReset    = new();
    public CustomEvent GameStart            = new();

    // ═══════════════ Rule ═══════════════
    public CustomEvent RuleChanged = new();

    // ═══════════════ Skill ═══════════════
    public CustomEvent<SkillTriggerContext> SkillEffect       = new();
    public CustomEvent<SkillTriggerContext> SkillEffectAfter  = new();
    public CustomEvent<SkillTriggerContext> SkillEffectBefore = new();
    public CustomEvent                     SkillEffectEnd     = new();
    public CustomEvent                     SkillEffectFired   = new();
    public CustomEvent<SkillTriggerContext> SkillTrigger      = new();

    // ═══════════════ Table ═══════════════
    public CustomEvent                     TableAfterDeal      = new();
    public CustomEvent<GameState>          TableCallCard       = new();
    public CustomEvent                     TableChoseDealer    = new();
    public CustomEvent                     TableEnd            = new();
    public CustomEvent                     TableFlipAllCard    = new();
    public CustomEvent                     TableFlopDownOne    = new();
    public CustomEvent                     TableFlopOne        = new();
    public CustomEvent                     TableFlopUpOne      = new();
    public CustomEvent<CardCell>           TableGetCard        = new();
    public CustomEvent<List<DiceAttribute>> TableGetUsedDice   = new();
    public CustomEvent                     TableInit           = new();
    public CustomEvent                     TableNewGame        = new();
    public CustomEvent                     TableReturn         = new();
    public CustomEvent<List<DiceAttribute>> TableSetAllDice    = new();
    public CustomEvent                     TableShow           = new();

    // ═══════════════ Turn ═══════════════
    public CustomEvent<CharacterAttribute>  TurnActionCompleted = new();
    public CustomEvent                      TurnBegin           = new();
    public CustomEvent<TurnPhaseExternal>   TurnEnd             = new();
    public CustomEvent                      TurnFinish          = new();
    public CustomEvent<TurnPhaseExternal>   TurnStart           = new();

    public void Init()
    {
    }

    protected override void EventListener()
    {
    }
}
