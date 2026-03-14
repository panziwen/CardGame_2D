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

    public class HotHand : BaseCharacterSkill // 每局第一次掷骰时，点数自动 + 1（最高不超过6）。                          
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
                Debug.Log($"{Owner.CharacterName} 触发 [HotHand]，下一次掷骰点数 +1");
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.DiceTurn.RemoveListener(OnDiceTurn);
        }
    }

    public class OpeningArcana : BaseCharacterSkill // 每局开始时额外获得一张魔法牌（持牌上限仍受规则限制）。                   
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
                              ? $"{Owner.CharacterName} 触发 [OpeningArcana]，获得一张魔法卡"
                              : $"{Owner.CharacterName} 触发 [OpeningArcana]，但魔法卡栏已满或卡池为空");
                Owner.Attribute.OpeningArcanaBonusGiven = true;
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.CharacterAfterNewTurnReset.RemoveListener(OnNewRound);
        }
    }

    public class DesperationRaise : BaseCharacterSkill // 筹码量低于初始值50 % 时，单回合最大下注额提升20 %。             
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
                    Debug.Log($"{Owner.CharacterName} 触发 [DesperationRaise]，最大下注额提升 20%");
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

    public class FutureGlimpse : BaseCharacterSkill // 公共牌翻开前，有10 % 概率提前窥视下一张公共牌。                    
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.TableCallCard.AddListener(OnTableCallCard);
        }

        private void OnTableCallCard(GameState state)
        {
            // 在发 Flop, Turn, River 之前尝试触发
            if (state == GameState.DealHoleCards || state == GameState.DealFlop ||
                state == GameState.DealTurn) Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && !Owner.Attribute.FutureGlimpseTriggered)
                if (Random.value < 0.1f)
                {
                    Owner.Attribute.FutureGlimpseTriggered = true;
                    // 逻辑：窥视下一张公共牌。这里需要通知 UI 显示下一张牌。
                    Debug.Log($"{Owner.CharacterName} 触发 [FutureGlimpse]，窥视下一张公共牌");
                    // 假设 GlobalEventCenter 有相关事件，或者直接修改状态
                    // Owner.Attribute.LoseVision = false; // 确保没有失去视野
                }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null) GlobalEventCenter.TableCallCard.RemoveListener(OnTableCallCard);
        }
    }

    public class MisfortuneImmunity : BaseCharacterSkill // 每次掷出负面效果骰时，有25 % 概率免除该效果。                
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.MisfortuneImmunityRate = 0.25f;
                Debug.Log($"{Owner.CharacterName} 激活 [MisfortuneImmunity]，负面骰子免除率 25%");
            }
        }
    }

    public class BonusJoker : BaseCharacterSkill // 每局可额外获得一次鬼牌使用机会（每局限用一次）。                         
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ExtraJokerCount = 1;
                Debug.Log($"{Owner.CharacterName} 获得额外鬼牌机会");
            }
        }
    }

    public class FateRewrite : BaseCharacterSkill // 能随机改变一张手牌为任何一种类型的牌（如转为同花顺等）。                    
    {
        protected override void OnInit()
        {
            // 这种主动技能通常需要某种触发，如果是被动库，可能也是赋予某种标记
            base.OnInit();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.CanRewriteFate = true;
                Debug.Log($"{Owner.CharacterName} 获得命运重写能力");
            }
        }
    }

    public class LifeExchange : BaseCharacterSkill // 可以使用一次交换手牌的机会，且可以使用魔法牌再生生命值。                   
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.CanExchangeLife = true;
                Debug.Log($"{Owner.CharacterName} 获得生命交换能力");
            }
        }
    }

    public class PickpocketRoll : BaseCharacterSkill // 每轮掷骰时，有概率偷取其他玩家的筹码或魔法牌。                      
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
                if (Random.value < 0.15f) // 假设基础 15% 概率
                {
                    var stolen = 50; // 假设偷 50 筹码
                    Owner.Enemy.Attribute.Event.CharacterModifyChips.Invoke(-stolen);
                    Owner.Attribute.Event.CharacterModifyChips.Invoke(stolen);
                    Debug.Log($"{Owner.CharacterName} 偷取了 {Owner.Enemy.CharacterName} 的 {stolen} 筹码");
                }
        }
    }

    public class ChaosRedistribution : BaseCharacterSkill // 通过骰子随机改变筹码和卡牌的分配，使对手迷惑。                 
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
                // 逻辑：随机交换部分筹码
                var totalChips = Owner.Attribute.Chips + Owner.Enemy.Attribute.Chips;
                var ratio      = Random.Range(0.4f, 0.6f);
                var newChips   = (int)(totalChips * ratio);
                Owner.Attribute.Chips       = newChips;
                Owner.Enemy.Attribute.Chips = totalChips - newChips;
                Debug.Log($"{Owner.CharacterName} 触发 [ChaosRedistribution]，重新分配筹码");
            }
        }
    }

    public class JokerOverride : BaseCharacterSkill // 能够使用额外的两次鬼牌替代其他的行动，能显著影响局面。                   
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ExtraJokerCount += 2;
                Debug.Log($"{Owner.CharacterName} 触发 [JokerOverride]，获得 2 次额外鬼牌机会");
            }
        }
    }

    public class RoundCalculator : BaseCharacterSkill // 具备利用每轮结束后所有玩家筹码和牌局情况的特殊技能。                  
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
                Debug.Log($"{Owner.CharacterName} 触发 [RoundCalculator]：局势劣势，获得补偿筹码 {bonus} 与运气+1");
                return;
            }

            Owner.Attribute.MisfortuneImmunityRate = Mathf.Max(Owner.Attribute.MisfortuneImmunityRate, 0.1f);
            Debug.Log($"{Owner.CharacterName} 触发 [RoundCalculator]：局势平稳，负面免疫率提升到 {Owner.Attribute.MisfortuneImmunityRate:P0}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter == null) return;
            GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
            GlobalEventCenter.GameFlowEndRound.RemoveListener(OnRoundEnd);
        }
    }

    public class ArcaneProfit : BaseCharacterSkill // 偶尔使用魔法牌，帮助玩家获取更多筹码。                            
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
            Debug.Log($"{Owner.CharacterName} 触发 [ArcaneProfit]：魔法回利 +{rebate}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class StrategicDice : BaseCharacterSkill // 擅长使用随机骰子，改变局势，增强策略性。                          
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.LuckBonus += 1;
                Debug.Log($"{Owner.CharacterName} 触发 [StrategicDice]，运气 +1");
            }
        }
    }

    public class FieldController : BaseCharacterSkill // 专注于控制局势，偶尔使用鬼牌。                             
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
                // 逻辑：每局有 15% 概率获得一张鬼牌
                if (Random.value < 0.15f)
                {
                    Owner.Attribute.ExtraJokerCount += 1;
                    Debug.Log($"{Owner.CharacterName} 触发 [FieldController]，获得鬼牌");
                }
        }
    }

    public class ProfitSelection : BaseCharacterSkill // 通过骰子选择能够增加收入的手段。                            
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
                    Debug.Log($"{Owner.CharacterName} 触发 [ProfitSelection]：稳健收益 +{chips}，运气+1");
                    return;
                }
                case 1:
                {
                    var gotMagic = Owner.Attribute.TryAddRandomMagicCard();
                    if (gotMagic)
                    {
                        Debug.Log($"{Owner.CharacterName} 触发 [ProfitSelection]：获得额外魔法卡");
                    }
                    else
                    {
                        var chips = Mathf.Max(15, ResolveBigBlindSafe() / 3);
                        Owner.Attribute.Event.CharacterModifyChips.Invoke(chips);
                        Debug.Log($"{Owner.CharacterName} 触发 [ProfitSelection]：魔法卡栏已满，转为筹码 +{chips}");
                    }

                    return;
                }
                default:
                    Owner.Attribute.NextDiceBonus          += 1;
                    Owner.Attribute.MisfortuneImmunityRate =  Mathf.Max(Owner.Attribute.MisfortuneImmunityRate, 0.2f);
                    Debug.Log($"{Owner.CharacterName} 触发 [ProfitSelection]：强化下一次骰子并提升负面免疫");
                    return;
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class GrandTheft : BaseCharacterSkill // 擅长偷窃玩家的魔法牌或筹码。                                   
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
            {
                var stolen = 100;
                Owner.Enemy.Attribute.Event.CharacterModifyChips.Invoke(-stolen);
                Owner.Attribute.Event.CharacterModifyChips.Invoke(stolen);
                Debug.Log($"{Owner.CharacterName} 触发 [GrandTheft]，偷取 100 筹码");
            }
        }
    }

    public class LuckyMomentCharacter : BaseCharacterSkill // 在某些关键时刻使用幸运骰子，增加成功概率。                           
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ApplyLuckyMomentNextRound();
                Debug.Log($"{Owner.CharacterName} 触发 [LuckyMomentCharacter]");
            }
        }
    }

    public class DiceSuppression : BaseCharacterSkill // 会根据骰子的结果调整牌局进程，并减少敌人的筹码。                    
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
            {
                var reduce = 30;
                Owner.Enemy.Attribute.Event.CharacterModifyChips.Invoke(-reduce);
                Debug.Log($"{Owner.CharacterName} 触发 [DiceSuppression]，对手筹码 -30");
            }
        }
    }

    public class AdvancedTactics : BaseCharacterSkill // 依赖高级骰子，频繁交换卡牌或公共牌，擅长战术。                     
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

            Debug.Log($"{Owner.CharacterName} 触发 [AdvancedTactics]：优化自身手牌({upgradedSelf})，扰动对手({disturbedEnemy})");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class DoubleGain : BaseCharacterSkill // 每回合有一次翻倍机会来增加自己得到的筹码。                            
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
            Debug.Log($"{Owner.CharacterName} 触发 [DoubleGain]：本轮翻倍收益 +{reward}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class CardBurglar : BaseCharacterSkill // 擅长盗取其他玩家的卡牌。                                    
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
                      $"{Owner.CharacterName} 触发 [CardBurglar]：偷走对手一张牌({stolenCard?.Suit}-{stolenCard?.NumberInt})，并获得筹码 +{chips}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class StateMorph : BaseCharacterSkill // 能随机改变对局中的牌面，变换成另一种状态。                            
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

            Debug.Log($"{Owner.CharacterName} 触发 [StateMorph]：{(affectSelf ? "重塑自身牌面" : "扰乱对手牌面")} ({changed})");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class RiskMastery : BaseCharacterSkill // 控制风险，高回报的决策，能够增加自己赢得一轮的概率。                      
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.LuckBonus += 2;
                Debug.Log($"{Owner.CharacterName} 触发 [RiskMastery]，运气 +2");
            }
        }
    }

    public class VictoryRecovery : BaseCharacterSkill // 每次获胜后可以恢复部分筹码。                              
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
            Debug.Log($"{Owner.CharacterName} 触发 [VictoryRecovery]：胜利回补筹码 +{recover}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter == null) return;
            GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
            GlobalEventCenter.GameFlowEndRound.RemoveListener(OnRoundEnd);
        }
    }

    public class ShadowTrade : BaseCharacterSkill // 能通过不可预知的方式出售卡牌，增加对局难度。                          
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
                      $"{Owner.CharacterName} 触发 [ShadowTrade]：出售 {soldCard.Suit}-{soldCard.NumberInt}，获得筹码 +{payout}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class BehaviorManipulation : BaseCharacterSkill // 通过观察并调整对方的行动，使自己的计划得以实施。               
    {
        protected override void OnEffect()
        {
            // 逻辑：强制对手只能跟注一轮
            if (Owner?.Enemy?.Attribute != null)
            {
                Owner.Enemy.Attribute.OnlyCall = true;
                Debug.Log($"{Owner.CharacterName} 触发 [BehaviorManipulation]，限制对手行动");
            }
        }
    }

    public class RandomEvent : BaseCharacterSkill // 每回合增加一个随机事件，可能有正负效果。                            
    {
        protected override void OnEffect()
        {
            if (Random.value < 0.5f)
                Debug.Log("触发了正面随机事件");
            else
                Debug.Log("触发了负面随机事件");
        }
    }

    public class LimitedTelepathy : BaseCharacterSkill // 提前知道某个玩家的手牌，但在某些情况下受到限制。                   
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                var card = Owner.Enemy.Attribute.HandCards.FirstOrDefault();
                if (card != null) Debug.Log($"{Owner.CharacterName} 窥视到对手的一张牌: {card.Suit} {card.NumberInt}");
            }
        }
    }

    public class JokerSaboteur : BaseCharacterSkill // 专门用鬼牌来改变游戏的结果，打乱其他玩家的局势。                      
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                Owner.Enemy.Attribute.LuckBonus -= 1;
                Debug.Log($"{Owner.CharacterName} 触发 [JokerSaboteur]，降低对手运气");
            }
        }
    }

    public class PhantomTrick : BaseCharacterSkill // 会不定期制造幻象，阻碍玩家对局判断。                             
    {
        protected override void OnEffect()
        {
            if (Owner?.Enemy?.Attribute != null)
            {
                Owner.Enemy.Attribute.ApplyLoseVision();
                Debug.Log($"{Owner.CharacterName} 触发 [PhantomTrick]，干扰对手视野");
            }
        }
    }

    public class FortuneAura : BaseCharacterSkill // 具有较强的骰子运气，并能给自己带来更多的筹码和机会。                      
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.LuckBonus += 2;
                Owner.Attribute.Event.CharacterModifyChips.Invoke(20);
                Debug.Log($"{Owner.CharacterName} 触发 [FortuneAura]，运气 +2，筹码 +20");
            }
        }
    }

    public class JokerTyrant : BaseCharacterSkill // 大部分时间使用鬼牌，能够控制牌局进程并掌控玩家的资源。                     
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ExtraJokerCount += 3;
                Debug.Log($"{Owner.CharacterName} 触发 [JokerTyrant]，获得 3 次鬼牌机会");
            }
        }
    }

    public class RuleBender : BaseCharacterSkill // 多次使用魔法牌来改变游戏规则，拥有多面骰子来调整战局。                      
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
                Debug.Log($"{Owner.CharacterName} 触发 [RuleBender]：回合开始重写规则，强化资源上限");
            }

            if (_pendingDiceSkill)
            {
                _pendingDiceSkill                =  false;
                Owner.Attribute.ConvertBadToGood =  true;
                Owner.Attribute.NextDiceBonus    += 1;
                Debug.Log($"{Owner.CharacterName} 触发 [RuleBender]：骰子规则扭转，负面转正面并获得额外点数");
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class PositiveBias : BaseCharacterSkill // 通过幸运骰子提升事件的正向结果，强大的控制力，能够逆转局势。                 
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null)
            {
                Owner.Attribute.ConvertBadToGood = true;
                Debug.Log($"{Owner.CharacterName} 触发 [PositiveBias]，所有负面转正面");
            }
        }
    }

    public class ResourceSwap : BaseCharacterSkill // 通过交换玩家的卡牌、筹码或魔法牌来扰乱对手，掌握局势的力量。                 
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
            {
                // 简单的筹码交换逻辑
                var myChips = Owner.Attribute.Chips;
                Owner.Attribute.Chips       = Owner.Enemy.Attribute.Chips;
                Owner.Enemy.Attribute.Chips = myChips;
                Debug.Log($"{Owner.CharacterName} 触发 [ResourceSwap]，交换双方筹码");
            }
        }
    }

    public class BlankFaceBluff : BaseCharacterSkill // 能够在每个回合用独特的规则影响玩家的选择，并擅长利用“空白”骰面来欺骗。         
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
            Debug.Log($"{Owner.CharacterName} 触发 [BlankFaceBluff]：欺骗成功，压制对手决策");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class ExtremeGamble : BaseCharacterSkill // 通过极度冒险和高风险策略，每回合有机会进行一次多重掷骰，可能改变全局。       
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
                Debug.Log($"{Owner.CharacterName} 触发 [ExtremeGamble]：高风险成功({a}+{b}+{c})，收益 +{gain}");
                return;
            }

            if (sum >= 9)
            {
                var gain = ResolveBigBlindSafe();
                Owner.Attribute.Event.CharacterModifyChips.Invoke(gain);
                Debug.Log($"{Owner.CharacterName} 触发 [ExtremeGamble]：中等收益({a}+{b}+{c})，筹码 +{gain}");
                return;
            }

            var loss = Mathf.Max(ResolveBigBlindSafe() / 2, Mathf.RoundToInt(Owner.Attribute.Chips * 0.1f));
            Owner.Attribute.Event.CharacterModifyChips.Invoke(-loss);
            Debug.Log($"{Owner.CharacterName} 触发 [ExtremeGamble]：冒险失败({a}+{b}+{c})，筹码 -{loss}");
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        }
    }

    public class BossMomentumOverclock : BaseCharacterSkill // Boss: 每回合开始获得动量并施加压力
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

    public class BossRelentlessRhythm : BaseCharacterSkill // Boss: 自己回合获得骰子节奏优势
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
            if (DataStream.I == null || !DataStream.I.IsCurrentTurnActor(Owner.Attribute)) return;

            Owner.Attribute.NextDiceBonus = Mathf.Max(Owner.Attribute.NextDiceBonus, 1);
            Owner.Attribute.LuckBonus     += 1;
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
                GlobalEventCenter.TurnStart.RemoveListener(OnTurnStart);
        }
    }

    public class BossPredatoryRaise : BaseCharacterSkill // Boss: 加注/全下时获得压制动量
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

    public class BossFinaleBlitz : BaseCharacterSkill // Boss: 终盘强化节奏与混沌压力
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

    public class BossOpeningProbe : BaseCharacterSkill // Boss: 开局试探节奏，强化洞察与骰面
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
            if (Owner?.Attribute == null || !Owner.IsBoss) return;
            if (DataStream.I?.WorldProgress != null && DataStream.I.WorldProgress.Chapter < 2) return;
            if (!IsOpeningWindow()) return;

            Owner.Attribute.TryAddLinkageTag(LinkageTagType.Insight);
            Owner.Attribute.NextDiceBonus = Mathf.Max(Owner.Attribute.NextDiceBonus, 1);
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

    public class BossMidfightClamp : BaseCharacterSkill // Boss: 中盘压迫节奏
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
            if (Owner?.Attribute == null || !Owner.IsBoss) return;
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
            if (DataStream.I == null || !DataStream.I.IsCurrentTurnActor(Owner.Attribute)) return;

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
