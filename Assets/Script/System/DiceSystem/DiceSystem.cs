using System.Collections.Generic;
using UnityEngine;

public class DiceSystem : BaseSystem
{
    private DiceRule    _diceRule;
    private TableSystem _tableSystem;

    private CharacterAttribute PlayerAtt => DataStream.I.PlayerAtt;
    private CharacterAttribute NpcAtt    => DataStream.I.NpcAtt;

    public void Init(TableSystem tableSystem, DiceRule diceRule)
    {
        _tableSystem = tableSystem;
        _diceRule    = diceRule;
        EventListener();
    }

    public void DrawDice(BelongTo cardBelongTo)
    {
        //bug todo
    }

    public void NewGameInit()
    {
        _diceRule.CalculateDiceDistribution(DataStream.I.CharacterCount, out var common, out var advanced,
                                            out var rare);
        var commonDice   = GetDice(common,   DiceRarity.Common);
        var advancedDice = GetDice(advanced, DiceRarity.Advanced);
        var rareDice     = GetDice(rare,     DiceRarity.Rare);
        CreateAllDicePackage(commonDice, advancedDice, rareDice);
    }

    private List<DiceAttribute> GetDice(int count, DiceRarity type)
    {
        var result = new List<DiceAttribute>();
        for (var i = 0; i < count; i++)
        {
            var d = new DiceAttribute();
            d.Sides = _diceRule.SetNewDice(type);
            result.Add(d);
        }

        return result;
    }

    private void GetDiceToCharacter() //node 这里可以需要修改
    {
        _diceRule.GetDiceToCharacter(PlayerAtt, out var playerDice, out var npcDice);
        PlayerAtt.SetCurrentDice(playerDice);
        NpcAtt.SetCurrentDice(npcDice);
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void CharacterUseDice()
    {
        //node 临时用AI模拟操作流程.
        var playerDice = PlayerAtt.UseDice();
        if (playerDice != null)
        {
            _tableSystem.AddUsedDice(new List<DiceAttribute> { playerDice });
            _tableSystem.CreateDiceOBJ(playerDice);
        }

        var npcDice = NpcAtt.UseDice();
        if (npcDice != null)
        {
            _tableSystem.AddUsedDice(new List<DiceAttribute> { npcDice });
            _tableSystem.CreateDiceOBJ(npcDice);
        }

        Debug.Log($"当前公共骰子剩余数量{_tableSystem.PublicDiceCells.Count}\n当前用过的骰子池数量{_tableSystem.UsedDiceCells.Count}");
    }

    private void CreateAllDicePackage(List<DiceAttribute> commonDice, List<DiceAttribute> advancedDice,
                                      List<DiceAttribute> rareDice)
    {
        var AllDiceCells = new List<DiceAttribute>(commonDice);
        AllDiceCells.AddRange(advancedDice);
        AllDiceCells.AddRange(rareDice);
        _tableSystem.SetAllDice(AllDiceCells);
    }

    protected sealed override void EventListener()
    {
        GlobalEventCenter.StartDiceInit.AddListener(NewGameInit);
        GlobalEventCenter.GetDiceToCharacter.AddListener(GetDiceToCharacter);
        GlobalEventCenter.UseDice.AddListener(CharacterUseDice);
        GlobalEventCenter.DrawDice.AddListener(DrawDice);
    }
}