using NPOI.Util;

public enum Suits
{
    Spade, // 黑桃
    Heart, // 红心
    Diamond, // 方块
    Club, // 梅花
    None,
}

public enum DiceType
{
    D4,
    D6,
    D8,
    D10,
    D12,
    D20,
    D100,
}

public enum DiceValueType
{
    Number,
    Event,
    Mix,
}

public enum BelongTo
{
    Player,
    Npc,
    Public,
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
    HighCard,
}

public enum GameState
{
    NotStarted, // 游戏未开始
    PreFlop, // 发完玩家与对家手牌后，等待操作阶段
    Flop, // 翻前三张公共牌后，等待操作阶段
    Turn, // 翻第四张公共牌后，等待操作阶段
    River, // 翻第五张公共牌后，等待操作阶段
    Showdown, // 摊牌结算
    GameEnd // 本局游戏结束/等待开始下一局
}

public enum AIActionType
{
    Check,
    Call,
    Raise,
    Fold
}

public enum CharacterType
{
    Player,
    Npc,
    Boss,
}

public enum AppScene
{
    Title,
    Start,
    CharacterSelect,
    Game
}