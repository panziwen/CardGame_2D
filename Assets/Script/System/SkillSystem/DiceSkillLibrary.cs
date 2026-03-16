using System.Linq;
using UnityEngine;

public partial class SkillLibrary
{
    public class BaseDiceSkill : DiceSkill
    {
        protected SkillTriggerContext LinkageContext => CurrentContext;

        protected bool ReplaceWeakestHandCard(Character target)
        {
            if (target?.Attribute == null) return false;
            var cards = target.Attribute.HandCards;
            if (cards == null || cards.Count == 0) return false;

            var weak = cards.OrderBy(c => c.NumberInt).FirstOrDefault();
            if (weak == null) return false;
            target.Attribute.RemoveCardFromHand(weak);
            GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(target.IsPlayer ? BelongTo.Player : BelongTo.Npc);
            return true;
        }

        protected bool ReplaceRandomHandCard(Character target)
        {
            if (target?.Attribute == null) return false;
            var cards = target.Attribute.HandCards;
            if (cards == null || cards.Count == 0) return false;

            var any = cards[Random.Range(0, cards.Count)];
            if (any == null) return false;
            target.Attribute.RemoveCardFromHand(any);
            GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(target.IsPlayer ? BelongTo.Player : BelongTo.Npc);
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

        protected bool TryConsumeTag(LinkageTagType tag)
        {
            if (tag              == LinkageTagType.None) return false;
            if (Owner?.Attribute == null) return false;
            if (!Owner.Attribute.TryConsumeLinkageTag(tag)) return false;

            if (LinkageContext != null)
            {
                LinkageContext.LinkageTriggered = true;
                if (LinkageContext.ConsumedLinkageTag == LinkageTagType.None)
                    LinkageContext.ConsumedLinkageTag = tag;
                else if (LinkageContext.ConsumedLinkageTag != tag)
                    AppendLinkageNote($"extraConsume:{tag}");
            }

            return true;
        }

        protected bool TryGainMomentum(int amount, string reason = "", bool ignoreRoundCap = false)
        {
            if (amount           <= 0) return false;
            if (Owner?.Attribute == null) return false;
            if (!Owner.Attribute.TryGainMomentum(amount, $"Dice:{SkillName}/{reason}", ignoreRoundCap))
                return false;

            if (LinkageContext != null)
            {
                LinkageContext.LinkageTriggered =  true;
                LinkageContext.MomentumDelta    += amount;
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
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;
            var granted = Owner.Attribute.TryAddRandomMagicCard();
            if (!granted)
            {
                Debug.Log($"{Owner.CharacterName} triggered [LuckyDraw], but magic hand is full or pool is empty");
                return;
            }

            TryProduceTag(LinkageTagType.Insight);
            if (TryGainMomentum(1, "LuckyDraw"))
                AppendLinkageNote("LuckyDraw: +1 Momentum.");
        }
    }

    public class IncreaseChips : BaseDiceSkill //Positive	增加当前下注筹码的一部分（例如50%）。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            var bonus = (int)(Owner.Attribute.Chips * 0.5f);
            Owner.Attribute.Event.CharacterModifyChips.Invoke(bonus);
        }
    }

    public class DoubleDiceLuck : BaseDiceSkill //Positive	下次掷骰结果加1（确保不会超过最大值）。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;

            var insightBoost = TryConsumeTag(LinkageTagType.Insight);
            var nextBonus    = insightBoost ? 2 : 1;
            Owner.Attribute.NextDiceBonus = Mathf.Max(Owner.Attribute.NextDiceBonus, nextBonus);
            if (insightBoost && TryGainMomentum(1, "DoubleDiceLuckInsight"))
                AppendLinkageNote("Insight boost: next dice +2 and +1 Momentum.");

