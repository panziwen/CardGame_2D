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
            DestinyTag           = string.Empty
        };
        Connect(fallback, gameFlow, allGameUseDataSet);
    }
}
