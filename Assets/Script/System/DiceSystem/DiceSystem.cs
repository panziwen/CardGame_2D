using System.Collections.Generic;
using UnityEngine;

public class DiceSystem : BaseSystem
{
    private DiceRule    _diceRule;
    private EventCenter _eventCenter;
    private TableSystem _tableSystem;

    private CurGameSaveData      CurGameSaveData => _tableSystem.CurGameSaveData;
    private CharacterPackage PlayerAtt   => _tableSystem.CurGameSaveData.PlayerAtt;
    private CharacterPackage NpcAtt      => _tableSystem.CurGameSaveData.NpcAtt;

    public void Init(TableSystem tableSystem, EventCenter eventCenter, DiceRule diceRule)
    {
        _tableSystem = tableSystem;
        _eventCenter = eventCenter;
        _diceRule    = diceRule;
        EventListener();
    }

    public void NewGameInit()
    {
        _diceRule.CalculateDiceDistribution(CurGameSaveData.CharacterCount, out var common, out var advanced, out var rare);
        var commonDice   = GetDice(common,   DiceRarity.Common);
        var advancedDice = GetDice(advanced, DiceRarity.Advanced);
        var rareDice     = GetDice(rare,     DiceRarity.Rare);
        CreateAllDicePackage(commonDice, advancedDice, rareDice);
    }

    private List<DicePackage> GetDice(int count, DiceRarity type)
    {
        var result = new List<DicePackage>();
        for (var i = 0; i < count; i++)
        {
            var d = new DicePackage(_eventCenter);
            d.Sides = _diceRule.SetNewDice(type);
            result.Add(d);
        }

        return result;
    }

    private void GetDiceToCharacter()
    {
        _diceRule.GetDiceToCharacter(PlayerAtt, out var playerDice, out var npcDice);
        PlayerAtt.SetCurrentDice(playerDice);
        NpcAtt.SetCurrentDice(npcDice);
    }

    private void CharacterUseDice()
    {
        //node 临时用AI模拟操作流程.
        var playerDice = PlayerAtt.UseDice();
        if (playerDice != null)
        {
            _tableSystem.AddUsedDice(new List<DicePackage> { playerDice });
            _tableSystem.CreateDiceOBJ(playerDice);
        }

        var npcDice = NpcAtt.UseDice();
        if (npcDice != null)
        {
            _tableSystem.AddUsedDice(new List<DicePackage> { npcDice });
            _tableSystem.CreateDiceOBJ(npcDice);
        }

        Debug.Log($"当前公共骰子剩余数量{_tableSystem.PublicDiceCells.Count}\n当前用过的骰子池数量{_tableSystem.UsedDiceCells.Count}");
    }

    private void CreateAllDicePackage(List<DicePackage> commonDice, List<DicePackage> advancedDice,
                                      List<DicePackage> rareDice)
    {
        var AllDiceCells = new List<DicePackage>(commonDice);
        AllDiceCells.AddRange(advancedDice);
        AllDiceCells.AddRange(rareDice);
        _tableSystem.SetAllDice(AllDiceCells);
    }

    protected sealed override void EventListener()
    {
        _eventCenter.GetDiceToCharacter.AddListener(GetDiceToCharacter);
        _eventCenter.UseDice.AddListener(CharacterUseDice);
    }
}