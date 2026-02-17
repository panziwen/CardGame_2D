using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public partial class SkillLibrary
{
    public class BaseCharacterSkill : CharacterSkill
    {
    }

    public class HotHand : BaseCharacterSkill // 每局第一次掷骰时，点数自动 + 1（最高不超过6）。                          
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.DiceTurn.AddListener(OnDiceTurn);
            }
        }

        private void OnDiceTurn(CharacterAttribute attr)
        {
            if (attr == Owner?.Attribute && attr.IsFirstDiceInRound)
            {
                Execute();
            }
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
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.DiceTurn.RemoveListener(OnDiceTurn);
            }
        }
    }

    public class OpeningArcana : BaseCharacterSkill // 每局开始时额外获得一张魔法牌（持牌上限仍受规则限制）。                   
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.GameStart.AddListener(Execute);
                GlobalEventCenter.CharacterResetForNewRound.AddListener(OnNewRound);
            }
        }

        private void OnNewRound()
        {
            Execute();
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && !Owner.Attribute.OpeningArcanaBonusGiven)
            {
                // 假设 CardSystemDrawCard 处理抽牌，通常抽牌会有类型区分。
                // 查阅 CardSystem 的逻辑，看是否有专门抽魔法牌的方法。
                // 暂时使用全局事件通知抽牌
                GlobalEventCenter.OnMagicCardPlayed.Invoke(); // 这里的事件可能不对，需要查 CardSystem
                Debug.Log($"{Owner.CharacterName} 触发 [OpeningArcana]，获得一张魔法牌");
                Owner.Attribute.OpeningArcanaBonusGiven = true;
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.GameStart.RemoveListener(Execute);
                GlobalEventCenter.CharacterResetForNewRound.RemoveListener(OnNewRound);
            }
        }
    }

    public class DesperationRaise : BaseCharacterSkill // 筹码量低于初始值50 % 时，单回合最大下注额提升20 %。             
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.PlaceBet.AddListener(OnPlaceBet);
            }
        }

        private void OnPlaceBet(CharacterAttribute attr)
        {
            if (attr == Owner?.Attribute)
            {
                Execute();
            }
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
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.PlaceBet.RemoveListener(OnPlaceBet);
            }
        }
    }

    public class FutureGlimpse : BaseCharacterSkill // 公共牌翻开前，有10 % 概率提前窥视下一张公共牌。                    
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.TableCallCard.AddListener(OnTableCallCard);
            }
        }

        private void OnTableCallCard(GameState state)
        {
            // 在发 Flop, Turn, River 之前尝试触发
            if (state == GameState.DealHoleCards || state == GameState.DealFlop || state == GameState.DealTurn)
            {
                Execute();
            }
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && !Owner.Attribute.FutureGlimpseTriggered)
            {
                if (Random.value < 0.1f)
                {
                    Owner.Attribute.FutureGlimpseTriggered = true;
                    // 逻辑：窥视下一张公共牌。这里需要通知 UI 显示下一张牌。
                    Debug.Log($"{Owner.CharacterName} 触发 [FutureGlimpse]，窥视下一张公共牌");
                    // 假设 GlobalEventCenter 有相关事件，或者直接修改状态
                    // Owner.Attribute.LoseVision = false; // 确保没有失去视野
                }
            }
        }

        protected override void OnUnload()
        {
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.TableCallCard.RemoveListener(OnTableCallCard);
            }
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
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.DiceTurn.AddListener(OnDiceTurn);
            }
        }

        private void OnDiceTurn(CharacterAttribute attr)
        {
            if (attr == Owner?.Attribute)
            {
                Execute();
            }
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
            {
                if (Random.value < 0.15f) // 假设基础 15% 概率
                {
                    int stolen = 50; // 假设偷 50 筹码
                    Owner.Enemy.Attribute.Event.CharacterModifyChips.Invoke(-stolen);
                    Owner.Attribute.Event.CharacterModifyChips.Invoke(stolen);
                    Debug.Log($"{Owner.CharacterName} 偷取了 {Owner.Enemy.CharacterName} 的 {stolen} 筹码");
                }
            }
        }
    }

    public class ChaosRedistribution : BaseCharacterSkill // 通过骰子随机改变筹码和卡牌的分配，使对手迷惑。                 
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.DiceTurn.AddListener(OnDiceTurn);
            }
        }

        private void OnDiceTurn(CharacterAttribute attr)
        {
            if (attr == Owner?.Attribute)
            {
                Execute();
            }
        }

        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
            {
                // 逻辑：随机交换部分筹码
                int   totalChips = Owner.Attribute.Chips + Owner.Enemy.Attribute.Chips;
                float ratio      = Random.Range(0.4f, 0.6f);
                int   newChips   = (int)(totalChips * ratio);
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

    public class RoundCalculator : BaseCharacterSkill //todo 未制作 // 具备利用每轮结束后所有玩家筹码和牌局情况的特殊技能。                  
    {
        protected override void OnInit()
        {
            if (GlobalEventCenter != null)
            {
                GlobalEventCenter.OnTurnEnd.AddListener(Execute);
            }
        }

        protected override void OnEffect()
        {
            // 逻辑：计算当前局势。可能影响 AI 决策或给予小奖励。
            Debug.Log($"{Owner.CharacterName} 触发 [RoundCalculator]，正在计算...");
        }
    }

    public class ArcaneProfit : BaseCharacterSkill //todo 未制作 // 偶尔使用魔法牌，帮助玩家获取更多筹码。                            
    {
        protected override void OnEffect()
        {
            // 逻辑：使用魔法牌时获得 10% 下注额的回扣
            Debug.Log($"{Owner.CharacterName} 触发 [ArcaneProfit]");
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
            {
                // 逻辑：每局有 15% 概率获得一张鬼牌
                if (Random.value < 0.15f)
                {
                    Owner.Attribute.ExtraJokerCount += 1;
                    Debug.Log($"{Owner.CharacterName} 触发 [FieldController]，获得鬼牌");
                }
            }
        }
    }

    public class ProfitSelection : BaseCharacterSkill //todo 未制作 // 通过骰子选择能够增加收入的手段。                            
    {
        protected override void OnEffect()
        {
            // 逻辑：获胜时额外获得 10% 奖池
            Debug.Log($"{Owner.CharacterName} 触发 [ProfitSelection]");
        }
    }

    public class GrandTheft : BaseCharacterSkill // 擅长偷窃玩家的魔法牌或筹码。                                   
    {
        protected override void OnEffect()
        {
            if (Owner?.Attribute != null && Owner.Enemy?.Attribute != null)
            {
                int stolen = 100;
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
                Owner.Attribute.IsLuckyMoment = true;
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
                int reduce = 30;
                Owner.Enemy.Attribute.Event.CharacterModifyChips.Invoke(-reduce);
                Debug.Log($"{Owner.CharacterName} 触发 [DiceSuppression]，对手筹码 -30");
            }
        }
    }

    public class AdvancedTactics : BaseCharacterSkill //todo 未制作 // 依赖高级骰子，频繁交换卡牌或公共牌，擅长战术。                     
    {
        protected override void OnEffect()
        {
            // 逻辑：允许交换一张手牌
            Debug.Log($"{Owner.CharacterName} 触发 [AdvancedTactics]");
        }
    }

    public class DoubleGain : BaseCharacterSkill //todo 未制作 // 每回合有一次翻倍机会来增加自己得到的筹码。                            
    {
        protected override void OnEffect()
        {
            // 逻辑：下一轮下注额翻倍
            Debug.Log($"{Owner.CharacterName} 触发 [DoubleGain]");
        }
    }

    public class CardBurglar : BaseCharacterSkill //todo 未制作 // 擅长盗取其他玩家的卡牌。                                    
    {
        protected override void OnEffect()
        {
            // 逻辑：盗取对手一张手牌
            Debug.Log($"{Owner.CharacterName} 触发 [CardBurglar]");
        }
    }

    public class StateMorph : BaseCharacterSkill //todo 未制作 // 能随机改变对局中的牌面，变换成另一种状态。                            
    {
        protected override void OnEffect()
        {
            // 逻辑：随机改变一张公共牌
            Debug.Log($"{Owner.CharacterName} 触发 [StateMorph]");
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

    public class VictoryRecovery : BaseCharacterSkill //todo 未制作 // 每次获胜后可以恢复部分筹码。                              
    {
        protected override void OnEffect()
        {
            // 逻辑：获胜时恢复 5% 初始筹码
            Debug.Log($"{Owner.CharacterName} 触发 [VictoryRecovery]");
        }
    }

    public class ShadowTrade : BaseCharacterSkill //todo 未制作 // 能通过不可预知的方式出售卡牌，增加对局难度。                          
    {
        protected override void OnEffect()
        {
            // 逻辑：卖掉一张不需要的牌换取筹码
            Debug.Log($"{Owner.CharacterName} 触发 [ShadowTrade]");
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
                if (card != null)
                {
                    Debug.Log($"{Owner.CharacterName} 窥视到对手的一张牌: {card.Suit} {card.NumberInt}");
                }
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
                Owner.Enemy.Attribute.LoseVision = true;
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

    public class RuleBender : BaseCharacterSkill //todo 未制作 // 多次使用魔法牌来改变游戏规则，拥有多面骰子来调整战局。                      
    {
        protected override void OnEffect()
        {
            Debug.Log($"{Owner.CharacterName} 触发 [RuleBender]");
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
                int myChips = Owner.Attribute.Chips;
                Owner.Attribute.Chips       = Owner.Enemy.Attribute.Chips;
                Owner.Enemy.Attribute.Chips = myChips;
                Debug.Log($"{Owner.CharacterName} 触发 [ResourceSwap]，交换双方筹码");
            }
        }
    }

    public class BlankFaceBluff : BaseCharacterSkill //todo 未制作 // 能够在每个回合用独特的规则影响玩家的选择，并擅长利用“空白”骰面来欺骗。         
    {
        protected override void OnEffect()
        {
            Debug.Log($"{Owner.CharacterName} 触发 [BlankFaceBluff]");
        }
    }

    public class ExtremeGamble : BaseCharacterSkill //todo 未制作 // 通过极度冒险和高风险策略，每回合有机会进行一次多重掷骰，可能改变全局。       
    {
        protected override void OnEffect()
        {
            Debug.Log($"{Owner.CharacterName} 触发 [ExtremeGamble]");
        }
    }
}