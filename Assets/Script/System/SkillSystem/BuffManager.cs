using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkillSystem
{
    /// <summary>
    ///     管理单个实体（GameObject）上的 buffs。
    ///     挂到需要管理 buff 的对象上（例如角色、卡牌容器等）。
    /// </summary>
    public class BuffManager : MonoBehaviour
    {
        [Tooltip("当前 active 的 Buff 实例列表")] public List<BuffInstance> activeBuffs = new();

        /// <summary>
        ///     添加一个 buff 到 owner（this.gameObject）。
        ///     如果可叠加并且已有同 id 的 buff，则增加层数并重置持续时间（可根据需求调整策略）。
        /// </summary>
        public BuffInstance AddBuff(BuffDefinition def, int stacks = 1)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));

            var exist = activeBuffs.Find(b => b.definition != null && b.definition.buffId == def.buffId);
            if (exist != null)
            {
                if (def.stackable)
                {
                    if (def.maxStacks > 0)
                        exist.stacks = Math.Min(def.maxStacks, exist.stacks + stacks);
                    else
                        exist.stacks += stacks;
                }

                // 重置所有启用轴的持续时间到定义的默认值
                if ((def.durationTypes & BuffDurationType.ByRound) == BuffDurationType.ByRound)
                    exist.remainingRoundDuration = def.defaultRoundDuration <= 0 ? -1 : def.defaultRoundDuration;
                if ((def.durationTypes & BuffDurationType.ByGameState) == BuffDurationType.ByGameState)
                    exist.remainingGameStateDuration =
                        def.defaultGameStateDuration <= 0 ? -1 : def.defaultGameStateDuration;
                if ((def.durationTypes & BuffDurationType.ByMatch) == BuffDurationType.ByMatch)
                    exist.remainingMatchDuration = def.defaultMatchDuration <= 0 ? -1 : def.defaultMatchDuration;
                if ((def.durationTypes & BuffDurationType.ByTurn) == BuffDurationType.ByTurn)
                    exist.remainingTurnDuration = def.defaultTurnDuration <= 0 ? -1 : def.defaultTurnDuration;

                def.OnApply(gameObject, exist);
                return exist;
            }

            var inst = new BuffInstance(def, stacks);
            activeBuffs.Add(inst);
            def.OnApply(gameObject, inst);
            return inst;
        }

        /// <summary>
        ///     移除 buff（全部层数）
        /// </summary>
        public bool RemoveBuff(string buffId)
        {
            var idx = activeBuffs.FindIndex(b => b.definition != null && b.definition.buffId == buffId);
            if (idx >= 0)
            {
                var inst = activeBuffs[idx];
                inst.definition.OnRemove(gameObject, inst);
                activeBuffs.RemoveAt(idx);
                return true;
            }

            return false;
        }

        /// <summary>
        ///     减少某 buff 的层数。如果层数降到 0，则移除。
        /// </summary>
        public bool ReduceStacks(string buffId, int reduceBy = 1)
        {
            var inst = activeBuffs.Find(b => b.definition != null && b.definition.buffId == buffId);
            if (inst == null) return false;
            inst.stacks -= reduceBy;
            if (inst.stacks <= 0)
            {
                RemoveBuff(buffId);
                return true;
            }

            return true;
        }

        /// <summary>
        ///     按“大回合”推进：调用此方法以减少所有按 ByRound 的 buff 的剩余 round 时长。
        ///     调用时机请由游戏主循环或回合控制器调用（例如每个大回合结束时）。
        /// </summary>
        public void TickByRound(int amount = 1)
        {
            TickInternal(BuffDurationType.ByRound, amount);
        }

        /// <summary>
        ///     按“游戏状态”推进：例如每次 Bet、每次 Draw 等事件触发时调用。
        /// </summary>
        public void TickByGameState(int amount = 1)
        {
            TickInternal(BuffDurationType.ByGameState, amount);
        }

        /// <summary>
        ///     按“比赛/牌局”推进：当一场牌局结束并进入下一场时调用（用于像“接下来的几场牌局”这样的效果）。
        /// </summary>
        public void TickByMatch(int amount = 1)
        {
            TickInternal(BuffDurationType.ByMatch, amount);
        }

        /// <summary>
        ///     按“回合/步”推进：回合内细粒度推进（可选）。
        /// </summary>
        public void TickByTurn(int amount = 1)
        {
            TickInternal(BuffDurationType.ByTurn, amount);
        }

        private void TickInternal(BuffDurationType tickType, int amount = 1)
        {
            // 使用倒序遍历以便安全移除
            for (var i = activeBuffs.Count - 1; i >= 0; i--)
            {
                var inst = activeBuffs[i];
                if (inst.definition                            == null) continue;
                if ((inst.definition.durationTypes & tickType) != tickType) continue;

                // 对应轴触发 OnTick（默认实现为空）
                inst.definition.OnTick(gameObject, inst);

                // 如果该轴是有限的，则减少
                inst.Reduce(tickType, amount);

                // 如果实例认为已到期（参见 BuffInstance.IsExpired），则移除
                if (inst.IsExpired())
                {
                    inst.definition.OnRemove(gameObject, inst);
                    activeBuffs.RemoveAt(i);
                }
            }
        }

        /// <summary>
        ///     检查当前是否有某个 buff
        /// </summary>
        public bool HasBuff(string buffId)
        {
            return activeBuffs.Exists(b => b.definition != null && b.definition.buffId == buffId);
        }

        /// <summary>
        ///     获取 buff 实例
        /// </summary>
        public BuffInstance GetBuff(string buffId)
        {
            return activeBuffs.Find(b => b.definition != null && b.definition.buffId == buffId);
        }
    }
}
