public enum CardType
{
    Poker,
    Magic,
    Joker,
    None,
}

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
    PreFlopBetting,
    DealFlop,
    FlopBetting,
    DealTurn,
    TurnBetting,
    DealRiver,
    RiverBetting,
    Showdown,
    EndRound,
    SomeOneAllIn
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
    Player,
    Npc,
    Boss
}

public enum AppScene
{
    Title,
    Start,
    CharacterSelect,
    Game
}

public enum PlayerAction
{
    Fold,  // 弃牌
    Call,  // 跟注（跟住）
    Raise, // 加注
    Check  // 过牌
}