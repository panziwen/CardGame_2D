# Backup 2026-05-29 before code cleanup

Source: Assets/Script/System/SkillSystem/CharacterSkillLibrary.cs

```csharp
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public partial class SkillLibrary
{
    public class BaseCharacterSkill : CharacterSkill
    {
        protected BelongTo ResolveBelong(Character target)
        {
            if (target == null) return BelongTo.No;
            return target.IsPlayer ? BelongTo.Player : BelongTo.Npc;
        }

        protected int ResolveBigBlindSafe()
        {
            return Mathf.Max(20, DataStream.I?.CurGameSaveData?.BigBlind ?? 20);
        }

        protected bool IsOwnerContext(SkillTriggerContext context, TriggerTiming timing)
        {
            if (context           == null || Owner                     == null) return false;
            return context.Timing == timing && context.SourceCharacter == Owner;
        }

        protected void DrawHandCard(Character target, int count = 1)
        {
            if (target == null || count <= 0) return;
            var belong = ResolveBelong(target);
            for (var i = 0; i < count; i++)
                GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(belong);
        }

        protected bool RemoveWeakestHandCard(Character target, out CardAttribute removed)
        {
            removed = null;
            if (target?.Attribute == null) return false;

            var cards = target.Attribute.HandCards;
            if (cards == null || cards.Count == 0) return false;

            removed = cards.OrderBy(c => c.NumberInt).FirstOrDefault();
            if (removed == null) return false;

            return target.Attribute.RemoveCardFromHand(removed);
        }

        protected bool RemoveRandomHandCard(Character target, out CardAttribute removed)
        {
            removed = null;
            if (target?.Attribute == null) return false;

            var cards = target.Attribute.HandCards;
            if (cards == null || cards.Count == 0) return false;

            removed = cards[Random.Range(0, cards.Count)];
            if (removed == null) return false;

            return target.Attribute.RemoveCardFromHand(removed);
        }

        protected bool ReplaceWeakestHandCard(Character target)
        {
            if (RemoveWeakestHandCard(target, out _))
            {
                DrawHandCard(target);
                return true;
            }

            return false;
        }

        protected bool ReplaceRandomHandCard(Character target)
        {
            if (RemoveRandomHandCard(target, out _))
            {
                DrawHandCard(target);
                return true;
            }

            return false;
        }
    }

    public class HotHand : BaseCharacterSkill // 锟斤拷 + 1锟斤拷6锟斤拷锟斤拷                          
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.DiceTurn.AddListener(OnDiceTurn);
        }

        private void OnDiceTurn(CharacterAttribute attr)
        {
            if (attr == Owner?.Attribute && attr.IsFirstDiceInRound) Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.NextDiceBonus      += 1;
                Owner.Attribute.IsFirstDiceInRound =  false;
                Debug.Log($"{Owner.CharacterName}  [HotHand]锟斤拷 +1");
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.DiceTurn.RemoveListener(OnDiceTurn);
        }
    }

    public class OpeningArcana : BaseCharacterSkill // 锟斤拷锟斤拷锟斤拷                   
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.CharacterAfterNewTurnReset.AddListener(OnNewRound);
        }

        private void OnNewRound()
        {
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && !Owner.Attribute.OpeningArcanaBonusGiven)
            {
                var granted = Owner.Attribute.TryAddRandomMagicCard();
                Debug.Log(granted
                              ? $"{Owner.CharacterName}  [OpeningArcana]锟斤拷"
                              : $"{Owner.CharacterName}  [OpeningArcana]锟斤拷");
                Owner.Attribute.OpeningArcanaBonusGiven = true;
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.CharacterAfterNewTurnReset.RemoveListener(OnNewRound);
        }
    }

    public class DesperationRaise : BaseCharacterSkill // 50 % 锟斤拷20 %锟斤拷             
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.PlaceBet.AddListener(OnPlaceBet);
        }

        private void OnPlaceBet(CharacterAttribute attr)
        {
            if (attr == Owner?.Attribute) Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                if (Owner.Attribute.Chips < Owner.Attribute.Data.f_Chips * 0.5f)
                {
                    Owner.Attribute.RaiseLimitMultiplier = 1.2f;
                    Debug.Log($"{Owner.CharacterName}  [DesperationRaise]锟斤拷 20%");
                }
                else
                {
                    Owner.Attribute.RaiseLimitMultiplier = 1.0f;
                }
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.PlaceBet.RemoveListener(OnPlaceBet);
        }
    }

    public class FutureGlimpse : BaseCharacterSkill // 锟斤拷10 % 锟斤拷                    
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.TableCallCard.AddListener(OnTableCallCard);
        }

        private void OnTableCallCard(GameState state)
        {
            //  Flop, Turn, River 
            if (state == GameState.DealHoleCards || state == GameState.DealFlop ||
                state == GameState.DealTurn) Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && !Owner.Attribute.FutureGlimpseTriggered)
                if (Random.value < 0.1f)
                {
                    Owner.Attribute.FutureGlimpseTriggered = true;
                    // 锟斤拷锟斤拷 UI 锟斤拷
                    Debug.Log($"{Owner.CharacterName}  [FutureGlimpse]锟斤拷");
                    //  GlobalEventCenter 锟斤拷
                    // Owner.Attribute.LoseVision = false; // 
                }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.TableCallCard.RemoveListener(OnTableCallCard);
        }
    }

    public class MisfortuneImmunity : BaseCharacterSkill // 锟斤拷25 % 锟斤拷                
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.MisfortuneImmunityRate = 0.25f;
                Debug.Log($"{Owner.CharacterName}  [MisfortuneImmunity]锟斤拷 25%");
            }
        }
    }

    public class BonusJoker : BaseCharacterSkill // 锟斤拷锟斤拷锟斤拷                         
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ExtraJokerCount = 1;
                Debug.Log($"{Owner.CharacterName} ");
            }
        }
    }

    public class FateRewrite : BaseCharacterSkill // 锟斤拷锟斤拷锟斤拷                    
    {
        protected override void OnInit()
        {
            // 锟斤拷锟斤拷
            base.OnInit();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.CanRewriteFate = true;
                Debug.Log($"{Owner.CharacterName} ");
            }
        }
    }

    public class LifeExchange : BaseCharacterSkill // 锟斤拷锟斤拷                   
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.CanExchangeLife = true;
                Debug.Log($"{Owner.CharacterName} ");
            }
        }
    }

    public class PickpocketRoll : BaseCharacterSkill // 锟斤拷锟斤拷                      
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.DiceTurn.AddListener(OnDiceTurn);
        }

        private void OnDiceTurn(CharacterAttribute attr)
        {
            if (attr == Owner?.Attribute) Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
                if (Random.value < 0.15f) //  15% 
                {
                    var stolen = 50; //  50 
                    Owner.Enemy.Attribute.Event.CharacterModifyChips.Invoke(-stolen);
                    Owner.Attribute.Event.CharacterModifyChips.Invoke(stolen);
                    Debug.Log($"{Owner.CharacterName}  {Owner.Enemy.CharacterName}  {stolen} ");
                }
        }
    }

    public class ChaosRedistribution : BaseCharacterSkill // 锟斤拷锟斤拷                 
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.DiceTurn.AddListener(OnDiceTurn);
        }

        private void OnDiceTurn(CharacterAttribute attr)
        {
            if (attr == Owner?.Attribute) Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
            {
                // 锟斤拷
                var totalChips = Owner.Attribute.Chips + Owner.Enemy.Attribute.Chips;
                var ratio      = Random.Range(0.4f, 0.6f);
                var newChips   = (int)(totalChips * ratio);
                Owner.Attribute.Chips       = newChips;
                Owner.Enemy.Attribute.Chips = totalChips - newChips;
                Debug.Log($"{Owner.CharacterName}  [ChaosRedistribution]锟斤拷");
            }
        }
    }

    public class JokerOverride : BaseCharacterSkill // 锟斤拷锟斤拷                   
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ExtraJokerCount += 2;
                Debug.Log($"{Owner.CharacterName}  [JokerOverride]锟斤拷 2 ");
            }
        }
    }

    public class RoundCalculator : BaseCharacterSkill // 锟斤拷                  
    {
        private int _roundStartEnemyChips;
        private int _roundStartSelfChips;

        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
                GlobalEventCenter.GameFlowEndRound.AddListener(OnRoundEnd);
            }
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (!IsOwnerContext(context, TriggerTiming.OnRoundStart)) return;
            _roundStartSelfChips  = Owner?.Attribute?.Chips        ?? 0;
            _roundStartEnemyChips = Owner?.Enemy?.Attribute?.Chips ?? 0;
        }

        private void OnRoundEnd()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            Execute();
        }

        protected override void OnEffect()
        {
            var selfDelta  = Owner.Attribute.Chips       - _roundStartSelfChips;
            var enemyDelta = Owner.Enemy.Attribute.Chips - _roundStartEnemyChips;

            if (selfDelta < enemyDelta)
            {
                var bonus = Mathf.Max(10, ResolveBigBlindSafe() / 2);
                Owner.Attribute.Event.CharacterModifyChips.Invoke(bonus);
                Owner.Attribute.LuckBonus += 1;
                Debug.Log($"{Owner.CharacterName}  [RoundCalculator]锟斤拷锟斤拷 {bonus} +1");
                return;
            }

            Owner.Attribute.MisfortuneImmunityRate = Mathf.Max(Owner.Attribute.MisfortuneImmunityRate, 0.1f);
            Debug.Log($"{Owner.CharacterName}  [RoundCalculator]锟斤拷锟斤拷 {Owner.Attribute.MisfortuneImmunityRate:P0}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter == null) return;
            GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
            GlobalEventCenter.GameFlowEndRound.RemoveListener(OnRoundEnd);
        }
    }

    public class ArcaneProfit : BaseCharacterSkill // 锟斤拷锟斤拷                            
    {
        private bool _armed;

        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (IsOwnerContext(context, TriggerTiming.OnRoundStart))
            {
                _armed = false;
                return;
            }

            if (IsOwnerContext(context, TriggerTiming.OnMagicCardPlayed))
            {
                _armed = true;
                Execute();
            }
        }

        protected override void OnEffect()
        {
            if (!_armed || Owner?.Attribute == null) return;
            _armed = false;

            if (Random.value > 0.45f) return;

            var floorReward = Mathf.Max(10,          ResolveBigBlindSafe() / 2);
            var rebate      = Mathf.Max(floorReward, Mathf.RoundToInt(Owner.Attribute.LastBetAmount * 0.2f));
            Owner.Attribute.Event.CharacterModifyChips.Invoke(rebate);
            Debug.Log($"{Owner.CharacterName}  [ArcaneProfit]锟斤拷 +{rebate}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class StrategicDice : BaseCharacterSkill // 锟斤拷锟斤拷锟斤拷                          
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.LuckBonus += 1;
                Debug.Log($"{Owner.CharacterName}  [StrategicDice]锟斤拷 +1");
            }
        }
    }

    public class FieldController : BaseCharacterSkill // 锟斤拷锟斤拷                             
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
                // 锟斤拷 15% 
                if (Random.value < 0.15f)
                {
                    Owner.Attribute.ExtraJokerCount += 1;
                    Debug.Log($"{Owner.CharacterName}  [FieldController]锟斤拷");
                }
        }
    }

    public class ProfitSelection : BaseCharacterSkill // 锟斤拷                            
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (IsOwnerContext(context, TriggerTiming.OnDiceSkill))
                Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;

            var choice = Random.Range(0, 3);
            switch (choice)
            {
                case 0:
                {
                    var chips = Mathf.Max(20, ResolveBigBlindSafe() / 2);
                    Owner.Attribute.Event.CharacterModifyChips.Invoke(chips);
                    Owner.Attribute.LuckBonus += 1;
                    Debug.Log($"{Owner.CharacterName}  [ProfitSelection]锟斤拷 +{chips}锟斤拷+1");
                    return;
                }
                case 1:
                {
                    var gotMagic = Owner.Attribute.TryAddRandomMagicCard();
                    if (gotMagic)
                    {
                        Debug.Log($"{Owner.CharacterName}  [ProfitSelection]锟斤拷");
                    }
                    else
                    {
                        var chips = Mathf.Max(15, ResolveBigBlindSafe() / 3);
                        Owner.Attribute.Event.CharacterModifyChips.Invoke(chips);
                        Debug.Log($"{Owner.CharacterName}  [ProfitSelection]锟斤拷锟斤拷 +{chips}");
                    }

                    return;
                }
                default:
                    Owner.Attribute.NextDiceBonus          += 1;
                    Owner.Attribute.MisfortuneImmunityRate =  Mathf.Max(Owner.Attribute.MisfortuneImmunityRate, 0.2f);
                    Debug.Log($"{Owner.CharacterName}  [ProfitSelection]锟斤拷");
                    return;
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class GrandTheft : BaseCharacterSkill // 锟斤拷                                   
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
            {
                var stolen = 100;
                Owner.Enemy.Attribute.Event.CharacterModifyChips.Invoke(-stolen);
                Owner.Attribute.Event.CharacterModifyChips.Invoke(stolen);
                Debug.Log($"{Owner.CharacterName}  [GrandTheft]锟斤拷 100 ");
            }
        }
    }

    public class LuckyMomentCharacter : BaseCharacterSkill // 锟斤拷锟斤拷                           
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ApplyLuckyMomentNextRound();
                Debug.Log($"{Owner.CharacterName}  [LuckyMomentCharacter]");
            }
        }
    }

    public class DiceSuppression : BaseCharacterSkill // 锟斤拷锟斤拷                    
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
            {
                var reduce = 30;
                Owner.Enemy.Attribute.Event.CharacterModifyChips.Invoke(-reduce);
                Debug.Log($"{Owner.CharacterName}  [DiceSuppression]锟斤拷 -30");
            }
        }
    }

    public class AdvancedTactics : BaseCharacterSkill // 锟斤拷锟斤拷锟斤拷                     
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (IsOwnerContext(context, TriggerTiming.OnDiceSkill))
                Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;

            var upgradedSelf   = ReplaceWeakestHandCard(Owner);
            var disturbedEnemy = Random.value < 0.5f && ReplaceRandomHandCard(Owner.Enemy);

            if (upgradedSelf)
                Owner.Attribute.NextDiceBonus += 1;
            if (disturbedEnemy)
                Owner.Enemy.Attribute.ApplyLoseVision();

            Debug.Log($"{Owner.CharacterName}  [AdvancedTactics]锟斤拷({upgradedSelf})锟斤拷({disturbedEnemy})");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class DoubleGain : BaseCharacterSkill // 锟斤拷                            
    {
        private bool _availableThisRound;

        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (IsOwnerContext(context, TriggerTiming.OnRoundStart))
            {
                _availableThisRound = true;
                return;
            }

            if (!_availableThisRound || context?.SourceCharacter != Owner) return;
            if (context.Timing != TriggerTiming.OnBettingAction) return;
            if (context.BettingAction is ActionType.Raise or ActionType.AllIn)
                Execute();
        }

        protected override void OnEffect()
        {
            if (!_availableThisRound || Owner?.Attribute == null) return;
            _availableThisRound = false;

            var cap    = ResolveBigBlindSafe() * 2;
            var reward = Mathf.Clamp(Owner.Attribute.LastBetAmount, 0, cap);
            if (reward <= 0)
                reward = Mathf.Max(10, ResolveBigBlindSafe() / 2);

            Owner.Attribute.Event.CharacterModifyChips.Invoke(reward);
            Debug.Log($"{Owner.CharacterName}  [DoubleGain]锟斤拷 +{reward}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class CardBurglar : BaseCharacterSkill // 锟斤拷                                    
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (!IsOwnerContext(context, TriggerTiming.OnTurnStart)) return;
            if (Random.value > 0.35f) return;
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;

            if (!RemoveRandomHandCard(Owner.Enemy, out var stolenCard)) return;

            DrawHandCard(Owner);
            var chips = Mathf.Max(10, ResolveBigBlindSafe() / 4);
            Owner.Attribute.Event.CharacterModifyChips.Invoke(chips);
            Debug.Log(
                      $"{Owner.CharacterName}  [CardBurglar]锟斤拷({stolenCard?.Suit}-{stolenCard?.NumberInt})锟斤拷 +{chips}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class StateMorph : BaseCharacterSkill // 锟斤拷锟斤拷                            
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (!IsOwnerContext(context, TriggerTiming.OnTurnEnd)) return;
            if (Random.value > 0.3f) return;
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;

            var affectSelf = Random.value < 0.5f;
            var changed    = affectSelf ? ReplaceRandomHandCard(Owner) : ReplaceRandomHandCard(Owner.Enemy);

            if (changed)
                Owner.Attribute.LuckBonus += 1;

            Debug.Log($"{Owner.CharacterName}  [StateMorph]锟斤拷{(affectSelf ? "" : "")} ({changed})");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class RiskMastery : BaseCharacterSkill // 锟斤拷锟斤拷锟斤拷                      
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.LuckBonus += 2;
                Debug.Log($"{Owner.CharacterName}  [RiskMastery]锟斤拷 +2");
            }
        }
    }

    public class VictoryRecovery : BaseCharacterSkill // 锟斤拷                              
    {
        private int _roundStartChips;

        protected override void OnInit()
        {
            if (GlobalEventCenter == null) return;
            GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
            GlobalEventCenter.GameFlowEndRound.AddListener(OnRoundEnd);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (!IsOwnerContext(context, TriggerTiming.OnRoundStart)) return;
            _roundStartChips = Owner?.Attribute?.Chips ?? 0;
        }

        private void OnRoundEnd()
        {
            if (Owner?.Attribute == null) return;
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute      == null) return;
            if (Owner.Attribute.Chips <= _roundStartChips) return;

            var recover = Mathf.Max(ResolveBigBlindSafe() / 2,
                                    Mathf.RoundToInt(Owner.Attribute.Data.f_Chips * 0.05f));
            Owner.Attribute.Event.CharacterModifyChips.Invoke(recover);
            Debug.Log($"{Owner.CharacterName}  [VictoryRecovery]锟斤拷 +{recover}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter == null) return;
            GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
            GlobalEventCenter.GameFlowEndRound.RemoveListener(OnRoundEnd);
        }
    }

    public class ShadowTrade : BaseCharacterSkill // 锟斤拷锟斤拷                          
    {
        private bool _usedThisRound;

        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (IsOwnerContext(context, TriggerTiming.OnRoundStart))
            {
                _usedThisRound = false;
                return;
            }

            if (_usedThisRound || context?.SourceCharacter != Owner) return;
            if (context.Timing != TriggerTiming.OnBettingAction) return;
            if (Random.value   > 0.35f) return;
            Execute();
        }

        protected override void OnEffect()
        {
            if (_usedThisRound || Owner?.Attribute == null) return;
            if (!RemoveWeakestHandCard(Owner, out var soldCard)) return;

            _usedThisRound = true;
            var payout = Mathf.Max(ResolveBigBlindSafe(), soldCard.NumberInt * 5);
            Owner.Attribute.Event.CharacterModifyChips.Invoke(payout);
            Debug.Log(
                      $"{Owner.CharacterName}  [ShadowTrade]锟斤拷 {soldCard.Suit}-{soldCard.NumberInt}锟斤拷 +{payout}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class BehaviorManipulation : BaseCharacterSkill // 锟斤拷锟斤拷               
    {
        protected override void OnEffect()
        {
            // 锟斤拷
            if (Owner?.Enemy?.Attribute != null)
            {
                Owner.Enemy.Attribute.OnlyCall = true;
                Debug.Log($"{Owner.CharacterName}  [BehaviorManipulation]锟斤拷");
            }
        }
    }

    public class RandomEvent : BaseCharacterSkill // 锟斤拷锟斤拷                            
    {
        protected override void OnEffect()
        {
            if (Random.value < 0.5f)
                Debug.Log("");
            else
                Debug.Log("");
        }
    }

    public class LimitedTelepathy : BaseCharacterSkill // 锟斤拷锟斤拷                   
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                var card = Owner.Enemy.Attribute.HandCards.FirstOrDefault();
                if (card != null) Debug.Log($"{Owner.CharacterName} : {card.Suit} {card.NumberInt}");
            }
        }
    }

    public class JokerSaboteur : BaseCharacterSkill // 锟斤拷锟斤拷                      
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                Owner.Enemy.Attribute.LuckBonus -= 1;
                Debug.Log($"{Owner.CharacterName}  [JokerSaboteur]锟斤拷");
            }
        }
    }

    public class PhantomTrick : BaseCharacterSkill // 锟斤拷锟斤拷                             
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                Owner.Enemy.Attribute.ApplyLoseVision();
                Debug.Log($"{Owner.CharacterName}  [PhantomTrick]锟斤拷");
            }
        }
    }

    public class FortuneAura : BaseCharacterSkill // 锟斤拷锟斤拷                      
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.LuckBonus += 2;
                Owner.Attribute.Event.CharacterModifyChips.Invoke(20);
                Debug.Log($"{Owner.CharacterName}  [FortuneAura]锟斤拷 +2锟斤拷 +20");
            }
        }
    }

    public class JokerTyrant : BaseCharacterSkill // 锟斤拷锟斤拷                     
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ExtraJokerCount += 3;
                Debug.Log($"{Owner.CharacterName}  [JokerTyrant]锟斤拷 3 ");
            }
        }
    }

    public class RuleBender : BaseCharacterSkill // 锟斤拷锟斤拷                      
    {
        private bool _pendingDiceSkill;
        private bool _pendingRoundStart;

        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (IsOwnerContext(context, TriggerTiming.OnRoundStart))
            {
                _pendingRoundStart = true;
                Execute();
                return;
            }

            if (IsOwnerContext(context, TriggerTiming.OnDiceSkill))
            {
                _pendingDiceSkill = true;
                Execute();
            }
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;

            if (_pendingRoundStart)
            {
                _pendingRoundStart = false;
                var granted = Owner.Attribute.TryAddRandomMagicCard();
                if (!granted)
                {
                    var chips = Mathf.Max(15, ResolveBigBlindSafe() / 2);
                    Owner.Attribute.Event.CharacterModifyChips.Invoke(chips);
                }

                Owner.Attribute.MisfortuneImmunityRate = Mathf.Max(Owner.Attribute.MisfortuneImmunityRate, 0.2f);
                Debug.Log($"{Owner.CharacterName}  [RuleBender]锟斤拷锟斤拷");
            }

            if (_pendingDiceSkill)
            {
                _pendingDiceSkill                =  false;
                Owner.Attribute.ConvertBadToGood =  true;
                Owner.Attribute.NextDiceBonus    += 1;
                Debug.Log($"{Owner.CharacterName}  [RuleBender]锟斤拷锟斤拷");
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class PositiveBias : BaseCharacterSkill // 锟斤拷锟斤拷锟斤拷                 
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ConvertBadToGood = true;
                Debug.Log($"{Owner.CharacterName}  [PositiveBias]锟斤拷");
            }
        }
    }

    public class ResourceSwap : BaseCharacterSkill // 锟斤拷锟斤拷锟斤拷                 
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
            {
                // 
                var myChips = Owner.Attribute.Chips;
                Owner.Attribute.Chips       = Owner.Enemy.Attribute.Chips;
                Owner.Enemy.Attribute.Chips = myChips;
                Debug.Log($"{Owner.CharacterName}  [ResourceSwap]锟斤拷");
            }
        }
    }

    public class BlankFaceBluff : BaseCharacterSkill // 锟斤拷锟斤拷锟斤拷锟斤拷         
    {
        private bool _usedThisRound;

        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (IsOwnerContext(context, TriggerTiming.OnRoundStart))
            {
                _usedThisRound = false;
                return;
            }

            if (_usedThisRound) return;
            if (!IsOwnerContext(context, TriggerTiming.OnTurnStart)) return;
            if (Random.value > 0.4f) return;
            Execute();
        }

        protected override void OnEffect()
        {
            if (_usedThisRound || Owner?.Attribute == null || Owner.Enemy?.Attribute == null) return;
            _usedThisRound = true;

            Owner.Enemy.Attribute.OnlyCall = true;
            if (Random.value < 0.5f)
                Owner.Enemy.Attribute.ApplyLoseVision();

            Owner.Attribute.MisfortuneImmunityRate = Mathf.Max(Owner.Attribute.MisfortuneImmunityRate, 0.25f);
            Debug.Log($"{Owner.CharacterName}  [BlankFaceBluff]锟斤拷锟斤拷");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class ExtremeGamble : BaseCharacterSkill // 锟斤拷锟斤拷锟斤拷       
    {
        private bool _usedThisRound;

        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (IsOwnerContext(context, TriggerTiming.OnRoundStart))
            {
                _usedThisRound = false;
                return;
            }

            if (_usedThisRound) return;
            if (IsOwnerContext(context, TriggerTiming.OnDiceSkill))
                Execute();
        }

        protected override void OnEffect()
        {
            if (_usedThisRound || Owner?.Attribute == null) return;
            _usedThisRound = true;

            var a   = Random.Range(1, 7);
            var b   = Random.Range(1, 7);
            var c   = Random.Range(1, 7);
            var sum = a + b + c;

            if (sum >= 14)
            {
                var gain = ResolveBigBlindSafe() * 2;
                Owner.Attribute.Event.CharacterModifyChips.Invoke(gain);
                Owner.Attribute.LuckBonus += 1;
                Debug.Log($"{Owner.CharacterName}  [ExtremeGamble]锟斤拷({a}+{b}+{c})锟斤拷 +{gain}");
                return;
            }

            if (sum >= 9)
            {
                var gain = ResolveBigBlindSafe();
                Owner.Attribute.Event.CharacterModifyChips.Invoke(gain);
                Debug.Log($"{Owner.CharacterName}  [ExtremeGamble]锟斤拷({a}+{b}+{c})锟斤拷 +{gain}");
                return;
            }

            var loss = Mathf.Max(ResolveBigBlindSafe() / 2, Mathf.RoundToInt(Owner.Attribute.Chips * 0.1f));
            Owner.Attribute.Event.CharacterModifyChips.Invoke(-loss);
            Debug.Log($"{Owner.CharacterName}  [ExtremeGamble]锟斤拷({a}+{b}+{c})锟斤拷 -{loss}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class BossMomentumOverclock : BaseCharacterSkill // Boss: 
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.CharacterAfterNewTurnReset.AddListener(OnNewRound);
        }

        private void OnNewRound()
        {
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (DataStream.I?.WorldProgress != null && DataStream.I.WorldProgress.Chapter < 2) return;

            Owner.Attribute.TryGainMomentum(1, "BossOverclock", true);
            Owner.Attribute.TryAddLinkageTag(LinkageTagType.Pressure);
            if (Owner.Enemy != null && Owner.Attribute.Chips < Owner.Enemy.Attribute.Chips)
                Owner.Attribute.TryAddLinkageTag(LinkageTagType.Guard);
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.CharacterAfterNewTurnReset.RemoveListener(OnNewRound);
        }
    }

    public class BossRelentlessRhythm : BaseCharacterSkill // Boss: 
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.TurnStart.AddListener(OnTurnStart);
        }

        private void OnTurnStart(TurnPhaseExternal _)
        {
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (DataStream.I?.WorldProgress != null && DataStream.I.WorldProgress.Chapter < 3) return;
            if (DataStream.I                == null || !DataStream.I.IsCurrentTurnActor(Owner.Attribute)) return;

            Owner.Attribute.NextDiceBonus =  Mathf.Max(Owner.Attribute.NextDiceBonus, 1);
            Owner.Attribute.LuckBonus     += 1;
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.TurnStart.RemoveListener(OnTurnStart);
        }
    }

    public class BossPredatoryRaise : BaseCharacterSkill // Boss: /
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.PlaceBet.AddListener(OnPlaceBet);
        }

        private void OnPlaceBet(CharacterAttribute attr)
        {
            if (attr == Owner?.Attribute) Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (DataStream.I?.WorldProgress != null && DataStream.I.WorldProgress.Chapter < 2) return;

            if (Owner.Attribute.ActionType is ActionType.Raise or ActionType.AllIn)
            {
                Owner.Attribute.TryGainMomentum(1, "BossPredatoryRaise", true);
                Owner.Attribute.TryAddLinkageTag(LinkageTagType.Pressure);
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.PlaceBet.RemoveListener(OnPlaceBet);
        }
    }

    public class BossFinaleBlitz : BaseCharacterSkill // Boss: 
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.CharacterAfterNewTurnReset.AddListener(OnNewRound);
        }

        private void OnNewRound()
        {
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (DataStream.I?.WorldProgress != null && DataStream.I.WorldProgress.Chapter < 3) return;
            if (!IsFinisherWindow()) return;

            Owner.Attribute.TryGainMomentum(1, "BossFinaleBlitz", true);
            Owner.Attribute.TryAddLinkageTag(LinkageTagType.Chaos);
            Owner.Attribute.NextDiceBonus = Mathf.Max(Owner.Attribute.NextDiceBonus, 1);
        }

        private bool IsFinisherWindow()
        {
            var wp = DataStream.I?.WorldProgress;
            if (wp == null || !wp.CurrentIsBoss) return false;

            var enemy = Owner?.Enemy?.Attribute;
            if (enemy == null) return false;

            var roundIndex = Mathf.Max(1, wp.LastRoundIndex + 1);
            var selfChips  = Mathf.Max(0, Owner.Attribute.Chips);
            var enemyChips = Mathf.Max(0, enemy.Chips);
            var total      = Mathf.Max(1, selfChips + enemyChips);
            var selfShare  = selfChips / (float)total;

            return roundIndex >= 5 || selfShare < 0.42f;
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.CharacterAfterNewTurnReset.RemoveListener(OnNewRound);
        }
    }

    public class BossOpeningProbe : BaseCharacterSkill // Boss: 锟斤拷
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.CharacterAfterNewTurnReset.AddListener(OnNewRound);
        }

        private void OnNewRound()
        {
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute            == null || !Owner.IsBoss) return;
            if (DataStream.I?.WorldProgress != null && DataStream.I.WorldProgress.Chapter < 2) return;
            if (!IsOpeningWindow()) return;

            Owner.Attribute.TryAddLinkageTag(LinkageTagType.Insight);
            Owner.Attribute.NextDiceBonus =  Mathf.Max(Owner.Attribute.NextDiceBonus, 1);
            Owner.Attribute.LuckBonus     += 1;
        }

        private bool IsOpeningWindow()
        {
            var wp = DataStream.I?.WorldProgress;
            if (wp == null || !wp.CurrentIsBoss) return false;

            var enemy = Owner?.Enemy?.Attribute;
            if (enemy == null) return false;

            var roundIndex = Mathf.Max(1, wp.LastRoundIndex + 1);
            var selfChips  = Mathf.Max(0, Owner.Attribute.Chips);
            var enemyChips = Mathf.Max(0, enemy.Chips);
            var total      = Mathf.Max(1, selfChips + enemyChips);
            var selfShare  = selfChips / (float)total;

            return roundIndex <= 2 && selfShare >= 0.48f;
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.CharacterAfterNewTurnReset.RemoveListener(OnNewRound);
        }
    }

    public class BossMidfightClamp : BaseCharacterSkill // Boss: 
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.CharacterAfterNewTurnReset.AddListener(OnNewRound);
        }

        private void OnNewRound()
        {
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute            == null || !Owner.IsBoss) return;
            if (DataStream.I?.WorldProgress != null && DataStream.I.WorldProgress.Chapter < 3) return;
            if (!IsMidfightWindow()) return;

            Owner.Attribute.TryGainMomentum(1, "BossMidfightClamp", true);
            Owner.Attribute.TryAddLinkageTag(LinkageTagType.Pressure);
            if (Owner.Enemy != null && Owner.Attribute.Chips < Owner.Enemy.Attribute.Chips)
                Owner.Attribute.TryAddLinkageTag(LinkageTagType.Guard);
        }

        private bool IsMidfightWindow()
        {
            var wp = DataStream.I?.WorldProgress;
            if (wp == null || !wp.CurrentIsBoss) return false;

            var enemy = Owner?.Enemy?.Attribute;
            if (enemy == null) return false;

            var roundIndex = Mathf.Max(1, wp.LastRoundIndex + 1);
            var selfChips  = Mathf.Max(0, Owner.Attribute.Chips);
            var enemyChips = Mathf.Max(0, enemy.Chips);
            var total      = Mathf.Max(1, selfChips + enemyChips);
            var selfShare  = selfChips / (float)total;

            var opening  = roundIndex <= 2 && selfShare >= 0.48f;
            var finisher = roundIndex >= 5 || selfShare < 0.42f;
            return !opening && !finisher;
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.CharacterAfterNewTurnReset.RemoveListener(OnNewRound);
        }
    }

    public class RhythmGuard : BaseCharacterSkill // Passive: gain guard tempo when behind.
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        }

        private void OnSkillTrigger(SkillTriggerContext context)
        {
            if (!IsOwnerContext(context, TriggerTiming.OnRoundStart)) return;
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (DataStream.I?.WorldProgress != null && DataStream.I.WorldProgress.Chapter < 2) return;

            var enemy  = Owner.Enemy?.Attribute;
            var behind = enemy != null && Owner.Attribute.Chips < enemy.Chips;
            if (behind)
            {
                Owner.Attribute.TryGainMomentum(1, "RhythmGuard", true);
                Owner.Attribute.TryAddLinkageTag(LinkageTagType.Guard);
            }
            else
            {
                Owner.Attribute.TryAddLinkageTag(LinkageTagType.Insight);
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class FinalStand : BaseCharacterSkill // Passive: extra tempo when low on chips.
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.TurnStart.AddListener(OnTurnStart);
        }

        private void OnTurnStart(TurnPhaseExternal _)
        {
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute == null) return;
            if (DataStream.I?.WorldProgress != null && DataStream.I.WorldProgress.Chapter < 3) return;
            if (DataStream.I                == null || !DataStream.I.IsCurrentTurnActor(Owner.Attribute)) return;

            var baseChips = Mathf.Max(1, Owner.Attribute.Data.f_Chips);
            if (Owner.Attribute.Chips > Mathf.RoundToInt(baseChips * 0.35f))
                return;

            Owner.Attribute.TryGainMomentum(1, "FinalStand", true);
            Owner.Attribute.NextDiceBonus = Mathf.Max(Owner.Attribute.NextDiceBonus, 1);
            Owner.Attribute.TryAddLinkageTag(LinkageTagType.Guard);
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.TurnStart.RemoveListener(OnTurnStart);
        }
    }
}

```
