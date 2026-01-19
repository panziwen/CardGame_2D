using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkillSystem
{
    /// <summary>
    /// 管理单个实体（GameObject）上的 buffs。
    /// 挂到需要管理 buff 的对象上（例如角色、卡牌容器等）。
    /// </summary>
    public class BuffManager : MonoBehaviour
    {
        [Tooltip("当前 active 的 Buff 实例列表")]
        public List<BuffInstance> activeBuffs = new List<BuffInstance>();

        /// <summary>
        /// 添加一个 buff 到 owner（this.gameObject）。
        /// 如果可叠加并且已有同 id 的 buff，则增加层数并重置持续时间（可根据需求调整策略）。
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

                // 重置持续时间到默认（如果 defaultDuration <=0 则保持无限）
                exist.remainingDuration = def.defaultDuration <= 0 ? -1 : def.defaultDuration;
                def.OnApply(gameObject, exist);
                return exist;
            }

            var inst = new BuffInstance(def, stacks);
            activeBuffs.Add(inst);
            def.OnApply(gameObject, inst);
            return inst;
        }

        /// <summary>
        /// 移除 buff（全部层数）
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
        /// 减少某 buff 的层数。如果层数降到 0，则移除。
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
        /// 按“大回合”推进：遍历所有按 ByRound 的 buff，减少 remainingDuration 并在到期时移除。
        /// 调用时机请由游戏主循环或回合控制器调用（例如每个大回合结束时）。
        /// </summary>
        public void TickByRound()
        {
            TickInternal(BuffDurationType.ByRound);
        }

        /// <summary>
        /// 按“游戏状态”推进：遍历所有按 ByGameState 的 buff，减少 remainingDuration 并在到期时移除。
        /// 例如每次 Bet、每次 Draw 等事件触发时调用。
        /// </summary>
        public void TickByGameState()
        {
            TickInternal(BuffDurationType.ByGameState);
        }

        private void TickInternal(BuffDurationType tickType)
        {
            // 使用倒序遍历以便安全移除
            for (int i = activeBuffs.Count - 1; i >= 0; i--)
            {
                var inst = activeBuffs[i];
                if (inst.definition == null) continue;
                if (inst.definition.durationType != tickType) continue;

                // 调用 OnTick 回调
                inst.definition.OnTick(gameObject, inst);

                if (inst.remainingDuration == -1) continue; // 无限时长

                inst.remainingDuration -= 1;
                if (inst.remainingDuration <= 0)
                {
                    inst.definition.OnRemove(gameObject, inst);
                    activeBuffs.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// 检查当前是否有某个 buff
        /// </summary>
        public bool HasBuff(string buffId)
        {
            return activeBuffs.Exists(b => b.definition != null && b.definition.buffId == buffId);
        }

        /// <summary>
        /// 获取 buff 实例
        /// </summary>
        public BuffInstance GetBuff(string buffId)
        {
            return activeBuffs.Find(b => b.definition != null && b.definition.buffId == buffId);
        }
    }
}
