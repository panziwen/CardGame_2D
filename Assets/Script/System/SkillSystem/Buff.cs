using System;
using UnityEngine;

namespace SkillSystem
{
    /// <summary>
    ///     Duration axes for buff ticking. Flags can be combined when one buff needs multiple timing axes.
    /// </summary>
    [Flags]
    public enum BuffDurationType
    {
        None        = 0,
        ByRound     = 1 << 0,
        ByGameState = 1 << 1,
        ByMatch     = 1 << 2,
        ByTurn      = 1 << 3
    }

    /// <summary>
    ///     ScriptableObject definition for a buff.
    /// </summary>
    [CreateAssetMenu(menuName = "SkillSystem/BuffDefinition", fileName = "NewBuff")]
    public class BuffDefinition : ScriptableObject
    {
        [Tooltip("Unique ID used to identify the buff at runtime (lowercase short word recommended).")]
        public string buffId;

        [Tooltip("Display name (Inspector).")] public string displayName;

        [Tooltip("Duration timing axes (multi-select).")]
        public BuffDurationType durationTypes = BuffDurationType.ByRound;

        [Header("Default Durations (<=0 = infinite)")] [Tooltip("Default duration by round (<=0 = infinite).")]
        public int defaultRoundDuration = 1;

        [Tooltip("Default duration by game state (<=0 = infinite).")]
        public int defaultGameStateDuration;

        [Tooltip("Default duration by match (<=0 = infinite), e.g. next N matches.")]
        public int defaultMatchDuration;

        [Tooltip("Default duration by turn/step (<=0 = infinite).")]
        public int defaultTurnDuration;

        [Tooltip("Whether stacking is allowed.")]
        public bool stackable = true;

        [Tooltip("Max stacks; <=0 means unlimited.")]
        public int maxStacks;

        public virtual void OnApply(GameObject owner, BuffInstance instance)
        {
        }

        public virtual void OnRemove(GameObject owner, BuffInstance instance)
        {
        }

        /// <summary>
        ///     Optional callback after a duration axis ticks.
        /// </summary>
        public virtual void OnTick(GameObject owner, BuffInstance instance)
        {
        }
    }

    /// <summary>
    ///     Runtime buff instance with stacks and remaining durations.
    /// </summary>
    [Serializable]
    public class BuffInstance
    {
        public BuffDefinition definition;

        /// <summary>
        ///     Current stack count.
        /// </summary>
        public int stacks;

        // -1 means infinite duration on that axis.
        public int remainingRoundDuration;
        public int remainingGameStateDuration;
        public int remainingMatchDuration;
        public int remainingTurnDuration;

        public BuffInstance(BuffDefinition def, int stacks)
        {
            definition  = def;
            this.stacks = Math.Max(0, stacks);

            if (def == null)
            {
                remainingRoundDuration     = -1;
                remainingGameStateDuration = -1;
                remainingMatchDuration     = -1;
                remainingTurnDuration      = -1;
            }
            else
            {
                remainingRoundDuration     = def.defaultRoundDuration     <= 0 ? -1 : def.defaultRoundDuration;
                remainingGameStateDuration = def.defaultGameStateDuration <= 0 ? -1 : def.defaultGameStateDuration;
                remainingMatchDuration     = def.defaultMatchDuration     <= 0 ? -1 : def.defaultMatchDuration;
                remainingTurnDuration      = def.defaultTurnDuration      <= 0 ? -1 : def.defaultTurnDuration;
            }
        }

        /// <summary>
        ///     Returns the remaining duration for a single timing axis.
        /// </summary>
        public int GetRemaining(BuffDurationType type)
        {
            if ((type & BuffDurationType.ByRound) == BuffDurationType.ByRound) return remainingRoundDuration;
            if ((type & BuffDurationType.ByGameState) == BuffDurationType.ByGameState)
                return remainingGameStateDuration;
            if ((type & BuffDurationType.ByMatch) == BuffDurationType.ByMatch) return remainingMatchDuration;
            if ((type & BuffDurationType.ByTurn)  == BuffDurationType.ByTurn) return remainingTurnDuration;
            return -1;
        }

        /// <summary>
        ///     Reduces one timing axis by amount. Callers should pass one axis at a time.
        /// </summary>
        public void Reduce(BuffDurationType type, int amount = 1)
        {
            if (amount <= 0) return;

            if ((type & BuffDurationType.ByRound) == BuffDurationType.ByRound)
            {
                if (remainingRoundDuration != -1) remainingRoundDuration -= amount;
                return;
            }

            if ((type & BuffDurationType.ByGameState) == BuffDurationType.ByGameState)
            {
                if (remainingGameStateDuration != -1) remainingGameStateDuration -= amount;
                return;
            }

            if ((type & BuffDurationType.ByMatch) == BuffDurationType.ByMatch)
            {
                if (remainingMatchDuration != -1) remainingMatchDuration -= amount;
                return;
            }

            if ((type & BuffDurationType.ByTurn) == BuffDurationType.ByTurn)
                if (remainingTurnDuration != -1)
                    remainingTurnDuration -= amount;
        }

        /// <summary>
        ///     A buff expires when any enabled finite duration axis reaches zero.
        /// </summary>
        public bool IsExpired()
        {
            if (definition == null) return false;
            var dt = definition.durationTypes;

            if ((dt & BuffDurationType.ByRound) == BuffDurationType.ByRound)
                if (remainingRoundDuration != -1 && remainingRoundDuration <= 0)
                    return true;
            if ((dt & BuffDurationType.ByGameState) == BuffDurationType.ByGameState)
                if (remainingGameStateDuration != -1 && remainingGameStateDuration <= 0)
                    return true;
            if ((dt & BuffDurationType.ByMatch) == BuffDurationType.ByMatch)
                if (remainingMatchDuration != -1 && remainingMatchDuration <= 0)
                    return true;
            if ((dt & BuffDurationType.ByTurn) == BuffDurationType.ByTurn)
                if (remainingTurnDuration != -1 && remainingTurnDuration <= 0)
                    return true;

            return false;
        }
    }
}
