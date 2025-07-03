public partial class SkillLibrary
{
    public class BaseDiceSkill : DiceSkill
    {
        protected override void DiceInit()
        {
            base.DiceInit();
        }

        protected override void DiceEffect()
        {
            base.DiceEffect();
        }

        protected override void DiceUnload()
        {
            base.DiceUnload();
        }
    }

    public class LuckyDraw : BaseDiceSkill //Positive	从牌堆中随机抽取一张牌，若为魔法牌，立即获得。
    {
    }

    public class IncreaseChips : BaseDiceSkill //Positive	增加当前下注筹码的一部分（例如50%）。
    {
    }

    public class DoubleDiceLuck : BaseDiceSkill //Positive	下次掷骰结果加1（确保不会超过最大值）。
    {
    }

    public class FriendshipBonus : BaseDiceSkill //Positive	查看对方的一张暗牌。
    {
    }

    public class StrongHandCombo : BaseDiceSkill //Positive	交换一张手牌与一张公共牌，获得更好的牌型。
    {
    }

    public class MysteriousCardPower : BaseDiceSkill //Positive	将自己的手牌中最差的一张替换为公共牌中的一张。
    {
    }

    public class LuckyMoment : BaseDiceSkill //Positive	在下一轮下注时，不受底注限制。
    {
    }

    public class LoseChips : BaseDiceSkill //Negative	失去部分筹码（例如20%）。
    {
    }

    public class SelfSabotage : BaseDiceSkill //Negative	必须弃掉一张手牌，且不允许重新抽卡。
    {
    }

    public class MissedOpportunity : BaseDiceSkill //Negative	只能选择跟注，不能加注。
    {
    }

    public class LockedGame : BaseDiceSkill //Negative	下一轮必须放弃手牌并弃牌。
    {
    }

    public class LoseVision : BaseDiceSkill //Negative	无法查看下一张公共牌。
    {
    }

    public class HandShuffle : BaseDiceSkill //Negative	随机将两张手牌互换，可能使牌型不利。
    {
    }

    public class EmergencyDiscard : BaseDiceSkill //Negative	被迫丢掉最强的手牌，给对手一个机会。
    {
    }

    public class ExchangeHands : BaseDiceSkill //Neutral	选择与对方交换一张手牌，未知结果。
    {
    }

    public class ChangeBettingStrategy : BaseDiceSkill //Neutral	更改下注模式（从加注改为跟注或反之）。
    {
    }

    public class TemporaryChaos : BaseDiceSkill //Neutral	随机选择一张公共牌进行交换。
    {
    }

    public class BalancedGambling : BaseDiceSkill //Neutral	当前回合的所有下注都与起始注相同。
    {
    }

    public class ReversalOpportunity : BaseDiceSkill //Neutral	选择一名玩家的下一次骰子事件被逆转（例如坏事件变成好事件）。
    {
    }

    public class LuckBalance : BaseDiceSkill //Neutral	双方重新评估一个骰子事件的结果，避免直接的坏影响。
    {
    }

    public class ComebackChance : BaseDiceSkill //Neutral	在下一个阶段开始前，查看一张对方的暗牌。
    {
    }
}