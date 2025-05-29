using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DiceSystem : BaseSystem
{
    private readonly TableSystem _tableSystem;
    public List<DiceCell> AllDiceCells = new List<DiceCell>();

    public DiceSystem(TableSystem tableSystem)
    {
        _tableSystem = tableSystem;
    }

    public void Init()
    {
    }

    public List<DiceCell> GetDice(bool __d100 = false)
    {
        var d = new List<DiceCell>();
        var count = 1;
        var face = SetFace(__d100);
        if (face == DiceType.D100)
        {
            count = 2;
        }

        for (var i = 0; i < count; i++)
        {
            //node 需要调整
            // var dice = GameObject.Instantiate(GM.AllGameUseDataSet.Dice, Vector3.zero, Quaternion.identity);
            // dice.DiceInit(face, i == 0);
            // AllDiceCells.Add(dice);
        }

        return d;
    }

    private DiceType SetFace(bool __d100)
    {
        return __d100
            ? DiceType.D100
            : CSharpExpand.EnumToList<DiceType>().Where(o => o != DiceType.D100).ToList().RandomList().First();
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}