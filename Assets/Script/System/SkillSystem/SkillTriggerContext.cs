public enum SkillSourceType
{
    None,
    Passive,
    Card,
    MagicCard,
    Joker,
    Dice,
    Betting,
    System
}

public class SkillTriggerContext
{
    public TriggerTiming   Timing          { get; set; } = TriggerTiming.None;
    public SkillSourceType SourceType      { get; set; } = SkillSourceType.None;
    public Character       SourceCharacter { get; set; }
    public Character       TargetCharacter { get; set; }
    public CardCell        SourceCard      { get; set; }
    public PokerData       BurnedCard      { get; set; }
    public DiceSkill       DiceSkill       { get; set; }
    public JokerKind       JokerKind       { get; set; } = JokerKind.None;
    public ActionType      BettingAction   { get; set; } = ActionType.None;
    public GameState       GameState       { get; set; } = GameState.NotStarted;

    public static SkillTriggerContext Create(TriggerTiming timing, SkillSourceType sourceType = SkillSourceType.None,
                                             Character sourceCharacter = null)
    {
        var gameState = DataStream.I != null ? DataStream.I.CurrentState : GameState.NotStarted;
        return new SkillTriggerContext
        {
            Timing          = timing,
            SourceType      = sourceType,
            SourceCharacter = sourceCharacter,
            GameState       = gameState
        };
    }

    public SkillTriggerContext Clone()
    {
        return new SkillTriggerContext
        {
            Timing          = Timing,
            SourceType      = SourceType,
            SourceCharacter = SourceCharacter,
            TargetCharacter = TargetCharacter,
            SourceCard      = SourceCard,
            BurnedCard      = BurnedCard,
            DiceSkill       = DiceSkill,
            JokerKind       = JokerKind,
            BettingAction   = BettingAction,
            GameState       = GameState
        };
    }
}
