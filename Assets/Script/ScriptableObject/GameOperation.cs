using System;
using Sirenix.OdinInspector;
using UnityEngine;

[Serializable]
[CreateAssetMenu(fileName = "GameOperation", menuName = "DataAssetGeneration/GameOperation", order = 0)]
[Searchable]
public class GameOperation : CusScriptableObject
{
    private static GameOperation _instance;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public int Operations = 5;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public int PlayerPokerCount = 2;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public int NpcPokerCount = 2;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public int MaxMagicCardCount = 3;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public int MagicCardUsePerBettingTurn = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public int DealFlopPublicPokerLimit = 3;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public int OtherPublicPokerLimit = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public float maxAngle = 60f; // 左右卡牌的最大角度（总共是 maxAngle * 2）

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public float CardDuration = 0.3f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [Range(0f, 1f)]
    public float JokerDrawChance = 0.12f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public bool UseSeparatePublicJokerChance;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [Range(0f, 1f)]
    public float PublicJokerDrawChance = 0.12f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [Range(0f, 1f)]
    public float BigJokerRate = 0.45f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public int JokerPityDraws = 8;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public bool UseSeparatePublicJokerPity;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")]
    public int PublicJokerPityDraws = 8;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [MinValue(1)]
    public int SmallJokerUsePerRoundLimit = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [MinValue(1)]
    public int BigJokerUsePerRoundLimit = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [MinValue(1)]
    public int SmallJokerEffectTriggerCount = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [MinValue(1)]
    public int BigJokerEffectTriggerCount = 2;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [MinValue(0)]
    public int SmallJokerMomentumCost = 2;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [MinValue(0)]
    public int BigJokerMomentumCost = 4;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [MinValue(0)]
    public int PublicSmallJokerPerRoundLimit = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/CardCell")] [MinValue(0)]
    public int PublicBigJokerPerRoundLimit = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/DiceCell")]
    public int DiceInitCount = 3;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/DiceCell")]
    public float DiceRollTime = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/DiceCell")]
    public float DiceVisualRecycleDelay = 0.18f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/DiceCell")]
    public int PublicPoolDiceMinCount = 3;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Animation")]
    public Vector2 DealStartPos;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/SaveSystem")]
    public float AutoSaveTime = 60f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")]
    public bool EnableAutoPlayForPlayer;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")]
    public bool AutoContinueNextRound;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")] [MinValue(0)]
    public int AutoContinueMaxRounds = 100;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")] [MinValue(0f)]
    public float AutoContinueDelay = 0.15f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")] [MinValue(1f)]
    public float BatchTimeScale = 8f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")]
    public bool EnableBatchMinAiLevel = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")]
    public AILevel BatchMinAiLevel = AILevel.Intermediate;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")]
    public bool EnableRoundMetricsLog = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")]
    public bool EnableMetricsCsvExport = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")]
    public bool MetricsCsvAppend = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")]
    public string MetricsCsvDirectoryName = "BattleMetrics";

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Debug")]
    public string MetricsCsvFilePrefix = "battle_metrics";

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow")]
    public bool EnableTurnTimeoutAutoAction = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow")] [MinValue(0.5f)]
    public float TurnTimeoutSeconds = 15f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow")]
    public bool PauseTurnTimeoutWhileSettingsOpen = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow")]
    public bool TurnTimeoutControlPlayerByAI = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow")]
    public bool EnableTutorialGuide = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow/Tutorial")] [MultiLineProperty(2)]
    public string TutorialHintIntroOnTurn = "T1/5: Open Betting, then choose Check or Call.";

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow/Tutorial")] [MultiLineProperty(2)]
    public string TutorialHintIntroWait = "T1/5: Wait until betting turn comes to you.";

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow/Tutorial")] [MultiLineProperty(2)]
    public string TutorialHintBettingDoneOnTurn = "T2/5: Open Dice, pick one, then press Use or Cancel.";

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow/Tutorial")] [MultiLineProperty(2)]
    public string TutorialHintBettingDoneWait = "T2/5: Betting done. Wait for your dice phase.";

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow/Tutorial")] [MultiLineProperty(2)]
    public string TutorialHintDiceDone = "T3/5: Try using a Magic or Joker card when available.";

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow/Tutorial")] [MultiLineProperty(2)]
    public string TutorialHintMagicOrJoker =
        "T4/5: Trigger a linkage combo by producing or consuming a tag.";

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/Flow/Tutorial")] [MultiLineProperty(2)]
    public string TutorialHintLinkage = "T5/5: Round ending soon. Press Continue after result.";

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/FX")]
    public bool EnableVfx = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/FX")]
    public bool EnableTextFx = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(0)]
    public int MaxChapterCount;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress")]
    public bool ReturnToStartOnChapterTerminal = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress")]
    public bool EnableAutoUnlockByCurrency = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress")]
    public bool RestrictMagicByUnlock = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress")]
    public bool RestrictDiceByUnlock = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress")] [MinValue(1)]
    public int DefaultInitialMagicUnlockCount = 8;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint")]
    public bool EnableFatePointSystem = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")]
    public bool EnableFateUnlockCost = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")] [MinValue(0)]
    public int FateUnlockCharacterBaseCost = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")] [MinValue(0)]
    public int FateUnlockMagicBaseCost = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")] [MinValue(0)]
    public int FateUnlockDiceBaseCost = 2;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")] [MinValue(0)]
    public int FateUnlockStepCost = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")] [MinValue(0)]
    public int FateUnlockCostCap = 8;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")] [MinValue(1f)]
    public float FateUnlockBossMultiplier = 2f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")]
    public bool EnableFateTicketExchange = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")] [MinValue(1)]
    public int FateTicketBaseCost = 3;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")] [MinValue(0)]
    public int FateTicketStepCost = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Spend")] [MinValue(0)]
    public int FateTicketCostCap = 10;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint")] [MinValue(0)]
    public int FatePointBasePerSettlement;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint")] [MinValue(0)]
    public int FatePointWinBonus = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint")] [MinValue(0)]
    public int FatePointDrawBonus;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint")] [MinValue(0)]
    public int FatePointLoseBonus;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint")] [MinValue(1)]
    public int FatePointMaxPerSettlement = 10;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint")] [MinValue(0f)]
    public float FateHiddenDeltaToPointScale = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightMadness = 0.30f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightDeceit = 0.30f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightParanoia = 0.25f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightRationality = 0.25f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightUnyielding = 0.35f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightPersistence = 0.30f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightBroken = 0.30f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightLuck = 0.25f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightArrogance = 0.20f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightTotalObsession = 0.40f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightTrophyCount = 1.20f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightAllInCount = 0.35f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightBluffSuccessCount = 0.35f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightComebackCount = 0.60f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/HiddenWeights")] [MinValue(0f)]
    public float FateWeightBankruptcyCount = 0.15f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Convert")] [MinValue(1)]
    public int FateConvertMinSpend = 1;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Convert")] [MinValue(0f)]
    public float FateToMadnessPerPoint = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Convert")] [MinValue(0f)]
    public float FateToDeceitPerPoint = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Convert")] [MinValue(0f)]
    public float FateToParanoiaPerPoint = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Convert")] [MinValue(0f)]
    public float FateToRationalityPerPoint = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Convert")] [MinValue(0f)]
    public float FateToUnyieldingPerPoint = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Convert")] [MinValue(0f)]
    public float FateToPersistencePerPoint = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Convert")] [MinValue(0f)]
    public float FateToBrokenPerPoint = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Convert")] [MinValue(0f)]
    public float FateToLuckPerPoint = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/MetaProgress/FatePoint/Convert")] [MinValue(0f)]
    public float FateToArrogancePerPoint = 1f;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem")]
    public bool EnableAIDecisionLog;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem")]
    public bool EnableAIDecisionSummaryLog;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem")] [MinValue(10)]
    public int AIDecisionSummaryInterval = 30;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem")]
    public bool EnableBossStageScript = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem")]
    public bool EnableLongTermMemory = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem")]
    public bool EnableDestinyMemoryModel = true;

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem/BossStage")]
    public BossLinePackageTuning BossLinePackage = BossLinePackageTuning.CreateDefault();

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem/LongTermMemory")]
    public DestinyMemoryWeightTuning DestinyMemoryWeights = DestinyMemoryWeightTuning.CreateDefault();

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem/OpponentClassifier")]
    public OpponentTypeClassifierTuning OpponentTypeClassifier = OpponentTypeClassifierTuning.CreateDefault();

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem/DifficultyLayer")]
    public AIDifficultyLayerTuning AIDifficultyLayer = AIDifficultyLayerTuning.CreateDefault();

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem")]
    public AIProfileTuning JuniorAI = AIProfileTuning.CreateJunior();

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem")]
    public AIProfileTuning IntermediateAI = AIProfileTuning.CreateIntermediate();

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem")]
    public AIProfileTuning SeniorAI = AIProfileTuning.CreateSenior();

    [BoxGroup("BaseSystem")] [FoldoutGroup("BaseSystem/AISystem")]
    public AIProfileTuning BossAI = AIProfileTuning.CreateBoss();

    public static GameOperation I
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<GameOperation>("DataSet/GameOperation");

            return _instance;
        }
    }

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

    public BossLinePackageTuning GetBossLinePackage()
    {
        return BossLinePackage ??= BossLinePackageTuning.CreateDefault();
    }

    public DestinyMemoryWeightTuning GetDestinyMemoryWeights()
    {
        return DestinyMemoryWeights ??= DestinyMemoryWeightTuning.CreateDefault();
    }

    public OpponentTypeClassifierTuning GetOpponentTypeClassifier()
    {
        return OpponentTypeClassifier ??= OpponentTypeClassifierTuning.CreateDefault();
    }

    public AIDifficultyLayerTuning GetAIDifficultyLayer()
    {
        return AIDifficultyLayer ??= AIDifficultyLayerTuning.CreateDefault();
    }

    public void ApplyManualFlowMode()
    {
        EnableAutoPlayForPlayer = false;
        AutoContinueNextRound   = false;
        // Manual flow should only disable regression automation, not core turn countdown.
        EnableTurnTimeoutAutoAction  = true;
        TurnTimeoutControlPlayerByAI = false;
        EnableRoundMetricsLog        = false;
        EnableMetricsCsvExport       = false;
        MetricsCsvFilePrefix         = "battle_metrics";
    }

    public void ApplyRegressionFlowMode(int rounds, string csvPrefix)
    {
        EnableAutoPlayForPlayer      = true;
        AutoContinueNextRound        = true;
        AutoContinueMaxRounds        = Mathf.Max(1, rounds);
        AutoContinueDelay            = 0f;
        BatchTimeScale               = Mathf.Max(1f, BatchTimeScale);
        EnableRoundMetricsLog        = true;
        EnableMetricsCsvExport       = true;
        EnableTurnTimeoutAutoAction  = true;
        TurnTimeoutControlPlayerByAI = true;

        // Regression samples should append into the same csv for a run prefix.
        MetricsCsvAppend        = true;
        MetricsCsvDirectoryName = "BattleMetrics";

        if (!string.IsNullOrWhiteSpace(csvPrefix))
            MetricsCsvFilePrefix = csvPrefix.Trim();
    }

    public float GetFateToObsessionRatio(ObsessionType type)
    {
        return type switch
        {
            ObsessionType.Madness     => Mathf.Max(0f, FateToMadnessPerPoint),
            ObsessionType.Deceit      => Mathf.Max(0f, FateToDeceitPerPoint),
            ObsessionType.Paranoia    => Mathf.Max(0f, FateToParanoiaPerPoint),
            ObsessionType.Rationality => Mathf.Max(0f, FateToRationalityPerPoint),
            ObsessionType.Unyielding  => Mathf.Max(0f, FateToUnyieldingPerPoint),
            ObsessionType.Persistence => Mathf.Max(0f, FateToPersistencePerPoint),
            ObsessionType.Broken      => Mathf.Max(0f, FateToBrokenPerPoint),
            ObsessionType.Luck        => Mathf.Max(0f, FateToLuckPerPoint),
            ObsessionType.Arrogance   => Mathf.Max(0f, FateToArrogancePerPoint),
            _                         => 0f
        };
    }

    [Serializable]
    public class OpponentTypeClassifierTuning
    {
        [Range(0f, 1f)] public float MinimumReadConfidence       = 0.32f;
        [Range(0f, 1f)] public float NitFoldThreshold            = 0.58f;
        [Range(0f, 1f)] public float NitAggressionMax            = 0.52f;
        [Range(0f, 1f)] public float LagAggressionThreshold      = 0.64f;
        [Range(0f, 1f)] public float LagRaiseRateThreshold       = 0.28f;
        [Range(0f, 1f)] public float LagFoldMax                  = 0.5f;
        [Range(0f, 1f)] public float CallingStationCallThreshold = 0.4f;
        [Range(0f, 1f)] public float CallingStationFoldMax       = 0.26f;
        [Range(0f, 1f)] public float CallingStationRaiseMax      = 0.24f;
        [Range(0f, 1f)] public float ManiacAggressionThreshold   = 0.78f;
        [Range(0f, 1f)] public float ManiacAggroCommitThreshold  = 0.62f;
        [Range(0f, 1f)] public float ManiacVolatilityThreshold   = 0.62f;
        [Range(0f, 1f)] public float VolatilityWeight            = 0.28f;
        [Range(0f, 1f)] public float PressureWeight              = 0.18f;

        public static OpponentTypeClassifierTuning CreateDefault()
        {
            return new OpponentTypeClassifierTuning();
        }
    }

    [Serializable]
    public class AIDifficultyLayerTuning
    {
        public DecisionLayer Junior       = DecisionLayer.CreateJunior();
        public DecisionLayer Intermediate = DecisionLayer.CreateIntermediate();
        public DecisionLayer Senior       = DecisionLayer.CreateSenior();
        public DecisionLayer Boss         = DecisionLayer.CreateBoss();

        public DecisionLayer Get(AILevel level)
        {
            return level switch
            {
                AILevel.Junior       => Junior       ?? DecisionLayer.CreateJunior(),
                AILevel.Intermediate => Intermediate ?? DecisionLayer.CreateIntermediate(),
                AILevel.Senior       => Senior       ?? DecisionLayer.CreateSenior(),
                AILevel.Boss         => Boss         ?? DecisionLayer.CreateBoss(),
                _                    => Intermediate ?? DecisionLayer.CreateIntermediate()
            };
        }

        public static AIDifficultyLayerTuning CreateDefault()
        {
            return new AIDifficultyLayerTuning();
        }

        [Serializable]
        public class DecisionLayer
        {
            [Range(0.5f,  1.5f)] public float BaseScoreScale       = 1f;
            [Range(0.3f,  2f)]   public float ExploitLineBiasScale = 1f;
            [Range(0.3f,  2f)]   public float PhaseReadBiasScale   = 1f;
            [Range(0.3f,  2f)]   public float BossBiasScale        = 1f;
            [Range(0.4f,  1.8f)] public float RandomnessScale      = 1f;
            [Range(-0.3f, 0.3f)] public float CheckOffset;
            [Range(-0.3f, 0.3f)] public float CallOffset;
            [Range(-0.3f, 0.3f)] public float FoldOffset;
            [Range(-0.3f, 0.3f)] public float RaiseOffset;
            [Range(-0.3f, 0.3f)] public float AllInOffset;
            [Range(0f,    0.4f)] public float PressureFoldBonus;

            public static DecisionLayer CreateJunior()
            {
                return new DecisionLayer
                {
                    BaseScoreScale       = 0.96f,
                    ExploitLineBiasScale = 0.72f,
                    PhaseReadBiasScale   = 0.74f,
                    BossBiasScale        = 0.84f,
                    RandomnessScale      = 1.32f,
                    CheckOffset          = 0.04f,
                    CallOffset           = 0.06f,
                    FoldOffset           = 0.06f,
                    RaiseOffset          = -0.05f,
                    AllInOffset          = -0.08f,
                    PressureFoldBonus    = 0.2f
                };
            }

            public static DecisionLayer CreateIntermediate()
            {
                return new DecisionLayer();
            }

            public static DecisionLayer CreateSenior()
            {
                return new DecisionLayer
                {
                    BaseScoreScale       = 1.04f,
                    ExploitLineBiasScale = 1.14f,
                    PhaseReadBiasScale   = 1.12f,
                    BossBiasScale        = 1.08f,
                    RandomnessScale      = 0.82f,
                    CheckOffset          = -0.02f,
                    FoldOffset           = -0.04f,
                    RaiseOffset          = 0.03f,
                    AllInOffset          = 0.02f,
                    PressureFoldBonus    = 0.08f
                };
            }

            public static DecisionLayer CreateBoss()
            {
                return new DecisionLayer
                {
                    BaseScoreScale       = 1.08f,
                    ExploitLineBiasScale = 1.24f,
                    PhaseReadBiasScale   = 1.26f,
                    BossBiasScale        = 1.2f,
                    RandomnessScale      = 0.66f,
                    CheckOffset          = -0.04f,
                    CallOffset           = -0.02f,
                    FoldOffset           = -0.06f,
                    RaiseOffset          = 0.05f,
                    AllInOffset          = 0.04f,
                    PressureFoldBonus    = 0.04f
                };
            }
        }
    }

    [Serializable]
    public class AIProfileTuning
    {
        [Range(0f, 1f)]        public float Aggression             = 0.45f;
        [Range(0f, 1f)]        public float BluffRate              = 0.08f;
        [Range(0f, 0.5f)]      public float RandomJitter           = 0.17f;
        [Range(0f, 1f)]        public float DiceUseBase            = 0.48f;
        [Range(0f, 1f)]        public float DiceRiskTolerance      = 0.48f;
        [Range(0f, 1f)]        public float AllInThreshold         = 0.82f;
        [MinValue(0.1f)]       public float RaisePotFactorMin      = 0.5f;
        [MinValue(0.1f)]       public float RaisePotFactorMax      = 1.0f;
        [Range(0f,     1f)]    public float MagicUseBaseChance     = 0.28f;
        [Range(0f,     1f)]    public float JokerUseBaseChance     = 0.22f;
        [Range(0.5f,   2f)]    public float EquitySampleMultiplier = 1f;
        [Range(0.03f,  0.15f)] public float EquityEarlyStopError   = 0.082f;
        [Range(-0.35f, 0.35f)] public float EnemyRangeTightnessBias;
        [Range(0.5f,   1.6f)]  public float RaiseProbeScale     = 1f;
        [Range(0.5f,   1.6f)]  public float RaisePressureScale  = 1f;
        [Range(0.5f,   1.8f)]  public float RaiseValueScale     = 1f;
        [Range(0.7f,   2f)]    public float RaisePolarizedScale = 1f;
        [Range(0f,     1f)]    public float LineBluffRate       = 0.2f;
        [Range(0f,     1f)]    public float LineTrapRate        = 0.25f;
        [Range(0f,     1f)]    public float LineThinValueRate   = 0.3f;
        [Range(0f,     1f)]    public float LineHeroCallRate    = 0.28f;

        public static AIProfileTuning CreateJunior()
        {
            return new AIProfileTuning
            {
                Aggression              = 0.24f,
                BluffRate               = 0.03f,
                RandomJitter            = 0.26f,
                DiceUseBase             = 0.36f,
                DiceRiskTolerance       = 0.3f,
                AllInThreshold          = 0.9f,
                RaisePotFactorMin       = 0.45f,
                RaisePotFactorMax       = 0.8f,
                MagicUseBaseChance      = 0.2f,
                JokerUseBaseChance      = 0.14f,
                EquitySampleMultiplier  = 0.85f,
                EquityEarlyStopError    = 0.1f,
                EnemyRangeTightnessBias = -0.02f,
                RaiseProbeScale         = 1.05f,
                RaisePressureScale      = 0.92f,
                RaiseValueScale         = 0.9f,
                RaisePolarizedScale     = 0.84f,
                LineBluffRate           = 0.1f,
                LineTrapRate            = 0.16f,
                LineThinValueRate       = 0.18f,
                LineHeroCallRate        = 0.14f
            };
        }

        public static AIProfileTuning CreateIntermediate()
        {
            return new AIProfileTuning
            {
                Aggression              = 0.45f,
                BluffRate               = 0.08f,
                RandomJitter            = 0.17f,
                DiceUseBase             = 0.48f,
                DiceRiskTolerance       = 0.48f,
                AllInThreshold          = 0.82f,
                RaisePotFactorMin       = 0.5f,
                RaisePotFactorMax       = 1.0f,
                MagicUseBaseChance      = 0.28f,
                JokerUseBaseChance      = 0.22f,
                EquitySampleMultiplier  = 1f,
                EquityEarlyStopError    = 0.082f,
                EnemyRangeTightnessBias = 0f,
                RaiseProbeScale         = 1f,
                RaisePressureScale      = 1f,
                RaiseValueScale         = 1f,
                RaisePolarizedScale     = 1f,
                LineBluffRate           = 0.2f,
                LineTrapRate            = 0.24f,
                LineThinValueRate       = 0.3f,
                LineHeroCallRate        = 0.28f
            };
        }

        public static AIProfileTuning CreateSenior()
        {
            return new AIProfileTuning
            {
                Aggression              = 0.62f,
                BluffRate               = 0.16f,
                RandomJitter            = 0.1f,
                DiceUseBase             = 0.56f,
                DiceRiskTolerance       = 0.63f,
                AllInThreshold          = 0.74f,
                RaisePotFactorMin       = 0.58f,
                RaisePotFactorMax       = 1.25f,
                MagicUseBaseChance      = 0.36f,
                JokerUseBaseChance      = 0.31f,
                EquitySampleMultiplier  = 1.15f,
                EquityEarlyStopError    = 0.068f,
                EnemyRangeTightnessBias = 0.02f,
                RaiseProbeScale         = 0.95f,
                RaisePressureScale      = 1.08f,
                RaiseValueScale         = 1.12f,
                RaisePolarizedScale     = 1.18f,
                LineBluffRate           = 0.28f,
                LineTrapRate            = 0.34f,
                LineThinValueRate       = 0.42f,
                LineHeroCallRate        = 0.38f
            };
        }

        public static AIProfileTuning CreateBoss()
        {
            return new AIProfileTuning
            {
                Aggression              = 0.78f,
                BluffRate               = 0.24f,
                RandomJitter            = 0.06f,
                DiceUseBase             = 0.64f,
                DiceRiskTolerance       = 0.8f,
                AllInThreshold          = 0.68f,
                RaisePotFactorMin       = 0.65f,
                RaisePotFactorMax       = 1.45f,
                MagicUseBaseChance      = 0.44f,
                JokerUseBaseChance      = 0.4f,
                EquitySampleMultiplier  = 1.3f,
                EquityEarlyStopError    = 0.056f,
                EnemyRangeTightnessBias = 0.04f,
                RaiseProbeScale         = 0.9f,
                RaisePressureScale      = 1.12f,
                RaiseValueScale         = 1.2f,
                RaisePolarizedScale     = 1.32f,
                LineBluffRate           = 0.36f,
                LineTrapRate            = 0.48f,
                LineThinValueRate       = 0.52f,
                LineHeroCallRate        = 0.44f
            };
        }
    }

    [Serializable]
    public class BossLinePackageTuning
    {
        [Range(0f,    1f)]   public float PackageRollRandomLerp               = 0.22f;
        [Range(0f,    1f)]   public float OpeningTrapBiasBase                 = 0.54f;
        [Range(0f,    1f)]   public float OpeningTrapPotentialWeight          = 0.24f;
        [Range(0f,    1f)]   public float OpeningLineTrapRateWeight           = 0.18f;
        [Range(0f,    1f)]   public float MidfightPressureBiasBase            = 0.56f;
        [Range(0f,    1f)]   public float MidfightStagePressureWeight         = 0.2f;
        [Range(0f,    1f)]   public float MidfightLineBluffRateWeight         = 0.12f;
        [Range(0f,    1f)]   public float FinisherKillBiasBase                = 0.62f;
        [Range(0f,    1f)]   public float FinisherStagePressureWeight         = 0.22f;
        [Range(0f,    1f)]   public float FinisherLineThinValueRateWeight     = 0.1f;
        [Range(-0.5f, 0.5f)] public float OpeningTrapPotFactorDelta           = -0.08f;
        [Range(-0.5f, 0.5f)] public float MidfightPressurePotFactorDelta      = 0.09f;
        [Range(-0.5f, 0.5f)] public float FinisherKillPotFactorBaseDelta      = 0.14f;
        [Range(0f,    0.5f)] public float FinisherKillPotFactorPressureWeight = 0.08f;

        public static BossLinePackageTuning CreateDefault()
        {
            return new BossLinePackageTuning();
        }
    }

    [Serializable]
    public class DestinyMemoryWeightTuning
    {
        public MemoryBlendWeights DefaultModel = MemoryBlendWeights.CreateDefault();
        public MemoryBlendWeights MadModel     = MemoryBlendWeights.CreateMad();
        public MemoryBlendWeights CheatModel   = MemoryBlendWeights.CreateCheat();
        public MemoryBlendWeights DebtModel    = MemoryBlendWeights.CreateDebt();
        public MemoryBlendWeights FateModel    = MemoryBlendWeights.CreateFate();

        public static DestinyMemoryWeightTuning CreateDefault()
        {
            return new DestinyMemoryWeightTuning();
        }

        [Serializable]
        public class MemoryBlendWeights
        {
            [Range(0f, 2f)] public float BlendScale        = 1f;
            [Range(0f, 2f)] public float AggressionWeight  = 1f;
            [Range(0f, 2f)] public float FoldWeight        = 1f;
            [Range(0f, 2f)] public float RaiseWeight       = 1f;
            [Range(0f, 2f)] public float CallWeight        = 1f;
            [Range(0f, 2f)] public float CommitWeight      = 1f;
            [Range(0f, 2f)] public float AggroCommitWeight = 1f;

            public static MemoryBlendWeights CreateDefault()
            {
                return new MemoryBlendWeights();
            }

            public static MemoryBlendWeights CreateMad()
            {
                return new MemoryBlendWeights
                {
                    BlendScale        = 1.2f,
                    AggressionWeight  = 1.24f,
                    FoldWeight        = 0.84f,
                    RaiseWeight       = 1.28f,
                    CallWeight        = 0.82f,
                    CommitWeight      = 1.06f,
                    AggroCommitWeight = 1.25f
                };
            }

            public static MemoryBlendWeights CreateCheat()
            {
                return new MemoryBlendWeights
                {
                    BlendScale        = 1.12f,
                    AggressionWeight  = 1.06f,
                    FoldWeight        = 1.05f,
                    RaiseWeight       = 1.14f,
                    CallWeight        = 0.9f,
                    CommitWeight      = 0.96f,
                    AggroCommitWeight = 1.08f
                };
            }

            public static MemoryBlendWeights CreateDebt()
            {
                return new MemoryBlendWeights
                {
                    BlendScale        = 0.92f,
                    AggressionWeight  = 0.82f,
                    FoldWeight        = 1.22f,
                    RaiseWeight       = 0.82f,
                    CallWeight        = 1.2f,
                    CommitWeight      = 1.1f,
                    AggroCommitWeight = 0.86f
                };
            }

            public static MemoryBlendWeights CreateFate()
            {
                return new MemoryBlendWeights
                {
                    BlendScale        = 1.04f,
                    AggressionWeight  = 1f,
                    FoldWeight        = 1f,
                    RaiseWeight       = 1f,
                    CallWeight        = 1f,
                    CommitWeight      = 1f,
                    AggroCommitWeight = 1f
                };
            }
        }
    }
}
