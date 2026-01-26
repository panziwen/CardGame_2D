using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class DiceSystem : BaseSystem
{
    private GameOperation       _gameOperation;
    private CharacterAttribute  PlayerAtt => DataStream.I.PlayerAtt;
    private CharacterAttribute  NpcAtt    => DataStream.I.NpcAtt;
    private List<DiceAttribute> PublicDiceCells = new();
    private List<DiceAttribute> UsedDiceCells   = new();

    public void Init(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
        EventListener();
    }

    private void NewGameInit()
    {
        CalculateDiceDistribution(DataStream.I.CharacterCount, out var common, out var advanced, out var rare);
        var commonDice   = GetDice(common,   DiceRarity.Common);
        var advancedDice = GetDice(advanced, DiceRarity.Advanced);
        var rareDice     = GetDice(rare,     DiceRarity.Rare);
        CreateAllDicePackage(commonDice, advancedDice, rareDice);
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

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

    private void CreateAllDicePackage(List<DiceAttribute> commonDice, List<DiceAttribute> advancedDice,
                                      List<DiceAttribute> rareDice)
    {
        var allDiceCells = new List<DiceAttribute>(commonDice);
        allDiceCells.AddRange(advancedDice);
        allDiceCells.AddRange(rareDice);

        foreach (var o in allDiceCells.Where(o => PublicDiceCells.Contains(o) == false))
        {
            PublicDiceCells.Add(o);
            DataStream.I.AddPublicDice(o);
        }

        GlobalEventCenter.TableSetAllDice.Invoke(PublicDiceCells);
    }

    private List<DiceAttribute> GetDice(int count, DiceRarity type)
    {
        var result = new List<DiceAttribute>();
        for (var i = 0; i < count; i++)
        {
            var d = new DiceAttribute();
            d.Sides = SetNewDice(type);
            result.Add(d);
        }

        return result;
    }

    private void GetDiceToCharacter()
    {
        GetDiceToCharacter(PlayerAtt, out var playerDice, out var npcDice);

        // 分配给玩家
        foreach (var dice in playerDice)
        {
            dice.InitDice(DataStream.I.Player);
            DataStream.I.AddCharacterDice(true, dice);
        }

        PlayerAtt.Event.CharacterSetCurrentDice.Invoke(playerDice);

        // 分配给NPC
        foreach (var dice in npcDice)
        {
            dice.InitDice(DataStream.I.Npc);
            DataStream.I.AddCharacterDice(false, dice);
        }

        NpcAtt.Event.CharacterSetCurrentDice.Invoke(npcDice);

        // 同步公共池状态到TableSystem
        GlobalEventCenter.TableSetAllDice.Invoke(PublicDiceCells);

        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private int SetNewDice(DiceRarity rarity)
    {
        var dice = rarity switch
        {
            DiceRarity.Common => GetRandomDiceTypeByWeight(new Dictionary<DiceType, float>
            {
                { DiceType.D4, 0.7f }, { DiceType.D6, 0.3f } // D4概率70%，D6概率30%
            }),
            DiceRarity.Advanced => GetRandomDiceTypeByWeight(new Dictionary<DiceType, float>
            {
                { DiceType.D8, 0.6f }, { DiceType.D10, 0.4f }
            }),
            DiceRarity.Rare => GetRandomDiceTypeByWeight(new Dictionary<DiceType, float>
            {
                { DiceType.D12, 0.65f }, { DiceType.D20, 0.35f }
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(rarity), rarity, null)
        };
        return Side(dice);
    }

    private void GetDiceToCharacter(CharacterAttribute      player, out List<DiceAttribute> playerDice,
                                    out List<DiceAttribute> npcDice)
    {
        var playerCount = player.SelfSaveData.IsDealer
                              ? _gameOperation.DiceInitCount
                              : _gameOperation.DiceInitCount - 1;
        var npcCount = player.SelfSaveData.IsDealer ? _gameOperation.DiceInitCount - 1 : _gameOperation.DiceInitCount;

        // 分配玩家的骰子
        var selfDice = new List<DiceAttribute>();
        for (var i = 0; i < playerCount; i++)
        {
            var dice = GetRandomDice();
            selfDice.AddRange(dice);
            RemovePublicDice(dice);
        }

        // 分配NPC的骰子
        var enemyDice = new List<DiceAttribute>();
        for (var i = 0; i < npcCount; i++)
        {
            var dice = GetRandomDice();
            enemyDice.AddRange(dice);
            RemovePublicDice(dice);
        }

        playerDice = selfDice;
        npcDice    = enemyDice;
    }

    private DiceType GetRandomDiceTypeByWeight(Dictionary<DiceType, float> diceWeight)
    {
        if (diceWeight == null || diceWeight.Count == 0)
            throw new ArgumentException("类型和权重数组不可为空，且长度必须相等");
        var rand       = Random.value;
        var cumulative = 0f;
        foreach (var o in diceWeight)
        {
            cumulative += o.Value;
            if (rand < cumulative)
                return o.Key;
        }

        // 防止因浮点数精度问题遗漏
        return diceWeight.Last().Key;
    }

    private int Side(DiceType dice)
    {
        return dice switch
        {
            DiceType.D4   => 4,
            DiceType.D6   => 6,
            DiceType.D8   => 8,
            DiceType.D10  => 10,
            DiceType.D12  => 12,
            DiceType.D20  => 20,
            DiceType.D100 => 100,
            _             => throw new ArgumentOutOfRangeException()
        };
    }

    private List<DiceAttribute> GetRandomDice(int count = 1)
    {
        var result = new List<DiceAttribute>();
        if (PublicDiceCells.Count <= _gameOperation.PublicPoolDiceMinCount && UsedDiceCells.Any())
        {
            PublicDiceCells.AddRange(UsedDiceCells);
            UsedDiceCells.Clear();
        }

        for (var i = 0; i < count; i++)
        {
            if (PublicDiceCells.Count == 0)
            {
                Debug.LogError("No public dice available to draw.");
                break;
            }

            var idx  = Random.Range(0, PublicDiceCells.Count);
            var dice = PublicDiceCells[idx];
            result.Add(dice);
        }

        return result;
    }

    private void RemovePublicDice(List<DiceAttribute> dices)
    {
        foreach (var dice in dices)
        {
            RemovePublicDice(dice);
        }
    }

    // 从公共池抽取骰子并标记为已使用，通知 TableSystem 创建骰子对象
    private void DrawDice()
    {
        DrawDice(1);
    }

    private void DrawDice(int count)
    {
        var dices = GetRandomDice(count);
        if (dices == null || dices.Count == 0)
        {
            GlobalEventCenter.OnPhaseCompleted.Invoke();
            return;
        }

        // 从公共池移除并加入已用池
        RemovePublicDice(dices);
        UsedDiceCells.AddRange(dices);

        // 让 Table 创建骰子对象并展示
        GlobalEventCenter.TableGetUsedDice.Invoke(dices);

        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void RemovePublicDice(DiceAttribute dice)
    {
        PublicDiceCells.Remove(dice);
        DataStream.I.RemovePublicDice(dice);
    }

    private void CharacterUseDice()
    {
        if (PlayerAtt == null || NpcAtt == null) return;

        // 如果双方都已使用骰子，本阶段结束
        if (PlayerAtt.HasUsedDice && NpcAtt.HasUsedDice)
        {
            GlobalEventCenter.PlaceBet.Invoke();
            return;
        }

        // 选择当前要使用骰子的角色：优先让未使用骰子的玩家行动
        CharacterAttribute cur = GetCurUseDiceCharacter();
        if (cur == null)
        {
            GlobalEventCenter.PlaceBet.Invoke();
            return;
        }

        // 触发该角色的使用骰子流程（玩家为 UI/手动，NPC 会通过 AI 系统执行）
        cur.Event.CharacterUseDice.Invoke();
        //node 这里需要调整
        // 通知技能系统开始处理骰子效果
        // GlobalEventCenter.OnDicePlayed.Invoke();
        //node 这里需要调整
        // 一些技能会在执行后触发 OnDicePlayedEnd；为了保证流程前进，尝试触发结束事件。
        // GlobalEventCenter.OnDicePlayedEnd.Invoke();
        //node 这里需要调整
        // 如果双方已用完则进入下一阶段，否则继续骰子回合
        // if (PlayerAtt.HasUsedDice && NpcAtt.HasUsedDice)
        //     GlobalEventCenter.PlaceBet.Invoke();
        // else
        //     GlobalEventCenter.DiceTurn.Invoke();
    }

    private CharacterAttribute GetCurUseDiceCharacter()
    {
        if (PlayerAtt.ActionType == ActionType.Fold || NpcAtt.ActionType == ActionType.Fold)
        {
            Debug.Log("GetCurBetCharacter 有人弃牌,直接开牌");
            return null;
        }

        if (PlayerAtt.HasUsedDice && NpcAtt.HasUsedDice)
            return null;
        if (!PlayerAtt.HasUsedDice || !NpcAtt.HasUsedDice)
        {
            if (!PlayerAtt.HasUsedDice && !NpcAtt.HasUsedDice)
                return PlayerAtt.SelfSaveData.IsDealer ? NpcAtt : PlayerAtt;
            if (!PlayerAtt.HasUsedDice) return PlayerAtt;
            if (!NpcAtt.HasUsedDice) return NpcAtt;
        }

        return null;
    }

    protected sealed override void EventListener()
    {
        GlobalEventCenter.StartGameDiceSystemInit.AddListener(NewGameInit);
        GlobalEventCenter.GetDiceToCharacter.AddListener(GetDiceToCharacter);
        GlobalEventCenter.DrawDice.AddListener(DrawDice);
        GlobalEventCenter.DiceTurn.AddListener(CharacterUseDice);
    }
}