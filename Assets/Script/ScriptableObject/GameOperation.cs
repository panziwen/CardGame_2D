using System;
using Sirenix.OdinInspector;
using UnityEngine;

[Serializable]
[CreateAssetMenu(fileName = "GameOperation", menuName = "DataAssetGeneration/GameOperation", order = 0)]
[Searchable]
public class GameOperation : CusScriptableObject
{
    [Serializable]
    public class AIProfileTuning
    {
        [Range(0f, 1f)]   public float Aggression         = 0.45f;
        [Range(0f, 1f)]   public float BluffRate          = 0.08f;
        [Range(0f, 0.5f)] public float RandomJitter       = 0.17f;
        [Range(0f, 1f)]   public float DiceUseBase        = 0.48f;
        [Range(0f, 1f)]   public float DiceRiskTolerance  = 0.48f;
        [Range(0f, 1f)]   public float AllInThreshold     = 0.82f;
        [MinValue(0.1f)]  public float RaisePotFactorMin  = 0.5f;
        [MinValue(0.1f)]  public float RaisePotFactorMax  = 1.0f;
        [Range(0f, 1f)]   public float MagicUseBaseChance = 0.28f;
        [Range(0f, 1f)]   public float JokerUseBaseChance = 0.22f;

        public static AIProfileTuning CreateJunior()
        {
            return new AIProfileTuning
            {
                Aggression         = 0.24f,
                BluffRate          = 0.03f,
                RandomJitter       = 0.26f,
                DiceUseBase        = 0.36f,
                DiceRiskTolerance  = 0.3f,
                AllInThreshold     = 0.9f,
                RaisePotFactorMin  = 0.45f,
                RaisePotFactorMax  = 0.8f,
                MagicUseBaseChance = 0.2f,
                JokerUseBaseChance = 0.14f
            };
        }

        public static AIProfileTuning CreateIntermediate()
        {
            return new AIProfileTuning
            {
                Aggression         = 0.45f,
                BluffRate          = 0.08f,
                RandomJitter       = 0.17f,
                DiceUseBase        = 0.48f,
                DiceRiskTolerance  = 0.48f,
                AllInThreshold     = 0.82f,
                RaisePotFactorMin  = 0.5f,
                RaisePotFactorMax  = 1.0f,
                MagicUseBaseChance = 0.28f,
                JokerUseBaseChance = 0.22f
            };
        }

        public static AIProfileTuning CreateSenior()
        {
            return new AIProfileTuning
            {
                Aggression         = 0.62f,
                BluffRate          = 0.16f,
                RandomJitter       = 0.1f,
                DiceUseBase        = 0.56f,
                DiceRiskTolerance  = 0.63f,
                AllInThreshold     = 0.74f,
                RaisePotFactorMin  = 0.58f,
                RaisePotFactorMax  = 1.25f,
                MagicUseBaseChance = 0.36f,
                JokerUseBaseChance = 0.31f
            };
        }

        public static AIProfileTuning CreateBoss()
        {
            return new AIProfileTuning
            {
                Aggression         = 0.78f,
                BluffRate          = 0.24f,
                RandomJitter       = 0.06f,
                DiceUseBase        = 0.64f,
                DiceRiskTolerance  = 0.8f,
                AllInThreshold     = 0.68f,
                RaisePotFactorMin  = 0.65f,
                RaisePotFactorMax  = 1.45f,
                MagicUseBaseChance = 0.44f,
                JokerUseBaseChance = 0.4f
            };
        }
    }

    private static GameOperation _instance;

    public static GameOperation I
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<GameOperation>("DataSet/GameOperation");

