using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class CardAttribute : BaseSystem
{
    private int       _numberInt = -1;
    public  PokerData PokerData { get; private set; }

    public CardCell Parent { get; private set; }

    public string ID     => PokerData.f_ID;
    public string Number => NumberInt.ReversePokerNumber();

    public int NumberInt
    {
        get
        {
            if (_numberInt == -1) _numberInt = PokerData.f_Number;

            return _numberInt;
        }
        set
        {
            _numberInt = value;
            Parent.CardFontInit();
        }
    }

    public Suits Suit => PokerData.GetSuits();

    public void SetData(PokerData __data, CardCell __card)
    {
        PokerData = __data;
        Parent    = __card;
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}

public class DiceAttribute : BaseSystem
{
    private readonly EventCenter    _eventCenter;
    private          float          _luckyValue = 0.5f;
    private          DiceCell       _parent;
    public           List<DiceFace> DiceFaces = new();
    public           DiceType       DiceType;
    public           int            Sides;
    public           bool           UnitsPlace;

    public DiceAttribute(EventCenter eventCenter)
    {
        _eventCenter = eventCenter;
    }

    public Character Owner { get; private set; }

    public DiceFace GetValue()
    {
        if (DiceFaces.Count == 0) return null;
        return DiceFaces.RandomList().FirstOrDefault();
    }

    public DiceFace GetValue(int value)
    {
        if (DiceFaces.Count == 0) return null;
        return DiceFaces.FirstOrDefault(d => d.FaceValue == value);
    }

    public void InitDice(Character owner, float lucky = 0.5f)
    {
        _luckyValue = lucky;
        for (var i = 0; i < Sides; i++)
        {
            //todo  这里暂留，现在的想法是使用骰子的时候初始化
            var face = new DiceFace(i + 1, _eventCenter);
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

        // 计算好事件和坏事件面数
        var goodFaceNum = (int)Math.Ceiling(_luckyValue        * faceCount);
        var badFaceNum  = (int)Math.Ceiling((1f - _luckyValue) * faceCount);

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
        var shuffledDiceFaces = DiceFaces.OrderBy(_ => Random.value).ToList();
        for (var i = 0; i < faceCount; i++) shuffledDiceFaces[i].InitData(allSkills[i], this);
    }

    protected override void EventListener()
    {
    }
}

public class DiceFace : BaseSystem
{
    private readonly EventCenter _eventCenter;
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

    public DiceFace(int __faceValue, EventCenter eventCenter, TriggerTiming __triggerTiming = TriggerTiming.None)
    {
        _eventCenter  = eventCenter;
        FaceValue     = __faceValue;
        TriggerTiming = __triggerTiming;
    }

    public int           FaceValue     { get; }
    public TriggerEvent  TriggerEvent  { get; private set; }
    public TriggerTiming TriggerTiming { get; private set; }

    public void InitData(SkillData skillData, DiceAttribute p)
    {
        _skillData = skillData;
        if (parent == null || parent != p) parent = p;

        SkillInit();
    }

    public void SkillInit()
    {
        if (_skillData != null)
        {
            var curSkill = SkillLibrary.GenSKillByCellName(_skillData.f_SkillName);
            _skill = curSkill;
            if (_skill is DiceSkill diceSkill)
            {
                diceSkill.SetEventCenter(_eventCenter);
                diceSkill.Owner     = parent.Owner;
                diceSkill.SkillData = _skillData;
            }
        }

        _skill?.SkillInit();
        hadInit = true;
    }

    public void DiceRollEnd()
    {
        _skill?.EventCenter.OnDicePlayed.Invoke();
    }

    protected override void EventListener()
    {
    }
}