using System;
using UnityEngine;

namespace SkillSystem
{
    /// <summary>
    ///     Buff 持续类型（可组合 flags）：按大回合计数（ByRound），按游戏状态计数（ByGameState，如每次 bet 触发），
    ///     按比赛/牌局计数（ByMatch，例如接下来的几场牌局）或按回合内的回合/回合步（ByTurn）。
    ///     使用 Flags 可以让同一个 Buff 同时响应多个推进轴。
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
    ///     Buff 定义（资源）: 可在 Inspector 创建并配置
    /// </summary>
    [CreateAssetMenu(menuName = "SkillSystem/BuffDefinition", fileName = "NewBuff")]
    public class BuffDefinition : ScriptableObject
    {
        [Tooltip("唯一 ID，用于在运行时识别同类 Buff（建议小写短词）")]
        public string buffId;

        [Tooltip("显示名称（Inspector）")] public string displayName;

        [Tooltip("Buff 持续的计时方式（可多选）")] public BuffDurationType durationTypes = BuffDurationType.ByRound;

        [Header("默认各轴的持续时间（<=0 表示无限）")] [Tooltip("按大回合计数的默认时长（<=0 表示无限）")]
        public int defaultRoundDuration = 1;

        [Tooltip("按游戏状态计数的默认时长（<=0 表示无限）")] public int defaultGameStateDuration;

        [Tooltip("按比赛/牌局计数的默认时长（<=0 表示无限）——例如接下来的几场牌局")]
        public int defaultMatchDuration;

        [Tooltip("按回合/步计数的默认时长（<=0 表示无限）")] public int defaultTurnDuration;

        [Tooltip("是否支持叠加层数")] public bool stackable = true;

        [Tooltip("最大层数，<=0 表示不限制")] public int maxStacks;

        // 可在子类中覆写具体效果
        public virtual void OnApply(GameObject owner, BuffInstance instance)
        {
            // 默认无逻辑，子类可以 override
        }

        public virtual void OnRemove(GameObject owner, BuffInstance instance)
        {
            // 默认无逻辑，子类可以 override
        }

        /// <summary>
        ///     在每次计时推进（回合或 gamestate）后触发（可选）
        /// </summary>
        public virtual void OnTick(GameObject owner, BuffInstance instance)
        {
        }
    }

    /// <summary>
    ///     运行时的 Buff 实例（记录层数与剩余时长）
    /// </summary>
    [Serializable]
    public class BuffInstance
    {
        public BuffDefinition definition;

        /// <summary>
        ///     当前层数
        /// </summary>
        public int stacks;

        // 为每个可能的计时轴单独记录剩余时长，-1 表示无限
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
        ///     获取指定轴的剩余时长（单一轴）。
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
        ///     对单一轴减少时长（amount >=1）。不会同时处理多个 flag 位：调用方应传入单一轴。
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
        ///     判断实体是否已到期（当前实现：如果 Buff 在定义中对某轴启用计时，则只要任意一个启用轴的剩余时长变为 <=0，则认为到期并移除）。
        ///     说明：这是一个保守策略（任何限制到期即移除）。如果你想要改为“所有轴都到期才移除”，可以修改此逻辑。
        /// </summary>
        public bool IsExpired()
        {
            if (definition == null) return false;
            var dt = definition.durationTypes;

            // 如果某轴被启用，且其 remaining <= 0（且不是 -1），则认为到期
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