            return _instance;
        }
    }

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int Operations = 5;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int PlayerPokerCount = 2;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int NpcPokerCount = 2;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int MaxMagicCardCount = 3;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int MagicCardUsePerBettingTurn = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int DealFlopPublicPokerLimit = 3;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int OtherPublicPokerLimit = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public float maxAngle = 60f; // 左右卡牌的最大角度（总共是 maxAngle * 2）

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public float CardDuration = 0.3f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [Range(0f, 1f)]
    public float JokerDrawChance = 0.12f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public bool UseSeparatePublicJokerChance = false;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [Range(0f, 1f)]
    public float PublicJokerDrawChance = 0.12f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [Range(0f, 1f)]
    public float BigJokerRate = 0.45f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int JokerPityDraws = 8;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public bool UseSeparatePublicJokerPity = false;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int PublicJokerPityDraws = 8;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [MinValue(1)]
    public int SmallJokerUsePerRoundLimit = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [MinValue(1)]
    public int BigJokerUsePerRoundLimit = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [MinValue(1)]
    public int SmallJokerEffectTriggerCount = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [MinValue(1)]
    public int BigJokerEffectTriggerCount = 2;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [MinValue(0)]
    public int SmallJokerMomentumCost = 2;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [MinValue(0)]
    public int BigJokerMomentumCost = 4;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [MinValue(0)]
    public int PublicSmallJokerPerRoundLimit = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")] [MinValue(0)]
    public int PublicBigJokerPerRoundLimit = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/DiceCell")]
    public int DiceInitCount = 3;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/DiceCell")]
    public float DiceRollTime = 1f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/DiceCell")]
    public float DiceVisualRecycleDelay = 0.18f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/DiceCell")]
    public int PublicPoolDiceMinCount = 3;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Animation")]
    public Vector2 DealStartPos = new Vector2();

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/SaveSystem")]
    public float AutoSaveTime = 60f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    public bool EnableAutoPlayForPlayer = false;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    public bool AutoContinueNextRound = false;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")] [MinValue(0)]
    public int AutoContinueMaxRounds = 100;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")] [MinValue(0f)]
    public float AutoContinueDelay = 0.15f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    public bool EnableRoundMetricsLog = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    public bool EnableMetricsCsvExport = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    public bool MetricsCsvAppend = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    public string MetricsCsvDirectoryName = "BattleMetrics";

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    public string MetricsCsvFilePrefix = "battle_metrics";

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Flow")]
    public bool EnableTurnTimeoutAutoAction = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Flow")] [MinValue(0.5f)]
    public float TurnTimeoutSeconds = 15f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Flow")]
    public bool PauseTurnTimeoutWhileSettingsOpen = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Flow")]
    public bool TurnTimeoutControlPlayerByAI = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Flow")]
    public bool EnableTutorialGuide = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/FX")]
    public bool EnableVfx = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/FX")]
    public bool EnableTextFx = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int MaxChapterCount = 0;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")]
    public bool ReturnToStartOnChapterTerminal = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")]
    public bool EnableAutoUnlockByCurrency = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")]
    public bool RestrictMagicByUnlock = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")]
    public bool RestrictDiceByUnlock = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(1)]
    public int DefaultInitialMagicUnlockCount = 8;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int MetaRpWinBase = 12;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int MetaRpDrawBase = 7;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int MetaRpLoseBase = 4;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0f)]
    public float MetaRpStakeFactor = 0.03f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0f)]
    public float MetaRpPowerFactor = 2f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int MetaBossWinToken = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int MetaBossDrawToken = 0;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int MetaBossLoseToken = 0;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int PlayerCharacterUnlockCostRp = 220;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int NpcCharacterUnlockCostRp = 140;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int MagicUnlockCostRp = 90;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int DiceUnlockCostRp = 130;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int DiceUnlockCostBossToken = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")]
    public bool EnableBossUnlockReward = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int BossUnlockRewardRp = 24;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int BossUnlockRewardBossToken = 0;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")]
    public bool EnableChapterAdvanceReward = true;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int ChapterAdvanceBaseRp = 80;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int ChapterAdvanceRpPerChapter = 25;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int ChapterAdvanceBaseBossToken = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int ChapterAdvanceExtraTokenEveryNChapter = 3;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int ChapterAdvanceExtraBossToken = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/AISystem")]
    public bool EnableAIDecisionLog = false;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/AISystem")]
    public AIProfileTuning JuniorAI = AIProfileTuning.CreateJunior();

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/AISystem")]
    public AIProfileTuning IntermediateAI = AIProfileTuning.CreateIntermediate();

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/AISystem")]
    public AIProfileTuning SeniorAI = AIProfileTuning.CreateSenior();

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/AISystem")]
    public AIProfileTuning BossAI = AIProfileTuning.CreateBoss();

    public AIProfileTuning GetAIProfile(AILevel level)
    {
        return level switch
        {
            AILevel.Junior       => JuniorAI       ?? AIProfileTuning.CreateJunior(),
            AILevel.Intermediate => IntermediateAI ?? AIProfileTuning.CreateIntermediate(),
            AILevel.Senior       => SeniorAI       ?? AIProfileTuning.CreateSenior(),
            AILevel.Boss         => BossAI         ?? AIProfileTuning.CreateBoss(),
            _                    => IntermediateAI ?? AIProfileTuning.CreateIntermediate()
        };
    }

    public void ApplyManualFlowMode()
    {
        EnableAutoPlayForPlayer = false;
        AutoContinueNextRound = false;
        // Manual flow should only disable regression automation, not core turn countdown.
        EnableTurnTimeoutAutoAction = true;
        TurnTimeoutControlPlayerByAI = false;
        EnableRoundMetricsLog = false;
        EnableMetricsCsvExport = false;
        MetricsCsvFilePrefix = "battle_metrics";
    }

    public void ApplyRegressionFlowMode(int rounds, string csvPrefix)
    {
        EnableAutoPlayForPlayer = true;
        AutoContinueNextRound = true;
        AutoContinueMaxRounds = Mathf.Max(1, rounds);
        AutoContinueDelay = 0.05f;
        EnableRoundMetricsLog = true;
        EnableMetricsCsvExport = true;
        EnableTurnTimeoutAutoAction = true;
        TurnTimeoutControlPlayerByAI = true;

        // Regression samples should append into the same csv for a run prefix.
        MetricsCsvAppend = true;
        MetricsCsvDirectoryName = "BattleMetrics";

        if (!string.IsNullOrWhiteSpace(csvPrefix))
            MetricsCsvFilePrefix = csvPrefix.Trim();
    }
}