            TryProduceTag(LinkageTagType.Pressure);
        }
    }

    public class FriendshipBonus : BaseDiceSkill //Positive	查看对方的一张暗牌。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            var enemyHand = Owner.Enemy.Attribute.HandCards;
            if (enemyHand.Count > 0)
            {
                var card = enemyHand.RandomList().FirstOrDefault();
                if (card != null && card.Parent != null)
                    // 假设 CardCell 有 Flip 逻辑，或者通过 Event 触发
                    Debug.Log($"{Owner.CharacterName} revealed opponent card: {card.Suit} {card.NumberInt}");
            }
        }
    }

    public class StrongHandCombo : BaseDiceSkill //Positive	交换一张手牌与一张公共牌，获得更好的牌型。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner == null) return;
            var changed                            = ReplaceWeakestHandCard(Owner);
            if (changed) Owner.Attribute.LuckBonus += 1;
            var pressureCombo                      = changed && TryConsumeTag(LinkageTagType.Pressure);
            if (pressureCombo)
            {
                Owner.Attribute.NextDiceBonus += 1;
                if (TryGainMomentum(1, "StrongHandComboPressure"))
                    AppendLinkageNote("Pressure combo: +1 Momentum and next dice +1.");
            }

            TryProduceTag(LinkageTagType.Pressure);
            Debug.Log($"{Owner.CharacterName} triggered [StrongHandCombo], reforged a weak card and gained luck bonus");
        }
    }

    public class MysteriousCardPower : BaseDiceSkill //Positive	将自己的手牌中最差的一张替换为公共牌中的一张。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner == null) return;
            var insightCombo = TryConsumeTag(LinkageTagType.Insight);
            var changed      = ReplaceWeakestHandCard(Owner);
            if (changed)
                Owner.Attribute.NextDiceBonus += insightCombo ? 2 : 1;

            if (insightCombo)
            {
                TryProduceTag(LinkageTagType.Guard);
                AppendLinkageNote("Insight combo: upgrade redraw and gain Guard.");
            }
            else
            {
                TryProduceTag(LinkageTagType.Insight);
            }

            Debug.Log($"{Owner.CharacterName} triggered [MysteriousCardPower], improved hand and boosted next dice");
        }
    }

    public class LuckyMoment : BaseDiceSkill //Positive	在下一轮下注时，不受底注限制。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            Owner.Attribute.ApplyLuckyMomentNextRound();
        }
    }

    public class LoseChips : BaseDiceSkill //Negative	失去部分筹码（例如20%）。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            var loss = (int)(Owner.Attribute.Chips * 0.2f);
            Owner.Attribute.Event.CharacterModifyChips.Invoke(-loss);
        }
    }

    public class SelfSabotage : BaseDiceSkill //Negative	必须弃掉一张手牌，且不允许重新抽卡。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner.Attribute.HandCards.Count > 0) Owner.Attribute.RemoveCardFromHand(Owner.Attribute.HandCards[0]);
        }
    }

    public class MissedOpportunity : BaseDiceSkill //Negative	只能选择跟注，不能加注。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            Owner.Attribute.OnlyCall = true;
        }
    }

    public class LockedGame : BaseDiceSkill //Negative	下一轮必须放弃手牌并弃牌。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            Owner.Attribute.ApplyLockedGameNextRound();
        }
    }

    public class LoseVision : BaseDiceSkill //Negative	无法查看下一张公共牌。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            Owner.Attribute.ApplyLoseVision();
        }
    }

    public class HandShuffle : BaseDiceSkill //Negative	随机将两张手牌互换，可能使牌型不利。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner.Attribute.HandCards.Count >= 2)
            {
                int i    = 0, j = 1;
                var temp = Owner.Attribute.HandCards[i];
                Owner.Attribute.HandCards[i] = Owner.Attribute.HandCards[j];
                Owner.Attribute.HandCards[j] = temp;
                Owner.Attribute.SyncHandStateFromCards();
            }
        }
    }

    public class EmergencyDiscard : BaseDiceSkill //Negative	被迫丢掉最强的手牌，给对手一个机会。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (TryConsumeTag(LinkageTagType.Guard))
            {
                TryProduceTag(LinkageTagType.Insight);
                AppendLinkageNote("Guard consumed: EmergencyDiscard negated.");
                Debug.Log($"{Owner?.CharacterName} triggered [EmergencyDiscard]; defensive stance negated discard.");
                return;
            }

            if (Owner.Attribute.HandCards.Count > 0)
            {
                var bestCard = Owner.Attribute.HandCards.OrderByDescending(c => c.NumberInt).FirstOrDefault();
                if (bestCard != null) Owner.Attribute.RemoveCardFromHand(bestCard);
            }

            TryProduceTag(LinkageTagType.Chaos);
        }
    }

    public class ExchangeHands : BaseDiceSkill //Neutral	选择与对方交换一张手牌，未知结果。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner.Attribute.HandCards.Count > 0 && Owner.Enemy.Attribute.HandCards.Count > 0)
            {
                var myCard    = Owner.Attribute.HandCards[0];
                var enemyCard = Owner.Enemy.Attribute.HandCards[0];

                Owner.Attribute.HandCards[0]       = enemyCard;
                Owner.Enemy.Attribute.HandCards[0] = myCard;
                Owner.Attribute.SyncHandStateFromCards();
                Owner.Enemy.Attribute.SyncHandStateFromCards();
            }
        }
    }

    public class ChangeBettingStrategy : BaseDiceSkill //Neutral	更改下注模式（从加注改为跟注或反之）。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            Owner.Attribute.OnlyCall = !Owner.Attribute.OnlyCall;
        }
    }

    public class TemporaryChaos : BaseDiceSkill //Neutral	随机选择一张公共牌进行交换。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Enemy == null) return;
            var a = ReplaceRandomHandCard(Owner);
            var b = ReplaceRandomHandCard(Owner.Enemy);
            if (a || b)
            {
                TryProduceTag(LinkageTagType.Chaos);
                if (TryConsumeTag(LinkageTagType.Guard) && TryGainMomentum(1, "TemporaryChaosGuard"))
                    AppendLinkageNote("Guard stabilizes chaos: +1 Momentum.");
            }

            Debug.Log($"Triggered [TemporaryChaos]: both sides reforge one random hand card ({a}/{b})");
        }
    }

    public class BalancedGambling : BaseDiceSkill //Neutral	当前回合的所有下注都与起始注相同。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Enemy == null) return;
            Owner.Attribute.OnlyCall       = true;
            Owner.Enemy.Attribute.OnlyCall = true;
            Debug.Log("Triggered [BalancedGambling]: both sides can only call this round");
        }
    }

    public class ReversalOpportunity : BaseDiceSkill //Neutral	选择一名玩家的下一次骰子事件被逆转（例如坏事件变成好事件）。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            Owner.Attribute.ConvertBadToGood = true;
        }
    }

    public class LuckBalance : BaseDiceSkill //Neutral	双方重新评估一个骰子事件的结果，避免直接的坏影响。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Enemy == null) return;
            Owner.Attribute.MisfortuneImmunityRate = Mathf.Max(Owner.Attribute.MisfortuneImmunityRate, 0.35f);
            Owner.Enemy.Attribute.MisfortuneImmunityRate =
                Mathf.Max(Owner.Enemy.Attribute.MisfortuneImmunityRate, 0.35f);
            Owner.Attribute.AllDiceBadThisRound       = false;
            Owner.Enemy.Attribute.AllDiceBadThisRound = false;
            var consumedChaos = TryConsumeTag(LinkageTagType.Chaos);
            TryProduceTag(LinkageTagType.Guard);
            if (consumedChaos && TryGainMomentum(1, "LuckBalanceChaos"))
                AppendLinkageNote("Chaos -> Guard: +1 Momentum.");
            Debug.Log("Triggered [LuckBalance]: negative dice effects are softened for both sides");
        }
    }

    public class ComebackChance : BaseDiceSkill //Neutral	在下一个阶段开始前，查看一张对方的暗牌。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            // 同 FriendshipBonus
        }
    }

    public class MomentumBloom : BaseDiceSkill //Positive	获得动量并强化下一次骰子。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;
            var insight = TryConsumeTag(LinkageTagType.Insight);
            var gain    = insight ? 2 : 1;
            if (TryGainMomentum(gain, "MomentumBloom", true))
                AppendLinkageNote($"MomentumBloom: +{gain} Momentum.");
            if (insight)
                Owner.Attribute.NextDiceBonus += 1;
            TryProduceTag(LinkageTagType.Insight);
        }
    }

    public class CripplingTax : BaseDiceSkill //Negative	失去筹码并触发下一次坏骰。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;
            var loss = Mathf.Max(1, Mathf.RoundToInt(Owner.Attribute.Chips * 0.12f));
            Owner.Attribute.Event.CharacterModifyChips.Invoke(-loss);
            Owner.Attribute.ApplyForceNextDiceBad();
            TryProduceTag(LinkageTagType.Chaos);
        }
    }

    public class TacticalPause : BaseDiceSkill //Neutral	调整节奏并准备下一次行动。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;
            var behind = Owner.Enemy != null && Owner.Attribute.Chips < Owner.Enemy.Attribute.Chips;
            if (behind)
            {
                Owner.Attribute.NextDiceBonus += 1;
                TryProduceTag(LinkageTagType.Guard);
            }
            else
            {
                Owner.Attribute.LuckBonus += 1;
                TryProduceTag(LinkageTagType.Insight);
            }
        }
    }

    public class FateWeave : BaseDiceSkill //Neutral	根据局势调整节奏，落后时稳住，领先时强化运气。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;

            var enemy  = Owner.Enemy?.Attribute;
            var behind = enemy != null && Owner.Attribute.Chips < enemy.Chips;
            if (behind)
            {
                if (TryGainMomentum(1, "FateWeaveBehind", true))
                    AppendLinkageNote("Behind: +1 Momentum.");
                Owner.Attribute.NextDiceBonus += 1;
                TryProduceTag(LinkageTagType.Guard);
            }
            else
            {
                Owner.Attribute.LuckBonus += 1;
                TryProduceTag(LinkageTagType.Insight);
            }
        }
    }

    public class DebtSpiral : BaseDiceSkill //Negative	损失筹码并触发下一次坏骰。
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;

            var loss = Mathf.Max(1, Mathf.RoundToInt(Owner.Attribute.Chips * 0.08f));
            if (TryConsumeTag(LinkageTagType.Guard))
            {
                loss = Mathf.Max(1, Mathf.RoundToInt(loss * 0.5f));
                AppendLinkageNote("Guard consumed: loss mitigated.");
            }

            Owner.Attribute.Event.CharacterModifyChips.Invoke(-loss);
            Owner.Attribute.ApplyForceNextDiceBad();
            TryProduceTag(LinkageTagType.Chaos);
        }
    }

    public class RiskPivot : BaseDiceSkill //Neutral	RiskPivot shifts tempo based on chip lead.
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;

            var enemy  = Owner.Enemy?.Attribute;
            var behind = enemy != null && Owner.Attribute.Chips < enemy.Chips;
            if (behind)
            {
                if (TryGainMomentum(1, "RiskPivotBehind", true))
                    AppendLinkageNote("Behind: +1 Momentum.");
                Owner.Attribute.NextDiceBonus += 1;
                TryProduceTag(LinkageTagType.Guard);
            }
            else
            {
                Owner.Attribute.LuckBonus += 1;
                if (TryConsumeTag(LinkageTagType.Insight))
                {
                    Owner.Attribute.NextDiceBonus += 1;
                    AppendLinkageNote("Insight boost: +1 next dice.");
                }
                TryProduceTag(LinkageTagType.Insight);
            }
        }
    }

    public class PressurePulse : BaseDiceSkill //Positive	PressurePulse pushes momentum with pressure synergy.
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;

            var consumed = TryConsumeTag(LinkageTagType.Pressure);
            var gain     = consumed ? 2 : 1;
            if (TryGainMomentum(gain, "PressurePulse", true))
                AppendLinkageNote($"PressurePulse: +{gain} Momentum.");
            Owner.Attribute.NextDiceBonus += 1;
            TryProduceTag(LinkageTagType.Pressure);
        }
    }

    public class LuckySurge : BaseDiceSkill //Positive	幸运突进，提升运气并强化下一次骰子
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;

            var insight = TryConsumeTag(LinkageTagType.Insight);
            Owner.Attribute.LuckBonus += insight ? 2 : 1;
            if (insight)
                Owner.Attribute.NextDiceBonus += 1;

            if (insight && TryGainMomentum(1, "LuckySurgeInsight", true))
                AppendLinkageNote("Insight boost: +1 Momentum.");

            TryProduceTag(LinkageTagType.Insight);
        }
    }

    public class RiskFlicker : BaseDiceSkill //Negative	风险闪烁，触发坏骰并损失筹码
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;

            if (TryConsumeTag(LinkageTagType.Guard))
            {
                TryProduceTag(LinkageTagType.Insight);
                AppendLinkageNote("Guard consumed: risk softened.");
                return;
            }

            var loss = Mathf.Max(1, Mathf.RoundToInt(Owner.Attribute.Chips * 0.06f));
            Owner.Attribute.Event.CharacterModifyChips.Invoke(-loss);
            Owner.Attribute.ApplyForceNextDiceBad();
            TryProduceTag(LinkageTagType.Chaos);
        }
    }

    public class DebtDrain : BaseDiceSkill //Negative	债务抽取，限制行动并损失筹码
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;

            var loss = Mathf.Max(1, Mathf.RoundToInt(Owner.Attribute.Chips * 0.1f));
            if (TryConsumeTag(LinkageTagType.Guard))
            {
                loss = Mathf.Max(1, Mathf.RoundToInt(loss * 0.5f));
                AppendLinkageNote("Guard consumed: loss mitigated.");
            }

            Owner.Attribute.Event.CharacterModifyChips.Invoke(-loss);
            Owner.Attribute.OnlyCall = true;
            TryProduceTag(LinkageTagType.Pressure);
        }
    }

    public class TrickShift : BaseDiceSkill //Neutral	诡计切换，扰乱对手视野并回收节奏
    {
        protected override void DiceEffect()
        {
            base.DiceEffect();
            if (Owner?.Attribute == null) return;

            var enemy = Owner.Enemy?.Attribute;
            if (enemy != null && !enemy.IsImmuneToNegativeMagic)
            {
                enemy.ApplyLoseVision();
                AppendLinkageNote("Enemy loses vision.");
            }

            if (TryConsumeTag(LinkageTagType.Insight) && TryGainMomentum(1, "TrickShiftInsight", true))
                AppendLinkageNote("Insight boost: +1 Momentum.");

            TryProduceTag(LinkageTagType.Insight);
        }
    }
}

