using System;
using System.Collections.Generic;
using System.Linq;
using ExcleTool;

public class CardPackage : BaseSystem
{
    private PokerData _pokerData;

    private CardCell parent;
    public string ID => _pokerData.f_ID;
    public string Number => NumberInt.ReversePokerNumber();
    private int _numberInt = -1;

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
        parent = __card;
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}

public class DicePackage : BaseSystem
{
    public int sides;
    public bool UnitsPlace;
    public List<DiceFace> DiceFaces = new List<DiceFace>();
    public DiceType DiceType;

    public void PackageInit(DiceType __type, bool __unitsPlace)
    {
        sides = __type switch
        {
            DiceType.D4 => 4,
            DiceType.D6 => 6,
            DiceType.D8 => 8,
            DiceType.D10 => 10,
            DiceType.D12 => 12,
            DiceType.D20 => 20,
            DiceType.D100 => 10,
            _ => 4,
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

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}

public class DiceFace
{
    public int FaceValue { get; private set; }
    public TriggerEvent TriggerEvent { get; private set; }
    public TriggerTiming TriggerTiming { get; private set; }

    public DiceFace(int __faceValue, TriggerTiming __triggerTiming = TriggerTiming.None)
    {
        FaceValue = __faceValue;
        TriggerTiming = __triggerTiming;
    }

    public bool VerifyFaceValue(int sides)
    {
        return FaceValue > 0 && FaceValue <= sides;
    }
}