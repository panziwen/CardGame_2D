using System.Collections.Generic;
using System;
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
        // CardAttribute currently has no event subscriptions.
        // Keep this override as a no-op to avoid runtime NotImplementedException.
    }
}
