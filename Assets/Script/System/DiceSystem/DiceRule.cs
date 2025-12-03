using System;
using System.Collections.Generic;
using System.Linq;
using Random = UnityEngine.Random;

public class DiceRule : BaseSystem
{
    private GameOperation _gameOperation;
    private TableSystem   _tableSystem;

    public void Init(TableSystem tableSystem, GameOperation gameOperation)
    {
        _tableSystem   = tableSystem;
        _gameOperation = gameOperation;
    }

    public void CalculateDiceDistribution(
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

    public int SetNewDice(DiceRarity rarity)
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

    public void GetDiceToCharacter(CharacterAttribute      player, out List<DiceAttribute> playerDice,
                                   out List<DiceAttribute> npcDice)
    {
        var playerCount = player.SelfSaveData.IsDealer ? _gameOperation.DiceInitCount : _gameOperation.DiceInitCount - 1;
        var npcCount    = player.SelfSaveData.IsDealer ? _gameOperation.DiceInitCount - 1 : _gameOperation.DiceInitCount;

        // 分配玩家的骰子
        var selfDice = new List<DiceAttribute>();
        for (var i = 0; i < playerCount; i++)
        {
            var dice = _tableSystem.GetRandomDice();
            selfDice.AddRange(dice);
            GlobalEventCenter.TableRemovePublicDice.Invoke(dice);
        }

        // 分配NPC的骰子
        var enemyDice = new List<DiceAttribute>();
        for (var i = 0; i < npcCount; i++)
        {
            var dice = _tableSystem.GetRandomDice();
            enemyDice.AddRange(dice);
            GlobalEventCenter.TableRemovePublicDice.Invoke(dice);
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

    private int CalculateTotalDice(int playerCount, int minTotal = 10)
    {
        if (playerCount <= 0) return minTotal;
        var a     = 1.5;
        var b     = 2.0;
        var total = (int)(a * playerCount + b * Math.Sqrt(playerCount));
        return Math.Max(total, minTotal);
    }

    protected override void EventListener()
    {
    }
}