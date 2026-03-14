using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public partial class SkillLibrary
{
    public class BaseMagicCard : MagicCard
    {
        protected SkillTriggerContext LinkageContext => CurrentContext;

        protected BelongTo ResolveBelong(Character target)
        {
            if (target == null) return BelongTo.No;
            return target.IsPlayer ? BelongTo.Player : BelongTo.Npc;
        }

        protected void RedrawHand(Character target, int count)
        {
            if (target?.Attribute == null || count <= 0) return;
            target.Attribute.ClearHandCards();
            var belong = ResolveBelong(target);
            for (var i = 0; i < count; i++)
                GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(belong);
        }

        protected bool ReplaceRandomHandCard(Character target)
        {
            if (target?.Attribute == null) return false;
            var cards = target.Attribute.HandCards;
            if (cards == null || cards.Count == 0) return false;

            var oldCard = cards[Random.Range(0, cards.Count)];
            if (oldCard == null) return false;

            target.Attribute.RemoveCardFromHand(oldCard);
            GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(ResolveBelong(target));
            return true;
        }

        protected bool ReplaceWeakestHandCard(Character target)
        {
            if (target?.Attribute == null) return false;
            var cards = target.Attribute.HandCards;
            if (cards == null || cards.Count == 0) return false;

            var weak = cards.OrderBy(c => c.NumberInt).FirstOrDefault();
            if (weak == null) return false;
            target.Attribute.RemoveCardFromHand(weak);
            GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(ResolveBelong(target));
            return true;
        }

        protected bool HasConsumedTag(LinkageTagType tag)
        {
            if (tag == LinkageTagType.None) return false;
            return LinkageContext != null && LinkageContext.ConsumedLinkageTag == tag;
        }

        protected bool TrySpendMagicMomentum(int cost, string reason = "")
        {
            if (cost             <= 0) return true;
            if (Owner?.Attribute == null) return false;

            if (!Owner.Attribute.TrySpendMomentum(cost, $"Magic:{SkillName}/{reason}"))
            {
                AppendLinkageNote($"Need {cost} Momentum");
                return false;
            }

            if (LinkageContext != null)
            {
                LinkageContext.LinkageTriggered =  true;
                LinkageContext.MomentumDelta    -= cost;
            }

            return true;
        }

        protected bool TryGainMagicMomentum(int amount, string reason = "")
        {
            if (amount           <= 0) return false;
            if (Owner?.Attribute == null) return false;
            if (!Owner.Attribute.TryGainMomentum(amount, $"Magic:{SkillName}/{reason}", true))
                return false;

            if (LinkageContext != null)
            {
                LinkageContext.LinkageTriggered =  true;
                LinkageContext.MomentumDelta    += amount;
            }

            return true;
        }

        protected bool TryProduceTag(LinkageTagType tag)
        {
            if (tag              == LinkageTagType.None) return false;
            if (Owner?.Attribute == null) return false;
            if (!Owner.Attribute.TryAddLinkageTag(tag)) return false;

            if (LinkageContext != null)
            {
                LinkageContext.LinkageTriggered = true;
                if (LinkageContext.ProducedLinkageTag == LinkageTagType.None)
                    LinkageContext.ProducedLinkageTag = tag;
                else if (LinkageContext.ProducedLinkageTag != tag)
                    AppendLinkageNote($"extraTag:{tag}");
            }

            return true;
        }

        protected void AppendLinkageNote(string note)
        {
            if (string.IsNullOrWhiteSpace(note) || LinkageContext == null) return;
            if (string.IsNullOrWhiteSpace(LinkageContext.LinkageNote))
            {
                LinkageContext.LinkageNote = note.Trim();
                return;
            }

            LinkageContext.LinkageNote += $" | {note.Trim()}";
        }
    }

    public class LuckyBlessing : BaseMagicCard // 幸运加持 幸运加持 增益类魔法卡	使本轮掷骰增加+1（最多至6）	幸运之神的恩赐，令你更容易获得好牌。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "LuckyBlessing")) return;

            var boostedByInsight = HasConsumedTag(LinkageTagType.Insight);
            Owner.Attribute.LuckBonus += boostedByInsight ? 2 : 1;
            if (boostedByInsight)
            {
                Owner.Attribute.NextDiceBonus += 1;
                AppendLinkageNote("Insight boost: +1 next dice.");
            }

            TryProduceTag(LinkageTagType.Guard);
            Debug.Log($"{Owner.CharacterName} 使用幸运加持，LuckBonus: {Owner.Attribute.LuckBonus}");
        }
    }

    public class DivineProtection : BaseMagicCard // 神圣庇护 增益类魔法卡	本轮不受负面魔法卡影响    神圣的力量包围了你，为你保驾护航。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "DivineProtection")) return;

            Owner.Attribute.IsImmuneToNegativeMagic = true;
            if (HasConsumedTag(LinkageTagType.Guard))
            {
                Owner.Attribute.ConvertBadToGood = true;
                AppendLinkageNote("Guard boost: bad dice convert to good.");
            }

            TryProduceTag(LinkageTagType.Guard);
            Debug.Log($"{Owner.CharacterName} 使用神圣庇护，获得负面魔法免疫");
        }
    }

    public class MentalInspiration : BaseMagicCard // 心灵激励 增益类魔法卡	恢复10%失去的筹码     友善的鼓励，使你的斗志重燃，筹码回到你的手中。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                var initialChips = Owner.Attribute.Data.f_Chips;
                var currentChips = Owner.Attribute.Chips;
                var lostChips    = Math.Max(0, initialChips - currentChips);
                var recovery     = (int)(lostChips * 0.1f);
                if (recovery > 0)
                {
                    Owner.Attribute.Event.CharacterAddChips.Invoke(recovery);
                    Debug.Log($"{Owner.CharacterName} 使用心灵激励，恢复了 {recovery} 筹码");
                }
            }
        }
    }

    public class HandOfMiracle : BaseMagicCard // 奇迹之手 增益类魔法卡	抽一张额外手牌，选择是否保留 命运之手为你带来新的选择。
    {
        protected override void OnEffect()
        {
            if (Owner == null) return;
            var belong = Owner.IsPlayer ? BelongTo.Player : BelongTo.Npc;
            GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(belong);
            Debug.Log($"{Owner.CharacterName} 使用奇迹之手，额外抽取一张牌");
        }
    }

    public class ShadowStealth : BaseMagicCard // 暗影潜行 增益类魔法卡	隐藏一张手牌，使对手无法看到 神秘的暗影遮掩了你的牌。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            Owner.Attribute.IsImmuneToNegativeMagic = true;
            if (Owner.Enemy?.Attribute != null)
                Owner.Enemy.Attribute.ApplyLoseVision();
            Debug.Log($"{Owner.CharacterName} 使用暗影潜行：本轮负面免疫并干扰对手视野");
        }
    }

    public class LightOfBlessing : BaseMagicCard // 祝福之光 增益类魔法卡	坏事骰面转化为好事，持续一轮 神圣的祝福让一切不利之事转化为好运。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ConvertBadToGood = true;
                Debug.Log($"{Owner.CharacterName} 使用祝福之光，坏事骰面将转化为好事");
            }
        }
    }

    public class InspirationalBoost : BaseMagicCard // 鼓舞人心 增益类魔法卡	全体玩家运气值+1（持续一轮）	激励队友，让他们获得更高的胜算。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute        != null) Owner.Attribute.LuckBonus       += 1;
            if (Owner?.Enemy?.Attribute != null) Owner.Enemy.Attribute.LuckBonus += 1;
            Debug.Log("全体玩家运气值+1");
        }
    }

    public class Clairvoyance : BaseMagicCard // 千里眼 增益类魔法卡	查看任意一名对手的暗牌        开启了千里眼，知晓对手的所有秘密。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "Clairvoyance")) return;

            var cards = Owner.Enemy.Attribute.HandCards;
            if (cards == null || cards.Count == 0) return;

            var boostedByInsight = HasConsumedTag(LinkageTagType.Insight);
            var peeked = boostedByInsight
                             ? cards.OrderByDescending(c => c.NumberInt).FirstOrDefault()
                             : cards[Random.Range(0, cards.Count)];
            if (peeked == null) return;

            Owner.Attribute.NextDiceBonus += 1;
            if (peeked.NumberInt >= 10) Owner.Attribute.LuckBonus += 1;
            if (boostedByInsight && TryGainMagicMomentum(1, "ClairvoyanceInsight"))
                AppendLinkageNote("Insight boost: +1 Momentum.");

            TryProduceTag(LinkageTagType.Insight);
            Debug.Log($"{Owner.CharacterName} 使用千里眼，窥视到 {peeked.Suit}-{peeked.NumberInt} 并获得洞察加成");
        }
    }

    public class MindLock : BaseMagicCard // 封锁思维 干扰类魔法卡	指定玩家跳过下一轮行动        干扰对方的思维，让他们无法做出决定。
    {
        protected override void OnEffect()
        {
            if (!TrySpendMagicMomentum(2, "MindLock")) return;
            if (Owner?.Enemy?.Attribute != null)
            {
                if (Owner.Enemy.Attribute.IsImmuneToNegativeMagic) return;
                Owner.Enemy.Attribute.ApplySkipNextTurn();
                if (HasConsumedTag(LinkageTagType.Pressure))
                {
                    Owner.Enemy.Attribute.ApplySilenceNextRound();
                    AppendLinkageNote("Pressure boost: also silence next round.");
                }

                TryProduceTag(LinkageTagType.Pressure);
                Debug.Log($"{Owner.Enemy.CharacterName} 将在下一个行动回合被封锁思维影响");
            }
        }
    }

    public class MistIllusion : BaseMagicCard // 迷雾幻象 干扰类魔法卡	指定玩家暗牌随机变换         迷雾迷住了对手的眼睛，他们失去了判断力。
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                if (Owner.Enemy.Attribute.IsImmuneToNegativeMagic) return;
                var count = Owner.Enemy.Attribute.HandCards.Count;
                RedrawHand(Owner.Enemy, count);
                Debug.Log($"{Owner.Enemy.CharacterName} 的手牌被迷雾幻象重置");
            }
        }
    }

    public class CursedTouch : BaseMagicCard // 诅咒之触 干扰类魔法卡	使指定玩家的下一次骰子结果必为坏事  黑暗魔力降临，令对手只能遭遇不幸。
    {
        protected override void OnEffect()
        {
            if (!TrySpendMagicMomentum(1, "CursedTouch")) return;
            if (Owner?.Enemy?.Attribute != null)
            {
                if (Owner.Enemy.Attribute.IsImmuneToNegativeMagic) return;
                Owner.Enemy.Attribute.ApplyForceNextDiceBad();
                if (HasConsumedTag(LinkageTagType.Chaos))
                {
                    Owner.Enemy.Attribute.AllDiceBadThisRound = true;
                    Owner.Enemy.Attribute.ConvertBadToGood    = false;
                    AppendLinkageNote("Chaos boost: all dice bad this round.");
                }

                TryProduceTag(LinkageTagType.Chaos);
                Debug.Log($"{Owner.Enemy.CharacterName} 被施加诅咒之触");
            }
        }
    }

    public class DeathsGaze : BaseMagicCard // 死神的凝视 干扰类魔法卡	摧毁指定玩家手中的最大牌       死神的目光令最强的牌消失。
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                if (Owner.Enemy.Attribute.IsImmuneToNegativeMagic) return;
                var cards = Owner.Enemy.Attribute.HandCards;
                if (cards.Count > 0)
                {
                    var maxCard = cards.OrderByDescending(c => c.NumberInt).First();
                    Owner.Enemy.Attribute.RemoveCardFromHand(maxCard);
                    Debug.Log($"{Owner.Enemy.CharacterName} 的最大牌 {maxCard.NumberInt} 被死神的凝视摧毁");
                }
            }
        }
    }

    public class SpatialDisplacement : BaseMagicCard // 错位时空 干扰类魔法卡	令指定玩家回溯上一次下注       时空错位，打乱了对方的节奏。
    {
        protected override void OnEffect()
        {
            if (!TrySpendMagicMomentum(2, "SpatialDisplacement")) return;
            if (Owner?.Enemy?.Attribute != null)
            {
                if (Owner.Enemy.Attribute.IsImmuneToNegativeMagic) return;
                var refund = Owner.Enemy.LastBetAmount;
                if (refund > 0)
                {
                    var rollbackByBet = Math.Min(refund, Owner.Enemy.Attribute.CurrentBet);
                    var rollbackByPot = DataStream.I.CurGameSaveData.MainPot;
                    var actualRefund  = Math.Min(rollbackByBet, rollbackByPot);
                    if (actualRefund <= 0) return;
                    Owner.Enemy.Attribute.RollbackBet(actualRefund);
                    DataStream.I.CurGameSaveData.RemoveFromPot(actualRefund);
                    if (HasConsumedTag(LinkageTagType.Pressure))
                    {
                        var remainPot     = DataStream.I.CurGameSaveData.MainPot;
                        var bonusTry      = Mathf.Max(1, actualRefund / 2);
                        var bonusRollback = Math.Min(Math.Min(bonusTry, remainPot), Owner.Enemy.Attribute.CurrentBet);
                        if (bonusRollback > 0)
                        {
                            Owner.Enemy.Attribute.RollbackBet(bonusRollback);
                            DataStream.I.CurGameSaveData.RemoveFromPot(bonusRollback);
                            actualRefund += bonusRollback;
                            AppendLinkageNote($"Pressure boost: extra rollback {bonusRollback}.");
                        }
                    }

                    if (HasConsumedTag(LinkageTagType.Guard) && TryGainMagicMomentum(1, "SpatialDisplacementGuard"))
                        AppendLinkageNote("Guard boost: +1 Momentum.");

                    TryProduceTag(LinkageTagType.Guard);
                    Debug.Log($"{Owner.Enemy.CharacterName} 回溯了上一次下注 {actualRefund}");
                }
            }
        }
    }

    public class Silence : BaseMagicCard // 沉默 干扰类魔法卡	指定玩家下一轮内无法使用魔法卡    神秘的沉默降临，封印了对方的力量。
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                if (Owner.Enemy.Attribute.IsImmuneToNegativeMagic) return;
                Owner.Enemy.Attribute.ApplySilenceNextRound();
                Debug.Log($"{Owner.Enemy.CharacterName} 将在下一回合被沉默");
            }
        }
    }

    public class NightmareDescends : BaseMagicCard // 恶梦降临 干扰类魔法卡	随机令一名玩家失去本轮掷骰机会    恶梦来临，打乱了对方的决策。
    {
        protected override void OnEffect()
        {
            var target = Random.value > 0.5f ? Owner : Owner?.Enemy;
            if (target != null && target.Attribute != null)
            {
                if (target.Attribute.IsImmuneToNegativeMagic && target != Owner) return;
                target.Attribute.HasUsedDice = true; // 标记为已使用，即失去机会
                Debug.Log($"{target.CharacterName} 失去了本轮掷骰机会");
            }
        }
    }

    public class MisfortuneStrikes : BaseMagicCard // 倒霉降临 干扰类魔法卡	本轮对指定玩家的好事事件全部变为坏事 黑暗的诅咒笼罩了他们的头顶。
    {
        protected override void OnEffect()
        {
            if (!TrySpendMagicMomentum(2, "MisfortuneStrikes")) return;
            if (Owner?.Enemy?.Attribute != null)
            {
                if (Owner.Enemy.Attribute.IsImmuneToNegativeMagic) return;
                Owner.Enemy.Attribute.AllDiceBadThisRound = true;
                Owner.Enemy.Attribute.ConvertBadToGood    = false;
                if (HasConsumedTag(LinkageTagType.Chaos) && TryGainMagicMomentum(1, "MisfortuneChaos"))
                    AppendLinkageNote("Chaos boost: +1 Momentum.");

                TryProduceTag(LinkageTagType.Pressure);
                Debug.Log($"{Owner.Enemy.CharacterName} 触发倒霉降临，本轮掷骰将偏向坏事");
            }
        }
    }

    public class WheelOfFate : BaseMagicCard // 命运转盘 变换类魔法卡	重新洗牌并随机重新分发手牌      命运的转盘旋转，一切归零。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            var selfCount  = Owner.Attribute.HandCards.Count;
            var enemyCount = Owner.Enemy.Attribute.HandCards.Count;
            RedrawHand(Owner,       selfCount);
            RedrawHand(Owner.Enemy, enemyCount);
            Debug.Log("命运转盘：双方手牌已重分发");
        }
    }

    public class InstantSwap : BaseMagicCard // 瞬间交换 变换类魔法卡	交换两名玩家手牌           时间停滞，交换了两位玩家的命运。
    {
        protected override void OnEffect()
        {
            if (Owner != null && Owner.Enemy != null)
            {
                var myCards    = new List<CardAttribute>(Owner.Attribute.HandCards);
                var enemyCards = new List<CardAttribute>(Owner.Enemy.Attribute.HandCards);

                Owner.Attribute.HandCards.Clear();
                Owner.Attribute.HandCards.AddRange(enemyCards);

                Owner.Enemy.Attribute.HandCards.Clear();
                Owner.Enemy.Attribute.HandCards.AddRange(myCards);
                Owner.Attribute.SyncHandStateFromCards();
                Owner.Enemy.Attribute.SyncHandStateFromCards();

                Debug.Log("瞬间交换：交换了双方手牌");
            }
        }
    }

    public class ComebackMoment : BaseMagicCard // 翻盘时刻 变换类魔法卡	改变公共牌中一张为对自己有利的牌   翻盘时刻，命运终于站到了你这边。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "ComebackMoment")) return;

            var changed  = ReplaceWeakestHandCard(Owner);
            var isBehind = Owner.Enemy != null && Owner.Attribute.Chips < Owner.Enemy.Attribute.Chips;
            if (isBehind)
                Owner.Attribute.LuckBonus += 1;

            if (isBehind && HasConsumedTag(LinkageTagType.Guard))
            {
                var initialChips = Owner.Attribute.Data != null ? Owner.Attribute.Data.f_Chips : Owner.Attribute.Chips;
                var lostChips    = Mathf.Max(0, initialChips - Owner.Attribute.Chips);
                var recovery     = Mathf.Max(0, Mathf.RoundToInt(lostChips * 0.05f));
                if (recovery > 0)
                {
                    Owner.Attribute.Event.CharacterAddChips.Invoke(recovery);
                    AppendLinkageNote($"Guard boost: recover {recovery} chips.");
                }
            }

            TryProduceTag(LinkageTagType.Insight);
            Debug.Log($"{Owner.CharacterName} 使用翻盘时刻：重铸弱牌({changed})并提升翻盘概率");
        }
    }

    public class RiftinTimeAndSpace : BaseMagicCard // 时空裂缝 变换类魔法卡	回到上一个回合，撤销所有行动     时空裂缝开启，一切重置。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            var pot = DataStream.I?.CurGameSaveData?.MainPot ?? 0;
            if (pot <= 0) return;

            var selfRollback = Owner.Attribute.RollbackBet(Math.Min(Owner.Attribute.LastBetAmount, pot));
            pot -= selfRollback;
            var enemyRollback = Owner.Enemy.Attribute.RollbackBet(Math.Min(Owner.Enemy.Attribute.LastBetAmount, pot));
            var totalRollback = selfRollback + enemyRollback;
            if (totalRollback > 0)
                DataStream.I.CurGameSaveData.RemoveFromPot(totalRollback);

            Debug.Log($"{Owner.CharacterName} 触发时空裂缝，回溯下注 {totalRollback}");
        }
    }

    public class MysteriousShift : BaseMagicCard // 神秘转换 变换类魔法卡	所有玩家本轮骰子结果随机变化     神秘的力量扰乱了所有人的抉择。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            ApplyRandomDiceShift(Owner.Attribute);
            ApplyRandomDiceShift(Owner.Enemy.Attribute);
            Debug.Log("神秘转换：双方下一次骰子状态已被扰动");
        }

        private static void ApplyRandomDiceShift(CharacterAttribute target)
        {
            if (target == null) return;
            if (Random.value < 0.5f)
                target.NextDiceBonus += 1;
            else
                target.ApplyForceNextDiceBad();
        }
    }

    public class FleetingMoment : BaseMagicCard // 转瞬即逝 变换类魔法卡	所有玩家弃掉手牌并重新发牌      一瞬之间，局势彻底改变。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;

            Owner.Attribute.ClearHandCards();
            Owner.Enemy.Attribute.ClearHandCards();

            for (var i = 0; i < 2; i++)
            {
                GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(Owner.IsPlayer ? BelongTo.Player : BelongTo.Npc);
                GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(Owner.Enemy.IsPlayer
                                                                       ? BelongTo.Player
                                                                       : BelongTo.Npc);
            }

            Debug.Log("转瞬即逝：双方弃牌并各自重发两张手牌");
        }
    }

    public class HandReforging : BaseMagicCard // 手牌重铸 变换类魔法卡	自行弃掉全部手牌并重新摸取同数量手牌 洗去旧命运，开启新篇章。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                var count = Owner.Attribute.HandCards.Count;
                Owner.Attribute.ClearHandCards();
                for (var i = 0; i < count; i++)
                    GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(Owner.IsPlayer ? BelongTo.Player : BelongTo.Npc);
                Debug.Log($"{Owner.CharacterName} 手牌重铸，重新摸取了 {count} 张牌");
            }
        }
    }

    public class MirrorChaos : BaseMagicCard // 镜像混乱 变换类魔法卡	所有玩家交换左手边玩家的一张暗牌   局势混乱，身份错位，无法预测。
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            var changedSelf  = ReplaceRandomHandCard(Owner);
            var changedEnemy = ReplaceRandomHandCard(Owner.Enemy);
            Debug.Log($"镜像混乱：双方各重铸一张手牌 ({changedSelf}/{changedEnemy})");
        }
    }

    public class AetherShield : BaseMagicCard // 以太护盾 增益类魔法卡	本轮坏事转好事，并强化下一次骰子
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "AetherShield")) return;

            Owner.Attribute.ConvertBadToGood = true;
            Owner.Attribute.LuckBonus += 1;

            if (HasConsumedTag(LinkageTagType.Guard))
            {
                Owner.Attribute.NextDiceBonus += 1;
                AppendLinkageNote("Guard boost: +1 next dice.");
            }

            TryProduceTag(LinkageTagType.Guard);
            Debug.Log($"{Owner.CharacterName} 使用以太护盾，坏事转好事并强化下次骰子");
        }
    }

    public class OracleSeal : BaseMagicCard // OracleSeal Buff magic: stabilize and reveal tempo.
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "OracleSeal")) return;

            var cleared = Owner.Attribute.ConsumeLoseVision();
            Owner.Attribute.NextDiceBonus += 1;
            if (cleared)
            {
                Owner.Attribute.LuckBonus += 1;
                AppendLinkageNote("OracleSeal: cleared vision loss.");
            }

            if (HasConsumedTag(LinkageTagType.Insight))
            {
                Owner.Attribute.NextDiceBonus += 1;
                AppendLinkageNote("Insight boost: +1 next dice.");
            }

            TryProduceTag(LinkageTagType.Insight);
            Debug.Log($"{Owner.CharacterName} 使用 OracleSeal，稳定视野并强化骰子");
        }
    }

    public class MomentumSiphon : BaseMagicCard // 动量虹吸 变换类魔法卡	抽取对手动量并制造洞察
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "MomentumSiphon")) return;

            var enemy = Owner.Enemy.Attribute;
            var stolen = enemy.Momentum > 0 && enemy.TrySpendMomentum(1, "MomentumSiphon");
            if (stolen)
            {
                if (TryGainMagicMomentum(1, "MomentumSiphon"))
                    AppendLinkageNote("Siphon: +1 Momentum.");
            }
            else
            {
                AppendLinkageNote("Siphon: enemy has no momentum.");
            }

            if (HasConsumedTag(LinkageTagType.Insight))
            {
                enemy.ApplyLoseVision();
                AppendLinkageNote("Insight boost: enemy loses vision.");
            }

            TryProduceTag(LinkageTagType.Insight);
            Debug.Log($"{Owner.CharacterName} 使用动量虹吸，抽取对手动量");
        }
    }

    public class FortuneVeil : BaseMagicCard // 命运帷幕 增益类魔法卡	根据局势提供护盾或好运
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "FortuneVeil")) return;

            var enemy  = Owner.Enemy?.Attribute;
            var behind = enemy != null && Owner.Attribute.Chips < enemy.Chips;
            if (behind)
            {
                Owner.Attribute.NextDiceBonus += 1;
                if (TryGainMagicMomentum(1, "FortuneVeilBehind"))
                    AppendLinkageNote("Behind: +1 Momentum.");
                TryProduceTag(LinkageTagType.Guard);
            }
            else
            {
                Owner.Attribute.ConvertBadToGood = true;
                Owner.Attribute.LuckBonus += 1;
                TryProduceTag(LinkageTagType.Insight);
            }

            if (HasConsumedTag(LinkageTagType.Guard))
            {
                Owner.Attribute.LuckBonus += 1;
                AppendLinkageNote("Guard boost: +1 Luck.");
            }
            else if (HasConsumedTag(LinkageTagType.Insight))
            {
                Owner.Attribute.NextDiceBonus += 1;
                AppendLinkageNote("Insight boost: +1 next dice.");
            }

            Debug.Log($"{Owner.CharacterName} 使用命运帷幕，调整节奏并强化骰子");
        }
    }

    public class TemporalEdge : BaseMagicCard // 时隙刃 变换类魔法卡	回溯敌方部分下注并获得压力增益
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            if (!TrySpendMagicMomentum(2, "TemporalEdge")) return;

            var pot = DataStream.I?.CurGameSaveData?.MainPot ?? 0;
            if (pot > 0 && Owner.Enemy.LastBetAmount > 0)
            {
                var rollbackTry = Mathf.Max(1, Owner.Enemy.LastBetAmount / 2);
                var actualRollback = Mathf.Min(rollbackTry, pot);
                if (actualRollback > 0)
                {
                    Owner.Enemy.Attribute.RollbackBet(actualRollback);
                    DataStream.I.CurGameSaveData.RemoveFromPot(actualRollback);
                }
            }

            if (HasConsumedTag(LinkageTagType.Pressure) && TryGainMagicMomentum(1, "TemporalEdgePressure"))
                AppendLinkageNote("Pressure boost: +1 Momentum.");

            TryProduceTag(LinkageTagType.Pressure);
            Debug.Log($"{Owner.CharacterName} 使用时隙刃，回溯敌方下注并制造压力");
        }
    }

    public class FateTether : BaseMagicCard // 命运牵引 变换类魔法卡	落后时积势，领先时干扰对手
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(2, "FateTether")) return;

            var enemy  = Owner.Enemy?.Attribute;
            var behind = enemy != null && Owner.Attribute.Chips < enemy.Chips;
            if (behind)
            {
                Owner.Attribute.NextDiceBonus += 1;
                if (TryGainMagicMomentum(1, "FateTetherBehind"))
                    AppendLinkageNote("Behind: +1 Momentum.");
                TryProduceTag(LinkageTagType.Guard);
            }
            else
            {
                if (enemy != null) enemy.ApplyLoseVision();
                TryProduceTag(LinkageTagType.Pressure);
                if (HasConsumedTag(LinkageTagType.Pressure) && TryGainMagicMomentum(1, "FateTetherPressure"))
                    AppendLinkageNote("Pressure boost: +1 Momentum.");
            }

            Debug.Log($"{Owner.CharacterName} 使用命运牵引，牵制对手并调整节奏");
        }
    }

    public class ChaosLoop : BaseMagicCard // ChaosLoop Transform magic: reroll both hands for tempo swings.
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            if (!TrySpendMagicMomentum(2, "ChaosLoop")) return;

            var selfChanged  = ReplaceRandomHandCard(Owner);
            var enemyChanged = ReplaceRandomHandCard(Owner.Enemy);

            if (HasConsumedTag(LinkageTagType.Chaos) && TryGainMagicMomentum(1, "ChaosLoopChaos"))
                AppendLinkageNote("Chaos boost: +1 Momentum.");

            TryProduceTag(LinkageTagType.Chaos);
            Debug.Log($"{Owner.CharacterName} 使用 ChaosLoop，重铸双方手牌 ({selfChanged}/{enemyChanged})");
        }
    }

    public class InsightBargain : BaseMagicCard // InsightBargain 魔法卡：落后时聚势，领先时遮断对手视野
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "InsightBargain")) return;

            var enemy  = Owner.Enemy?.Attribute;
            var behind = enemy != null && Owner.Attribute.Chips < enemy.Chips;
            if (behind)
            {
                if (TryGainMagicMomentum(1, "InsightBargainBehind"))
                    AppendLinkageNote("Behind: +1 Momentum.");
                Owner.Attribute.NextDiceBonus += 1;
            }
            else if (enemy != null)
            {
                if (!enemy.IsImmuneToNegativeMagic)
                {
                    enemy.ApplyLoseVision();
                    AppendLinkageNote("Ahead: enemy loses vision.");
                }
                else
                {
                    Owner.Attribute.LuckBonus += 1;
                    AppendLinkageNote("Enemy immune: +1 Luck.");
                }
            }

            TryProduceTag(LinkageTagType.Insight);
            Debug.Log($"{Owner.CharacterName} 使用 InsightBargain，调整视野与节奏");
        }
    }

    public class PressureExchange : BaseMagicCard // PressureExchange 魔法卡：交换压力节奏
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "PressureExchange")) return;

            var enemy = Owner.Enemy?.Attribute;
            if (enemy != null && enemy.HasLinkageTag(LinkageTagType.Pressure) &&
                enemy.TryConsumeLinkageTag(LinkageTagType.Pressure))
            {
                if (TryGainMagicMomentum(1, "PressureExchangeDrain"))
                    AppendLinkageNote("Drain: +1 Momentum.");
            }
            else if (enemy != null && !enemy.IsImmuneToNegativeMagic)
            {
                enemy.TryAddLinkageTag(LinkageTagType.Pressure);
                AppendLinkageNote("Applied enemy pressure.");
            }

            if (HasConsumedTag(LinkageTagType.Guard))
            {
                Owner.Attribute.NextDiceBonus += 1;
                AppendLinkageNote("Guard boost: +1 next dice.");
            }

            TryProduceTag(LinkageTagType.Pressure);
            Debug.Log($"{Owner.CharacterName} 使用 PressureExchange，交换压力节奏");
        }
    }

    public class GuardedRefill : BaseMagicCard // GuardedRefill 魔法卡：重铸弱牌并强化防守
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "GuardedRefill")) return;

            var changed = ReplaceWeakestHandCard(Owner);
            if (changed && HasConsumedTag(LinkageTagType.Guard))
            {
                GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(ResolveBelong(Owner));
                AppendLinkageNote("Guard boost: extra draw.");
            }

            TryProduceTag(LinkageTagType.Guard);
            Debug.Log($"{Owner.CharacterName} 使用 GuardedRefill，重铸弱牌并补强防守");
        }
    }

    public class DominionShift : BaseMagicCard // DominionShift 魔法卡：锁定对手节奏
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(2, "DominionShift")) return;

            var enemy = Owner.Enemy?.Attribute;
            if (enemy != null && !enemy.IsImmuneToNegativeMagic)
            {
                enemy.OnlyCall = true;
                enemy.ApplyLoseVision();
                AppendLinkageNote("Enemy locked to call.");
            }

            if (HasConsumedTag(LinkageTagType.Pressure) && TryGainMagicMomentum(1, "DominionShiftPressure"))
                AppendLinkageNote("Pressure boost: +1 Momentum.");

            TryProduceTag(LinkageTagType.Pressure);
            Debug.Log($"{Owner.CharacterName} 使用 DominionShift，压制对手决策");
        }
    }

    public class DreadReprisal : BaseMagicCard // DreadReprisal 魔法卡：落后补偿/领先压迫
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            if (!TrySpendMagicMomentum(2, "DreadReprisal")) return;

            var enemy  = Owner.Enemy.Attribute;
            var behind = Owner.Attribute.Chips < enemy.Chips;
            var bigBlind = Mathf.Max(20, DataStream.I?.CurGameSaveData?.BigBlind ?? 20);
            if (behind)
            {
                var gap   = Mathf.Max(0, enemy.Chips - Owner.Attribute.Chips);
                var bonus = Mathf.Max(bigBlind, Mathf.RoundToInt(gap * 0.08f));
                Owner.Attribute.Event.CharacterModifyChips.Invoke(bonus);
                Owner.Attribute.NextDiceBonus += 1;
                TryProduceTag(LinkageTagType.Guard);
                AppendLinkageNote($"Behind: chip bonus {bonus}.");
            }
            else
            {
                var tax = Mathf.Max(bigBlind, Mathf.RoundToInt(enemy.Chips * 0.05f));
                enemy.Event.CharacterModifyChips.Invoke(-tax);
                TryProduceTag(LinkageTagType.Pressure);
                AppendLinkageNote($"Ahead: enemy tax {tax}.");
            }

            if (HasConsumedTag(LinkageTagType.Chaos) && TryGainMagicMomentum(1, "DreadReprisalChaos"))
                AppendLinkageNote("Chaos boost: +1 Momentum.");

            Debug.Log($"{Owner.CharacterName} 使用 DreadReprisal，调整筹码压迫");
        }
    }

    public class ChaosDividend : BaseMagicCard // ChaosDividend 魔法卡：混沌压制与回利
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            if (!TrySpendMagicMomentum(2, "ChaosDividend")) return;

            var enemy = Owner.Enemy.Attribute;
            if (!enemy.IsImmuneToNegativeMagic)
            {
                enemy.AllDiceBadThisRound = true;
                enemy.ApplyForceNextDiceBad();
                AppendLinkageNote("Enemy dice turns bad.");
            }

            if (HasConsumedTag(LinkageTagType.Chaos))
            {
                if (TryGainMagicMomentum(1, "ChaosDividendChaos"))
                    AppendLinkageNote("Chaos boost: +1 Momentum.");
                Owner.Attribute.NextDiceBonus += 1;
            }

            TryProduceTag(LinkageTagType.Chaos);
            Debug.Log($"{Owner.CharacterName} 使用 ChaosDividend，强化混沌节奏");
        }
    }
}
