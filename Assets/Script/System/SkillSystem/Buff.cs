using System;
using UnityEngine;

namespace SkillSystem
{
    /// <summary>
    /// Buff 持续类型：按大回合计数（ByRound）或按游戏状态计数（ByGameState，如每次 bet 触发）
    /// </summary>
    public enum BuffDurationType
    {
        ByRound,
        ByGameState
    }

    /// <summary>
    /// Buff 定义（资源）: 可在 Inspector 创建并配置
    /// </summary>
    [CreateAssetMenu(menuName = "SkillSystem/BuffDefinition", fileName = "NewBuff")]
    public class BuffDefinition : ScriptableObject
    {
        [Tooltip("唯一 ID，用于在运行时识别同类 Buff（建议小写短词）")]
        public string buffId;

        [Tooltip("显示名称（Inspector）")]
        public string displayName;

        [Tooltip("Buff 持续的计时方式")]
        public BuffDurationType durationType = BuffDurationType.ByRound;

        [Tooltip("默认持续时间（回合数或游戏状态次数），为 0 则视为无限/不减少")]
        public int defaultDuration = 1;

        [Tooltip("是否支持叠加层数")]
        public bool stackable = true;

        [Tooltip("最大层数，<=0 表示不限制")]
        public int maxStacks = 0;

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
        /// 在每次计时推进（回合或 gamestate）后触发（可选）
        /// </summary>
        public virtual void OnTick(GameObject owner, BuffInstance instance)
        {
        }
    }

    /// <summary>
    /// 运行时的 Buff 实例（记录层数与剩余时长）
    /// </summary>
    [Serializable]
    public class BuffInstance
    {
        public BuffDefinition definition;

        /// <summary>
        /// 当前层数
        /// </summary>
        public int stacks;

        /// <summary>
        /// 剩余时长（按 definition.durationType 的单位计数）。-1 表示无限
        /// </summary>
        public int remainingDuration;

        public BuffInstance(BuffDefinition def, int stacks)
        {
            definition = def;
            this.stacks = Math.Max(0, stacks);
            if (def == null)
            {
                remainingDuration = -1;
            }
            else
            {
                remainingDuration = def.defaultDuration <= 0 ? -1 : def.defaultDuration;
            }
        }
    }
}
