using System;
using System.Collections.Generic;
using System.Linq;
using ExcleTool;
using UnityEngine;

public class CurGameData : BaseSystem
{
    public int                               BigBlind;   // 大盲注金额
    public int                               CurrentBet; // 当前本轮最高下注
    public int                               LastBet;    //上一次下注
    public int                               MainPot;    // 主池总额
    public CharacterPackage                  Npc;
    public CharacterPackage                  Player;
    public Dictionary<CharacterPackage, int> SidePot = new(); // 边池总额
    public int                               SmallBlind;      // 小盲注金额
    public bool                              CanContinueThisGame => Player.Chips >= BigBlind && Npc.Chips >= BigBlind;
    public bool                              NextState           => Player.HasActed          && Npc.HasActed;
    public int                               CharacterCount      => (Player != null ? 1 : 0) + (Npc != null ? 1 : 0);

    public void Init(CharacterPackage player, CharacterPackage npc)
    {
        Player = player;
        Npc    = npc;
        Player.ResetForNewGame();
        Npc.ResetForNewGame();
        SmallBlind = 0;
        BigBlind   = 0;
        LastBet    = 0;
        CurrentBet = 0;
        MainPot    = 0;
        SidePot.Add(Player, 0);
        SidePot.Add(Npc,    0);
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
            Player.AddChips(MainPot);
            Player.AddChips(SidePot[Player]);
            Debug.Log("玩家胜利！");
        }
        else if (playerScore < npcScore)
        {
            Npc.AddChips(MainPot);
            Npc.AddChips(SidePot[Player]);
            Debug.Log("对家胜利！");
        }
        else
        {
            var splitAmount = MainPot / 2;
            var remainder   = MainPot % 2;
            Player.ModifyChips(splitAmount);
            Player.AddChips(SidePot[Player]);
            Npc.ModifyChips(splitAmount);
            Npc.AddChips(SidePot[Npc]);
            if (Player.IsDealer)
            {
                Npc.AddChips(remainder);
            }
            else
            {
                Npc.AddChips(splitAmount);
                Player.AddChips(remainder);
            }

            Debug.Log("平局");
        }

        MainPot         = 0;
        SidePot[Player] = 0;
        SidePot[Npc]    = 0;
    }

    protected override void EventListener()
    {
    }
}

public class CardPackage : BaseSystem
{
    private int       _numberInt = -1;
    private PokerData _pokerData;
    public  CardCell  Parent => _parent;
    private CardCell  _parent;
    public  string    ID     => _pokerData.f_ID;
    public  string    Number => NumberInt.ReversePokerNumber();

    public int NumberInt
    {
        get
        {
            if (_numberInt == -1) _numberInt = _pokerData.f_Number;

            return _numberInt;
        }
        set
        {
            _numberInt = value;
            _parent.CardFont.CardInit();
        }
    }

    public Suits Suit => _pokerData.f_Suits;

    public void SetData(PokerData __data, CardCell __card)
    {
        _pokerData = __data;
        _parent    = __card;
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}

public class DicePackage : BaseSystem
{
    public  List<DiceFace> DiceFaces = new();
    public  DiceType       DiceType;
    public  int            Sides;
    public  bool           UnitsPlace;
    private DiceCell       _parent;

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

    public void InitDice()
    {
        for (var i = 0; i < Sides; i++)
        {
            //todo  这里暂留，现在的想法是使用骰子的时候初始化
            var face = new DiceFace(i + 1);
            DiceFaces.Add(face);
        }
    }

    public void Unload()
    {
        DiceFaces.Clear();
        UnitsPlace = false;
    }

    protected override void EventListener()
    {
    }
}

public class DiceFace : BaseSystem
{
    //node 后续可能会引入幸运值之类的设定,当前阶段先随机
    private Skill Skill;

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

    public void SkillInit()
    {
        Skill?.SkillInit();
    }

    protected override void EventListener()
    {
    }
}