using System;
using UnityEngine;

[Serializable]
public class TableChallengeInfo
{
    public int           StakeRequirement;
    public int           PowerLevel;
    public AILevel       AiLevel;
    public float         RewardMultiplier;
    public int           NpcBuyIn;
    public bool          IsBossTable;
    public int           BossPointRequirement;
    public bool          IsDestinyTable;
    public string        DestinyTag = string.Empty;
    public TableTag      Tag        = TableTag.Normal;
    public CharacterData NpcData;

    public bool CanChallenge(int playerChips)
    {
        return CanChallenge(playerChips, 0);
    }

    public bool CanChallenge(int playerChips, int bossPoint)
    {
        if (playerChips < StakeRequirement) return false;
        if (IsBossTable && bossPoint < BossPointRequirement) return false;
        return true;
    }

    public TableTag ResolveTableTag()
    {
        if (Tag != TableTag.Normal) return Tag;
        if (IsBossTable) return TableTag.Boss;
        if (IsDestinyTable) return ResolveDestinyTag(DestinyTag);
        return TableTag.Normal;
    }

    public static TableTag ResolveDestinyTag(string destinyTag)
    {
        if (string.IsNullOrWhiteSpace(destinyTag)) return TableTag.Normal;
        if (destinyTag.IndexOf("fate", StringComparison.OrdinalIgnoreCase) >= 0)
            return TableTag.DestinyFate;
        if (destinyTag.IndexOf("mad",   StringComparison.OrdinalIgnoreCase) >= 0 ||
            destinyTag.IndexOf("chaos", StringComparison.OrdinalIgnoreCase) >= 0)
            return TableTag.DestinyChaos;
        if (destinyTag.IndexOf("debt",  StringComparison.OrdinalIgnoreCase) >= 0 ||
            destinyTag.IndexOf("greed", StringComparison.OrdinalIgnoreCase) >= 0)
            return TableTag.DestinyGreed;
        if (destinyTag.IndexOf("cheat",   StringComparison.OrdinalIgnoreCase) >= 0 ||
            destinyTag.IndexOf("insight", StringComparison.OrdinalIgnoreCase) >= 0)
            return TableTag.DestinyInsight;
        return TableTag.Normal;
    }

    public string GetLockReason(int playerChips, int bossPoint)
    {
        if (playerChips < StakeRequirement)
            return $"Need {StakeRequirement} chips";
        if (IsBossTable && bossPoint < BossPointRequirement)
            return $"Need BossPoint {BossPointRequirement}";
        return string.Empty;
    }
}

public class CharacterTableParent : OBJ
{
    public  CharacterTable     cell;
    private AllGameUseDataSet  _allGameUseDataSet;
    private GameFlow           _gameFlow;
    public  TableChallengeInfo ChallengeInfo { get; private set; }
    public  Sprite             NormalTable;
    public  Sprite             FateTable;
    public  Sprite             ChaosTable;
    public  Sprite             InsightTable;
    public  Sprite             GreedTable;
    public  Sprite             BossTable;

    public bool TryGetTableSprite(TableTag tag, out Sprite sprite)
    {
        sprite = tag switch
        {
            TableTag.Boss           => BossTable,
            TableTag.DestinyFate    => FateTable,
            TableTag.DestinyChaos   => ChaosTable,
            TableTag.DestinyInsight => InsightTable,
            TableTag.DestinyGreed   => GreedTable,
            _                       => NormalTable
        };

        return sprite != null;
    }

    public void Connect(TableChallengeInfo info, GameFlow gameFlow, AllGameUseDataSet allGameUseDataSet)
    {
        ChallengeInfo      = info;
        _gameFlow          = gameFlow;
        _allGameUseDataSet = allGameUseDataSet;
        if (cell != null)
            cell.Init(ChallengeInfo, _gameFlow, this, _allGameUseDataSet);
    }

    // Backward compatibility for old call sites.
    public void Connect(TableChallengeInfo info, GameFlow gameFlow)
    {
        Connect(info, gameFlow, null);
    }

    // Backward compatibility for old call sites.
    public void Connect(CharacterData characterData, GameFlow gameFlow, AllGameUseDataSet allGameUseDataSet = null)
    {
        var fallback = new TableChallengeInfo
        {
            NpcData              = characterData,
            StakeRequirement     = 100,
            PowerLevel           = 1,
            AiLevel              = AILevel.Junior,
            RewardMultiplier     = 1f,
            NpcBuyIn             = 1000,
            IsBossTable          = false,
            BossPointRequirement = 0,
            IsDestinyTable       = false,
            DestinyTag           = string.Empty,
            Tag                  = TableTag.Normal
        };
        Connect(fallback, gameFlow, allGameUseDataSet);
    }
}
