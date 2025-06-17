using System;
using System.Collections.Generic;
using System.Linq;

public class DiceSystem : BaseSystem
{
    private readonly AISystem    _aiSystem;
    private readonly EventCenter _eventCenter;
    private readonly DiceRule    _diceRule;
    private readonly TableSystem _tableSystem;

    /*
    骰子阶段限定（建议）
    骰子加阶段限定，例如：
    盲注阶段骰子（调整底注、偷筹码）
    起手牌阶段骰子（重抽、偷看）
    翻牌阶段骰子（替换公共牌）
    转牌阶段骰子（冻结、变牌）
    河牌阶段骰子（全换、抽弃牌）
    摊牌阶段骰子（变鬼牌、偷看）
    UI和规则需清晰标示限制，避免误用
    方案一：固定初始数量
    建议数量：10~15颗骰子左右
    既能保证丰富的选择和策略，又不至于让玩家眼花缭乱。
    组成示例：
    基础骰子（常规效果）6~8颗
    特殊骰子（强力/限定效果）3~5颗
    角色专属骰子 1~2颗（根据人数和角色数调整）
    优点：设计简单，玩家容易上手，便于平衡。
    方案二：动态初始数量（随游戏进度调整）
    开局10颗，随着玩家晋级或赌桌升级，公共骰池逐渐增加或更换更强骰子。
    优点：游戏有成长感，后期策略更多样。
    方案三：玩家人数相关
    根据参与人数决定骰池数量
    2人局：10颗骰子
    3-4人局：12-15颗骰子
    更多玩家可适当增加
    推荐做法
    先用方案一的固定数量做基础测试，观察游戏节奏和玩家反馈，再考虑动态调整。
    初始大约10~12颗骰子，是个比较平衡的起点。
  */
    public DiceSystem(TableSystem tableSystem, AISystem aiSystem, EventCenter eventCenter, DiceRule diceRule)
    {
        _tableSystem = tableSystem;
        _aiSystem    = aiSystem;
        _eventCenter = eventCenter;
        _diceRule    = diceRule;
        EventListener();
    }

    private CurGameData      CurGameData => _tableSystem.CurGameData;
    private CharacterPackage Player      => _tableSystem.CurGameData.Player;
    private CharacterPackage Npc         => _tableSystem.CurGameData.Npc;

    public void Init()
    {
        // 1. 准备阶段
        // 构建公共骰池（基础骰子、特殊骰子、角色专属骰子）
        // 玩家轮流从公共骰池选取若干骰子放入个人骰子槽（建议2~3颗）
        // 发放每人2张底牌
        _diceRule.CalculateDiceDistribution(CurGameData.CharacterCount, out var common, out var advanced, out var rare);
        var commonDice   = GetDice(common,   DiceRarity.Common);
        var advancedDice = GetDice(advanced, DiceRarity.Advanced);
        var rareDice     = GetDice(rare,     DiceRarity.Rare);
        var AllDiceCells = new List<DicePackage>(commonDice);
        AllDiceCells.AddRange(advancedDice);
        AllDiceCells.AddRange(rareDice);
        _tableSystem.SetAllDice(AllDiceCells);
    }

    private List<DicePackage> GetDice(int count, DiceRarity type)
    {
        var result = new List<DicePackage>();
        for (var i = 0; i < count; i++)
        {
            var d = new DicePackage();
            d.sides = _diceRule.SetNewDice(type);
            result.Add(d);
        }

        return result;
    }

    //node 需要调整
    // public List<DiceCell> GetDice(bool __d100 = false)
    // {
    //     var d     = new List<DiceCell>();
    //     var count = 1;
    //     var face  = SetFace(__d100);
    //     if (face == DiceType.D100)
    //     {
    //         count = 2;
    //     }
    //     for (var i = 0; i < count; i++)
    //     {
    //         // var dice = GameObject.Instantiate(GM.AllGameUseDataSet.Dice, Vector3.zero, Quaternion.identity);
    //         // dice.DiceInit(face, i == 0);
    //         // AllDiceCells.Add(dice);
    //     }
    //     return d;
    // }
    // private DiceType SetFace(bool __d100)
    // {
    //     return __d100
    //                ? DiceType.D100
    //                : CSharpExpand.EnumToList<DiceType>().Where(o => o != DiceType.D100).ToList().RandomList().First();
    // }

    private void GetDiceToCharacter()
    {
        //NODE 这里的2和3后面需要提出来
        // 定义庄家/非庄家双方骰子数量
        _diceRule.GetDiceToCharacter(Player, out var playerDice, out var npcDice);
        Player.SetCurrentDice(playerDice);
        Npc.SetCurrentDice(npcDice);
    }

    private void CharacterUseDice()
    {
        //node 临时用AI模拟操作流程.
        _aiSystem.AIDice(Player);
        _aiSystem.AIDice(Npc);
    }

    protected sealed override void EventListener()
    {
        _eventCenter.GetDiceToCharacter.AddListener(GetDiceToCharacter);
        _eventCenter.UseDice.AddListener(CharacterUseDice);
    }
}