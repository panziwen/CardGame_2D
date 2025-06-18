internal partial class SkillLibrary
{
    public class BaseSkill : Skill
    {
    }

    public class 幸运加持 : BaseSkill //增益类魔法卡	使本轮掷骰增加+1（最多至6）	幸运之神的恩赐，令你更容易获得好牌。
    {
    }

    public class 神圣庇护 : BaseSkill //增益类魔法卡	本轮不受负面魔法卡影响    神圣的力量包围了你，为你保驾护航。
    {
    }

    public class 心灵激励 : BaseSkill //增益类魔法卡	恢复10%失去的筹码     友善的鼓励，使你的斗志重燃，筹码回到你的手中。
    {
    }

    public class 奇迹之手 : BaseSkill //增益类魔法卡	抽一张额外手牌，选择是否保留 命运之手为你带来新的选择。
    {
    }

    public class 暗影潜行 : BaseSkill //增益类魔法卡	隐藏一张手牌，使对手无法看到 神秘的暗影遮掩了你的牌。
    {
    }

    public class 祝福之光 : BaseSkill //增益类魔法卡	坏事骰面转化为好事，持续一轮 神圣的祝福让一切不利之事转化为好运。
    {
    }

    public class 鼓舞人心 : BaseSkill //增益类魔法卡	全体玩家运气值+1（持续一轮）	激励队友，让他们获得更高的胜算。
    {
    }

    public class 千里眼 : BaseSkill //增益类魔法卡	查看任意一名对手的暗牌        开启了千里眼，知晓对手的所有秘密。
    {
    }

    public class 封锁思维 : BaseSkill //干扰类魔法卡	指定玩家跳过下一轮行动        干扰对方的思维，让他们无法做出决定。
    {
    }

    public class 迷雾幻象 : BaseSkill //干扰类魔法卡	指定玩家暗牌随机变换         迷雾迷住了对手的眼睛，他们失去了判断力。
    {
    }

    public class 诅咒之触 : BaseSkill //干扰类魔法卡	使指定玩家的下一次骰子结果必为坏事  黑暗魔力降临，令对手只能遭遇不幸。
    {
    }

    public class 死神的凝视 : BaseSkill //干扰类魔法卡	摧毁指定玩家手中的最大牌       死神的目光令最强的牌消失。
    {
    }

    public class 错位时空 : BaseSkill //干扰类魔法卡	令指定玩家回溯上一次下注       时空错位，打乱了对方的节奏。
    {
    }

    public class 沉默 : BaseSkill //干扰类魔法卡	指定玩家下一轮内无法使用魔法卡    神秘的沉默降临，封印了对方的力量。
    {
    }

    public class 恶梦降临 : BaseSkill //干扰类魔法卡	随机令一名玩家失去本轮掷骰机会    恶梦来临，打乱了对方的决策。
    {
    }

    public class 倒霉降临 : BaseSkill //干扰类魔法卡	本轮对指定玩家的好事事件全部变为坏事 黑暗的诅咒笼罩了他们的头顶。
    {
    }

    public class 命运转盘 : BaseSkill //变换类魔法卡	重新洗牌并随机重新分发手牌      命运的转盘旋转，一切归零。
    {
    }

    public class 瞬间交换 : BaseSkill //变换类魔法卡	交换两名玩家手牌           时间停滞，交换了两位玩家的命运。
    {
    }

    public class 翻盘时刻 : BaseSkill //变换类魔法卡	改变公共牌中一张为对自己有利的牌   翻盘时刻，命运终于站到了你这边。
    {
    }

    public class 时空裂缝 : BaseSkill //变换类魔法卡	回到上一个回合，撤销所有行动     时空裂缝开启，一切重置。
    {
    }

    public class 神秘转换 : BaseSkill //变换类魔法卡	所有玩家本轮骰子结果随机变化     神秘的力量扰乱了所有人的抉择。
    {
    }

    public class 转瞬即逝 : BaseSkill //变换类魔法卡	所有玩家弃掉手牌并重新发牌      一瞬之间，局势彻底改变。
    {
    }

    public class 手牌重铸 : BaseSkill //变换类魔法卡	自行弃掉全部手牌并重新摸取同数量手牌 洗去旧命运，开启新篇章。
    {
    }

    public class 镜像混乱 : BaseSkill //变换类魔法卡	所有玩家交换左手边玩家的一张暗牌   局势混乱，身份错位，无法预测。
    {
    }
}