using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkillSystem
{
    /// <summary>
    ///     Manages active buffs on one GameObject.
    /// </summary>
    public class BuffManager : MonoBehaviour
    {
        [Tooltip("Current active Buff instances.")]
        public List<BuffInstance> activeBuffs = new();

        /// <summary>
        ///     Adds a buff, stacking and refreshing duration when the same buff already exists.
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
        ///     Removes all stacks of a buff.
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
        ///     Reduces buff stacks and removes the buff when stacks reach zero.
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
        ///     Ticks round-based buff durations.
        /// </summary>
        public void TickByRound(int amount = 1)
        {
            TickInternal(BuffDurationType.ByRound, amount);
        }

        /// <summary>
        ///     Ticks game-state-based buff durations.
        /// </summary>
        public void TickByGameState(int amount = 1)
        {
            TickInternal(BuffDurationType.ByGameState, amount);
        }

        /// <summary>
        ///     Ticks match-based buff durations.
        /// </summary>
        public void TickByMatch(int amount = 1)
        {
            TickInternal(BuffDurationType.ByMatch, amount);
        }

        /// <summary>
        ///     Ticks turn-step-based buff durations.
        /// </summary>
        public void TickByTurn(int amount = 1)
        {
            TickInternal(BuffDurationType.ByTurn, amount);
        }

        private void TickInternal(BuffDurationType tickType, int amount = 1)
        {
            for (var i = activeBuffs.Count - 1; i >= 0; i--)
            {
                var inst = activeBuffs[i];
                if (inst.definition                            == null) continue;
                if ((inst.definition.durationTypes & tickType) != tickType) continue;

                inst.definition.OnTick(gameObject, inst);

                inst.Reduce(tickType, amount);

                if (inst.IsExpired())
                {
                    inst.definition.OnRemove(gameObject, inst);
                    activeBuffs.RemoveAt(i);
                }
            }
        }

        /// <summary>
        ///     Checks whether a buff is active.
        /// </summary>
        public bool HasBuff(string buffId)
        {
            return activeBuffs.Exists(b => b.definition != null && b.definition.buffId == buffId);
        }

        /// <summary>
        ///     Gets the active buff instance.
        /// </summary>
        public BuffInstance GetBuff(string buffId)
        {
            return activeBuffs.Find(b => b.definition != null && b.definition.buffId == buffId);
        }
    }
}
