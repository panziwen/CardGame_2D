using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class CurGameData : BaseSystem
{
    public int BigBlind; // 大盲注金额
    public int SmallBlind; // 小盲注金额
    public int MainPot; // 主池总额
    public int CurrentBet; // 当前本轮最高下注
    public int LastBet; //上一次下注
    public int MinBet; //最小下注
    public CharacterPackage NpcAtt;
    public CharacterPackage PlayerAtt;
    public Dictionary<CharacterPackage, int> SidePot = new(); // 边池总额
    public bool CanContinueThisGame => PlayerAtt.Chips >= BigBlind && NpcAtt.Chips >= BigBlind;
    public bool NextState => PlayerAtt.HasActed && NpcAtt.HasActed;
    public int CharacterCount => (PlayerAtt != null ? 1 : 0) + (NpcAtt != null ? 1 : 0);

    public void Init(Character player, Character npc)
    {
        PlayerAtt = player.Attribute;
        NpcAtt    = npc.Attribute;
        PlayerAtt.ResetForNewGame();
        NpcAtt.ResetForNewGame();
        SmallBlind = 0;
        BigBlind   = 0;
        LastBet    = 0;
        CurrentBet = 0;
        MainPot    = 0;
        SidePot.Add(PlayerAtt, 0);
        SidePot.Add(NpcAtt,    0);
    }

    public void SetBlinds(int bb, int sb)
    {
        BigBlind   = bb;
        SmallBlind = sb;
    }

    public void SetCurrentBet(int bet)
    {
        LastBet    =  CurrentBet;
        CurrentBet =  bet;
        MainPot    += CurrentBet;
    }

    public void ClearPot(float playerScore, int npcScore)
    {
        //node 临时留测试结果用
        // 输出调试信息或后续游戏逻辑
        Debug.Log($"玩家牌型得分: {playerScore}, 对家牌型得分: {npcScore}");
        if (playerScore > npcScore)
        {
            PlayerAtt.AddChips(MainPot);
            PlayerAtt.AddChips(SidePot[PlayerAtt]);
            Debug.Log("玩家胜利！");
        }
        else if (playerScore < npcScore)
        {
            NpcAtt.AddChips(MainPot);
            NpcAtt.AddChips(SidePot[PlayerAtt]);
            Debug.Log("对家胜利！");
        }
        else
        {
            var splitAmount = MainPot / 2;
            var remainder   = MainPot % 2;
            PlayerAtt.ModifyChips(splitAmount);
            PlayerAtt.AddChips(SidePot[PlayerAtt]);
            NpcAtt.ModifyChips(splitAmount);
            NpcAtt.AddChips(SidePot[NpcAtt]);
            if (PlayerAtt.IsDealer)
            {
                NpcAtt.AddChips(remainder);
            }
            else
            {
                NpcAtt.AddChips(splitAmount);
                PlayerAtt.AddChips(remainder);
            }

            Debug.Log("平局");
        }

        MainPot            = 0;
        SidePot[PlayerAtt] = 0;
        SidePot[NpcAtt]    = 0;
    }

    protected override void EventListener()
    {
    }
}

public class CardPackage : BaseSystem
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

public class DicePackage : BaseSystem
{
    private readonly EventCenter    _eventCenter;
    private          float          _luckyValue = 0.5f;
    private          DiceCell       _parent;
    public           List<DiceFace> DiceFaces = new();
    public           DiceType       DiceType;
    public           int            Sides;
    public           bool           UnitsPlace;

    public DicePackage(EventCenter eventCenter)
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
    public  bool        hadInit;
    private DicePackage parent;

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

    public void InitData(SkillData skillData, DicePackage p)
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