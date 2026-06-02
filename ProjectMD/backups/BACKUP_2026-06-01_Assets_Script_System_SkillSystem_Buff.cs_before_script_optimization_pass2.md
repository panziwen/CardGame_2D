# Backup 2026-06-01

Source: Assets/Script/System/SkillSystem/Buff.cs
Reason: before script optimization pass 2

```csharp
using System;
using UnityEngine;

namespace SkillSystem
{
    /// <summary>
    ///     Buff 鎸佺画绫诲瀷锛堝彲缁勫悎 flags锛夛細鎸夊ぇ鍥炲悎璁℃暟锛圔yRound锛夛紝鎸夋父鎴忕姸鎬佽鏁帮紙ByGameState锛屽姣忔 bet 瑙﹀彂锛夛紝
    ///     鎸夋瘮璧?鐗屽眬璁℃暟锛圔yMatch锛屼緥濡傛帴涓嬫潵鐨勫嚑鍦虹墝灞€锛夋垨鎸夊洖鍚堝唴鐨勫洖鍚?鍥炲悎姝ワ紙ByTurn锛夈€?
    ///     浣跨敤 Flags 鍙互璁╁悓涓€涓?Buff 鍚屾椂鍝嶅簲澶氫釜鎺ㄨ繘杞淬€?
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
    ///     Buff 瀹氫箟锛堣祫婧愶級: 鍙湪 Inspector 鍒涘缓骞堕厤缃?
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

        // 鍙湪瀛愮被涓鍐欏叿浣撴晥鏋?
        public virtual void OnApply(GameObject owner, BuffInstance instance)
        {
            // 榛樿鏃犻€昏緫锛屽瓙绫诲彲浠?override
        }

        public virtual void OnRemove(GameObject owner, BuffInstance instance)
        {
            // 榛樿鏃犻€昏緫锛屽瓙绫诲彲浠?override
        }

        /// <summary>
        ///     鍦ㄦ瘡娆¤鏃舵帹杩涳紙鍥炲悎鎴?gamestate锛夊悗瑙﹀彂锛堝彲閫夛級
        /// </summary>
        public virtual void OnTick(GameObject owner, BuffInstance instance)
        {
        }
    }

    /// <summary>
    ///     杩愯鏃剁殑 Buff 瀹炰緥锛堣褰曞眰鏁颁笌鍓╀綑鏃堕暱锛?
    /// </summary>
    [Serializable]
    public class BuffInstance
    {
        public BuffDefinition definition;

        /// <summary>
        ///     褰撳墠灞傛暟
        /// </summary>
        public int stacks;

        // 涓烘瘡涓彲鑳界殑璁℃椂杞村崟鐙褰曞墿浣欐椂闀匡紝-1 琛ㄧず鏃犻檺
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
        ///     鑾峰彇鎸囧畾杞寸殑鍓╀綑鏃堕暱锛堝崟涓€杞达級銆?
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
        ///     瀵瑰崟涓€杞村噺灏戞椂闀匡紙amount >=1锛夈€備笉浼氬悓鏃跺鐞嗗涓?flag 浣嶏細璋冪敤鏂瑰簲浼犲叆鍗曚竴杞淬€?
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
        ///     鍒ゆ柇瀹炰綋鏄惁宸插埌鏈燂紙褰撳墠瀹炵幇锛氬鏋?Buff 鍦ㄥ畾涔変腑瀵规煇杞村惎鐢ㄨ鏃讹紝鍒欏彧瑕佷换鎰忎竴涓惎鐢ㄨ酱鐨勫墿浣欐椂闀垮彉涓?<=0锛屽垯璁や负鍒版湡骞剁Щ闄わ級銆?
        ///     璇存槑锛氳繖鏄竴涓繚瀹堢瓥鐣ワ紙浠讳綍闄愬埗鍒版湡鍗崇Щ闄わ級銆傚鏋滀綘鎯宠鏀逛负鈥滄墍鏈夎酱閮藉埌鏈熸墠绉婚櫎鈥濓紝鍙互淇敼姝ら€昏緫銆?
        /// </summary>
        public bool IsExpired()
        {
            if (definition == null) return false;
            var dt = definition.durationTypes;

            // 濡傛灉鏌愯酱琚惎鐢紝涓斿叾 remaining <= 0锛堜笖涓嶆槸 -1锛夛紝鍒欒涓哄埌鏈?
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

```
