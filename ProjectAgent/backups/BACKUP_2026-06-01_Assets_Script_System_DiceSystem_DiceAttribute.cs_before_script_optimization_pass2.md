# Backup 2026-06-01

Source: Assets/Script/System/DiceSystem/DiceAttribute.cs
Reason: before script optimization pass 2

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class DiceAttribute : BaseSystem
{
    private const int   DestinyFaceBias             = 2;
    private const float DestinyPreferredSkillChance = 0.65f;

    private static readonly string[] DestinyMadDiceKeywords =
    {
        "mad", "chaos", "rage", "risk", "wild"
    };

    private static readonly string[] DestinyCheatDiceKeywords =
    {
        "cheat", "trick", "rig", "steal", "lock"
    };

    private static readonly string[] DestinyDebtDiceKeywords =
    {
        "debt", "drain", "tax", "leech", "borrow"
    };

    private static readonly string[] DestinyFateDiceKeywords =
    {
        "fate", "luck", "fortune", "bless", "prophecy"
    };

    private float          _luckyValue = 0.5f;
    private DiceCell       _parent;
    public  List<DiceFace> DiceFaces = new();
    public  DiceType       DiceType;
    public  int            Sides;
    public  bool           UnitsPlace;
    public  Character      Owner   { get; private set; }
    public  string         DiceUid { get; private set; } = Guid.NewGuid().ToString("N");

    public DiceFace GetValue()
    {
        if (DiceFaces.Count == 0) return null;

        // [RuleModifier] Dice_Chaos: 鎺烽鍚庨殢鏈哄寲鎵€鏈夐潰
        if (RuleModifierManager.I != null && RuleModifierManager.I.HasRule("Dice_Chaos"))
        {
            Debug.Log($"[RuleModifier] Dice_Chaos: Randomizing faces for {DiceUid}");
            foreach (var f in DiceFaces)
            {
                // 杩欓噷绠€鍗曢殢鏈哄寲 FaceValue 锟?閲嶆柊鑾峰彇鎶€锟?                // 涓轰簡婕旂ず鏁堟灉锛屾垜浠噸鏂版墦涔遍潰锟?(淇濇寔 1-Sides)
                // 涔熷彲浠ュ彧鏄噸锟?GetFaceSkill
            }

            // 绠€鍗曠殑涔卞簭娲楃墝 (Shuffle DiceFaces positions or values)
            var values = DiceFaces.Select(f => f.FaceValue).ToList();
            for (var i = values.Count - 1; i > 0; i--)
            {
                var r = Random.Range(0, i + 1);
                (values[i], values[r]) = (values[r], values[i]);
            }

            for (var i = 0; i < DiceFaces.Count; i++) DiceFaces[i].FaceValue = values[i];
        }

        var face = DiceFaces[Random.Range(0, DiceFaces.Count)];
        if (face != null && Owner != null && Owner.Attribute.NextDiceBonus > 0)
        {
            var newVal = face.FaceValue + Owner.Attribute.NextDiceBonus;
            newVal                        = Math.Min(newVal, Sides);
            Owner.Attribute.NextDiceBonus = 0; // one-shot effect
            return DiceFaces.FirstOrDefault(d => d.FaceValue == newVal) ?? face;
        }

        return face;
    }

    public DiceFace GetValue(int value)
    {
        if (DiceFaces.Count == 0) return null;
        return DiceFaces.FirstOrDefault(d => d.FaceValue == value);
    }

    public void InitDice(Character owner, float lucky = 0.5f)
    {
        EnsureDiceUid();
        _luckyValue = lucky;
        DiceFaces.Clear();
        for (var i = 0; i < Sides; i++)
        {
            var face = new DiceFace(i + 1);
            DiceFaces.Add(face);
        }

        Owner = owner;
        GetFaceSkill();
    }

    public bool InitDiceFromSave(Character owner, SaveSystemClass.DiceInHand saveData, float lucky = 0.5f)
    {
        EnsureDiceUid();
        _luckyValue = lucky;
        Owner       = owner;
        DiceFaces.Clear();

        var faceCount = Mathf.Max(1, Sides);
        for (var i = 0; i < faceCount; i++)
            DiceFaces.Add(new DiceFace(i + 1));

        if (saveData?.Faces == null || saveData.Faces.Count == 0)
        {
            GetFaceSkill();
            return false;
        }

        var applied = 0;
        for (var i = 0; i < saveData.Faces.Count; i++)
        {
            var faceData = saveData.Faces[i];
            if (faceData == null || faceData.FaceValue <= 0) continue;
            var face = DiceFaces.FirstOrDefault(d => d != null && d.FaceValue == faceData.FaceValue);
            if (face == null) continue;

            face.InitData(ResolveDiceSkillData(faceData.SkillId), this);
            applied++;
        }

        for (var i = 0; i < DiceFaces.Count; i++)
        {
            var face = DiceFaces[i];
            if (face == null || face.hadInit) continue;
            face.InitData(null, this);
        }

        if (applied > 0) return true;

        GetFaceSkill();
        return false;
    }

    public void SetDiceUid(string diceUid)
    {
        DiceUid = string.IsNullOrWhiteSpace(diceUid) ? Guid.NewGuid().ToString("N") : diceUid;
    }

    public SaveSystemClass.DiceInHand ToSaveData(bool includeFaces = true)
    {
        EnsureDiceUid();

        var data = new SaveSystemClass.DiceInHand
        {
            DiceUid  = DiceUid,
            DiceType = DiceType,
            Faces    = new List<SaveSystemClass.DiceFaceInHand>()
        };

        if (!includeFaces || DiceFaces == null || DiceFaces.Count == 0)
        {
            data.EnsureValid();
            return data;
        }

        for (var i = 0; i < DiceFaces.Count; i++)
        {
            var face = DiceFaces[i];
            if (face == null || face.FaceValue <= 0) continue;
            data.Faces.Add(new SaveSystemClass.DiceFaceInHand
            {
                FaceValue = face.FaceValue,
                SkillId   = face.SkillData?.f_ID ?? string.Empty
            });
        }

        data.Faces = data.Faces.OrderBy(f => f.FaceValue).ToList();
        data.EnsureValid();
        return data;
    }

    public void Unload()
    {
        DiceFaces.Clear();
        UnitsPlace = false;
    }

    private void EnsureDiceUid()
    {
        if (string.IsNullOrWhiteSpace(DiceUid))
            DiceUid = Guid.NewGuid().ToString("N");
    }

    private static SkillData ResolveDiceSkillData(string skillId)
    {
        if (string.IsNullOrWhiteSpace(skillId))
            return null;

        var dicePool = DBTool.AllDiceSkillSkillData;
        if (dicePool != null && dicePool.Count > 0)
            for (var i = 0; i < dicePool.Count; i++)
            {
                var data = dicePool[i];
                if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
                if (!string.Equals(data.f_ID, skillId, StringComparison.Ordinal)) continue;
                return data;
            }

        return SkillData.FindEntity(d => d != null                          &&
                                         !string.IsNullOrWhiteSpace(d.f_ID) &&
                                         d.f_ID == skillId);
    }

    private void GetFaceSkill()
    {
        var faceCount       = DiceFaces.Count;
        var luckyValueToUse = _luckyValue;

        // 澶勭悊骞歌繍鍔犳垚 (LuckBonus 姣忕偣澧炲姞 5% 杩愭皵)
        if (Owner?.Attribute != null)
        {
            luckyValueToUse += Owner.Attribute.LuckBonus * 0.05f;
            luckyValueToUse =  Mathf.Clamp(luckyValueToUse, 0f, 1f);
            if (Owner.Attribute.AllDiceBadThisRound)
                luckyValueToUse = 0f;
        }

        // 澶勭悊璇呭拻涔嬭Е (涓嬩竴娆″繀涓哄潖锟?
        if (Owner?.Attribute != null && Owner.Attribute.ConsumeForceNextDiceBad())
        {
            // MisfortuneImmunity: 25% 姒傜巼鍏嶉櫎璐熼潰鏁堟灉
            if (Random.value < Owner.Attribute.MisfortuneImmunityRate)
                Debug.Log($"{Owner.CharacterName} triggered [MisfortuneImmunity].");
            else
                luckyValueToUse = 0f;
        }

        // Calculate good/bad face counts
        var goodFaceNum = (int)Math.Ceiling(luckyValueToUse        * faceCount);
        var badFaceNum  = (int)Math.Ceiling((1f - luckyValueToUse) * faceCount);

        // 澶勭悊绁濈涔嬪厜 (鍧忎簨杞ソ锟?
        if (Owner?.Attribute != null && Owner.Attribute.ConvertBadToGood && !Owner.Attribute.AllDiceBadThisRound)
        {
            goodFaceNum += badFaceNum;
            badFaceNum  =  0;
        }
        else if (Owner?.Attribute != null && badFaceNum > 0 && Random.value < Owner.Attribute.MisfortuneImmunityRate)
        {
            Debug.Log($"{Owner.CharacterName} triggered [MisfortuneImmunity].");
            var immuneNum = (int)(badFaceNum * Owner.Attribute.MisfortuneImmunityRate);
            // 绠€鍗曞鐞嗭細濡傛灉瑙﹀彂浜嗭紝鍒欏皢涓€閮ㄥ垎鍧忎簨杞负涓拷?            // 鎴栬€呮洿绠€鍗曪細鐩存帴鍒ゅ畾涓€娆★紝濡傛灉涓簡锛屽潖浜嬪叏閮ㄨ浆涓€э紵
            // 闇€姹傝鈥滄湁 25% 姒傜巼鍏嶉櫎璇ユ晥鏋溾€濓紝杩欓€氬父鎸囨幏鍑哄悗鐨勭粨鏋滐拷?            // 浣嗗湪鐢熸垚闃舵涔熷彲浠ヤ綋鐜颁负鍑忓皯姒傜巼锟?        }

            // 濡傛灉鍒嗛厤鍚庤秴鍑烘€绘暟锛屽垯璋冩暣
            if (goodFaceNum + badFaceNum > faceCount)
            {
                var exceed = goodFaceNum + badFaceNum - faceCount;
                // 浼樺厛鍑忓皯鍧忎簨浠讹紝鑻ヨ繕瓒呭嚭鍐嶅噺灏戝ソ浜嬩欢
                if (badFaceNum >= exceed)
                {
                    badFaceNum -= exceed;
                }
                else
                {
                    goodFaceNum -= exceed - badFaceNum;
                    badFaceNum  =  0;
                }
            }

            var neutralFaceNum  = faceCount - goodFaceNum - badFaceNum;
            var worldProgress   = DataStream.I?.WorldProgress;
            var destinyKeywords = Array.Empty<string>();
            if (worldProgress != null && worldProgress.CurrentIsDestiny &&
                !string.IsNullOrWhiteSpace(worldProgress.CurrentDestinyTag))
            {
                destinyKeywords = ResolveDestinyDiceKeywords(worldProgress.CurrentDestinyTag);
                ApplyDestinyDiceBias(worldProgress.CurrentDestinyTag, ref goodFaceNum, ref badFaceNum,
                                     ref neutralFaceNum);
            }

            var chapter      = Mathf.Max(1, DataStream.I?.WorldProgress?.Chapter ?? 1);
            var positivePool = SkillChapterGate.Filter(DBTool.AllPositiveSkillData, chapter);
            var negativePool = SkillChapterGate.Filter(DBTool.AllNegativeSkillData, chapter);
            var neutralPool  = SkillChapterGate.Filter(DBTool.AllNeutralSkillData,  chapter);

            var g         = GetRandomSkillData(positivePool, goodFaceNum,    destinyKeywords);
            var b         = GetRandomSkillData(negativePool, badFaceNum,     destinyKeywords);
            var n         = GetRandomSkillData(neutralPool,  neutralFaceNum, destinyKeywords);
            var allSkills = new List<SkillData>();
            allSkills.AddRange(g);
            allSkills.AddRange(b);
            allSkills.AddRange(n);

            // Shuffle DiceFaces to randomize assignment
            var shuffledDiceFaces = new List<DiceFace>(DiceFaces);
            for (var i = shuffledDiceFaces.Count - 1; i > 0; i--)
            {
                var j = Random.Range(0, i + 1);
                (shuffledDiceFaces[i], shuffledDiceFaces[j]) = (shuffledDiceFaces[j], shuffledDiceFaces[i]);
            }

            var assignCount = Math.Min(faceCount, allSkills.Count);
            for (var i = 0; i < assignCount; i++)
                shuffledDiceFaces[i].InitData(allSkills[i], this);
            for (var i = assignCount; i < faceCount; i++)
                shuffledDiceFaces[i].InitData(null, this);
        }
    }

    private static void ApplyDestinyDiceBias(string  destinyTag, ref int goodFaceNum, ref int badFaceNum,
                                             ref int neutralFaceNum)
    {
        if (string.IsNullOrWhiteSpace(destinyTag))
            return;

        if (ContainsAnyKeyword(destinyTag, DestinyMadDiceKeywords))
        {
            ShiftFaceCount(ref neutralFaceNum, ref badFaceNum,  DestinyFaceBias);
            ShiftFaceCount(ref neutralFaceNum, ref goodFaceNum, DestinyFaceBias);
            return;
        }

        if (ContainsAnyKeyword(destinyTag, DestinyCheatDiceKeywords))
        {
            ShiftFaceCount(ref badFaceNum,     ref neutralFaceNum, DestinyFaceBias);
            ShiftFaceCount(ref neutralFaceNum, ref goodFaceNum,    DestinyFaceBias);
            return;
        }

        if (ContainsAnyKeyword(destinyTag, DestinyDebtDiceKeywords))
        {
            ShiftFaceCount(ref goodFaceNum, ref badFaceNum, DestinyFaceBias);
            return;
        }

        if (ContainsAnyKeyword(destinyTag, DestinyFateDiceKeywords))
            ShiftFaceCount(ref neutralFaceNum, ref goodFaceNum, DestinyFaceBias);
    }

    private static void ShiftFaceCount(ref int from, ref int to, int amount)
    {
        if (amount <= 0 || from <= 0)
            return;

        var move = Math.Min(amount, from);
        if (move <= 0)
            return;

        from -= move;
        to   += move;
    }

    private static string[] ResolveDestinyDiceKeywords(string destinyTag)
    {
        if (ContainsAnyKeyword(destinyTag, DestinyMadDiceKeywords))
            return DestinyMadDiceKeywords;
        if (ContainsAnyKeyword(destinyTag, DestinyCheatDiceKeywords))
            return DestinyCheatDiceKeywords;
        if (ContainsAnyKeyword(destinyTag, DestinyDebtDiceKeywords))
            return DestinyDebtDiceKeywords;
        if (ContainsAnyKeyword(destinyTag, DestinyFateDiceKeywords))
            return DestinyFateDiceKeywords;
        return Array.Empty<string>();
    }

    private static bool ContainsAnyKeyword(string source, IReadOnlyList<string> keywords)
    {
        if (string.IsNullOrWhiteSpace(source) || keywords == null || keywords.Count == 0)
            return false;

        for (var i = 0; i < keywords.Count; i++)
        {
            var key = keywords[i];
            if (string.IsNullOrWhiteSpace(key))
                continue;
            if (source.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    private static List<SkillData> GetRandomSkillData(List<SkillData> pool, int count, string[] preferredKeywords)
    {
        var result = new List<SkillData>();
        if (pool == null || pool.Count == 0 || count <= 0) return result;
        List<SkillData> preferred = null;
        if (preferredKeywords != null && preferredKeywords.Length > 0)
        {
            preferred = new List<SkillData>();
            for (var i = 0; i < pool.Count; i++)
            {
                var skill = pool[i];
                if (skill == null || string.IsNullOrWhiteSpace(skill.f_SkillName))
                    continue;
                if (!ContainsAnyKeyword(skill.f_SkillName, preferredKeywords))
                    continue;
                preferred.Add(skill);
            }
        }

        for (var i = 0; i < count; i++)
        {
            var usePreferred = preferred    != null && preferred.Count > 0 &&
                               Random.value < DestinyPreferredSkillChance;
            var pickPool = usePreferred ? preferred : pool;
            result.Add(pickPool.RandomList().FirstOrDefault());
        }

        return result;
    }

    protected override void EventListener()
    {
    }
}

public class DiceFace : BaseSystem
{
    private Skill _skill;

    // node: reserve for future luck-related flags
    public  bool          hadInit;
    private DiceAttribute parent;

    public DiceFace()
    {
    }

    public DiceFace(int __faceValue)
    {
        FaceValue     = __faceValue;
        TriggerEvent  = TriggerEvent.None;
        TriggerTiming = TriggerTiming.None;
    }

    public DiceFace(int __faceValue, TriggerTiming __triggerTiming = TriggerTiming.None)
    {
        FaceValue     = __faceValue;
        TriggerTiming = __triggerTiming;
    }

    public int           FaceValue     { get; set; }
    public TriggerEvent  TriggerEvent  { get; private set; }
    public TriggerTiming TriggerTiming { get; private set; }
    public SkillData     SkillData     { get; private set; }

    public void InitData(SkillData skillData, DiceAttribute p)
    {
        SkillData = skillData;
        if (parent == null || parent != p) parent = p;

        SkillInit();
    }

    private void SkillInit()
    {
        if (SkillData != null)
        {
            _skill = SkillLibrary.GenSKillByCellName(SkillData);
            if (_skill != null) _skill.Setup(SkillData, parent.Owner, GlobalEventCenter);
        }

        hadInit = true;
    }

    public DiceSkill DiceRollEnd()
    {
        return _skill as DiceSkill;
    }

    protected override void EventListener()
    {
    }
}

```
