using System;
using System.Collections.Generic;
using ExcleTool;
using UnityEngine;

public class CurGameData : BaseSystem
{
    public CharacterPackage                  Player;
    public CharacterPackage                  Npc;
    public int                               MainPot;                                           // 主池总额
    public Dictionary<CharacterPackage, int> SidePot = new Dictionary<CharacterPackage, int>(); // 边池总额
    public int                               SmallBlind;                                        // 小盲注金额
    public int                               BigBlind;                                          // 大盲注金额
    public int                               LastBet;                                           //上一次下注
    public int                               CurrentBet;                                        // 当前本轮最高下注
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
    private PokerData _pokerData;

    private CardCell parent;
    public  string   ID     => _pokerData.f_ID;
    public  string   Number => NumberInt.ReversePokerNumber();
    private int      _numberInt = -1;

    public int NumberInt
    {
        get
        {
            if (_numberInt == -1)
            {
                _numberInt = _pokerData.f_Number;
            }

            return _numberInt;
        }
        set
        {
            _numberInt = value;
            parent.CardFont.CardInit();
        }
    }

    public Suits Suit => _pokerData.f_Suits;

    public void SetData(PokerData __data, CardCell __card)
    {
        _pokerData = __data;
        parent     = __card;
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}

public class DicePackage : BaseSystem
{
    public int            sides;
    public bool           UnitsPlace;
    public List<DiceFace> DiceFaces = new List<DiceFace>();
    public DiceType       DiceType;

    public void PackageInit(DiceType __type, bool __unitsPlace)
    {
        sides = __type switch
        {
            DiceType.D4   => 4,
            DiceType.D6   => 6,
            DiceType.D8   => 8,
            DiceType.D10  => 10,
            DiceType.D12  => 12,
            DiceType.D20  => 20,
            DiceType.D100 => 10,
            _             => 4,
        };
        UnitsPlace = __unitsPlace;
        DiceFaces.Clear();
        for (int i = 1; i <= sides; i++)
        {
            DiceFaces.Add(new DiceFace(i));
        }
    }

    public DiceFace GetValue()
    {
        return null;
    }

    public void SetNewDice(DiceRarity type)
    {
        switch (type)
        {
            case DiceRarity.Common:
                DiceType=DiceType.D4;
                DiceType=DiceType.D6;
                // 设置普通骰子属性
                break;
            case DiceRarity.Advanced:
                DiceType=DiceType.D10;
                DiceType=DiceType.D8;
                // 设置进阶骰子属性
                break;
            case DiceRarity.Rare:
                        DiceType=DiceType.D12;
                        DiceType=DiceType.D20;

                // 设置稀有骰子属性
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, null);
        }
    }

    public void InitDice()
    {
        for (int i = 0; i < sides; i++)
        {
        }
    }

    protected override void EventListener()
    {
    }
}

public class DiceFace : BaseSystem
{
    public int           FaceValue     { get; private set; }
    public TriggerEvent  TriggerEvent  { get; private set; }
    public TriggerTiming TriggerTiming { get; private set; }

    public DiceFace(int __faceValue, TriggerTiming __triggerTiming = TriggerTiming.None)
    {
        FaceValue     = __faceValue;
        TriggerTiming = __triggerTiming;
    }

    public bool VerifyFaceValue(int sides)
    {
        return FaceValue > 0 && FaceValue <= sides;
    }

    protected override void EventListener()
    {
    }
}