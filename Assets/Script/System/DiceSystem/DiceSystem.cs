using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Burst.Intrinsics;
using UnityEngine;

public class DiceSystem : BaseSystem
{
    /*

2. 翻牌前阶段（Pre-Flop）
玩家自由选择是否使用骰子（非强制）

第一轮下注

3. 翻牌阶段（Flop）
发出3张公共牌

【强制掷骰】 每位玩家依次掷1颗骰子，骰子效果影响翻牌区（如替换牌、暗牌等）

第二轮下注

4. 转牌阶段（Turn）
发出第4张公共牌

【强制掷骰】 每位玩家依次掷1颗骰子，骰子效果影响转牌（如冻结牌、改牌面等）

第三轮下注

5. 河牌阶段（River）
发出第5张公共牌

【强制掷骰】 每位玩家依次掷1颗骰子，骰子效果影响河牌（如全换公共牌、抽弃牌堆等）

最后一轮下注

6. 摊牌阶段（Showdown）
比较牌型大小决定胜负

玩家可自由使用“摊牌反击骰”（非强制），如偷看底牌、临时变鬼牌等

结算筹码

7. 骰子管理
已使用的骰子进入弃骰堆，部分特殊骰子可冷却复活

下一局重建公共骰池，玩家继续选骰

8. 骰子阶段限定（建议）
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

    private readonly TableSystem       _tableSystem;
    private readonly EventCenter       _eventCenter;
    public           List<DicePackage> AllDiceCells = new List<DicePackage>();
    private          CurGameData       CurGameData => _tableSystem.CurGameData;

    private CharacterPackage Player => _tableSystem.CurGameData.Player;
    private CharacterPackage Npc    => _tableSystem.CurGameData.Npc;

    public DiceSystem(TableSystem tableSystem, EventCenter eventCenter)
    {
        _tableSystem = tableSystem;
        _eventCenter = eventCenter;
        EventListener();
    }

    public void Init()
    {
        // 1. 准备阶段
        // 构建公共骰池（基础骰子、特殊骰子、角色专属骰子）
        // 玩家轮流从公共骰池选取若干骰子放入个人骰子槽（建议2~3颗）
        // 发放每人2张底牌
        CalculateDiceDistribution(CurGameData.CharacterCount, out var common, out var advanced, out var rare);
        var commonDice   = GetDice(common,   DiceRarity.Common);
        var advancedDice = GetDice(advanced, DiceRarity.Advanced);
        var rareDice     = GetDice(rare,     DiceRarity.Rare);
        AllDiceCells.AddRange(commonDice);
        AllDiceCells.AddRange(advancedDice);
        AllDiceCells.AddRange(rareDice);
        _tableSystem.SetAllDice(AllDiceCells);
    }

    public List<DicePackage> GetDice(int count, DiceRarity type)
    {
        var result = new List<DicePackage>();
        for (int i = 0; i < count; i++)
        {
            var d = new DicePackage();
            d.SetNewDice(type);
            result.Add(d);
        }

        return result;
    }

// public List<DiceCell> GetDice(bool __d100 = false)
// {
//     var d     = new List<DiceCell>();
//     var count = 1;
//     var face  = SetFace(__d100);
//     if (face == DiceType.D100)
//     {
//         count = 2;
//     }
//
//     for (var i = 0; i < count; i++)
//     {
//         //node 需要调整
//         // var dice = GameObject.Instantiate(GM.AllGameUseDataSet.Dice, Vector3.zero, Quaternion.identity);
//         // dice.DiceInit(face, i == 0);
//         // AllDiceCells.Add(dice);
//     }
//
//     return d;
// }

// private DiceType SetFace(bool __d100)
// {
//     return __d100
//                ? DiceType.D100
//                : CSharpExpand.EnumToList<DiceType>().Where(o => o != DiceType.D100).ToList().RandomList().First();
// }

    private void CalculateDiceDistribution(
        int     playerCount,
        out int commonDice,
        out int advancedDice,
        out int rareDice,
        float   r_common   = 0.6f,
        float   r_advanced = 0.3f)
    {
        var total = CalculateTotalDice(playerCount);

        // 为了防止浮点误差，最后一个用“总数减前两者”
        commonDice   = (int)Math.Floor(total * r_common);
        advancedDice = (int)Math.Floor(total * r_advanced);
        rareDice     = total - commonDice - advancedDice;
    }

    private int CalculateTotalDice(int playerCount, int minTotal = 10)
    {
        if (playerCount <= 0) return minTotal;

        var a     = 1.5;
        var b     = 2.0;
        var total = (int)(a * playerCount + b * Math.Sqrt(playerCount));
        return Math.Max(total, minTotal);
    }

    private void GetDiceToCharacter()
    {
        var playerDice = new List<DicePackage>();
        var npcDice = new List<DicePackage>();
        if (Player.IsDealer)
        {
            // 庄家领取3个骰子
            for (int i = 0; i < 3; i++)
            {
                var dice = AllDiceCells.RandomList().FirstOrDefault(); /* 生成或获取一个骰子数据包 */
                playerDice.Add(dice);
            }
            for (int i = 0; i < 2; i++)
            {
                var dice = AllDiceCells.RandomList().FirstOrDefault(); /* 生成或获取一个骰子数据包 */
                npcDice.Add(dice);
            }
        }
        else
        {
            // 非庄家可自定义，例如领取2个骰子
            for (int i = 0; i < 2; i++)
            {
                var dice = AllDiceCells.RandomList().FirstOrDefault(); /* 生成或获取一个骰子数据包 */
                playerDice.Add(dice);
            }
            for (int i = 0; i < 3; i++)
            {
                var dice = AllDiceCells.RandomList().FirstOrDefault(); /* 生成或获取一个骰子数据包 */
                npcDice.Add(dice);
            }
        }
        
            Player.SetCurrentDice(playerDice);
            Npc.SetCurrentDice(npcDice);
    }

    protected sealed override void EventListener()
    {
        _eventCenter.GetDiceToCharacter.AddListener(GetDiceToCharacter);
    }
}