# Backup 2026-06-01

Source: Assets/Script/System/SkillSystem/BuffManager.cs
Reason: before script optimization pass 2

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkillSystem
{
    /// <summary>
    ///     绠＄悊鍗曚釜瀹炰綋锛圙ameObject锛変笂鐨?buffs銆?
    ///     鎸傚埌闇€瑕佺鐞?buff 鐨勫璞′笂锛堜緥濡傝鑹层€佸崱鐗屽鍣ㄧ瓑锛夈€?
    /// </summary>
    public class BuffManager : MonoBehaviour
    {
        [Tooltip("Current active Buff instances.")]
        public List<BuffInstance> activeBuffs = new();

        /// <summary>
        ///     娣诲姞涓€涓?buff 鍒?owner锛坱his.gameObject锛夈€?
        ///     濡傛灉鍙彔鍔犲苟涓斿凡鏈夊悓 id 鐨?buff锛屽垯澧炲姞灞傛暟骞堕噸缃寔缁椂闂达紙鍙牴鎹渶姹傝皟鏁寸瓥鐣ワ級銆?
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

                // 閲嶇疆鎵€鏈夊惎鐢ㄨ酱鐨勬寔缁椂闂村埌瀹氫箟鐨勯粯璁ゅ€?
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
        ///     绉婚櫎 buff锛堝叏閮ㄥ眰鏁帮級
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
        ///     鍑忓皯鏌?buff 鐨勫眰鏁般€傚鏋滃眰鏁伴檷鍒?0锛屽垯绉婚櫎銆?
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
        ///     鎸夆€滃ぇ鍥炲悎鈥濇帹杩涳細璋冪敤姝ゆ柟娉曚互鍑忓皯鎵€鏈夋寜 ByRound 鐨?buff 鐨勫墿浣?round 鏃堕暱銆?
        ///     璋冪敤鏃舵満璇风敱娓告垙涓诲惊鐜垨鍥炲悎鎺у埗鍣ㄨ皟鐢紙渚嬪姣忎釜澶у洖鍚堢粨鏉熸椂锛夈€?
        /// </summary>
        public void TickByRound(int amount = 1)
        {
            TickInternal(BuffDurationType.ByRound, amount);
        }

        /// <summary>
        ///     鎸夆€滄父鎴忕姸鎬佲€濇帹杩涳細渚嬪姣忔 Bet銆佹瘡娆?Draw 绛変簨浠惰Е鍙戞椂璋冪敤銆?
        /// </summary>
        public void TickByGameState(int amount = 1)
        {
            TickInternal(BuffDurationType.ByGameState, amount);
        }

        /// <summary>
        ///     鎸夆€滄瘮璧?鐗屽眬鈥濇帹杩涳細褰撲竴鍦虹墝灞€缁撴潫骞惰繘鍏ヤ笅涓€鍦烘椂璋冪敤锛堢敤浜庡儚鈥滄帴涓嬫潵鐨勫嚑鍦虹墝灞€鈥濊繖鏍风殑鏁堟灉锛夈€?
        /// </summary>
        public void TickByMatch(int amount = 1)
        {
            TickInternal(BuffDurationType.ByMatch, amount);
        }

        /// <summary>
        ///     鎸夆€滃洖鍚?姝モ€濇帹杩涳細鍥炲悎鍐呯粏绮掑害鎺ㄨ繘锛堝彲閫夛級銆?
        /// </summary>
        public void TickByTurn(int amount = 1)
        {
            TickInternal(BuffDurationType.ByTurn, amount);
        }

        private void TickInternal(BuffDurationType tickType, int amount = 1)
        {
            // 浣跨敤鍊掑簭閬嶅巻浠ヤ究瀹夊叏绉婚櫎
            for (var i = activeBuffs.Count - 1; i >= 0; i--)
            {
                var inst = activeBuffs[i];
                if (inst.definition                            == null) continue;
                if ((inst.definition.durationTypes & tickType) != tickType) continue;

                // 瀵瑰簲杞磋Е鍙?OnTick锛堥粯璁ゅ疄鐜颁负绌猴級
                inst.definition.OnTick(gameObject, inst);

                // 濡傛灉璇ヨ酱鏄湁闄愮殑锛屽垯鍑忓皯
                inst.Reduce(tickType, amount);

                // 濡傛灉瀹炰緥璁や负宸插埌鏈燂紙鍙傝 BuffInstance.IsExpired锛夛紝鍒欑Щ闄?
                if (inst.IsExpired())
                {
                    inst.definition.OnRemove(gameObject, inst);
                    activeBuffs.RemoveAt(i);
                }
            }
        }

        /// <summary>
        ///     妫€鏌ュ綋鍓嶆槸鍚︽湁鏌愪釜 buff
        /// </summary>
        public bool HasBuff(string buffId)
        {
            return activeBuffs.Exists(b => b.definition != null && b.definition.buffId == buffId);
        }

        /// <summary>
        ///     鑾峰彇 buff 瀹炰緥
        /// </summary>
        public BuffInstance GetBuff(string buffId)
        {
            return activeBuffs.Find(b => b.definition != null && b.definition.buffId == buffId);
        }
    }
}

```
