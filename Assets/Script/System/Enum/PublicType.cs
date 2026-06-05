using System;

public enum CardType
{
    Poker,
    Magic,
    Joker,
    None
}

public enum JokerKind
{
    None,
    Small,
    Big
}

[Serializable]
public enum Suits
{
    Spade,   // 黑桃
    Heart,   // 红心
    Diamond, // 方块
    Club,    // 梅花
    None
}

public enum DiceRarity
{
    Common,
    Advanced,
    Rare
}

[Serializable]
public enum DiceType
{
    D4,
    D6,
    D8,
    D10,
    D12,
    D20,
    D100
}

public enum DiceValueType
{
    Number,
    Event,
    Mix
}

public enum BelongTo
{
    No,
    Player,
    Npc,
    Public
}

public enum CardPoints
{
    RoyalFlush,
    StraightFlush,
    FourOfAKind,
    FullHouse,
    Flush,
    Straight,
    ThreeOfAKind,
    TwoPair,
    Pair,
    HighCard
}

public enum GameState
{
    NotStarted,
    StartRound,
    DealHoleCards,
    PreFlopDice,
    PreFlopBetting,
    DealFlop,
    FlopBetting,
    DealTurn,
    TurnBetting,
    DealRiver,
    RiverBetting,
    Showdown,
    EndRound,
    SomeOneAllIn,
    BornCard
}

public enum ActionType
{
    None,
    Check,
    Call,
    Raise,
    Fold,
    AllIn
}

public enum CharacterType
{
    None,
    Player,
    Npc,
    Boss
}

public enum AILevel
{
    Junior,
    Intermediate,
    Senior,
    Boss
}

public enum AppScene
{
    Title,
    Start,
    CharacterSelect,
    World,
    Game,
    MetaUnlock
}

public enum RuleCategory
{
    Base,        // 基础规则
    Process,     // 流程规则
    Information, // 信息规则
    Dice,        // 骰子/随机性规则
    BuffDebuff   // 增益/惩罚规则
}

public enum RuleStability
{
    Stable1 = 1,
    Stable2 = 2,
    Stable3 = 3,
    Stable4 = 4,
    Stable5 = 5
}

public enum SceneInterfacePanel
{
    BettingPanel,
    BettingRaise,
    DicePanel,
    MagicJokerPanel,
    SettingsPanel
}

public enum TurnActorResult
{
    PlayerNext,
    NpcNext,
    PhaseEnd
}

public enum TurnPhaseExternal
{
    None,
    Betting,
    Dice
}

public enum Language
{
    Chinese,
    English
}

public enum TableTag
{
    Normal,
    Boss,
    DestinyFate,
    DestinyChaos,
    DestinyInsight,
    DestinyGreed
}
