public enum BuffType
{
    Positive,
    Negative,
    Neutral
}

public enum BuffEnum
{
    LuckyDraw,             //幸运抽卡：从牌堆中随机抽取一张牌，若为魔法牌，立即获得
    IncreaseChips,         //增加筹码：增加当前下注筹码的一部分（例如50 %）
    DoubleDiceLuck,        //加倍骰运：下次掷骰结果加1（确保不会超过最大值）
    FriendshipBonus,       //友谊加成：查看对方的一张暗牌
    StrongHandCombo,       //强力配牌：交换一张手牌与一张公共牌，获得更好的牌型
    MysteriousCardPower,   //神秘牌力：将自己的手牌中最差的一张替换为公共牌中的一张
    LuckyMoment,           //幸运时刻：在下一轮下注时，不受底注限制
    LoseChips,             //丧失筹码：失去部分筹码（例如20 %）
    SelfSabotage,          //自我削弱：必须弃掉一张手牌且不允许重新抽卡
    MissedOpportunity,     //错失机会：只能选择跟注不能加注
    LockedGame,            //牌局锁定：下一轮必须放弃手牌并弃牌
    LoseVision,            //丧失视野：无法查看下一张公共牌
    HandShuffle,           //手牌混乱：随机将两张手牌互换可能使牌型不利
    EmergencyDiscard,      //紧急弃牌：被迫丢掉最强的手牌给对手一个机会
    ExchangeHands,         //交换手牌：选择与对方交换一张手牌未知结果
    ChangeBettingStrategy, //改变下注策略：更改下注模式（从加注改为跟注或反之）
    TemporaryChaos,        //临时混乱：随机选择一张公共牌进行交换
    BalancedGambling,      //平衡赌博：当前回合的所有下注都与起始注相同
    ReversalOpportunity,   //逆转时机：选择一名玩家的下一次骰子事件被逆转（例如坏事件变成好事件）
    LuckBalance,           //运气平衡：双方重新评估一个骰子事件的结果避免直接的坏影响
    ComebackChance         //翻盘机会：在下一个阶段开始前查看一张对方的暗牌
}
