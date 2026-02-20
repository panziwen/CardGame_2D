using System.Collections.Generic;
using System;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class DiceAttribute : BaseSystem
{
    private float          _luckyValue = 0.5f;
    private DiceCell       _parent;
    public  List<DiceFace> DiceFaces = new();
    public  DiceType       DiceType;
    public  int            Sides;
    public  bool           UnitsPlace;
    public  Character      Owner { get; private set; }

    public DiceFace GetValue()
    {
        if (DiceFaces.Count == 0) return null;
        var face = DiceFaces[Random.Range(0, DiceFaces.Count)];
        if (face != null && Owner != null && Owner.Attribute.NextDiceBonus > 0)
        {
            var newVal = face.FaceValue + Owner.Attribute.NextDiceBonus;
            newVal = Math.Min(newVal, Sides);
            Owner.Attribute.NextDiceBonus = 0; // 一次性效果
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
        _luckyValue = lucky;
        DiceFaces.Clear();
        for (var i = 0; i < Sides; i++)
        {
            //todo  这里暂留，现在的想法是使用骰子的时候初始化
            var face = new DiceFace(i + 1);
            DiceFaces.Add(face);
        }

        Owner = owner;
        GetFaceSkill();
    }

    public void Unload()
    {
        DiceFaces.Clear();
        UnitsPlace = false;
    }

    private void GetFaceSkill()
    {
        var faceCount = DiceFaces.Count;
        var luckyValueToUse = _luckyValue;

        // 处理幸运加成 (LuckBonus 每点增加 5% 运气)
        if (Owner?.Attribute != null)
        {
            luckyValueToUse += Owner.Attribute.LuckBonus * 0.05f;
            luckyValueToUse = Mathf.Clamp(luckyValueToUse, 0f, 1f);
            if (Owner.Attribute.AllDiceBadThisRound)
                luckyValueToUse = 0f;
        }

        // 处理诅咒之触 (下一次必为坏事)
        if (Owner?.Attribute != null && Owner.Attribute.ConsumeForceNextDiceBad())
        {
            // MisfortuneImmunity: 25% 概率免除负面效果
            if (Random.value < Owner.Attribute.MisfortuneImmunityRate)
            {
                Debug.Log($"{Owner.CharacterName} 触发 [MisfortuneImmunity]，免除了必为坏事的诅咒");
            }
            else
            {
                luckyValueToUse = 0f;
            }
        }

        // 计算好事件和坏事件面数
        var goodFaceNum = (int)Math.Ceiling(luckyValueToUse        * faceCount);
        var badFaceNum  = (int)Math.Ceiling((1f - luckyValueToUse) * faceCount);

        // 处理祝福之光 (坏事转好事)
        if (Owner?.Attribute != null && Owner.Attribute.ConvertBadToGood && Owner.Attribute.AllDiceBadThisRound == false)
        {
            goodFaceNum += badFaceNum;
            badFaceNum = 0;
        }
        else if (Owner?.Attribute != null && badFaceNum > 0 && Random.value < Owner.Attribute.MisfortuneImmunityRate)
        {
            // 如果有坏事面，且触发了免除概率
            Debug.Log($"{Owner.CharacterName} 触发 [MisfortuneImmunity]，尝试减少负面骰面");
            int immuneNum = (int)(badFaceNum * Owner.Attribute.MisfortuneImmunityRate); 
            // 简单处理：如果触发了，则将一部分坏事转为中性
            // 或者更简单：直接判定一次，如果中了，坏事全部转中性？
            // 需求说“有 25% 概率免除该效果”，这通常指掷出后的结果。
            // 但在生成阶段也可以体现为减少概率。
        }

        // 如果分配后超出总数，则调整
        if (goodFaceNum + badFaceNum > faceCount)
        {
            var exceed = goodFaceNum + badFaceNum - faceCount;
            // 优先减少坏事件，若还超出再减少好事件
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

        var neutralFaceNum = faceCount - goodFaceNum - badFaceNum;
        var g              = DBTool.GetRandomPositiveSkillData(goodFaceNum);
        var b              = DBTool.GetRandomNegativeSkillData(badFaceNum);
        var n              = DBTool.GetRandomNeutralSkillData(neutralFaceNum);
        var allSkills      = new List<SkillData>();
        allSkills.AddRange(g);
        allSkills.AddRange(b);
        allSkills.AddRange(n);

        // 将 DiceFaces 打乱以实现随机分配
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

    protected override void EventListener()
    {
    }
}

public class DiceFace : BaseSystem
{
    private          Skill       _skill;

    private SkillData _skillData;

    //node 后续可能会引入幸运值之类的设定,当前阶段先随机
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

    public int           FaceValue     { get; }
    public TriggerEvent  TriggerEvent  { get; private set; }
    public TriggerTiming TriggerTiming { get; private set; }
    public SkillData     SkillData     => _skillData;

    public void InitData(SkillData skillData, DiceAttribute p)
    {
        _skillData = skillData;
        if (parent == null || parent != p) parent = p;

        SkillInit();
    }

    private void SkillInit()
    {
        if (_skillData != null)
        {
            _skill = SkillLibrary.GenSKillByCellName(_skillData);
            if (_skill != null)
            {
                _skill.Setup(_skillData, parent.Owner, GlobalEventCenter);
            }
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
