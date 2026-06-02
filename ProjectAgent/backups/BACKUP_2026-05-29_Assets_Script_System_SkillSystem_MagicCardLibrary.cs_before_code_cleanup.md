# Backup 2026-05-29 before code cleanup

Source: Assets/Script/System/SkillSystem/MagicCardLibrary.cs

```csharp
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

    public class LuckyBlessing : BaseMagicCard //   	+1锟斤拷6锟斤拷	锟斤拷锟斤拷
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
            Debug.Log($"{Owner.CharacterName} 锟斤拷LuckBonus: {Owner.Attribute.LuckBonus}");
        }
    }

    public class DivineProtection : BaseMagicCard //  	    锟斤拷锟斤拷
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
            Debug.Log($"{Owner.CharacterName} 锟斤拷");
        }
    }

    public class MentalInspiration : BaseMagicCard //  	10%     锟斤拷锟斤拷锟斤拷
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
                    Debug.Log($"{Owner.CharacterName} 锟斤拷 {recovery} ");
                }
            }
        }
    }

    public class HandOfMiracle : BaseMagicCard //  	锟斤拷 锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner == null) return;
            var belong = Owner.IsPlayer ? BelongTo.Player : BelongTo.Npc;
            GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(belong);
            Debug.Log($"{Owner.CharacterName} 锟斤拷");
        }
    }

    public class ShadowStealth : BaseMagicCard //  	锟斤拷 锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            Owner.Attribute.IsImmuneToNegativeMagic = true;
            if (Owner.Enemy?.Attribute != null)
                Owner.Enemy.Attribute.ApplyLoseVision();
            Debug.Log($"{Owner.CharacterName} 锟斤拷");
        }
    }

    public class LightOfBlessing : BaseMagicCard //  	锟斤拷 锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ConvertBadToGood = true;
                Debug.Log($"{Owner.CharacterName} 锟斤拷");
            }
        }
    }

    public class InspirationalBoost : BaseMagicCard //  	+1锟斤拷锟斤拷	锟斤拷锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute        != null) Owner.Attribute.LuckBonus       += 1;
            if (Owner?.Enemy?.Attribute != null) Owner.Enemy.Attribute.LuckBonus += 1;
            Debug.Log("+1");
        }
    }

    public class Clairvoyance : BaseMagicCard //  	        锟斤拷锟斤拷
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
            Debug.Log($"{Owner.CharacterName} 锟斤拷 {peeked.Suit}-{peeked.NumberInt} ");
        }
    }

    public class MindLock : BaseMagicCard //  	        锟斤拷锟斤拷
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
                Debug.Log($"{Owner.Enemy.CharacterName} ");
            }
        }
    }

    public class MistIllusion : BaseMagicCard //  	         锟斤拷锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                if (Owner.Enemy.Attribute.IsImmuneToNegativeMagic) return;
                var count = Owner.Enemy.Attribute.HandCards.Count;
                RedrawHand(Owner.Enemy, count);
                Debug.Log($"{Owner.Enemy.CharacterName} ");
            }
        }
    }

    public class CursedTouch : BaseMagicCard //  	  锟斤拷锟斤拷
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
                Debug.Log($"{Owner.Enemy.CharacterName} ");
            }
        }
    }

    public class DeathsGaze : BaseMagicCard //  	       锟斤拷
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
                    Debug.Log($"{Owner.Enemy.CharacterName}  {maxCard.NumberInt} ");
                }
            }
        }
    }

    public class SpatialDisplacement : BaseMagicCard //  	       锟斤拷锟斤拷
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
                    Debug.Log($"{Owner.Enemy.CharacterName}  {actualRefund}");
                }
            }
        }
    }

    public class Silence : BaseMagicCard //  	    锟斤拷锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                if (Owner.Enemy.Attribute.IsImmuneToNegativeMagic) return;
                Owner.Enemy.Attribute.ApplySilenceNextRound();
                Debug.Log($"{Owner.Enemy.CharacterName} ");
            }
        }
    }

    public class NightmareDescends : BaseMagicCard //  	    锟斤拷锟斤拷
    {
        protected override void OnEffect()
        {
            var target = Random.value > 0.5f ? Owner : Owner?.Enemy;
            if (target != null && target.Attribute != null)
            {
                if (target.Attribute.IsImmuneToNegativeMagic && target != Owner) return;
                target.Attribute.HasUsedDice = true; // 锟斤拷
                Debug.Log($"{target.CharacterName} ");
            }
        }
    }

    public class MisfortuneStrikes : BaseMagicCard //  	 锟斤拷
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
                Debug.Log($"{Owner.Enemy.CharacterName} 锟斤拷");
            }
        }
    }

    public class WheelOfFate : BaseMagicCard //  	      锟斤拷锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            var selfCount  = Owner.Attribute.HandCards.Count;
            var enemyCount = Owner.Enemy.Attribute.HandCards.Count;
            RedrawHand(Owner,       selfCount);
            RedrawHand(Owner.Enemy, enemyCount);
            Debug.Log("锟斤拷");
        }
    }

    public class InstantSwap : BaseMagicCard //  	           锟斤拷锟斤拷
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

                Debug.Log("锟斤拷");
            }
        }
    }

    public class ComebackMoment : BaseMagicCard //  	   锟斤拷锟斤拷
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
            Debug.Log($"{Owner.CharacterName} 锟斤拷({changed})");
        }
    }

    public class RiftinTimeAndSpace : BaseMagicCard //  	锟斤拷     锟斤拷锟斤拷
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

            Debug.Log($"{Owner.CharacterName} 锟斤拷 {totalRollback}");
        }
    }

    public class MysteriousShift : BaseMagicCard //  	     锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            ApplyRandomDiceShift(Owner.Attribute);
            ApplyRandomDiceShift(Owner.Enemy.Attribute);
            Debug.Log("锟斤拷");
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

    public class FleetingMoment : BaseMagicCard //  	      锟斤拷锟斤拷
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

            Debug.Log("锟斤拷");
        }
    }

    public class HandReforging : BaseMagicCard //  	 锟斤拷锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                var count = Owner.Attribute.HandCards.Count;
                Owner.Attribute.ClearHandCards();
                for (var i = 0; i < count; i++)
                    GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(Owner.IsPlayer ? BelongTo.Player : BelongTo.Npc);
                Debug.Log($"{Owner.CharacterName} 锟斤拷 {count} ");
            }
        }
    }

    public class MirrorChaos : BaseMagicCard //  	   锟斤拷锟斤拷锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            var changedSelf  = ReplaceRandomHandCard(Owner);
            var changedEnemy = ReplaceRandomHandCard(Owner.Enemy);
            Debug.Log($"锟斤拷 ({changedSelf}/{changedEnemy})");
        }
    }

    public class AetherShield : BaseMagicCard //  	锟斤拷
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "AetherShield")) return;

            Owner.Attribute.ConvertBadToGood =  true;
            Owner.Attribute.LuckBonus        += 1;

            if (HasConsumedTag(LinkageTagType.Guard))
            {
                Owner.Attribute.NextDiceBonus += 1;
                AppendLinkageNote("Guard boost: +1 next dice.");
            }

            TryProduceTag(LinkageTagType.Guard);
            Debug.Log($"{Owner.CharacterName} 锟斤拷");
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
            Debug.Log($"{Owner.CharacterName}  OracleSeal锟斤拷");
        }
    }

    public class MomentumSiphon : BaseMagicCard //  	
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            if (!TrySpendMagicMomentum(1, "MomentumSiphon")) return;

            var enemy  = Owner.Enemy.Attribute;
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
            Debug.Log($"{Owner.CharacterName} 锟斤拷");
        }
    }

    public class FortuneVeil : BaseMagicCard //  	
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
                Owner.Attribute.ConvertBadToGood =  true;
                Owner.Attribute.LuckBonus        += 1;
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

            Debug.Log($"{Owner.CharacterName} 锟斤拷");
        }
    }

    public class TemporalEdge : BaseMagicCard //  	
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            if (!TrySpendMagicMomentum(2, "TemporalEdge")) return;

            var pot = DataStream.I?.CurGameSaveData?.MainPot ?? 0;
            if (pot > 0 && Owner.Enemy.LastBetAmount > 0)
            {
                var rollbackTry    = Mathf.Max(1, Owner.Enemy.LastBetAmount / 2);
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
            Debug.Log($"{Owner.CharacterName} 锟斤拷");
        }
    }

    public class FateTether : BaseMagicCard //  	锟斤拷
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

            Debug.Log($"{Owner.CharacterName} 锟斤拷");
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
            Debug.Log($"{Owner.CharacterName}  ChaosLoop锟斤拷 ({selfChanged}/{enemyChanged})");
        }
    }

    public class InsightBargain : BaseMagicCard // InsightBargain 锟斤拷锟斤拷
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
            Debug.Log($"{Owner.CharacterName}  InsightBargain锟斤拷");
        }
    }

    public class PressureExchange : BaseMagicCard // PressureExchange 锟斤拷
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
            Debug.Log($"{Owner.CharacterName}  PressureExchange锟斤拷");
        }
    }

    public class GuardedRefill : BaseMagicCard // GuardedRefill 锟斤拷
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
            Debug.Log($"{Owner.CharacterName}  GuardedRefill锟斤拷");
        }
    }

    public class DominionShift : BaseMagicCard // DominionShift 锟斤拷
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
            Debug.Log($"{Owner.CharacterName}  DominionShift锟斤拷");
        }
    }

    public class DreadReprisal : BaseMagicCard // DreadReprisal 锟斤拷/
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            if (!TrySpendMagicMomentum(2, "DreadReprisal")) return;

            var enemy    = Owner.Enemy.Attribute;
            var behind   = Owner.Attribute.Chips < enemy.Chips;
            var bigBlind = Mathf.Max(20, DataStream.I?.CurGameSaveData?.BigBlind ?? 20);
            if (behind)
            {
                var gap   = Mathf.Max(0,        enemy.Chips - Owner.Attribute.Chips);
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

            Debug.Log($"{Owner.CharacterName}  DreadReprisal锟斤拷");
        }
    }

    public class ChaosDividend : BaseMagicCard // ChaosDividend 锟斤拷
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
            Debug.Log($"{Owner.CharacterName}  ChaosDividend锟斤拷");
        }
    }
}

```
