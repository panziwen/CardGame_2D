using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class AISystem : BaseSystem
{
    private const float InvalidScore               = -999f;
    private const float WeakHandThreshold          = 0.45f;
    private const float StrongHandThreshold        = 0.75f;
    private const float DefaultEnemyAggression     = 0.5f;
    private const float DefaultEnemyFoldTendency   = 0.35f;
    private const float DefaultEnemyRangeTightness = 0.52f;
    private const int   RankBase                   = 15;
    private const int   RankDigitCount             = 5;
    private const int   RankBasePow5               = 759375; // 15^5

    private static readonly float[] CategoryStrengthFloor =
        { 0.20f, 0.45f, 0.59f, 0.68f, 0.75f, 0.82f, 0.88f, 0.94f, 0.985f };

    private static readonly float[] CategoryStrengthCeil =
        { 0.44f, 0.58f, 0.67f, 0.74f, 0.81f, 0.87f, 0.93f, 0.98f, 0.999f };

    private static readonly Dictionary<string, OpponentLongTermMemory> OpponentLongTermMemoryByKey =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<AILevel, DecisionTelemetry> _decisionTelemetryByLevel = new();
    private readonly Dictionary<int, OpponentReadState> _opponentReads = new();
    private GameOperation _gameOperation;
    private bool _longTermMemoryBootstrapped;
    private bool EnableDecisionLog => _gameOperation != null && _gameOperation.EnableAIDecisionLog;
    private bool EnableDecisionSummaryLog => _gameOperation != null && _gameOperation.EnableAIDecisionSummaryLog;
    private int DecisionSummaryInterval => Mathf.Max(10, _gameOperation?.AIDecisionSummaryInterval ?? 30);
    private bool EnableBossStageScript => _gameOperation == null || _gameOperation.EnableBossStageScript;
    private bool EnableLongTermMemory => _gameOperation == null || _gameOperation.EnableLongTermMemory;
    private bool EnableDestinyMemoryModel => _gameOperation == null || _gameOperation.EnableDestinyMemoryModel;

    private GameOperation.BossLinePackageTuning BossLinePackageConfig =>
        _gameOperation?.GetBossLinePackage() ?? GameOperation.BossLinePackageTuning.CreateDefault();

    private GameOperation.DestinyMemoryWeightTuning DestinyMemoryConfig =>
        _gameOperation?.GetDestinyMemoryWeights() ?? GameOperation.DestinyMemoryWeightTuning.CreateDefault();

    private GameOperation.OpponentTypeClassifierTuning OpponentTypeClassifierConfig =>
        _gameOperation?.GetOpponentTypeClassifier() ?? GameOperation.OpponentTypeClassifierTuning.CreateDefault();

    private GameOperation.AIDifficultyLayerTuning AIDifficultyLayerConfig =>
        _gameOperation?.GetAIDifficultyLayer() ?? GameOperation.AIDifficultyLayerTuning.CreateDefault();

    public void Init(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
        _opponentReads.Clear();
        _decisionTelemetryByLevel.Clear();
        _longTermMemoryBootstrapped = false;
        EventListener();
    }

    private static LinkageArchetypeType GetArchetype(Character character)
    {
        return character?.Attribute != null
                   ? character.Attribute.LinkageArchetype
                   : LinkageArchetypeType.None;
    }

    private static bool IsBehind(Character character, float ratio = 0.3f)
    {
        return character?.Attribute != null && character.Attribute.IsBehindByRatio(ratio);
    }

    private void AIBet(Character self)
    {
        EnsureLongTermMemoryBootstrapped();
        if (!TryBuildBettingContext(self, out var context))
            return;

        if (context.EnemyFolded)
        {
            var settleAction = context.ToCall > 0 ? ActionType.Call : ActionType.Check;
            RecordBetDecision(self, context, settleAction, 0);
            SetAction(self, context.ToCall, 0, settleAction);
            return;
        }

        var profile = BuildAdaptiveProfile(self, context);

        // Encourage cross-system chaining: betting AI may use both joker and magic in one betting window.
        var usedJoker = TryUseJokerCard(self, context, profile);
        var usedMagic = TryUseMagicCard(self, context, profile);
        if (EnableDecisionLog && (usedJoker || usedMagic))
            Debug.Log(
                      $"[AI-Linkage] {self.CharacterName}/{self.AILevel} pre-bet used: joker={(usedJoker ? "Y" : "N")}, magic={(usedMagic ? "Y" : "N")}");

        if (!TryBuildBettingContext(self, out context))
            return;

        profile = BuildAdaptiveProfile(self, context);

        var action = ChooseBettingAction(context,
                                         profile,
                                         out var raiseAmount,
                                         out var exploitMode,
                                         out var lineIntent,
                                         out var bossLinePackage);
        if (!context.LegalActions.Contains(action))
            action = context.LegalActions.FirstOrDefault();

        if (action == ActionType.None)
            action = context.ToCall > 0 ? ActionType.Fold : ActionType.Check;

        if (action == ActionType.Raise && raiseAmount <= 0)
            action = context.ToCall > 0 && context.LegalActions.Contains(ActionType.Call)
                         ? ActionType.Call
                         : ActionType.Check;

        if (EnableDecisionLog)
            Debug.Log(
                      $"[AI-Bet] {self.CharacterName}/{self.AILevel} street={context.Street} phase={context.Phase} bossStage={context.BossStage} bossP={context.BossStagePressure:F2} bossPack={bossLinePackage} round={context.MatchRoundIndex} mode={exploitMode} line={lineIntent} hand={context.HandStrength:F2} eq={context.ShowdownEquity:F2} unc={context.EquityUncertainty:F3} conf={context.DecisionConfidence:F2} draw={context.DrawPotential:F2} wet={context.BoardWetness:F2} trap={context.TrapPotential:F2} ctrl={context.PotControlPreference:F2} oppAgg={context.EnemyAggression:F2} oppFold={context.EnemyFoldTendency:F2} oppRaise={context.EnemyRaiseRate:F2} oppCall={context.EnemyCallRate:F2} oppCommit={context.EnemyVoluntaryCommitRate:F2} oppACommit={context.EnemyAggroCommitRate:F2} oppVol={context.EnemyVolatility:F2} oppPress={context.EnemyActionPressure:F2} oppStyle={context.EnemyStyle} styleConf={context.EnemyStyleConfidence:F2} read={context.EnemyReadConfidence:F2} mem={context.LongTermReadWeight:F2} memModel={context.DestinyMemoryModel} toCall={context.ToCall} pot={context.Pot} spr={context.Spr:F2} legal=[{string.Join(",", context.LegalActions)}] action={action} raise={raiseAmount}");

        RecordBetDecision(self, context, action, raiseAmount);
        SetAction(self, context.ToCall, raiseAmount, action);
    }

    private AIProfile BuildAdaptiveProfile(Character self, BettingDecisionContext context)
    {
        var profile = GetProfile(self.AILevel);
        profile = ApplyWorldBehaviorModifiers(profile, self, true, context);
        profile = ApplyPhaseAndOpponentModifiers(profile, context);
        if (EnableBossStageScript)
            profile = ApplyBossStageScript(profile, context);
        return profile;
    }

    private bool TryBuildBettingContext(Character self, out BettingDecisionContext context)
    {
        context = new BettingDecisionContext
        {
            LegalActions = new List<ActionType>()
        };

        if (self == null || self.Attribute == null || self.Enemy == null || self.Enemy.Attribute == null)
            return false;

        context.Self  = self;
        context.Enemy = self.Enemy;
        var handEval = EvaluateHandEvaluation(self);
        context.HandStrength       = handEval.Strength;
        context.DrawPotential      = handEval.DrawPotential;
        context.ShowdownEquity     = handEval.ShowdownEquity;
        context.EquityUncertainty  = handEval.EquityUncertainty;
        context.DecisionConfidence = handEval.Confidence;
        context.ToCall             = Mathf.Max(0, context.Enemy.CurrentBet - self.CurrentBet);
        context.MinRaise           = Mathf.Max(1, DataStream.I?.CurGameSaveData?.MinRaise ?? 1);
        context.Pot                = Mathf.Max(0, DataStream.I?.CurGameSaveData?.MainPot  ?? 0);
        context.PublicCount        = DataStream.I?.CurGameSaveData?.PublicCard?.Count ?? 0;
        context.Street             = ResolveStreetPhase(context.PublicCount);
        context.BoardWetness       = EvaluateBoardWetness();
        context.PotOdds = context.ToCall > 0
                              ? context.ToCall / (float)Mathf.Max(1, context.Pot + context.ToCall)
                              : 0f;
        var effectiveStack = Mathf.Min(self.Chips, context.Enemy.Chips);
        context.Spr = context.Pot > 0 ? effectiveStack / (float)context.Pot : 4f;
        context.ChipPressure = context.ToCall > 0
                                   ? Mathf.Clamp01(context.ToCall / (float)Mathf.Max(1, self.Chips))
                                   : 0f;
        context.MatchRoundIndex = Mathf.Max(1, DataStream.I?.WorldProgress?.LastRoundIndex ?? 1);
        context.OnlyCall        = self.Attribute.OnlyCall;
        context.EnemyAllIn      = context.Enemy.ActionType == ActionType.AllIn;
        context.EnemyFolded     = context.Enemy.ActionType == ActionType.Fold;
        UpdateOpponentRead(ref context);
        ApplyLongTermOpponentMemory(ref context);
        var profile = GetProfile(self.AILevel);
        context.EnemyRangeTightness = EstimateEnemyRangeTightness(context.EnemyAggression,
                                                                  context.EnemyFoldTendency,
                                                                  context.Enemy.ActionType,
                                                                  context.Pot,
                                                                  context.Enemy.RoundContribution,
                                                                  profile.EnemyRangeTightnessBias);
        context.TrapPotential = EvaluateTrapPotential(context.HandStrength,
                                                      context.EnemyAggression,
                                                      context.BoardWetness,
                                                      context.PublicCount);
        context.PotControlPreference = EvaluatePotControlPreference(context.HandStrength,
                                                                    context.Spr,
                                                                    context.BoardWetness,
                                                                    context.EnemyAggression,
                                                                    context.PublicCount);
        context.Phase = ResolveMatchPhase(context);
        if (EnableBossStageScript)
        {
            context.BossStage         = ResolveBossStage(context);
            context.BossStagePressure = EvaluateBossStagePressure(context);
        }
        else
        {
            context.BossStage         = BossStage.None;
            context.BossStagePressure = 0f;
        }

        ResolveOpponentStyle(ref context);
        context.LegalActions = BuildLegalActions(context);
        return true;
    }

    private static List<ActionType> BuildLegalActions(BettingDecisionContext context)
    {
        var actions = new List<ActionType>();
        var stack   = Mathf.Max(0, context.Self?.Chips ?? 0);

        if (context.EnemyFolded)
        {
            actions.Add(context.ToCall > 0 ? ActionType.Call : ActionType.Check);
            return actions;
        }

        if (context.ToCall <= 0)
            actions.Add(ActionType.Check);
        else if (stack > 0)
            actions.Add(ActionType.Call);

        if (context.ToCall > 0)
            actions.Add(ActionType.Fold);

        var canRaise = !context.OnlyCall
                       && stack                  > context.ToCall
                       && stack - context.ToCall >= context.MinRaise;
        if (canRaise)
            actions.Add(ActionType.Raise);

        var canAllIn = stack > 0 && (!context.OnlyCall || stack <= context.ToCall);
        if (canAllIn)
            actions.Add(ActionType.AllIn);

        if (actions.Count == 0)
            actions.Add(context.ToCall > 0 ? ActionType.Fold : ActionType.Check);

        return actions;
    }

    private void UpdateOpponentRead(ref BettingDecisionContext context)
    {
        var enemy = context.Enemy;
        if (enemy == null)
        {
            context.EnemyAggression          = DefaultEnemyAggression;
            context.EnemyFoldTendency        = DefaultEnemyFoldTendency;
            context.EnemyRangeTightness      = DefaultEnemyRangeTightness;
            context.EnemyRaiseRate           = 0.22f;
            context.EnemyCallRate            = 0.26f;
            context.EnemyVoluntaryCommitRate = 0.42f;
            context.EnemyAggroCommitRate     = 0.45f;
            context.EnemyReadConfidence      = 0f;
            context.EnemyVolatility          = 0.4f;
            context.EnemyActionPressure      = 0f;
            context.EnemyStyle               = OpponentStyle.Unknown;
            context.EnemyStyleConfidence     = 0f;
            return;
        }

        var key = enemy.GetInstanceID();
        _opponentReads.TryGetValue(key, out var state);
        var enemyAction       = enemy.ActionType;
        var roundContribution = enemy.RoundContribution;
        var changedObservation = state.LastObservedAction            != enemyAction       ||
                                 state.LastObservedRoundContribution != roundContribution ||
                                 state.LastObservedPot               != context.Pot;

        if (changedObservation)
        {
            var actionAggression = enemyAction switch
            {
                ActionType.Fold  => 0.1f,
                ActionType.Check => 0.35f,
                ActionType.Call  => 0.45f,
                ActionType.Raise => 0.82f,
                ActionType.AllIn => 1f,
                _                => 0.5f
            };
            var sizeSignal = Mathf.Clamp01(enemy.LastBetAmount / (float)Mathf.Max(1, context.Pot + context.ToCall));
            var combinedAggression = Mathf.Clamp01(actionAggression * 0.75f + sizeSignal * 0.25f);

            var foldSignal = enemyAction switch
            {
                ActionType.Fold  => 1f,
                ActionType.Check => 0.35f,
                ActionType.Call  => 0.25f,
                ActionType.Raise => 0.12f,
                ActionType.AllIn => 0.06f,
                _                => 0.25f
            };

            var lerpRate        = state.Samples <= 0 ? 1f : 0.24f;
            var baseAggression  = state.Samples <= 0 ? DefaultEnemyAggression : state.Aggression;
            var baseFold        = state.Samples <= 0 ? DefaultEnemyFoldTendency : state.FoldTendency;
            var previousSignal  = state.Samples <= 0 ? combinedAggression : state.LastAggressionSignal;
            var aggressionDelta = Mathf.Abs(combinedAggression - previousSignal);
            var deltaLerp       = state.Samples <= 0 ? 1f : 0.32f;
            state.AggressionDeltaEma = Mathf.Lerp(state.AggressionDeltaEma, aggressionDelta, deltaLerp);
            var actionSwitchSignal = state.Samples            > 0                &&
                                     state.LastObservedAction != ActionType.None &&
                                     enemyAction              != ActionType.None &&
                                     state.LastObservedAction != enemyAction
                                         ? 1f
                                         : 0f;
            var volatilitySignal = Mathf.Clamp01(state.AggressionDeltaEma * 1.3f  +
                                                 actionSwitchSignal       * 0.32f +
                                                 sizeSignal               * 0.24f);
            var volatilityLerp = state.Samples <= 0 ? 1f : 0.26f;
            state.Volatility = Mathf.Lerp(state.Volatility, volatilitySignal, volatilityLerp);

            state.Aggression           = Mathf.Lerp(baseAggression, combinedAggression, lerpRate);
            state.FoldTendency         = Mathf.Lerp(baseFold,       foldSignal,         lerpRate * 0.85f);
            state.Samples              = Mathf.Min(2000, state.Samples + 1);
            state.LastAggressionSignal = combinedAggression;
            switch (enemyAction)
            {
                case ActionType.Check:
                    state.CheckCount++;
                    break;
                case ActionType.Call:
                    state.CallCount++;
                    state.CommitCount++;
                    break;
                case ActionType.Fold:
                    state.FoldCount++;
                    break;
                case ActionType.Raise:
                    state.RaiseCount++;
                    state.CommitCount++;
                    state.AggressiveCommitCount++;
                    break;
                case ActionType.AllIn:
                    state.AllInCount++;
                    state.CommitCount++;
                    state.AggressiveCommitCount++;
                    break;
            }

            state.LastObservedAction            = enemyAction;
            state.LastObservedRoundContribution = roundContribution;
            state.LastObservedPot               = context.Pot;
            _opponentReads[key]                 = state;
        }
        else if (state.Samples > 0)
        {
            state.Volatility    = Mathf.Lerp(state.Volatility, 0f, 0.03f);
            _opponentReads[key] = state;
        }

        context.EnemyAggression = state.Samples > 0 ? state.Aggression : DefaultEnemyAggression;
        context.EnemyFoldTendency = state.Samples > 0 ? state.FoldTendency : DefaultEnemyFoldTendency;
        var totalActions = state.CheckCount + state.CallCount + state.FoldCount + state.RaiseCount + state.AllInCount;
        var aggressiveActions = state.RaiseCount + state.AllInCount;
        context.EnemyRaiseRate           = SmoothedRate(aggressiveActions,           totalActions,      0.22f, 6f);
        context.EnemyCallRate            = SmoothedRate(state.CallCount,             totalActions,      0.26f, 6f);
        context.EnemyVoluntaryCommitRate = SmoothedRate(state.CommitCount,           totalActions,      0.42f, 8f);
        context.EnemyAggroCommitRate     = SmoothedRate(state.AggressiveCommitCount, state.CommitCount, 0.45f, 5f);
        context.EnemyReadConfidence      = Mathf.Clamp01(state.Samples / 14f);
        context.EnemyVolatility          = Mathf.Clamp01(state.Samples > 0 ? state.Volatility : 0.4f);
        var actionPressureBase =
            Mathf.Clamp01(enemy.RoundContribution / (float)Mathf.Max(1, context.Pot + context.ToCall));
        var actionPressureDelta =
            Mathf.Clamp01(enemy.LastBetAmount / (float)Mathf.Max(1, context.Pot + context.ToCall));
        context.EnemyActionPressure = Mathf.Clamp01(actionPressureBase * 0.65f + actionPressureDelta * 0.35f);
    }

    private static float SmoothedRate(int numerator, int denominator, float priorRate, float priorWeight)
    {
        var safeDen         = Mathf.Max(0, denominator);
        var safeNum         = Mathf.Clamp(numerator, 0, Mathf.Max(0, denominator));
        var safePriorWeight = Mathf.Max(0.01f, priorWeight);
        return Mathf.Clamp01((safeNum + Mathf.Clamp01(priorRate) * safePriorWeight) / (safeDen + safePriorWeight));
    }

    private void ResolveOpponentStyle(ref BettingDecisionContext context)
    {
        context.EnemyStyle           = OpponentStyle.Unknown;
        context.EnemyStyleConfidence = 0f;

        var read   = Mathf.Clamp01(context.EnemyReadConfidence);
        var config = OpponentTypeClassifierConfig ?? GameOperation.OpponentTypeClassifierTuning.CreateDefault();
        if (read < Mathf.Clamp01(config.MinimumReadConfidence))
            return;

        var fold            = Mathf.Clamp01(context.EnemyFoldTendency);
        var aggression      = Mathf.Clamp01(context.EnemyAggression);
        var raiseRate       = Mathf.Clamp01(context.EnemyRaiseRate);
        var callRate        = Mathf.Clamp01(context.EnemyCallRate);
        var aggroCommitRate = Mathf.Clamp01(context.EnemyAggroCommitRate);
        var volatility      = Mathf.Clamp01(context.EnemyVolatility);
        var pressure        = Mathf.Clamp01(context.EnemyActionPressure);

        var nitScore =
            Mathf.Clamp01((fold - config.NitFoldThreshold) / Mathf.Max(0.01f, 1f - config.NitFoldThreshold)) * 0.62f +
            Mathf.Clamp01((config.NitAggressionMax - aggression) / Mathf.Max(0.01f, config.NitAggressionMax)) * 0.38f;

        var lagScore = Mathf.Clamp01((aggression - config.LagAggressionThreshold) /
                                     Mathf.Max(0.01f, 1f - config.LagAggressionThreshold)) * 0.46f +
                       Mathf.Clamp01((raiseRate - config.LagRaiseRateThreshold) /
                                     Mathf.Max(0.01f, 1f - config.LagRaiseRateThreshold)) * 0.34f +
                       Mathf.Clamp01((config.LagFoldMax - fold) / Mathf.Max(0.01f, config.LagFoldMax)) * 0.2f;

        var callingStationScore =
            Mathf.Clamp01((callRate - config.CallingStationCallThreshold) /
                          Mathf.Max(0.01f, 1f - config.CallingStationCallThreshold)) * 0.5f +
            Mathf.Clamp01((config.CallingStationFoldMax - fold) / Mathf.Max(0.01f, config.CallingStationFoldMax)) *
            0.28f +
            Mathf.Clamp01((config.CallingStationRaiseMax - raiseRate) /
                          Mathf.Max(0.01f, config.CallingStationRaiseMax)) * 0.22f;

        var maniacScore =
            Mathf.Clamp01((aggression - config.ManiacAggressionThreshold) /
                          Mathf.Max(0.01f, 1f - config.ManiacAggressionThreshold)) * 0.42f +
            Mathf.Clamp01((aggroCommitRate - config.ManiacAggroCommitThreshold) /
                          Mathf.Max(0.01f, 1f - config.ManiacAggroCommitThreshold)) * 0.32f +
            Mathf.Clamp01((volatility - config.ManiacVolatilityThreshold) /
                          Mathf.Max(0.01f, 1f - config.ManiacVolatilityThreshold)) *
            Mathf.Clamp01(config.VolatilityWeight) +
            pressure * Mathf.Clamp01(config.PressureWeight);

        var balancedDistance = Mathf.Abs(aggression - 0.56f) * 0.36f +
                               Mathf.Abs(fold       - 0.36f) * 0.28f +
                               Mathf.Abs(raiseRate  - 0.28f) * 0.2f  +
                               Mathf.Abs(callRate   - 0.3f)  * 0.16f;
        var balancedScore = Mathf.Clamp01(1f - balancedDistance * 2.1f);

        var styleScores = new Dictionary<OpponentStyle, float>
        {
            { OpponentStyle.Nit, nitScore },
            { OpponentStyle.Lag, lagScore },
            { OpponentStyle.Maniac, maniacScore },
            { OpponentStyle.CallingStation, callingStationScore },
            { OpponentStyle.Balanced, balancedScore }
        };

        var ordered = styleScores.OrderByDescending(pair => pair.Value).ToList();
        if (ordered.Count == 0)
            return;

        var bestScore       = Mathf.Clamp01(ordered[0].Value);
        var secondScore     = ordered.Count > 1 ? Mathf.Clamp01(ordered[1].Value) : 0f;
        var margin          = Mathf.Clamp01(bestScore - secondScore);
        var chosenStyle     = ordered[0].Key;
        var styleConfidence = Mathf.Clamp01(read * 0.62f + margin * 0.38f);

        var enemy = context.Enemy;
        if (enemy != null && _opponentReads.TryGetValue(enemy.GetInstanceID(), out var state))
        {
            if (state.LastStyle != OpponentStyle.Unknown &&
                styleScores.TryGetValue(state.LastStyle, out var lastScore))
            {
                var switchBuffer = 0.08f + (1f - read) * 0.12f + state.StyleStability * 0.12f;
                if (lastScore + switchBuffer >= bestScore && margin < 0.28f)
                {
                    chosenStyle     = state.LastStyle;
                    styleConfidence = Mathf.Max(styleConfidence * 0.85f, state.LastStyleConfidence * 0.72f);
                }
            }

            var stabilityTarget = Mathf.Clamp01(margin * 1.15f);
            var stabilityLerp   = state.Samples <= 8 ? 0.6f : 0.25f;
            state.StyleStability = Mathf.Lerp(state.StyleStability, stabilityTarget, stabilityLerp);
            if (state.LastStyle != OpponentStyle.Unknown && chosenStyle != state.LastStyle)
                state.StyleStability = Mathf.Max(0f, state.StyleStability - 0.18f);

            state.LastStyle                       = chosenStyle;
            state.LastStyleConfidence             = styleConfidence;
            _opponentReads[enemy.GetInstanceID()] = state;
        }

        styleConfidence              *= 1f - context.EnemyVolatility * 0.22f;
        context.EnemyStyle           =  chosenStyle;
        context.EnemyStyleConfidence =  Mathf.Clamp01(styleConfidence);
        if (context.EnemyStyle == OpponentStyle.Balanced && context.EnemyStyleConfidence < 0.4f)
        {
            context.EnemyStyle           = OpponentStyle.Unknown;
            context.EnemyStyleConfidence = 0f;
        }
    }

    private void ApplyLongTermOpponentMemory(ref BettingDecisionContext context)
    {
        context.LongTermReadWeight  = 0f;
        context.DestinyMemoryWeight = 0f;
        context.DestinyMemoryModel  = DestinyMemoryModel.Default;
        if (!EnableLongTermMemory)
            return;

        EnsureLongTermMemoryBootstrapped();
        context.EnemyIdentityKey = ResolveCharacterIdentityKey(context.Enemy);
        if (string.IsNullOrWhiteSpace(context.EnemyIdentityKey))
            return;

        if (!OpponentLongTermMemoryByKey.TryGetValue(context.EnemyIdentityKey, out var memory) || memory.Rounds <= 0)
            return;

        var world          = DataStream.I?.WorldProgress;
        var destinyTag     = world != null && world.CurrentIsDestiny ? world.CurrentDestinyTag : string.Empty;
        var destinyWeights = ResolveDestinyMemoryWeights(destinyTag);
        context.DestinyMemoryModel = destinyWeights.Model;

        var memoryConfidence = Mathf.Clamp01(memory.Rounds / 14f + memory.Matches / 8f * 0.35f);
        var localConfidence  = Mathf.Clamp01(context.EnemyReadConfidence);
        var blend            = memoryConfidence * (1f - localConfidence * 0.72f);
        blend *= 1f - context.EnemyVolatility * 0.38f;
        if (blend <= 0.01f)
            return;

        var blendScale = Mathf.Clamp01((blend * 0.72f + 0.12f) * destinyWeights.BlendScale);
        context.EnemyAggression = Mathf.Lerp(context.EnemyAggression,
                                             memory.Aggression,
                                             Mathf.Clamp01(blendScale * destinyWeights.AggressionWeight));
        context.EnemyFoldTendency = Mathf.Lerp(context.EnemyFoldTendency,
                                               memory.FoldTendency,
                                               Mathf.Clamp01(blendScale * destinyWeights.FoldWeight));
        context.EnemyRaiseRate = Mathf.Lerp(context.EnemyRaiseRate,
                                            memory.RaiseRate,
                                            Mathf.Clamp01(blendScale * destinyWeights.RaiseWeight));
        context.EnemyCallRate = Mathf.Lerp(context.EnemyCallRate,
                                           memory.CallRate,
                                           Mathf.Clamp01(blendScale * destinyWeights.CallWeight));
        context.EnemyVoluntaryCommitRate = Mathf.Lerp(context.EnemyVoluntaryCommitRate,
                                                      memory.VoluntaryCommitRate,
                                                      Mathf.Clamp01(blendScale * destinyWeights.CommitWeight));
        context.EnemyAggroCommitRate = Mathf.Lerp(context.EnemyAggroCommitRate,
                                                  memory.AggroCommitRate,
                                                  Mathf.Clamp01(blendScale * destinyWeights.AggroCommitWeight));
        context.EnemyReadConfidence = Mathf.Clamp01(Mathf.Max(localConfidence, memoryConfidence * 0.78f));
        context.LongTermReadWeight  = blendScale;
        context.DestinyMemoryWeight = blendScale;
    }

    private DestinyMemoryWeights ResolveDestinyMemoryWeights(string destinyTag)
    {
        var config = DestinyMemoryConfig ?? GameOperation.DestinyMemoryWeightTuning.CreateDefault();
        if (!EnableDestinyMemoryModel)
            return BuildDestinyMemoryWeights(DestinyMemoryModel.Default, config.DefaultModel);

        if (ContainsAnyDestinyKeyword(destinyTag, "\u75AF\u5B50", "mad"))
            return BuildDestinyMemoryWeights(DestinyMemoryModel.MadSpike, config.MadModel);

        if (ContainsAnyDestinyKeyword(destinyTag, "\u8001\u5343", "cheat"))
            return BuildDestinyMemoryWeights(DestinyMemoryModel.CheatExploit, config.CheatModel);

        if (ContainsAnyDestinyKeyword(destinyTag, "\u501F\u503A", "debt"))
            return BuildDestinyMemoryWeights(DestinyMemoryModel.DebtSurvival, config.DebtModel);

        if (ContainsAnyDestinyKeyword(destinyTag, "\u5BBF\u547D", "fate"))
            return BuildDestinyMemoryWeights(DestinyMemoryModel.FateBalanced, config.FateModel);

        return BuildDestinyMemoryWeights(DestinyMemoryModel.Default, config.DefaultModel);
    }

    private static DestinyMemoryWeights BuildDestinyMemoryWeights(
        DestinyMemoryModel                                         model,
        GameOperation.DestinyMemoryWeightTuning.MemoryBlendWeights weights)
    {
        weights ??= GameOperation.DestinyMemoryWeightTuning.MemoryBlendWeights.CreateDefault();
        return new DestinyMemoryWeights(model,
                                        Mathf.Clamp(weights.BlendScale,        0f, 2f),
                                        Mathf.Clamp(weights.AggressionWeight,  0f, 2f),
                                        Mathf.Clamp(weights.FoldWeight,        0f, 2f),
                                        Mathf.Clamp(weights.RaiseWeight,       0f, 2f),
                                        Mathf.Clamp(weights.CallWeight,        0f, 2f),
                                        Mathf.Clamp(weights.CommitWeight,      0f, 2f),
                                        Mathf.Clamp(weights.AggroCommitWeight, 0f, 2f));
    }

    private void GetOpponentReadSnapshot(Character enemy, out float aggression, out float foldTendency)
    {
        if (enemy == null)
        {
            aggression   = DefaultEnemyAggression;
            foldTendency = DefaultEnemyFoldTendency;
            return;
        }

        var key = enemy.GetInstanceID();
        if (_opponentReads.TryGetValue(key, out var state) && state.Samples > 0)
        {
            aggression   = state.Aggression;
            foldTendency = state.FoldTendency;
            return;
        }

        aggression   = DefaultEnemyAggression;
        foldTendency = DefaultEnemyFoldTendency;
    }

    private static float EstimateEnemyRangeTightness(float      enemyAggression,
                                                     float      enemyFoldTendency,
                                                     ActionType enemyAction,
                                                     int        pot,
                                                     int        enemyRoundContribution,
                                                     float      rangeBias)
    {
        var tightness = DefaultEnemyRangeTightness;
        tightness += (enemyFoldTendency      - DefaultEnemyFoldTendency) * 0.9f;
        tightness += (DefaultEnemyAggression - enemyAggression)          * 0.65f;
        tightness += Mathf.Clamp(rangeBias, -0.35f, 0.35f);

        var commitment = pot > 0 ? Mathf.Clamp01(enemyRoundContribution / (float)Mathf.Max(1, pot)) : 0f;
        tightness += commitment * 0.2f;
        tightness += enemyAction switch
        {
            ActionType.Check => -0.06f,
            ActionType.Call  => 0.04f,
            ActionType.Raise => 0.1f,
            ActionType.AllIn => 0.18f,
            ActionType.Fold  => 0.22f,
            _                => 0f
        };

        return Mathf.Clamp01(tightness);
    }

    private static float EvaluateBoardWetness()
    {
        var board = DataStream.I?.CurGameSaveData?.PublicCard;
        if (board == null || board.Count == 0)
            return 0f;

        var ranks      = new List<int>(board.Count + 1);
        var suitCount  = new Dictionary<Suits, int>();
        var pairGroups = new Dictionary<int, int>();
        for (var i = 0; i < board.Count; i++)
        {
            var card = board[i];
            var rank = NormalizeCardRank(card.Number);
            ranks.Add(rank);
            if (rank == 14)
                ranks.Add(1);
            if (card.Suits != Suits.None)
            {
                if (!suitCount.ContainsKey(card.Suits))
                    suitCount[card.Suits] = 0;
                suitCount[card.Suits]++;
            }

            if (!pairGroups.ContainsKey(rank))
                pairGroups[rank] = 0;
            pairGroups[rank]++;
        }

        var maxSuit     = suitCount.Count > 0 ? suitCount.Max(o => o.Value) : 0;
        var flushFactor = Mathf.Clamp01((maxSuit - 2f) / 3f);

        var distinctRanks   = ranks.Distinct().OrderBy(v => v).ToList();
        var straightDensity = 0f;
        for (var i = 0; i < distinctRanks.Count; i++)
        for (var j = i + 2; j < distinctRanks.Count; j++)
        {
            var span  = distinctRanks[j] - distinctRanks[i];
            var count = j - i            + 1;
            if (count < 3 || span > 4) continue;
            straightDensity = Mathf.Max(straightDensity, count / 5f);
        }

        var pairFactor = 0f;
        foreach (var kvp in pairGroups)
        {
            if (kvp.Value >= 2) pairFactor += 0.18f;
            if (kvp.Value >= 3) pairFactor += 0.08f;
        }

        var wetness = flushFactor * 0.45f + straightDensity * 0.4f + Mathf.Clamp01(pairFactor) * 0.15f;
        if (board.Count < 3)
            wetness *= 0.4f;
        return Mathf.Clamp01(wetness);
    }

    private static StreetPhase ResolveStreetPhase(int publicCount)
    {
        return publicCount switch
        {
            <= 0 => StreetPhase.Preflop,
            <= 3 => StreetPhase.Flop,
            4    => StreetPhase.Turn,
            _    => StreetPhase.River
        };
    }

    private static MatchPhase ResolveMatchPhase(BettingDecisionContext context)
    {
        var chapter    = Mathf.Max(1, DataStream.I?.WorldProgress?.Chapter ?? 1);
        var roundIndex = Mathf.Max(1, context.MatchRoundIndex);
        var selfChips  = Mathf.Max(0, context.Self?.Chips  ?? 0);
        var enemyChips = Mathf.Max(0, context.Enemy?.Chips ?? 0);
        var shortStack = Mathf.Min(selfChips, enemyChips);
        var deepStack  = Mathf.Max(1, Mathf.Max(selfChips, enemyChips));
        var stackRatio = Mathf.Clamp01(shortStack / (float)deepStack);
        var pressured = context.Spr          < 1.15f ||
                        context.ChipPressure > 0.34f ||
                        roundIndex           >= 7    ||
                        stackRatio           < 0.28f;
        if (pressured)
            return MatchPhase.Endgame;

        var openingPotCap = Mathf.Max(120, context.MinRaise * 8);
        if (roundIndex <= 2 && context.Pot <= openingPotCap && chapter <= 2)
            return MatchPhase.Opening;

        return MatchPhase.Midgame;
    }

    private static BossStage ResolveBossStage(BettingDecisionContext context)
    {
        var world           = DataStream.I?.WorldProgress;
        var isBossTable     = world != null && world.CurrentIsBoss;
        var selfIsBossLevel = context.Self?.AILevel == AILevel.Boss;
        if (!isBossTable && !selfIsBossLevel)
            return BossStage.None;

        var roundIndex = Mathf.Max(1, context.MatchRoundIndex);
        var selfChips  = Mathf.Max(0, context.Self?.Chips  ?? 0);
        var enemyChips = Mathf.Max(0, context.Enemy?.Chips ?? 0);
        var totalChips = Mathf.Max(1, selfChips + enemyChips);
        var selfShare  = selfChips / (float)totalChips;

        if (roundIndex <= 2 && context.Street <= StreetPhase.Flop && selfShare >= 0.48f)
            return BossStage.Opening;

        var finisherWindow = roundIndex           >= 5    ||
                             context.Spr          < 1.1f  ||
                             selfShare            < 0.42f ||
                             context.ChipPressure > 0.34f;
        if (finisherWindow)
            return BossStage.Finisher;

        return BossStage.Midfight;
    }

    private static BossStage ResolveBossStageForDice(Character self)
    {
        var world = DataStream.I?.WorldProgress;
        if (self == null || self.Attribute == null || world == null)
            return BossStage.None;

        if (!world.CurrentIsBoss && self.AILevel != AILevel.Boss)
            return BossStage.None;

        var enemy = self.Enemy?.Attribute;
        if (enemy == null)
            return BossStage.None;

        var roundIndex = Mathf.Max(1, world.LastRoundIndex + 1);
        var selfChips  = Mathf.Max(0, self.Attribute.Chips);
        var enemyChips = Mathf.Max(0, enemy.Chips);
        var total      = Mathf.Max(1, selfChips + enemyChips);
        var selfShare  = selfChips / (float)total;

        if (roundIndex <= 2 && selfShare >= 0.48f)
            return BossStage.Opening;

        if (roundIndex >= 5 || selfShare < 0.42f)
            return BossStage.Finisher;

        return BossStage.Midfight;
    }

    private static float EvaluateBossStagePressure(BettingDecisionContext context)
    {
        if (context.BossStage == BossStage.None)
            return 0f;

        var selfChips     = Mathf.Max(0, context.Self?.Chips  ?? 0);
        var enemyChips    = Mathf.Max(0, context.Enemy?.Chips ?? 0);
        var deficit       = Mathf.Clamp01((enemyChips              - selfChips)   / (float)Mathf.Max(1, enemyChips));
        var roundPressure = Mathf.Clamp01((context.MatchRoundIndex - 3f)          / 5f);
        var sprPressure   = Mathf.Clamp01((1.4f                    - context.Spr) / 1.1f);
        var betPressure   = context.ChipPressure;
        var stageBase = context.BossStage switch
        {
            BossStage.Opening  => 0.18f,
            BossStage.Midfight => 0.42f,
            BossStage.Finisher => 0.74f,
            _                  => 0f
        };
        return Mathf.Clamp01(stageBase + deficit * 0.22f + roundPressure * 0.16f + sprPressure * 0.2f +
                             betPressure         * 0.18f);
    }

    private static float EvaluateTrapPotential(float handStrength, float enemyAggression, float boardWetness,
                                               int   publicCount)
    {
        if (handStrength < 0.8f)
            return 0f;

        var baseTrap = Mathf.Clamp01((handStrength - 0.78f) / 0.22f);
        baseTrap += Mathf.Clamp01((enemyAggression - 0.62f) / 0.38f) * 0.45f;
        baseTrap += publicCount >= 4 ? 0.08f : 0f;
        if (boardWetness > 0.72f)
            baseTrap -= 0.18f;
        return Mathf.Clamp01(baseTrap);
    }

    private static float EvaluatePotControlPreference(float handStrength,
                                                      float spr,
                                                      float boardWetness,
                                                      float enemyAggression,
                                                      int   publicCount)
    {
        var mediumBand = 1f - Mathf.Clamp01(Mathf.Abs(handStrength - 0.63f) / 0.27f);
        var control    = mediumBand * 0.5f;
        control += Mathf.Clamp01((spr          - 1.3f)  / 2.2f)  * 0.3f;
        control += Mathf.Clamp01((boardWetness - 0.55f) / 0.45f) * 0.24f;
        control += publicCount     >= 4 ? 0.08f : 0f;
        control += enemyAggression > 0.76f ? 0.06f : 0f;
        if (handStrength >= 0.84f)
            control *= 0.58f;
        return Mathf.Clamp01(control);
    }

    private ActionType ChooseBettingAction(BettingDecisionContext context,
                                           AIProfile              profile,
                                           out int                raiseAmount,
                                           out ExploitMode        exploitMode,
                                           out LineIntent         lineIntent,
                                           out BossLinePackage    bossLinePackage)
    {
        raiseAmount     = 0;
        exploitMode     = ExploitMode.Balanced;
        lineIntent      = LineIntent.Neutral;
        bossLinePackage = BossLinePackage.None;
        if (context.LegalActions == null || context.LegalActions.Count == 0)
            return ActionType.None;

        var decisionLayer = ResolveDifficultyDecisionLayer(context.Self?.AILevel ?? AILevel.Intermediate);
        exploitMode     = ResolveExploitMode(context);
        lineIntent      = ResolveLineIntent(context, profile, exploitMode);
        bossLinePackage = ResolveBossLinePackage(context, profile);
        lineIntent      = ForceLineIntentByBossPackage(context, profile, lineIntent, bossLinePackage);
        var scoreMap = new Dictionary<ActionType, float>();
        foreach (var action in context.LegalActions)
        {
            var score = ScoreAction(action, context, profile) * decisionLayer.BaseScoreScale;
            score += StreetWeightedActionBias(action, context);
            score += ExploitAndLineBias(action, context, profile, exploitMode, lineIntent) *
                     decisionLayer.ExploitLineBiasScale;
            score += PhaseAndReadActionBias(action, context, exploitMode, lineIntent) *
                     decisionLayer.PhaseReadBiasScale;
            score += BossPackageActionBias(action, context, bossLinePackage) * decisionLayer.BossBiasScale;
            score += ResolveActionOffset(action, decisionLayer);
            if (action == ActionType.Fold && context.ToCall > 0)
                score += context.ChipPressure * decisionLayer.PressureFoldBonus;
            var jitterScale = Mathf.Lerp(1f, 0.5f, context.DecisionConfidence);
            jitterScale = Mathf.Lerp(jitterScale, jitterScale * 0.75f, context.EnemyReadConfidence);
            score += Random.Range(-profile.RandomJitter, profile.RandomJitter) * jitterScale *
                     decisionLayer.RandomnessScale;
            scoreMap[action] = score;
        }

        var ordered = scoreMap.OrderByDescending(pair => pair.Value).ToList();
        var chosen  = ordered[0].Key;

        var candidateCount = Mathf.Min(3, ordered.Count);
        if (candidateCount > 1)
        {
            var top = ordered[0].Value;
            var temperature = Mathf.Clamp(0.18f                                +
                                          profile.RandomJitter         * 0.8f  +
                                          context.EquityUncertainty    * 0.72f +
                                          context.EnemyVolatility      * 0.06f +
                                          context.PotControlPreference * 0.08f -
                                          context.DecisionConfidence * 0.12f,
                                          0.12f,
                                          0.68f);
            temperature =  Mathf.Lerp(temperature, temperature * 0.78f, context.EnemyReadConfidence);
            temperature *= Mathf.Clamp(decisionLayer.RandomnessScale, 0.5f, 1.8f);
            if (context.Phase == MatchPhase.Endgame)
                temperature *= 0.9f;
            var totalWeight = 0f;
            var weights     = new float[candidateCount];
            for (var i = 0; i < candidateCount; i++)
            {
                var normalized = (ordered[i].Value - top) / Mathf.Max(0.01f, temperature);
                weights[i]  =  Mathf.Max(0.001f, Mathf.Exp(normalized));
                totalWeight += weights[i];
            }

            var deterministicRoll = DeterministicMixRoll(context, 17);
            var randomLerp        = Mathf.Clamp01(0.18f + decisionLayer.RandomnessScale * 0.22f);
            var pickRoll          = Mathf.Lerp(deterministicRoll, Random.value, randomLerp);
            var pick              = pickRoll * Mathf.Max(0.01f, totalWeight);
            for (var i = 0; i < candidateCount; i++)
            {
                pick -= weights[i];
                if (pick > 0f) continue;
                chosen = ordered[i].Key;
                break;
            }
        }

        if (chosen == ActionType.Raise && lineIntent == LineIntent.TrapControl && context.ToCall <= 0 &&
            context.LegalActions.Contains(ActionType.Check))
        {
            var trapRoll = Mathf.Lerp(DeterministicMixRoll(context, 29), Random.value, 0.2f);
            if (trapRoll < Mathf.Lerp(0.45f, 0.65f, profile.LineTrapRate))
                chosen = ActionType.Check;
        }

        if ((chosen == ActionType.Raise || chosen == ActionType.AllIn) && context.EquityUncertainty > 0.085f)
        {
            var fallbackAction = context.ToCall > 0 && context.LegalActions.Contains(ActionType.Call)
                                     ? ActionType.Call
                                     : ActionType.Check;
            if (scoreMap.TryGetValue(fallbackAction, out var fallbackScore) &&
                scoreMap.TryGetValue(chosen,         out var aggressiveScore))
            {
                var requiredEdge = 0.16f + context.PotControlPreference * 0.12f;
                if (aggressiveScore - fallbackScore < requiredEdge)
                    chosen = fallbackAction;
            }
        }

        if (chosen == ActionType.Raise)
        {
            raiseAmount = CalculateRaiseAmount(context,
                                               profile,
                                               exploitMode,
                                               lineIntent,
                                               bossLinePackage,
                                               BossLinePackageConfig);
            if (raiseAmount <= 0)
                chosen = context.ToCall > 0 && context.LegalActions.Contains(ActionType.Call)
                             ? ActionType.Call
                             : ActionType.Check;
        }

        if (chosen == ActionType.AllIn && context.OnlyCall && context.Self.Chips > context.ToCall)
            chosen = context.ToCall > 0 ? ActionType.Call : ActionType.Check;

        if (chosen == ActionType.Fold && context.ToCall > 0 && context.LegalActions.Contains(ActionType.Call))
        {
            var cheapCall = context.ToCall <= Mathf.Max(1, context.Pot * 0.15f) || context.PotOdds <= 0.24f;
            var playableHand = context.HandStrength       > 0.22f || context.DrawPotential > 0.08f ||
                               context.DecisionConfidence > 0.55f;
            if (cheapCall && playableHand)
                chosen = ActionType.Call;
        }

        return chosen;
    }

    private DifficultyDecisionLayer ResolveDifficultyDecisionLayer(AILevel level)
    {
        var config = AIDifficultyLayerConfig ?? GameOperation.AIDifficultyLayerTuning.CreateDefault();
        var layer  = config.Get(level) ?? GameOperation.AIDifficultyLayerTuning.DecisionLayer.CreateIntermediate();
        return new DifficultyDecisionLayer(Mathf.Clamp(layer.BaseScoreScale,       0.5f,  1.5f),
                                           Mathf.Clamp(layer.ExploitLineBiasScale, 0.3f,  2f),
                                           Mathf.Clamp(layer.PhaseReadBiasScale,   0.3f,  2f),
                                           Mathf.Clamp(layer.BossBiasScale,        0.3f,  2f),
                                           Mathf.Clamp(layer.RandomnessScale,      0.4f,  1.8f),
                                           Mathf.Clamp(layer.CheckOffset,          -0.3f, 0.3f),
                                           Mathf.Clamp(layer.CallOffset,           -0.3f, 0.3f),
                                           Mathf.Clamp(layer.FoldOffset,           -0.3f, 0.3f),
                                           Mathf.Clamp(layer.RaiseOffset,          -0.3f, 0.3f),
                                           Mathf.Clamp(layer.AllInOffset,          -0.3f, 0.3f),
                                           Mathf.Clamp(layer.PressureFoldBonus,    0f,    0.4f));
    }

    private static float ResolveActionOffset(ActionType action, DifficultyDecisionLayer layer)
    {
        return action switch
        {
            ActionType.Check => layer.CheckOffset,
            ActionType.Call  => layer.CallOffset,
            ActionType.Fold  => layer.FoldOffset,
            ActionType.Raise => layer.RaiseOffset,
            ActionType.AllIn => layer.AllInOffset,
            _                => 0f
        };
    }

    private static float StreetWeightedActionBias(ActionType action, BettingDecisionContext context)
    {
        return action switch
        {
            ActionType.Check => context.Street == StreetPhase.River ? -0.02f : 0f,
            ActionType.Call  => context.Street == StreetPhase.Flop ? 0.03f : 0.01f,
            ActionType.Fold  => context.Street == StreetPhase.Preflop ? 0.04f : 0f,
            ActionType.Raise => context.Street switch
            {
                StreetPhase.Preflop => -0.04f + (1f - context.EnemyRangeTightness) * 0.04f,
                StreetPhase.Flop    => 0.02f,
                StreetPhase.Turn    => 0.04f,
                StreetPhase.River   => context.DecisionConfidence > 0.7f ? 0.06f : -0.02f,
                _                   => 0f
            },
            ActionType.AllIn => context.Street == StreetPhase.River ? 0.08f : -0.08f,
            _                => 0f
        };
    }

    private static float PhaseAndReadActionBias(ActionType             action,
                                                BettingDecisionContext context,
                                                ExploitMode            exploitMode,
                                                LineIntent             lineIntent)
    {
        var bias = 0f;
        switch (context.Phase)
        {
            case MatchPhase.Opening:
                if (action == ActionType.Raise && context.ToCall <= 0 && context.HandStrength < 0.62f)
                    bias -= 0.08f;
                if (action == ActionType.Call && context.ToCall > 0 && context.PotOdds <= 0.22f)
                    bias += 0.04f;
                if (action == ActionType.Fold && context.ToCall > 0 && context.HandStrength < 0.32f)
                    bias += 0.05f;
                break;
            case MatchPhase.Midgame:
                if (action == ActionType.Raise && context.ToCall <= 0 && context.DrawPotential > 0.09f)
                    bias += 0.05f;
                break;
            case MatchPhase.Endgame:
                if (action == ActionType.AllIn && context.Spr < 1.2f && context.DecisionConfidence > 0.6f)
                    bias += 0.12f;
                if (action == ActionType.Check && context.ToCall <= 0 && context.HandStrength > 0.66f)
                    bias -= 0.08f;
                if (action                     == ActionType.Fold && context.ToCall > 0 && context.PotOdds < 0.18f &&
                    context.DecisionConfidence > 0.55f)
                    bias -= 0.06f;
                break;
        }

        var readWeight = Mathf.Lerp(0.2f, 1f, context.EnemyReadConfidence);
        if (action == ActionType.Raise && context.ToCall <= 0)
        {
            bias += (context.EnemyFoldTendency - 0.4f)                      * 0.16f * readWeight;
            bias -= (context.EnemyCallRate     - 0.3f)                      * 0.18f * readWeight;
            bias += (context.EnemyVoluntaryCommitRate < 0.38f ? 0.05f : 0f) * readWeight;
            bias -= context.EnemyVolatility                                 * 0.08f;
        }

        if (action == ActionType.Call && context.ToCall > 0)
        {
            bias += (context.EnemyAggroCommitRate - 0.5f)  * 0.2f * readWeight;
            bias += (context.EnemyVolatility      - 0.45f) * 0.1f * readWeight;
            bias -= context.EnemyActionPressure            * 0.08f;
        }

        if (action == ActionType.Fold && context.ToCall > 0)
        {
            bias += (context.EnemyRaiseRate       - 0.25f) * 0.16f * readWeight;
            bias -= (context.EnemyAggroCommitRate - 0.5f)  * 0.12f * readWeight;
            bias += context.EnemyActionPressure            * 0.12f;
            bias -= context.EnemyVolatility                * 0.06f;
        }

        if (context.Phase == MatchPhase.Endgame && lineIntent == LineIntent.HeroCallDown && action == ActionType.Call)
            bias += 0.06f * readWeight;
        if (context.Phase == MatchPhase.Opening && exploitMode == ExploitMode.PunishOverFold &&
            action        == ActionType.Raise)
            bias -= 0.04f;

        if (context.LongTermReadWeight > 0.01f)
        {
            if (action == ActionType.Raise && context.ToCall <= 0)
                bias += (context.EnemyFoldTendency - 0.46f) * context.LongTermReadWeight * 0.12f;
            if (action == ActionType.Call && context.ToCall > 0)
                bias += (context.EnemyAggroCommitRate - 0.5f) * context.LongTermReadWeight * 0.12f;
        }

        switch (context.BossStage)
        {
            case BossStage.Opening:
                if (action == ActionType.Raise && context.ToCall <= 0) bias += 0.04f;
                if (action == ActionType.AllIn) bias                        -= 0.16f;
                break;
            case BossStage.Midfight:
                if (action == ActionType.Raise) bias += 0.06f + context.BossStagePressure * 0.05f;
                if (action == ActionType.Check && context.ToCall <= 0) bias -= 0.04f;
                break;
            case BossStage.Finisher:
                if (action == ActionType.AllIn) bias += 0.08f + context.BossStagePressure * 0.08f;
                if (action == ActionType.Raise) bias += 0.08f;
                if (action == ActionType.Fold && context.ToCall > 0 && context.PotOdds < 0.24f) bias -= 0.08f;
                break;
        }

        return bias;
    }

    private static float DeterministicMixRoll(BettingDecisionContext context, int salt)
    {
        var selfId  = context.Self  != null ? context.Self.GetInstanceID() : 0;
        var enemyId = context.Enemy != null ? context.Enemy.GetInstanceID() : 0;
        var seed = (selfId                  * 73856093)  ^
                   (enemyId                 * 19349663)  ^
                   (context.Pot             * 83492791)  ^
                   (context.ToCall          * 265443576) ^
                   (context.PublicCount     * 104729)    ^
                   (context.MatchRoundIndex * 48611)     ^
                   (salt                    * 19997);
        var value = Mathf.Sin(seed * 0.000123f + 0.618f) * 43758.5453f;
        return value - Mathf.Floor(value);
    }

    private ExploitMode ResolveExploitMode(BettingDecisionContext context)
    {
        var classifier   = OpponentTypeClassifierConfig ?? GameOperation.OpponentTypeClassifierTuning.CreateDefault();
        var readReliable = context.EnemyReadConfidence >= Mathf.Clamp01(classifier.MinimumReadConfidence + 0.12f);
        if (context.EnemyStyleConfidence >= 0.34f)
            switch (context.EnemyStyle)
            {
                case OpponentStyle.Nit:
                    return context.EnemyFoldTendency >= classifier.NitFoldThreshold + 0.06f
                               ? ExploitMode.PunishOverFold
                               : ExploitMode.TightValueVsNit;
                case OpponentStyle.CallingStation:
                    return ExploitMode.PunishOverCall;
                case OpponentStyle.Lag:
                    return context.EnemyAggroCommitRate >= classifier.ManiacAggroCommitThreshold - 0.06f
                               ? ExploitMode.BluffCatchAggro
                               : ExploitMode.PunishOverCall;
                case OpponentStyle.Maniac:
                    return ExploitMode.BluffCatchAggro;
            }

        if (context.EnemyVolatility >= 0.68f && context.EnemyReadConfidence < 0.62f)
        {
            if (context.EnemyAggression >= 0.7f || context.EnemyActionPressure >= 0.55f)
                return ExploitMode.BluffCatchAggro;
            return ExploitMode.Balanced;
        }

        if (readReliable                                                    &&
            context.EnemyFoldTendency        >= classifier.NitFoldThreshold &&
            context.EnemyVoluntaryCommitRate <= 0.5f)
            return ExploitMode.PunishOverFold;
        if (readReliable                                                                  &&
            context.EnemyCallRate       >= classifier.CallingStationCallThreshold - 0.06f &&
            context.EnemyRangeTightness <= 0.62f)
            return ExploitMode.PunishOverCall;
        if (context.EnemyAggroCommitRate >= classifier.ManiacAggroCommitThreshold ||
            context.EnemyAggression      >= classifier.ManiacAggressionThreshold)
            return ExploitMode.BluffCatchAggro;
        if (context.EnemyRangeTightness      >= 0.74f                       &&
            context.EnemyAggression          <= classifier.NitAggressionMax &&
            context.EnemyVoluntaryCommitRate <= 0.5f)
            return ExploitMode.TightValueVsNit;
        if (context.EnemyFoldTendency >= classifier.NitFoldThreshold + 0.06f && context.EnemyAggression <= 0.7f)
            return ExploitMode.PunishOverFold;
        if (context.EnemyFoldTendency <= 0.2f && context.EnemyRangeTightness <= 0.58f)
            return ExploitMode.PunishOverCall;
        return ExploitMode.Balanced;
    }

    private static LineIntent ResolveLineIntent(BettingDecisionContext context, AIProfile profile,
                                                ExploitMode            exploitMode)
    {
        var edge = context.ShowdownEquity - context.PotOdds;

        if (context.ToCall > 0 && exploitMode == ExploitMode.BluffCatchAggro && edge > -0.05f && edge < 0.12f)
        {
            var heroRoll = Mathf.Lerp(DeterministicMixRoll(context, 59), Random.value, 0.28f);
            var heroRate = profile.LineHeroCallRate + (context.Phase == MatchPhase.Endgame ? 0.08f : 0f);
            if (heroRoll < Mathf.Clamp01(heroRate))
                return LineIntent.HeroCallDown;
        }

        if (context.ToCall <= 0 && context.TrapPotential > 0.55f &&
            (exploitMode == ExploitMode.BluffCatchAggro || exploitMode == ExploitMode.PunishOverCall))
        {
            var trapRoll = Mathf.Lerp(DeterministicMixRoll(context, 61), Random.value, 0.2f);
            if (trapRoll < profile.LineTrapRate)
                return LineIntent.TrapControl;
        }

        if (context.ToCall       <= 0   && context.Street       >= StreetPhase.Turn &&
            context.HandStrength > 0.6f && context.HandStrength < 0.84f             &&
            context.Phase        != MatchPhase.Opening)
        {
            var thinRoll = Mathf.Lerp(DeterministicMixRoll(context, 67), Random.value, 0.24f);
            if (thinRoll < profile.LineThinValueRate)
                return LineIntent.ThinValue;
        }

        if (context.ToCall        <= 0    && exploitMode == ExploitMode.PunishOverFold &&
            context.HandStrength  < 0.58f &&
            context.DrawPotential < 0.11f &&
            (context.Phase != MatchPhase.Opening || context.EnemyFoldTendency > 0.72f))
        {
            var bluffRoll = Mathf.Lerp(DeterministicMixRoll(context, 71), Random.value, 0.26f);
            if (bluffRoll < profile.LineBluffRate)
                return LineIntent.BluffPressure;
        }

        return LineIntent.Neutral;
    }

    private BossLinePackage ResolveBossLinePackage(BettingDecisionContext context, AIProfile profile)
    {
        if (!EnableBossStageScript || context.BossStage == BossStage.None)
            return BossLinePackage.None;

        var tuning    = BossLinePackageConfig ?? GameOperation.BossLinePackageTuning.CreateDefault();
        var rollLerp  = Mathf.Clamp01(tuning.PackageRollRandomLerp);
        var stageRoll = Mathf.Lerp(DeterministicMixRoll(context, 233), Random.value, rollLerp);
        switch (context.BossStage)
        {
            case BossStage.Opening:
            {
                var trapBias = tuning.OpeningTrapBiasBase                                +
                               context.TrapPotential * tuning.OpeningTrapPotentialWeight +
                               profile.LineTrapRate  * tuning.OpeningLineTrapRateWeight;
                return stageRoll < Mathf.Clamp01(trapBias)
                           ? BossLinePackage.OpeningTrap
                           : BossLinePackage.MidfightPressure;
            }
            case BossStage.Midfight:
            {
                var pressureBias = tuning.MidfightPressureBiasBase                                +
                                   context.BossStagePressure * tuning.MidfightStagePressureWeight +
                                   profile.LineBluffRate     * tuning.MidfightLineBluffRateWeight;
                return stageRoll < Mathf.Clamp01(pressureBias)
                           ? BossLinePackage.MidfightPressure
                           : BossLinePackage.OpeningTrap;
            }
            case BossStage.Finisher:
            {
                var killBias = tuning.FinisherKillBiasBase                                    +
                               context.BossStagePressure * tuning.FinisherStagePressureWeight +
                               profile.LineThinValueRate * tuning.FinisherLineThinValueRateWeight;
                return stageRoll < Mathf.Clamp01(killBias)
                           ? BossLinePackage.FinisherKill
                           : BossLinePackage.MidfightPressure;
            }
            default:
                return BossLinePackage.None;
        }
    }

    private static LineIntent ForceLineIntentByBossPackage(BettingDecisionContext context,
                                                           AIProfile              profile,
                                                           LineIntent             current,
                                                           BossLinePackage        package)
    {
        switch (package)
        {
            case BossLinePackage.OpeningTrap:
            {
                if (context.ToCall <= 0 && context.TrapPotential > 0.4f)
                    return LineIntent.TrapControl;
                if (context.ToCall > 0 && context.EnemyAggroCommitRate > 0.56f)
                    return LineIntent.HeroCallDown;
                return current;
            }
            case BossLinePackage.MidfightPressure:
            {
                if (context.ToCall <= 0)
                    return context.HandStrength >= 0.64f ? LineIntent.ThinValue : LineIntent.BluffPressure;
                if (context.EnemyAggression > 0.72f && context.ShowdownEquity >= context.PotOdds - 0.04f)
                    return LineIntent.HeroCallDown;
                return current;
            }
            case BossLinePackage.FinisherKill:
            {
                if (context.HandStrength >= 0.66f || context.ShowdownEquity >= 0.62f)
                    return LineIntent.ThinValue;
                if (context.ToCall <= 0 && context.EnemyFoldTendency > 0.6f && profile.LineBluffRate > 0.24f)
                    return LineIntent.BluffPressure;
                if (context.ToCall > 0 && context.EnemyAggroCommitRate > 0.62f)
                    return LineIntent.HeroCallDown;
                return current;
            }
            default:
                return current;
        }
    }

    private static float BossPackageActionBias(ActionType      action, BettingDecisionContext context,
                                               BossLinePackage package)
    {
        switch (package)
        {
            case BossLinePackage.OpeningTrap:
            {
                var bias                                                    = 0f;
                if (action == ActionType.Check && context.ToCall <= 0) bias += 0.12f;
                if (action == ActionType.Call  && context.ToCall > 0) bias  += 0.08f;
                if (action == ActionType.AllIn) bias                        -= 0.2f;
                return bias;
            }
            case BossLinePackage.MidfightPressure:
            {
                var bias                                                                               = 0f;
                if (action == ActionType.Raise) bias                                                   += 0.16f;
                if (action == ActionType.Check && context.ToCall <= 0) bias                            -= 0.1f;
                if (action == ActionType.Fold  && context.ToCall > 0 && context.PotOdds <= 0.18f) bias -= 0.04f;
                return bias;
            }
            case BossLinePackage.FinisherKill:
            {
                var bias = 0f;
                if (action == ActionType.Raise) bias += 0.14f;
                if (action == ActionType.AllIn) bias += 0.18f + context.BossStagePressure * 0.08f;
                if (action == ActionType.Check && context.ToCall <= 0) bias -= 0.14f;
                return bias;
            }
            default:
                return 0f;
        }
    }

    private static float ExploitAndLineBias(ActionType             action,
                                            BettingDecisionContext context,
                                            AIProfile              profile,
                                            ExploitMode            exploitMode,
                                            LineIntent             lineIntent)
    {
        var bias = 0f;

        switch (exploitMode)
        {
            case ExploitMode.PunishOverFold:
                if (action == ActionType.Raise && context.ToCall <= 0) bias                 += 0.12f;
                if (action == ActionType.Check && context.ToCall <= 0) bias                 -= 0.05f;
                if (action == ActionType.AllIn && context.Street != StreetPhase.River) bias -= 0.08f;
                break;
            case ExploitMode.PunishOverCall:
                if (action == ActionType.Raise && context.HandStrength >= 0.66f) bias                        += 0.1f;
                if (action == ActionType.Raise && context.HandStrength < 0.56f) bias                         -= 0.12f;
                if (action == ActionType.Check && context.HandStrength >= 0.68f && context.ToCall <= 0) bias -= 0.06f;
                break;
            case ExploitMode.BluffCatchAggro:
                if (action == ActionType.Call  && context.ToCall       > 0) bias     += 0.1f;
                if (action == ActionType.Fold  && context.ToCall       > 0) bias     -= 0.12f;
                if (action == ActionType.Raise && context.HandStrength < 0.64f) bias -= 0.08f;
                break;
            case ExploitMode.TightValueVsNit:
                if (action == ActionType.Fold  && context.ToCall       > 0 && context.PotOdds > 0.2f) bias += 0.06f;
                if (action == ActionType.Raise && context.HandStrength >= 0.7f) bias                       += 0.08f;
                if (action == ActionType.Raise && context.HandStrength < 0.62f) bias                       -= 0.1f;
                break;
        }

        switch (lineIntent)
        {
            case LineIntent.BluffPressure:
                if (action == ActionType.Raise) bias += 0.22f + profile.LineBluffRate * 0.12f;
                if (action == ActionType.Check && context.ToCall <= 0) bias -= 0.12f;
                if (action == ActionType.AllIn && context.Street == StreetPhase.River) bias += 0.06f;
                if (action == ActionType.Call  && context.ToCall > 0) bias -= 0.08f;
                break;
            case LineIntent.ThinValue:
                if (action == ActionType.Raise) bias                      += 0.14f + profile.LineThinValueRate * 0.1f;
                if (action == ActionType.Call && context.ToCall > 0) bias += 0.06f;
                if (action == ActionType.AllIn) bias                      -= 0.2f;
                break;
            case LineIntent.TrapControl:
                if (action == ActionType.Check && context.ToCall       <= 0) bias    += 0.22f;
                if (action == ActionType.Call  && context.ToCall       > 0) bias     += 0.12f;
                if (action == ActionType.Raise && context.BoardWetness < 0.72f) bias -= 0.18f;
                if (action == ActionType.AllIn) bias                                 -= 0.24f;
                break;
            case LineIntent.HeroCallDown:
                if (action == ActionType.Call && context.ToCall > 0) bias += 0.2f;
                if (action == ActionType.Fold && context.ToCall > 0) bias -= 0.18f;
                if (action == ActionType.Raise) bias                      -= 0.08f;
                if (action == ActionType.AllIn) bias                      -= 0.22f;
                break;
        }

        return bias;
    }

    private static float ScoreAction(ActionType action, BettingDecisionContext context, AIProfile profile)
    {
        return action switch
        {
            ActionType.Check => ScoreCheck(context, profile),
            ActionType.Call  => ScoreCall(context, profile),
            ActionType.Fold  => ScoreFold(context, profile),
            ActionType.Raise => ScoreRaise(context, profile),
            ActionType.AllIn => ScoreAllIn(context, profile),
            _                => InvalidScore
        };
    }

    private static float ScoreCheck(BettingDecisionContext context, AIProfile profile)
    {
        if (context.ToCall > 0) return InvalidScore;

        var effectiveStrength = Mathf.Max(context.HandStrength, context.ShowdownEquity * 0.92f);
        var score             = 0.42f;
        score += (1f - effectiveStrength)     * 0.18f;
        score += (1f - profile.Aggression)    * 0.12f;
        score += context.PotControlPreference * 0.16f;
        score += context.TrapPotential        * 0.24f;
        score += context.EquityUncertainty    * 0.1f;
        if (context.BoardWetness > 0.65f && effectiveStrength < 0.62f)
            score += 0.06f;
        if (context.EnemyAggression > 0.72f && effectiveStrength > 0.68f)
            score -= 0.05f;
        if (context.Street == StreetPhase.River && context.DecisionConfidence > 0.72f && effectiveStrength > 0.74f)
            score -= 0.12f;
        return score;
    }

    private static float ScoreCall(BettingDecisionContext context, AIProfile profile)
    {
        if (context.ToCall <= 0) return InvalidScore;

        var equity = Mathf.Max(context.ShowdownEquity, context.HandStrength * 0.9f + context.DrawPotential * 0.3f);
        var edge   = equity - context.PotOdds;
        var score  = 0.28f;
        score += edge                              * 1.25f;
        score += context.DrawPotential             * 0.24f;
        score += context.HandStrength              * 0.34f;
        score -= context.ChipPressure              * 0.22f;
        score -= context.EnemyRangeTightness       * Mathf.Clamp01(context.PotOdds * 1.2f) * 0.18f;
        score += context.PotControlPreference      * 0.12f;
        score += (context.EnemyVolatility - 0.45f) * 0.12f;
        score -= context.EnemyActionPressure       * 0.18f;
        score += (1f - profile.Aggression)         * 0.06f;
        if (context.EnemyAggression > 0.65f && edge > -0.04f)
            score += 0.08f;
        if (context.EnemyAllIn && edge < -0.06f)
            score -= 0.35f;
        if (context.Spr < 1.2f && edge > -0.02f)
            score += 0.05f;
        if (context.BoardWetness > 0.7f && context.DrawPotential > 0.08f)
            score += 0.06f;
        if (context.EnemyRangeTightness > 0.65f && context.DrawPotential > 0.1f && context.Spr > 1.8f)
            score += 0.05f;
        if (context.EquityUncertainty > 0.09f && edge > -0.03f && edge < 0.07f)
            score += 0.05f;
        if (context.Street == StreetPhase.River && context.DecisionConfidence > 0.78f && edge > 0.12f)
            score -= 0.05f;
        return score;
    }

    private static float ScoreFold(BettingDecisionContext context, AIProfile profile)
    {
        if (context.ToCall <= 0) return InvalidScore;

        var equity = Mathf.Max(context.ShowdownEquity, context.HandStrength);
        var edge   = equity                          - context.PotOdds;
        var danger = context.EnemyAggression * 0.45f + context.ChipPressure * 0.4f + context.PotOdds * 0.25f;
        var score  = 0.28f                           + danger;
        score += (context.PotOdds                    - equity) * 1.6f;
        score += context.EnemyRangeTightness                   * 0.24f;
        score += context.EnemyActionPressure                   * 0.28f;
        score -= context.DrawPotential                         * 0.28f;
        score -= context.EnemyVolatility                       * 0.12f;
        score -= profile.Aggression                            * 0.18f;
        score -= context.EquityUncertainty                     * 0.1f;
        if (edge > 0.08f)
            score -= 0.28f;
        if (context.HandStrength > 0.78f)
            score -= 0.38f;
        if (context.DrawPotential > 0.12f && context.Spr > 1.8f)
            score -= 0.06f;
        if (context.HandStrength < 0.22f) score += 0.18f;
        if (context.Street == StreetPhase.Preflop && context.EnemyRangeTightness > 0.65f && context.PotOdds > 0.24f)
            score += 0.06f;
        return score;
    }

    private static float ScoreRaise(BettingDecisionContext context, AIProfile profile)
    {
        if (context.OnlyCall) return InvalidScore;

        var equity      = Mathf.Max(context.ShowdownEquity, context.HandStrength);
        var valueWindow = Mathf.Clamp01((equity - 0.56f)  / 0.44f);
        var bluffWindow = Mathf.Clamp01((0.58f  - equity) / 0.58f);
        var score       = 0.34f;
        score += valueWindow                        * 0.95f;
        score += context.DrawPotential              * 0.12f;
        score += context.HandStrength               * 0.26f;
        score += profile.Aggression                 * 0.4f;
        score -= context.ChipPressure               * 0.34f;
        score -= context.PotOdds                    * 0.16f;
        score -= context.EnemyRangeTightness        * bluffWindow * 0.24f;
        score -= context.PotControlPreference       * 0.2f;
        score -= context.EnemyVolatility            * bluffWindow * 0.22f;
        score -= context.EnemyActionPressure        * (context.ToCall > 0 ? 0.14f : 0.08f);
        score -= context.EquityUncertainty          * (bluffWindow * 0.28f + 0.08f);
        score += context.DecisionConfidence         * valueWindow * 0.16f;
        score += profile.BluffRate                  * bluffWindow * (context.ToCall == 0 ? 0.62f : 0.28f);
        score += context.EnemyFoldTendency          * bluffWindow * 0.26f;
        score += (1f - context.EnemyRangeTightness) * valueWindow * 0.08f;
        if (context.BoardWetness > 0.68f && equity < 0.64f)
            score -= 0.12f;
        if (context.EnemyAggression > 0.72f && equity > 0.7f)
            score += 0.07f;

        if (context.Spr         > 2.0f) score += 0.08f;
        if (context.Spr         < 1.0f) score -= 0.1f;
        if (context.PublicCount >= 4) score   += 0.04f;
        if (context.TrapPotential > 0.68f && context.ToCall <= 0)
            score -= 0.1f;
        if (context.Street == StreetPhase.River && context.DecisionConfidence > 0.72f)
            score += valueWindow * 0.1f;

        var archetype = GetArchetype(context.Self);
        switch (archetype)
        {
            case LinkageArchetypeType.Burst:
                score += 0.1f;
                break;
            case LinkageArchetypeType.Control:
                score -= 0.06f;
                break;
            case LinkageArchetypeType.Comeback:
                if (IsBehind(context.Self))
                    score += 0.05f;
                break;
        }

        return score;
    }

    private static float ScoreAllIn(BettingDecisionContext context, AIProfile profile)
    {
        var emergency                                           = 0f;
        if (context.Self.Chips < context.Enemy.Chips) emergency += 0.14f;
        if (context.Spr        < 0.9f) emergency                += 0.24f;
        if (context.EnemyAllIn) emergency                       += 0.2f;
        if (context.EnemyAggression > 0.7f) emergency           += 0.08f;

        var equity = Mathf.Max(context.ShowdownEquity, context.HandStrength);
        var score  = 0.16f;
        score += (equity - profile.AllInThreshold) * 2.8f;
        score += emergency                         * 0.58f;
        score += profile.Aggression                * 0.25f;
        score -= context.EnemyRangeTightness       * (equity < 0.8f ? 0.18f : 0.05f);
        score -= context.EquityUncertainty         * 0.55f;
        score -= context.PotControlPreference      * (context.ToCall <= 0 ? 0.2f : 0.08f);
        score += context.DecisionConfidence        * (equity         > 0.84f ? 0.15f : 0.02f);
        if (context.DrawPotential > 0.12f && equity < 0.72f)
            score -= 0.2f;
        if (context.EnemyFoldTendency > 0.72f && context.ToCall == 0 && equity < 0.6f)
            score -= 0.12f;

        if (equity < profile.AllInThreshold - 0.2f)
            score -= 0.4f;
        if (context.ToCall == 0 && equity < 0.78f)
            score -= 0.24f;
        if (equity > 0.9f)
            score += 0.2f;
        if (context.Street == StreetPhase.River && equity > 0.88f)
            score += 0.1f;

        return score;
    }

    private static int CalculateRaiseAmount(BettingDecisionContext              context,
                                            AIProfile                           profile,
                                            ExploitMode                         exploitMode,
                                            LineIntent                          lineIntent,
                                            BossLinePackage                     bossLinePackage,
                                            GameOperation.BossLinePackageTuning bossLineTuning)
    {
        var maxRaiseByStack = context.Self.Chips - context.ToCall;
        if (maxRaiseByStack < context.MinRaise)
            return 0;

        bossLineTuning ??= GameOperation.BossLinePackageTuning.CreateDefault();

        var effectiveStrength = Mathf.Max(context.HandStrength, context.ShowdownEquity);
        var bucket            = ResolveRaiseSizingBucket(context, effectiveStrength);
        ResolveBucketPotFactorRange(bucket, context, profile, out var potFactorMin, out var potFactorMax);
        var potFactor = Random.Range(potFactorMin, potFactorMax);

        if (context.Self.Chips < context.Enemy.Chips)
            potFactor += 0.08f;
        if (context.Spr < 1f)
            potFactor -= 0.12f;
        if (context.EnemyRangeTightness > 0.68f && bucket == RaiseSizingBucket.Probe)
            potFactor -= 0.06f;
        if (context.EnemyFoldTendency > 0.65f && bucket == RaiseSizingBucket.Probe)
            potFactor += 0.1f;
        if (context.EnemyCallRate > 0.34f)
            potFactor += effectiveStrength >= 0.66f ? 0.09f : -0.07f;
        if (context.EnemyRaiseRate > 0.32f && context.ToCall <= 0 && effectiveStrength < 0.62f)
            potFactor -= 0.06f;
        if (context.EnemyVoluntaryCommitRate < 0.38f && context.ToCall <= 0)
            potFactor += 0.06f;
        if (context.LongTermReadWeight > 0.01f)
        {
            potFactor += (context.EnemyFoldTendency - 0.45f) * context.LongTermReadWeight * 0.18f;
            potFactor -= (context.EnemyCallRate     - 0.3f)  * context.LongTermReadWeight * 0.22f;
        }

        if (context.PotControlPreference > 0.62f)
            potFactor -= 0.12f;
        if (context.DecisionConfidence > 0.74f && effectiveStrength > 0.72f)
            potFactor += 0.08f;
        if (context.EquityUncertainty > 0.1f)
            potFactor -= 0.1f;
        if (context.Phase == MatchPhase.Opening)
            potFactor -= 0.08f;
        if (context.Phase == MatchPhase.Endgame)
            potFactor += effectiveStrength >= 0.66f ? 0.1f : -0.06f;
        if (context.BossStage == BossStage.Opening)
            potFactor += 0.05f;
        else if (context.BossStage == BossStage.Midfight)
            potFactor += 0.08f + context.BossStagePressure * 0.08f;
        else if (context.BossStage == BossStage.Finisher)
            potFactor += 0.12f + context.BossStagePressure * 0.1f;
        potFactor += bossLinePackage switch
        {
            BossLinePackage.OpeningTrap      => bossLineTuning.OpeningTrapPotFactorDelta,
            BossLinePackage.MidfightPressure => bossLineTuning.MidfightPressurePotFactorDelta,
            BossLinePackage.FinisherKill => bossLineTuning.FinisherKillPotFactorBaseDelta +
                                            context.BossStagePressure *
                                            bossLineTuning.FinisherKillPotFactorPressureWeight,
            _ => 0f
        };
        if (context.TrapPotential > 0.72f && context.ToCall <= 0)
            potFactor -= 0.1f;
        if (exploitMode == ExploitMode.PunishOverFold && lineIntent == LineIntent.BluffPressure)
            potFactor += 0.09f;
        if (exploitMode == ExploitMode.PunishOverCall && lineIntent == LineIntent.ThinValue)
            potFactor += 0.1f;
        if (lineIntent == LineIntent.TrapControl)
            potFactor -= 0.1f;
        if (lineIntent == LineIntent.HeroCallDown)
            potFactor -= 0.18f;
        if (context.BoardWetness > 0.68f && effectiveStrength < 0.7f)
            potFactor -= 0.1f;
        if (context.BoardWetness > 0.68f && effectiveStrength >= 0.72f)
            potFactor += 0.08f;
        if (effectiveStrength > 0.82f && context.Spr < 1.25f)
            potFactor += 0.12f;
        if (bucket == RaiseSizingBucket.Polarized && effectiveStrength > 0.92f && context.Spr < 1.05f)
            return maxRaiseByStack;

        var baseline = Mathf.Max(context.MinRaise,
                                 Mathf.RoundToInt((context.Pot + context.ToCall) * Mathf.Max(0.25f, potFactor)));
        var bigBlind = Mathf.Max(1, DataStream.I?.CurGameSaveData?.BigBlind ?? 1);
        var step     = Mathf.Max(1, bigBlind / 2);
        baseline = Mathf.CeilToInt(baseline / (float)step) * step;

        if (lineIntent == LineIntent.BluffPressure && context.ToCall <= 0)
            baseline = Mathf.Min(baseline,
                                 Mathf.RoundToInt(Mathf.Max(context.MinRaise, (context.Pot + context.ToCall) * 0.65f)));
        if (lineIntent == LineIntent.ThinValue)
            baseline = Mathf.Min(baseline,
                                 Mathf.RoundToInt(Mathf.Max(context.MinRaise, (context.Pot + context.ToCall) * 0.9f)));

        return Mathf.Clamp(baseline, context.MinRaise, maxRaiseByStack);
    }

    private static RaiseSizingBucket ResolveRaiseSizingBucket(BettingDecisionContext context, float effectiveStrength)
    {
        if (effectiveStrength >= 0.9f)
            return RaiseSizingBucket.Polarized;
        if (effectiveStrength >= 0.72f)
            return RaiseSizingBucket.Value;
        if (context.DrawPotential >= 0.1f || effectiveStrength >= 0.56f)
            return RaiseSizingBucket.Pressure;
        return context.ToCall == 0 ? RaiseSizingBucket.Probe : RaiseSizingBucket.Pressure;
    }

    private static void ResolveBucketPotFactorRange(RaiseSizingBucket      bucket,
                                                    BettingDecisionContext context,
                                                    AIProfile              profile,
                                                    out float              minFactor,
                                                    out float              maxFactor)
    {
        var baseMin = Mathf.Min(profile.RaisePotFactorMin, profile.RaisePotFactorMax);
        var baseMax = Mathf.Max(profile.RaisePotFactorMin, profile.RaisePotFactorMax);

        switch (bucket)
        {
            case RaiseSizingBucket.Probe:
                minFactor = baseMin * 0.5f;
                maxFactor = Mathf.Lerp(baseMin, baseMax, 0.45f);
                break;
            case RaiseSizingBucket.Pressure:
                minFactor = Mathf.Lerp(baseMin, baseMax, 0.35f);
                maxFactor = Mathf.Lerp(baseMin, baseMax, 0.72f);
                break;
            case RaiseSizingBucket.Value:
                minFactor = Mathf.Lerp(baseMin, baseMax, 0.6f);
                maxFactor = baseMax * 1.08f;
                break;
            case RaiseSizingBucket.Polarized:
                minFactor = Mathf.Lerp(baseMin, baseMax, 0.8f);
                maxFactor = baseMax * 1.3f;
                break;
            default:
                minFactor = baseMin;
                maxFactor = baseMax;
                break;
        }

        var bucketScale = bucket switch
        {
            RaiseSizingBucket.Probe     => profile.RaiseProbeScale,
            RaiseSizingBucket.Pressure  => profile.RaisePressureScale,
            RaiseSizingBucket.Value     => profile.RaiseValueScale,
            RaiseSizingBucket.Polarized => profile.RaisePolarizedScale,
            _                           => 1f
        };
        minFactor *= bucketScale;
        maxFactor *= bucketScale;

        if (context.ToCall > 0)
        {
            minFactor += 0.06f;
            maxFactor += 0.1f;
        }

        minFactor = Mathf.Clamp(minFactor, 0.2f,              2.2f);
        maxFactor = Mathf.Clamp(maxFactor, minFactor + 0.05f, 2.6f);
    }

    private bool TryUseJokerCard(Character self, BettingDecisionContext context, AIProfile profile)
    {
        if (self?.Attribute == null || !self.Attribute.CanUseAnyJoker())
            return false;

        var archetype    = GetArchetype(self);
        var tagCount     = self.Attribute.LinkageTags?.Count ?? 0;
        var weakNeed     = Mathf.Clamp01((0.58f - context.HandStrength) / 0.58f);
        var pressureNeed = Mathf.Clamp01(context.ChipPressure + context.PotOdds * 0.6f);
        var lateStreet   = context.PublicCount >= 4 ? 0.1f : context.PublicCount >= 3 ? 0.05f : 0f;
        var hasAnyTag = self.Attribute.HasLinkageTag(LinkageTagType.Insight)  ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Pressure) ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Chaos)    ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Guard);

        var useChance = profile.JokerUseBaseChance + weakNeed * 0.45f + pressureNeed * 0.32f + lateStreet;
        useChance += (1f                           - context.HandStrength) * 0.1f;
        useChance += Mathf.Clamp01(0.08f + tagCount * 0.06f + (context.DecisionConfidence < 0.6f ? 0.05f : 0f));
        if (context.ToCall > 0) useChance += 0.06f;
        if (context.HandStrength > StrongHandThreshold && context.ToCall == 0)
            useChance -= 0.12f;
        if (archetype == LinkageArchetypeType.Burst)
            useChance += 0.12f;
        else if (archetype == LinkageArchetypeType.Control && self.Attribute.HasLinkageTag(LinkageTagType.Insight))
            useChance += 0.08f;
        else if (archetype == LinkageArchetypeType.Comeback && IsBehind(self))
            useChance += 0.15f;
        if (hasAnyTag)
            useChance = Mathf.Max(useChance, profile.JokerUseBaseChance + 0.18f);
        useChance = Mathf.Clamp01(useChance);

        if (Random.value > useChance)
            return false;

        var preferred = ResolvePreferredJoker(self, context);
        if (self.Attribute.TryUseJokerCard(preferred))
        {
            Debug.Log($"{self.CharacterName} AI({self.AILevel}) used {preferred} Joker before betting.");
            return true;
        }

        return false;
    }

    private static JokerKind ResolvePreferredJoker(Character self, BettingDecisionContext context)
    {
        if (self?.Attribute == null) return JokerKind.None;

        var attr         = self.Attribute;
        var archetype    = GetArchetype(self);
        var highPressure = context.EnemyAllIn || context.ToCall > Mathf.RoundToInt(self.Chips * 0.35f);

        if (archetype == LinkageArchetypeType.Control && attr.CanUseJoker(JokerKind.Small))
            return JokerKind.Small;

        if (archetype == LinkageArchetypeType.Burst && attr.CanUseJoker(JokerKind.Big))
            return JokerKind.Big;

        if (archetype == LinkageArchetypeType.Comeback)
        {
            if (IsBehind(self) && attr.CanUseJoker(JokerKind.Big))
                return JokerKind.Big;
            if (attr.CanUseJoker(JokerKind.Small))
                return JokerKind.Small;
        }

        if ((context.HandStrength < WeakHandThreshold || highPressure) && attr.CanUseJoker(JokerKind.Big))
            return JokerKind.Big;

        if (context.HandStrength >= StrongHandThreshold && attr.CanUseJoker(JokerKind.Small))
            return JokerKind.Small;

        if (attr.CanUseJoker(JokerKind.Small))
            return JokerKind.Small;
        if (attr.CanUseJoker(JokerKind.Big))
            return JokerKind.Big;
        return JokerKind.None;
    }

    private bool TryUseMagicCard(Character self, BettingDecisionContext context, AIProfile profile)
    {
        if (self?.Attribute == null || !self.Attribute.CanUseMagicCardNow())
            return false;

        var archetype         = GetArchetype(self);
        var tagCount          = self.Attribute.LinkageTags?.Count ?? 0;
        var cheapestMagicCost = self.Attribute.GetCheapestMagicMomentumCost();
        var weakNeed          = Mathf.Clamp01((0.62f - context.HandStrength) / 0.62f);
        var callStress        = Mathf.Clamp01(context.ToCall                 / (float)Mathf.Max(1, self.Chips));
        var lateStreet        = context.PublicCount >= 3 ? 0.06f : 0f;
        var hasAnyTag = self.Attribute.HasLinkageTag(LinkageTagType.Insight)  ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Pressure) ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Chaos)    ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Guard);

        var useChance = profile.MagicUseBaseChance + weakNeed * 0.55f + callStress * 0.3f + lateStreet;
        useChance += (1f                           - context.HandStrength) * 0.08f;
        useChance += Mathf.Clamp01(0.12f + tagCount * 0.07f + (context.DecisionConfidence < 0.6f ? 0.06f : 0f));
        if (cheapestMagicCost > 0 && self.Attribute.Momentum >= cheapestMagicCost)
            useChance += 0.1f;
        if (context.ToCall > 0) useChance += 0.05f;
        if (context.HandStrength > 0.82f && context.ToCall == 0)
            useChance -= 0.2f;
        if (archetype == LinkageArchetypeType.Control && self.Attribute.HasLinkageTag(LinkageTagType.Insight))
            useChance += 0.12f;
        else if (archetype == LinkageArchetypeType.Burst && self.Attribute.HasLinkageTag(LinkageTagType.Pressure))
            useChance += 0.11f;
        else if (archetype == LinkageArchetypeType.Comeback &&
                 (self.Attribute.HasLinkageTag(LinkageTagType.Guard) ||
                  self.Attribute.HasLinkageTag(LinkageTagType.Chaos)))
            useChance += 0.1f;
        if (archetype == LinkageArchetypeType.Comeback && IsBehind(self))
            useChance += 0.08f;
        switch (context.BossStage)
        {
            case BossStage.Opening:
                useChance -= 0.05f;
                break;
            case BossStage.Midfight:
                useChance += 0.05f;
                break;
            case BossStage.Finisher:
                useChance += 0.12f;
                break;
        }

        if (context.Phase == MatchPhase.Endgame)
            useChance += 0.05f;
        else if (context.Phase == MatchPhase.Opening)
            useChance -= 0.03f;
        if (hasAnyTag)
            useChance = Mathf.Max(useChance, profile.MagicUseBaseChance + 0.2f);
        useChance = Mathf.Clamp01(useChance);

        if (Random.value > useChance)
            return false;

        if (self.Attribute.TryUseMagicCardByArchetype())
        {
            Debug.Log($"{self.CharacterName} AI({self.AILevel}) used a magic card before betting.");
            return true;
        }

        return false;
    }

    private void AIUseDice(Character character)
    {
        if (character == null || character.Attribute == null || character.Attribute.HasUsedDice)
            return;

        character.Attribute.HasUsedDice = true;
        if (character.DiceCount <= 0)
        {
            GlobalEventCenter.TurnActionCompleted.Invoke(character.Attribute);
            return;
        }

        var profile = GetProfile(character.AILevel);
        profile = ApplyWorldBehaviorModifiers(profile, character, false, default);
        var handEval     = EvaluateHandEvaluation(character);
        var handStrength = handEval.Strength;

        var bossStage = ResolveBossStageForDice(character);
        if (!ShouldUseDice(character, handStrength, handEval.DrawPotential, profile, bossStage))
        {
            Debug.Log($"{character.CharacterName} AI({character.AILevel}) keeps dice this turn.");
            GlobalEventCenter.TurnActionCompleted.Invoke(character.Attribute);
            return;
        }

        var dice = SelectBestDice(character, handStrength, handEval.DrawPotential, profile, bossStage);
        if (dice == null)
        {
            GlobalEventCenter.TurnActionCompleted.Invoke(character.Attribute);
            return;
        }

        Debug.Log($"{character.CharacterName} AI({character.AILevel}) uses dice {dice.DiceType}({dice.Sides}).");
        if (EnableDecisionLog)
            Debug.Log($"[AI-Dice] {character.CharacterName}/{character.AILevel} hand={handStrength:F2} selected={dice.DiceType}({dice.Sides})");
        character.Attribute.ExecuteUseDice(dice);
    }

    private static bool ShouldUseDice(Character self, float handStrength, float drawPotential, AIProfile profile,
                                      BossStage bossStage)
    {
        if (self == null || self.Attribute == null || self.DiceCount <= 0)
            return false;

        var attr        = self.Attribute;
        var archetype   = GetArchetype(self);
        var publicCount = DataStream.I?.CurGameSaveData?.PublicCard?.Count ?? 0;
        var stageBonus = publicCount switch
        {
            3 => 0.05f,
            4 => 0.08f,
            5 => 0.12f,
            _ => 0f
        };

        var chipDeficit = Mathf.Clamp01((self.Enemy.Chips - self.Chips)   / (float)Mathf.Max(1, self.Enemy.Chips));
        var needSwing   = Mathf.Clamp01((0.62f            - handStrength) / 0.62f);

        var buffBonus                        = 0f;
        if (attr.ConvertBadToGood) buffBonus += 0.35f;
        if (attr.LuckBonus > 0) buffBonus    += Mathf.Clamp(attr.LuckBonus * 0.08f, 0f, 0.25f);

        var riskPenalty                                                        = 0f;
        if (attr.AllDiceBadThisRound) riskPenalty                              += 0.45f;
        if (attr.ForceNextDiceBad || attr.ForceNextDiceBadPending) riskPenalty += 0.35f;

        var useScore = profile.DiceUseBase + needSwing * 0.8f + chipDeficit * 0.5f + stageBonus + buffBonus -
                       riskPenalty;
        useScore += drawPotential * 0.2f;
        useScore += 0.08f;
        if (handStrength > 0.78f)
            useScore -= 0.35f * (1f - profile.DiceRiskTolerance);

        switch (archetype)
        {
            case LinkageArchetypeType.Control:
                if (attr.HasLinkageTag(LinkageTagType.Insight)) useScore += 0.08f;
                break;
            case LinkageArchetypeType.Burst:
                useScore += 0.07f;
                break;
            case LinkageArchetypeType.Comeback:
                if (IsBehind(self)) useScore += 0.12f;
                break;
        }

        switch (bossStage)
        {
            case BossStage.Opening:
                useScore -= 0.06f;
                break;
            case BossStage.Midfight:
                useScore += 0.05f;
                break;
            case BossStage.Finisher:
                useScore += 0.12f;
                break;
        }

        useScore = Mathf.Clamp01(useScore);
        return Random.value < useScore;
    }

    private static DiceAttribute SelectBestDice(Character self,    float     handStrength, float drawPotential,
                                                AIProfile profile, BossStage bossStage)
    {
        if (self?.Attribute?.dicePackger == null || self.Attribute.dicePackger.Count == 0)
            return null;

        var attr        = self.Attribute;
        var archetype   = GetArchetype(self);
        var chipDeficit = Mathf.Clamp01((self.Enemy.Chips - self.Chips) / (float)Mathf.Max(1, self.Enemy.Chips));
        var targetSides = Mathf.Lerp(6f, 14f, Mathf.Clamp01((1f - handStrength) * 0.65f + chipDeficit * 0.35f));

        if (attr.ConvertBadToGood) targetSides += 4f;
        if (attr.LuckBonus > 0) targetSides    += Mathf.Min(3f, attr.LuckBonus * 0.8f);

        if (attr.AllDiceBadThisRound || attr.ForceNextDiceBad || attr.ForceNextDiceBadPending)
            targetSides = Mathf.Lerp(4f, 8f, profile.DiceRiskTolerance * 0.25f);

        if (handStrength > StrongHandThreshold)
            targetSides = Mathf.Lerp(targetSides, 6f, 0.8f);
        if (drawPotential > 0.08f)
            targetSides = Mathf.Lerp(targetSides, 12f, Mathf.Clamp01(drawPotential * 2.2f) * 0.35f);

        switch (archetype)
        {
            case LinkageArchetypeType.Control:
                targetSides = Mathf.Lerp(targetSides, 8f, 0.45f);
                break;
            case LinkageArchetypeType.Burst:
                targetSides = Mathf.Lerp(targetSides, 14f, 0.45f);
                break;
            case LinkageArchetypeType.Comeback:
                if (IsBehind(self))
                    targetSides = Mathf.Lerp(targetSides, 12f, 0.35f);
                break;
        }

        switch (bossStage)
        {
            case BossStage.Opening:
                targetSides = Mathf.Lerp(targetSides, 8f, 0.35f);
                break;
            case BossStage.Midfight:
                targetSides = Mathf.Lerp(targetSides, 12f, 0.25f);
                break;
            case BossStage.Finisher:
                targetSides = Mathf.Lerp(targetSides, 16f, 0.45f);
                break;
        }

        targetSides = Mathf.Clamp(targetSides, 4f, 20f);

        DiceAttribute bestDice  = null;
        var           bestScore = float.NegativeInfinity;

        foreach (var dice in attr.dicePackger)
        {
            if (dice == null) continue;

            var score                   = -Mathf.Abs(dice.Sides - targetSides);
            if (dice.Sides >= 10) score += (profile.DiceRiskTolerance - 0.5f)                      * 0.6f;
            if (dice.Sides <= 6) score  += (1f                        - profile.DiceRiskTolerance) * 0.45f;
            score += Random.Range(-profile.RandomJitter * 0.35f, profile.RandomJitter * 0.35f);

            if (score > bestScore)
            {
                bestScore = score;
                bestDice  = dice;
            }
        }

        return bestDice;
    }

    private AIProfile GetProfile(AILevel level)
    {
        var op = _gameOperation;
        if (op == null)
            return GetFallbackProfile(level);

        var tuning = op.GetAIProfile(level);
        if (tuning == null)
            return GetFallbackProfile(level);

        var fallback = GetFallbackProfile(level);
        return new AIProfile
        {
            Aggression         = ClampOrFallback01(tuning.Aggression, fallback.Aggression),
            BluffRate          = ClampOrFallback01(tuning.BluffRate,  fallback.BluffRate),
            RandomJitter       = ClampOrFallback(tuning.RandomJitter, 0f, 0.5f, fallback.RandomJitter),
            DiceUseBase        = ClampOrFallback01(tuning.DiceUseBase,       fallback.DiceUseBase),
            DiceRiskTolerance  = ClampOrFallback01(tuning.DiceRiskTolerance, fallback.DiceRiskTolerance),
            AllInThreshold     = ClampOrFallback01(tuning.AllInThreshold,    fallback.AllInThreshold),
            RaisePotFactorMin  = ClampOrFallback(tuning.RaisePotFactorMin, 0.1f, 2f,   fallback.RaisePotFactorMin),
            RaisePotFactorMax  = ClampOrFallback(tuning.RaisePotFactorMax, 0.1f, 2.5f, fallback.RaisePotFactorMax),
            MagicUseBaseChance = ClampOrFallback01(tuning.MagicUseBaseChance, fallback.MagicUseBaseChance),
            JokerUseBaseChance = ClampOrFallback01(tuning.JokerUseBaseChance, fallback.JokerUseBaseChance),
            EquitySampleMultiplier =
                ClampOrFallback(tuning.EquitySampleMultiplier, 0.5f, 2f, fallback.EquitySampleMultiplier),
            EquityEarlyStopError =
                ClampOrFallback(tuning.EquityEarlyStopError, 0.03f, 0.15f, fallback.EquityEarlyStopError),
            EnemyRangeTightnessBias = ClampOrFallback(tuning.EnemyRangeTightnessBias,
                                                      -0.35f,
                                                      0.35f,
                                                      fallback.EnemyRangeTightnessBias),
            RaiseProbeScale     = ClampOrFallback(tuning.RaiseProbeScale,     0.5f, 1.6f, fallback.RaiseProbeScale),
            RaisePressureScale  = ClampOrFallback(tuning.RaisePressureScale,  0.5f, 1.6f, fallback.RaisePressureScale),
            RaiseValueScale     = ClampOrFallback(tuning.RaiseValueScale,     0.5f, 1.8f, fallback.RaiseValueScale),
            RaisePolarizedScale = ClampOrFallback(tuning.RaisePolarizedScale, 0.7f, 2f,   fallback.RaisePolarizedScale),
            LineBluffRate       = ClampOrFallback01(tuning.LineBluffRate,     fallback.LineBluffRate),
            LineTrapRate        = ClampOrFallback01(tuning.LineTrapRate,      fallback.LineTrapRate),
            LineThinValueRate   = ClampOrFallback01(tuning.LineThinValueRate, fallback.LineThinValueRate),
            LineHeroCallRate    = ClampOrFallback01(tuning.LineHeroCallRate,  fallback.LineHeroCallRate)
        };
    }

    private static AIProfile ApplyWorldBehaviorModifiers(AIProfile profile, Character self, bool hasContext,
                                                         BettingDecisionContext context)
    {
        var world = DataStream.I?.WorldProgress;
        if (world == null)
            return profile;

        var adjusted = profile;
        if (world.CurrentIsBoss || self?.AILevel == AILevel.Boss)
            adjusted = ApplyBossBehaviorModifiers(adjusted, Mathf.Max(1, world.Chapter));

        if (world.CurrentIsDestiny && !string.IsNullOrWhiteSpace(world.CurrentDestinyTag))
            adjusted = ApplyDestinyBehaviorModifiers(adjusted, world.CurrentDestinyTag, hasContext, context);

        adjusted.Aggression              = Mathf.Clamp01(adjusted.Aggression);
        adjusted.BluffRate               = Mathf.Clamp01(adjusted.BluffRate);
        adjusted.RandomJitter            = Mathf.Clamp(adjusted.RandomJitter, 0f, 0.5f);
        adjusted.DiceUseBase             = Mathf.Clamp01(adjusted.DiceUseBase);
        adjusted.DiceRiskTolerance       = Mathf.Clamp01(adjusted.DiceRiskTolerance);
        adjusted.AllInThreshold          = Mathf.Clamp01(adjusted.AllInThreshold);
        adjusted.RaisePotFactorMin       = Mathf.Clamp(adjusted.RaisePotFactorMin, 0.1f, 2f);
        adjusted.RaisePotFactorMax       = Mathf.Clamp(adjusted.RaisePotFactorMax, 0.1f, 2.5f);
        adjusted.MagicUseBaseChance      = Mathf.Clamp01(adjusted.MagicUseBaseChance);
        adjusted.JokerUseBaseChance      = Mathf.Clamp01(adjusted.JokerUseBaseChance);
        adjusted.EquitySampleMultiplier  = Mathf.Clamp(adjusted.EquitySampleMultiplier,  0.5f,   2f);
        adjusted.EquityEarlyStopError    = Mathf.Clamp(adjusted.EquityEarlyStopError,    0.03f,  0.15f);
        adjusted.EnemyRangeTightnessBias = Mathf.Clamp(adjusted.EnemyRangeTightnessBias, -0.35f, 0.35f);
        adjusted.RaiseProbeScale         = Mathf.Clamp(adjusted.RaiseProbeScale,         0.5f,   1.6f);
        adjusted.RaisePressureScale      = Mathf.Clamp(adjusted.RaisePressureScale,      0.5f,   1.6f);
        adjusted.RaiseValueScale         = Mathf.Clamp(adjusted.RaiseValueScale,         0.5f,   1.8f);
        adjusted.RaisePolarizedScale     = Mathf.Clamp(adjusted.RaisePolarizedScale,     0.7f,   2f);
        adjusted.LineBluffRate           = Mathf.Clamp01(adjusted.LineBluffRate);
        adjusted.LineTrapRate            = Mathf.Clamp01(adjusted.LineTrapRate);
        adjusted.LineThinValueRate       = Mathf.Clamp01(adjusted.LineThinValueRate);
        adjusted.LineHeroCallRate        = Mathf.Clamp01(adjusted.LineHeroCallRate);
        return adjusted;
    }

    private static AIProfile ApplyPhaseAndOpponentModifiers(AIProfile profile, BettingDecisionContext context)
    {
        var adjusted     = profile;
        var readWeight   = Mathf.Lerp(0.25f, 1f, context.EnemyReadConfidence);
        var memoryWeight = Mathf.Clamp01(context.LongTermReadWeight);

        switch (context.Phase)
        {
            case MatchPhase.Opening:
                adjusted.Aggression   -= 0.05f;
                adjusted.BluffRate    -= 0.03f;
                adjusted.RandomJitter += 0.01f;
                adjusted.LineTrapRate -= 0.03f;
                break;
            case MatchPhase.Midgame:
                adjusted.Aggression += 0.01f;
                break;
            case MatchPhase.Endgame:
                adjusted.Aggression        += 0.08f;
                adjusted.BluffRate         -= 0.02f;
                adjusted.RandomJitter      -= 0.03f;
                adjusted.LineThinValueRate += 0.06f;
                adjusted.LineHeroCallRate  += 0.05f;
                adjusted.AllInThreshold    -= 0.06f;
                break;
        }

        var foldEdge   = (context.EnemyFoldTendency        - 0.45f) * readWeight;
        var callEdge   = (context.EnemyCallRate            - 0.3f)  * readWeight;
        var raiseEdge  = (context.EnemyRaiseRate           - 0.24f) * readWeight;
        var aggroEdge  = (context.EnemyAggroCommitRate     - 0.52f) * readWeight;
        var commitEdge = (context.EnemyVoluntaryCommitRate - 0.42f) * readWeight;

        adjusted.BluffRate          += foldEdge * 0.32f;
        adjusted.RaiseProbeScale    += foldEdge * 0.36f;
        adjusted.RaisePressureScale += foldEdge * 0.22f;

        adjusted.BluffRate         -= callEdge * 0.34f;
        adjusted.LineThinValueRate += callEdge * 0.25f;
        adjusted.RaiseValueScale   += callEdge * 0.32f;

        adjusted.LineTrapRate        += raiseEdge * 0.24f + aggroEdge * 0.2f;
        adjusted.LineHeroCallRate    += aggroEdge * 0.28f;
        adjusted.RaisePolarizedScale += aggroEdge * 0.14f;
        adjusted.AllInThreshold      -= aggroEdge * 0.05f;

        if (commitEdge > 0f)
        {
            adjusted.BluffRate         -= commitEdge * 0.16f;
            adjusted.LineThinValueRate += commitEdge * 0.14f;
        }
        else
        {
            adjusted.BluffRate       += -commitEdge * 0.08f;
            adjusted.RaiseProbeScale += -commitEdge * 0.12f;
        }

        var styleWeight = Mathf.Clamp01(context.EnemyStyleConfidence);
        switch (context.EnemyStyle)
        {
            case OpponentStyle.Nit:
                adjusted.BluffRate         += styleWeight * 0.1f;
                adjusted.RaiseProbeScale   += styleWeight * 0.12f;
                adjusted.LineThinValueRate += styleWeight * 0.08f;
                break;
            case OpponentStyle.CallingStation:
                adjusted.BluffRate         -= styleWeight * 0.12f;
                adjusted.LineThinValueRate += styleWeight * 0.1f;
                adjusted.RaiseValueScale   += styleWeight * 0.1f;
                break;
            case OpponentStyle.Lag:
                adjusted.LineTrapRate     += styleWeight * 0.1f;
                adjusted.LineHeroCallRate += styleWeight * 0.08f;
                adjusted.RaiseProbeScale  -= styleWeight * 0.05f;
                break;
            case OpponentStyle.Maniac:
                adjusted.Aggression       -= styleWeight * 0.06f;
                adjusted.BluffRate        -= styleWeight * 0.04f;
                adjusted.LineHeroCallRate += styleWeight * 0.14f;
                adjusted.AllInThreshold   += styleWeight * 0.04f;
                adjusted.RaiseProbeScale  -= styleWeight * 0.08f;
                break;
        }

        if (memoryWeight > 0.01f)
        {
            adjusted.RandomJitter     -= memoryWeight                           * 0.04f;
            adjusted.BluffRate        += (context.EnemyFoldTendency    - 0.45f) * memoryWeight * 0.16f;
            adjusted.LineHeroCallRate += (context.EnemyAggroCommitRate - 0.5f)  * memoryWeight * 0.14f;
            var destinyMemoryWeight = Mathf.Clamp01(context.DestinyMemoryWeight);
            switch (context.DestinyMemoryModel)
            {
                case DestinyMemoryModel.MadSpike:
                    adjusted.Aggression         += destinyMemoryWeight * 0.06f;
                    adjusted.RaisePressureScale += destinyMemoryWeight * 0.08f;
                    adjusted.AllInThreshold     -= destinyMemoryWeight * 0.05f;
                    break;
                case DestinyMemoryModel.CheatExploit:
                    adjusted.BluffRate       += destinyMemoryWeight * 0.05f;
                    adjusted.RaiseProbeScale += destinyMemoryWeight * 0.07f;
                    adjusted.LineTrapRate    += destinyMemoryWeight * 0.05f;
                    break;
                case DestinyMemoryModel.DebtSurvival:
                    adjusted.Aggression       -= destinyMemoryWeight * 0.05f;
                    adjusted.LineHeroCallRate += destinyMemoryWeight * 0.08f;
                    adjusted.RaiseValueScale  += destinyMemoryWeight * 0.06f;
                    break;
                case DestinyMemoryModel.FateBalanced:
                    adjusted.RandomJitter      -= destinyMemoryWeight * 0.02f;
                    adjusted.RaiseValueScale   += destinyMemoryWeight * 0.04f;
                    adjusted.LineThinValueRate += destinyMemoryWeight * 0.04f;
                    break;
            }
        }

        adjusted.Aggression              = Mathf.Clamp01(adjusted.Aggression);
        adjusted.BluffRate               = Mathf.Clamp01(adjusted.BluffRate);
        adjusted.RandomJitter            = Mathf.Clamp(adjusted.RandomJitter, 0f, 0.5f);
        adjusted.DiceUseBase             = Mathf.Clamp01(adjusted.DiceUseBase);
        adjusted.DiceRiskTolerance       = Mathf.Clamp01(adjusted.DiceRiskTolerance);
        adjusted.AllInThreshold          = Mathf.Clamp01(adjusted.AllInThreshold);
        adjusted.RaisePotFactorMin       = Mathf.Clamp(adjusted.RaisePotFactorMin, 0.1f, 2f);
        adjusted.RaisePotFactorMax       = Mathf.Clamp(adjusted.RaisePotFactorMax, 0.1f, 2.5f);
        adjusted.MagicUseBaseChance      = Mathf.Clamp01(adjusted.MagicUseBaseChance);
        adjusted.JokerUseBaseChance      = Mathf.Clamp01(adjusted.JokerUseBaseChance);
        adjusted.EquitySampleMultiplier  = Mathf.Clamp(adjusted.EquitySampleMultiplier,  0.5f,   2f);
        adjusted.EquityEarlyStopError    = Mathf.Clamp(adjusted.EquityEarlyStopError,    0.03f,  0.15f);
        adjusted.EnemyRangeTightnessBias = Mathf.Clamp(adjusted.EnemyRangeTightnessBias, -0.35f, 0.35f);
        adjusted.RaiseProbeScale         = Mathf.Clamp(adjusted.RaiseProbeScale,         0.5f,   1.6f);
        adjusted.RaisePressureScale      = Mathf.Clamp(adjusted.RaisePressureScale,      0.5f,   1.6f);
        adjusted.RaiseValueScale         = Mathf.Clamp(adjusted.RaiseValueScale,         0.5f,   1.8f);
        adjusted.RaisePolarizedScale     = Mathf.Clamp(adjusted.RaisePolarizedScale,     0.7f,   2f);
        adjusted.LineBluffRate           = Mathf.Clamp01(adjusted.LineBluffRate);
        adjusted.LineTrapRate            = Mathf.Clamp01(adjusted.LineTrapRate);
        adjusted.LineThinValueRate       = Mathf.Clamp01(adjusted.LineThinValueRate);
        adjusted.LineHeroCallRate        = Mathf.Clamp01(adjusted.LineHeroCallRate);
        return adjusted;
    }

    private static AIProfile ApplyBossStageScript(AIProfile profile, BettingDecisionContext context)
    {
        if (context.BossStage == BossStage.None)
            return profile;

        var adjusted = profile;
        var pressure = context.BossStagePressure;
        switch (context.BossStage)
        {
            case BossStage.Opening:
                adjusted.Aggression          += 0.05f;
                adjusted.RandomJitter        -= 0.03f;
                adjusted.LineTrapRate        += 0.1f;
                adjusted.RaiseProbeScale     += 0.1f;
                adjusted.RaisePressureScale  += 0.06f;
                adjusted.MagicUseBaseChance  += 0.04f;
                adjusted.JokerUseBaseChance  += 0.04f;
                adjusted.RaisePotFactorMin   -= 0.04f;
                adjusted.RaisePolarizedScale -= 0.05f;
                break;
            case BossStage.Midfight:
                adjusted.Aggression         += 0.1f  + pressure * 0.08f;
                adjusted.BluffRate          += 0.04f + pressure * 0.05f;
                adjusted.RaisePressureScale += 0.12f + pressure * 0.15f;
                adjusted.RaiseValueScale    += 0.08f + pressure * 0.1f;
                adjusted.LineBluffRate      += 0.06f + pressure * 0.06f;
                adjusted.LineThinValueRate  += 0.06f + pressure * 0.08f;
                adjusted.DiceUseBase        += 0.06f;
                adjusted.DiceRiskTolerance  += 0.06f + pressure * 0.05f;
                adjusted.MagicUseBaseChance += 0.06f;
                adjusted.JokerUseBaseChance += 0.04f;
                break;
            case BossStage.Finisher:
                adjusted.Aggression          += 0.16f + pressure * 0.1f;
                adjusted.BluffRate           += 0.03f;
                adjusted.RandomJitter        -= 0.06f;
                adjusted.AllInThreshold      -= 0.14f + pressure * 0.08f;
                adjusted.RaisePressureScale  += 0.22f + pressure * 0.16f;
                adjusted.RaisePolarizedScale += 0.18f + pressure * 0.18f;
                adjusted.LineHeroCallRate    += 0.08f;
                adjusted.LineThinValueRate   += 0.1f;
                adjusted.JokerUseBaseChance  += 0.1f + pressure * 0.05f;
                adjusted.MagicUseBaseChance  += 0.08f;
                adjusted.RaisePotFactorMin   += 0.04f;
                adjusted.RaisePotFactorMax   += 0.06f;
                break;
        }

        adjusted.Aggression              = Mathf.Clamp01(adjusted.Aggression);
        adjusted.BluffRate               = Mathf.Clamp01(adjusted.BluffRate);
        adjusted.RandomJitter            = Mathf.Clamp(adjusted.RandomJitter, 0f, 0.5f);
        adjusted.DiceUseBase             = Mathf.Clamp01(adjusted.DiceUseBase);
        adjusted.DiceRiskTolerance       = Mathf.Clamp01(adjusted.DiceRiskTolerance);
        adjusted.AllInThreshold          = Mathf.Clamp01(adjusted.AllInThreshold);
        adjusted.RaisePotFactorMin       = Mathf.Clamp(adjusted.RaisePotFactorMin, 0.1f, 2f);
        adjusted.RaisePotFactorMax       = Mathf.Clamp(adjusted.RaisePotFactorMax, 0.1f, 2.5f);
        adjusted.MagicUseBaseChance      = Mathf.Clamp01(adjusted.MagicUseBaseChance);
        adjusted.JokerUseBaseChance      = Mathf.Clamp01(adjusted.JokerUseBaseChance);
        adjusted.EquitySampleMultiplier  = Mathf.Clamp(adjusted.EquitySampleMultiplier,  0.5f,   2f);
        adjusted.EquityEarlyStopError    = Mathf.Clamp(adjusted.EquityEarlyStopError,    0.03f,  0.15f);
        adjusted.EnemyRangeTightnessBias = Mathf.Clamp(adjusted.EnemyRangeTightnessBias, -0.35f, 0.35f);
        adjusted.RaiseProbeScale         = Mathf.Clamp(adjusted.RaiseProbeScale,         0.5f,   1.6f);
        adjusted.RaisePressureScale      = Mathf.Clamp(adjusted.RaisePressureScale,      0.5f,   1.6f);
        adjusted.RaiseValueScale         = Mathf.Clamp(adjusted.RaiseValueScale,         0.5f,   1.8f);
        adjusted.RaisePolarizedScale     = Mathf.Clamp(adjusted.RaisePolarizedScale,     0.7f,   2f);
        adjusted.LineBluffRate           = Mathf.Clamp01(adjusted.LineBluffRate);
        adjusted.LineTrapRate            = Mathf.Clamp01(adjusted.LineTrapRate);
        adjusted.LineThinValueRate       = Mathf.Clamp01(adjusted.LineThinValueRate);
        adjusted.LineHeroCallRate        = Mathf.Clamp01(adjusted.LineHeroCallRate);
        return adjusted;
    }

    private static AIProfile ApplyBossBehaviorModifiers(AIProfile profile, int chapter)
    {
        var highChapter = chapter >= 3;
        profile.Aggression         += highChapter ? 0.12f : 0.08f;
        profile.BluffRate          += highChapter ? 0.06f : 0.04f;
        profile.RandomJitter       -= highChapter ? 0.04f : 0.03f;
        profile.DiceUseBase        += 0.06f;
        profile.DiceRiskTolerance  += highChapter ? 0.08f : 0.05f;
        profile.AllInThreshold     -= highChapter ? 0.07f : 0.05f;
        profile.RaisePotFactorMin  += 0.08f;
        profile.RaisePotFactorMax  += highChapter ? 0.12f : 0.1f;
        profile.MagicUseBaseChance += 0.06f;
        profile.JokerUseBaseChance += highChapter ? 0.1f : 0.08f;
        profile.LineBluffRate      += highChapter ? 0.08f : 0.05f;
        profile.LineTrapRate       += highChapter ? 0.1f : 0.06f;
        profile.LineThinValueRate  += highChapter ? 0.08f : 0.05f;
        profile.LineHeroCallRate   += highChapter ? 0.05f : 0.03f;
        return profile;
    }

    private static AIProfile ApplyDestinyBehaviorModifiers(AIProfile profile, string destinyTag, bool hasContext,
                                                           BettingDecisionContext context)
    {
        if (ContainsAnyDestinyKeyword(destinyTag, "\u75AF\u5B50", "mad"))
        {
            profile.Aggression          += 0.05f;
            profile.BluffRate           += 0.08f;
            profile.RandomJitter        += 0.12f;
            profile.DiceRiskTolerance   += 0.14f;
            profile.AllInThreshold      -= 0.06f;
            profile.LineBluffRate       += 0.08f;
            profile.LineHeroCallRate    += 0.04f;
            profile.RaisePressureScale  += 0.08f;
            profile.RaisePolarizedScale += 0.1f;
            profile.LineTrapRate        += 0.05f;
        }
        else if (ContainsAnyDestinyKeyword(destinyTag, "\u8001\u5343", "cheat"))
        {
            profile.Aggression         += 0.04f;
            profile.BluffRate          += 0.16f;
            profile.RandomJitter       -= 0.05f;
            profile.RaisePotFactorMin  += 0.06f;
            profile.RaisePotFactorMax  += 0.08f;
            profile.MagicUseBaseChance += 0.1f;
            profile.JokerUseBaseChance += 0.08f;
            profile.LineTrapRate       += 0.08f;
            profile.LineThinValueRate  += 0.06f;
            profile.RaiseProbeScale    += 0.08f;
            profile.RaiseValueScale    += 0.04f;
            profile.LineBluffRate      += 0.06f;
        }
        else if (ContainsAnyDestinyKeyword(destinyTag, "\u501F\u503A", "debt"))
        {
            profile.Aggression         += 0.06f;
            profile.BluffRate          += 0.04f;
            profile.DiceUseBase        += 0.08f;
            profile.DiceRiskTolerance  += 0.09f;
            profile.AllInThreshold     -= 0.09f;
            profile.MagicUseBaseChance += 0.06f;
            profile.JokerUseBaseChance += 0.06f;
            profile.LineHeroCallRate   += 0.06f;
            profile.RaisePressureScale += 0.06f;
            profile.LineHeroCallRate   += 0.02f;

            if (hasContext && context.ChipPressure >= 0.3f)
            {
                profile.Aggression         += 0.05f;
                profile.AllInThreshold     -= 0.05f;
                profile.JokerUseBaseChance += 0.04f;
            }
        }
        else if (ContainsAnyDestinyKeyword(destinyTag, "\u5BBF\u547D", "fate"))
        {
            profile.RandomJitter       -= 0.08f;
            profile.DiceUseBase        += 0.1f;
            profile.DiceRiskTolerance  += 0.05f;
            profile.MagicUseBaseChance += 0.07f;
            profile.JokerUseBaseChance += 0.04f;
            profile.RaisePotFactorMin  += 0.05f;
            profile.LineTrapRate       += 0.05f;
            profile.LineThinValueRate  += 0.05f;
            profile.RaiseValueScale    += 0.06f;
            profile.LineThinValueRate  += 0.03f;
            profile.LineHeroCallRate   += 0.03f;
        }

        return profile;
    }

    private static bool ContainsAnyDestinyKeyword(string source, params string[] keywords)
    {
        if (string.IsNullOrWhiteSpace(source) || keywords == null || keywords.Length == 0)
            return false;

        for (var i = 0; i < keywords.Length; i++)
        {
            var key = keywords[i];
            if (string.IsNullOrWhiteSpace(key))
                continue;
            if (source.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    private static AIProfile GetFallbackProfile(AILevel level)
    {
        return level switch
        {
            AILevel.Junior => new AIProfile
            {
                Aggression              = 0.24f,
                BluffRate               = 0.03f,
                RandomJitter            = 0.26f,
                DiceUseBase             = 0.46f,
                DiceRiskTolerance       = 0.3f,
                AllInThreshold          = 0.9f,
                RaisePotFactorMin       = 0.45f,
                RaisePotFactorMax       = 0.8f,
                MagicUseBaseChance      = 0.32f,
                JokerUseBaseChance      = 0.26f,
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
            },
            AILevel.Intermediate => new AIProfile
            {
                Aggression              = 0.45f,
                BluffRate               = 0.08f,
                RandomJitter            = 0.17f,
                DiceUseBase             = 0.58f,
                DiceRiskTolerance       = 0.48f,
                AllInThreshold          = 0.82f,
                RaisePotFactorMin       = 0.5f,
                RaisePotFactorMax       = 1.0f,
                MagicUseBaseChance      = 0.44f,
                JokerUseBaseChance      = 0.36f,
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
            },
            AILevel.Senior => new AIProfile
            {
                Aggression              = 0.62f,
                BluffRate               = 0.16f,
                RandomJitter            = 0.1f,
                DiceUseBase             = 0.7f,
                DiceRiskTolerance       = 0.63f,
                AllInThreshold          = 0.74f,
                RaisePotFactorMin       = 0.58f,
                RaisePotFactorMax       = 1.25f,
                MagicUseBaseChance      = 0.52f,
                JokerUseBaseChance      = 0.46f,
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
            },
            AILevel.Boss => new AIProfile
            {
                Aggression              = 0.78f,
                BluffRate               = 0.24f,
                RandomJitter            = 0.06f,
                DiceUseBase             = 0.64f,
                DiceRiskTolerance       = 0.8f,
                AllInThreshold          = 0.68f,
                RaisePotFactorMin       = 0.65f,
                RaisePotFactorMax       = 1.45f,
                MagicUseBaseChance      = 0.56f,
                JokerUseBaseChance      = 0.52f,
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
            },
            _ => new AIProfile
            {
                Aggression              = 0.45f,
                BluffRate               = 0.08f,
                RandomJitter            = 0.17f,
                DiceUseBase             = 0.58f,
                DiceRiskTolerance       = 0.48f,
                AllInThreshold          = 0.82f,
                RaisePotFactorMin       = 0.5f,
                RaisePotFactorMax       = 1.0f,
                MagicUseBaseChance      = 0.44f,
                JokerUseBaseChance      = 0.36f,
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
            }
        };
    }

    private static float ClampOrFallback(float value, float min, float max, float fallback)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            return Mathf.Clamp(fallback, min, max);
        return Mathf.Clamp(value, min, max);
    }

    private static float ClampOrFallback01(float value, float fallback)
    {
        return ClampOrFallback(value, 0f, 1f, fallback);
    }

    private HandEvaluation EvaluateHandEvaluation(Character self)
    {
        var allCards = BuildEvaluationCards(self);
        if (allCards.Count <= 0)
            return new HandEvaluation(0.1f, 0f, 0.1f, 0.14f, 0.2f);

        if (allCards.Count <= 2)
        {
            var pre           = EvaluatePreFlop(allCards);
            var preConfidence = Mathf.Clamp01(0.28f + pre * 0.35f);
            return new HandEvaluation(pre, 0f, pre, 0.12f, preConfidence);
        }

        var madeStrength  = EvaluatePostFlop(allCards);
        var drawPotential = madeStrength >= StrongHandThreshold ? 0f : EvaluateDrawPotential(allCards);
        var publicCards   = BuildPublicCardsSnapshot();
        var profile       = GetProfile(self?.AILevel ?? AILevel.Intermediate);
        GetOpponentReadSnapshot(self?.Enemy, out var enemyAggression, out var enemyFoldTendency);
        var enemyAction = self?.Enemy?.ActionType ?? ActionType.None;
        var estimate = EstimateShowdownEquity(self,
                                              publicCards,
                                              madeStrength + drawPotential,
                                              enemyAggression,
                                              enemyFoldTendency,
                                              enemyAction,
                                              profile);
        var showdownEquity  = estimate.Equity;
        var blendedStrength = BlendStrength(madeStrength, drawPotential, showdownEquity, publicCards.Count);
        var confidence = EvaluateDecisionConfidence(estimate.StdError,
                                                    publicCards.Count,
                                                    drawPotential,
                                                    blendedStrength,
                                                    showdownEquity);
        return new HandEvaluation(blendedStrength, drawPotential, showdownEquity, estimate.StdError, confidence);
    }

    private float EvaluateHandStrength(Character self)
    {
        return EvaluateHandEvaluation(self).Strength;
    }

    private static List<SaveSystemClass.CardInHand> BuildEvaluationCards(Character self)
    {
        var allCards  = new List<SaveSystemClass.CardInHand>();
        var holeCards = BuildHoleCardsSnapshot(self);
        if (holeCards.Count > 0)
            allCards.AddRange(holeCards);

        var publicCards = BuildPublicCardsSnapshot();
        if (publicCards.Count > 0)
            allCards.AddRange(publicCards);

        return allCards;
    }

    private static List<SaveSystemClass.CardInHand> BuildHoleCardsSnapshot(Character self)
    {
        var holeCards = new List<SaveSystemClass.CardInHand>(2);
        if (self?.Attribute?.HandCards != null && self.Attribute.HandCards.Count > 0)
        {
            foreach (var card in self.Attribute.HandCards)
            {
                if (card == null) continue;
                holeCards.Add(new SaveSystemClass.CardInHand
                {
                    Suits  = card.Suit,
                    Number = card.NumberInt
                });
            }
        }
        else if (self != null && DataStream.I != null)
        {
            var fromSave = self.IsPlayer
                               ? DataStream.I.PlayerSaveData?.CardInHand
                               : DataStream.I.NpcSaveData?.CardInHand;
            if (fromSave != null)
                holeCards.AddRange(fromSave);
        }

        return holeCards;
    }

    private static List<SaveSystemClass.CardInHand> BuildPublicCardsSnapshot()
    {
        if (DataStream.I?.CurGameSaveData?.PublicCard == null)
            return new List<SaveSystemClass.CardInHand>();
        return new List<SaveSystemClass.CardInHand>(DataStream.I.CurGameSaveData.PublicCard);
    }

    private static float EvaluatePreFlop(List<SaveSystemClass.CardInHand> cards)
    {
        if (cards == null || cards.Count < 2) return 0.1f;

        var card1    = NormalizeCardRank(cards[0].Number);
        var card2    = NormalizeCardRank(cards[1].Number);
        var suit1    = cards[0].Suits;
        var suit2    = cards[1].Suits;
        var isSuited = suit1 == suit2 && suit1 != Suits.None;

        if (card1 > card2) (card1, card2) = (card2, card1);

        if (card1 == card2)
        {
            if (card1 >= 11) return 0.9f;
            if (card1 >= 8) return 0.75f;
            return 0.6f;
        }

        if (card2 >= 11)
        {
            if (card1 >= 10)
                return isSuited ? 0.8f : 0.7f;
            if (card1 >= 8)
                return isSuited ? 0.7f : 0.6f;
            return isSuited ? 0.6f : 0.5f;
        }

        if (card2 - card1 <= 2 && card1 >= 8)
            return isSuited ? 0.65f : 0.55f;
        if (card2 - card1 <= 3)
            return isSuited ? 0.5f : 0.4f;

        return isSuited ? 0.4f : 0.3f;
    }

    private static float EvaluatePostFlop(List<SaveSystemClass.CardInHand> allCards)
    {
        var bestScore = EvaluateBestEncodedScore(allCards);
        if (bestScore <= 0)
            return 0.2f;

        return MapEncodedScoreToStrength(bestScore);
    }

    private static int EvaluateBestEncodedScore(List<SaveSystemClass.CardInHand> allCards)
    {
        if (allCards == null || allCards.Count < 5)
            return 0;

        var cardCount = allCards.Count;
        var bestScore = int.MinValue;
        for (var a = 0; a <= cardCount - 5; a++)
        for (var b = a + 1; b <= cardCount - 4; b++)
        for (var c = b + 1; c <= cardCount - 3; c++)
        for (var d = c + 1; d <= cardCount - 2; d++)
        for (var e = d + 1; e <= cardCount - 1; e++)
        {
            var score = EvaluateFiveCardScore(allCards[a], allCards[b], allCards[c], allCards[d], allCards[e]);
            if (score > bestScore)
                bestScore = score;
        }

        return bestScore > 0 ? bestScore : 0;
    }

    private static float EvaluateDrawPotential(List<SaveSystemClass.CardInHand> allCards)
    {
        if (allCards == null || allCards.Count < 4)
            return 0f;

        var publicCount = DataStream.I?.CurGameSaveData?.PublicCard?.Count ?? 0;
        if (publicCount >= 5)
            return 0f;

        var flushDraw                        = HasFlushDraw(allCards);
        var straightDraw                     = HasStraightDraw(allCards);
        var bonus                            = 0f;
        if (flushDraw) bonus                 += 0.08f;
        if (straightDraw) bonus              += 0.06f;
        if (flushDraw && straightDraw) bonus += 0.04f;
        return Mathf.Clamp(bonus, 0f, 0.18f);
    }

    private static float BlendStrength(float madeStrength, float drawPotential, float showdownEquity, int publicCount)
    {
        var equityWeight = publicCount switch
        {
            <= 0 => 0.12f,
            1    => 0.18f,
            2    => 0.24f,
            3    => 0.38f,
            4    => 0.5f,
            _    => 0.62f
        };
        var drawLift = drawPotential * (1f - equityWeight) * 0.5f;
        var blended  = Mathf.Lerp(madeStrength, showdownEquity, equityWeight) + drawLift;
        return Mathf.Clamp01(blended);
    }

    private static float EvaluateDecisionConfidence(float equityStdError,
                                                    int   publicCount,
                                                    float drawPotential,
                                                    float blendedStrength,
                                                    float showdownEquity)
    {
        var confidence = 1f - Mathf.Clamp01(equityStdError / 0.15f);
        confidence += publicCount switch
        {
            <= 0 => -0.16f,
            1    => -0.1f,
            2    => -0.05f,
            3    => 0.02f,
            4    => 0.08f,
            _    => 0.15f
        };
        confidence -= Mathf.Clamp01(drawPotential                               / 0.2f) * 0.18f;
        confidence -= Mathf.Clamp01(Mathf.Abs(blendedStrength - showdownEquity) / 0.2f) * 0.08f;
        return Mathf.Clamp01(confidence);
    }

    private ShowdownEstimate EstimateShowdownEquity(Character                        self,
                                                    List<SaveSystemClass.CardInHand> publicCards,
                                                    float                            fallbackStrength,
                                                    float                            enemyAggression,
                                                    float                            enemyFoldTendency,
                                                    ActionType                       enemyAction,
                                                    AIProfile                        profile)
    {
        if (self == null)
            return new ShowdownEstimate(Mathf.Clamp01(fallbackStrength), 0.14f, 0);

        var holeCards = BuildHoleCardsSnapshot(self);
        if (holeCards.Count < 2)
            return new ShowdownEstimate(Mathf.Clamp01(fallbackStrength), 0.14f, 0);

        var board = publicCards ?? new List<SaveSystemClass.CardInHand>();
        if (board.Count < 3)
            return new ShowdownEstimate(Mathf.Clamp01(fallbackStrength), 0.13f, 0);

        var deck = BuildStandardDeck();
        RemoveKnownCards(deck, holeCards);
        RemoveKnownCards(deck, board);

        var needBoardCards = Mathf.Max(0, 5 - board.Count);
        var drawCount      = 2 + needBoardCards;
        if (deck.Count < drawCount)
            return new ShowdownEstimate(Mathf.Clamp01(fallbackStrength), 0.13f, 0);

        var enemyCandidates = BuildEnemyHoleCandidates(deck,
                                                       board,
                                                       enemyAggression,
                                                       enemyFoldTendency,
                                                       enemyAction,
                                                       profile.EnemyRangeTightnessBias,
                                                       out var totalEnemyWeight);
        if (enemyCandidates.Count <= 0 || totalEnemyWeight <= 0.0001f)
            return new ShowdownEstimate(Mathf.Clamp01(fallbackStrength), 0.12f, 0);

        var heroEvalCards  = new List<SaveSystemClass.CardInHand>(7);
        var enemyEvalCards = new List<SaveSystemClass.CardInHand>(7);

        if (needBoardCards == 0)
        {
            heroEvalCards.Add(holeCards[0]);
            heroEvalCards.Add(holeCards[1]);
            for (var i = 0; i < board.Count; i++)
                heroEvalCards.Add(board[i]);

            var heroScore        = EvaluateBestEncodedScore(heroEvalCards);
            var weightedWinScore = 0f;
            var consideredWeight = 0f;

            for (var i = 0; i < enemyCandidates.Count; i++)
            {
                var candidate = enemyCandidates[i];
                enemyEvalCards.Clear();
                enemyEvalCards.Add(deck[candidate.FirstIndex]);
                enemyEvalCards.Add(deck[candidate.SecondIndex]);
                for (var b = 0; b < board.Count; b++)
                    enemyEvalCards.Add(board[b]);

                var enemyScore = EvaluateBestEncodedScore(enemyEvalCards);
                var outcome    = heroScore > enemyScore ? 1f : heroScore == enemyScore ? 0.5f : 0f;
                weightedWinScore += outcome * candidate.Weight;
                consideredWeight += candidate.Weight;
            }

            var riverEquity = consideredWeight > 0.0001f
                                  ? weightedWinScore / consideredWeight
                                  : fallbackStrength;
            return new ShowdownEstimate(Mathf.Clamp01(riverEquity), 0.01f, enemyCandidates.Count);
        }

        var sampleCount      = GetEquitySampleCount(self.AILevel, board.Count, profile.EquitySampleMultiplier);
        var stopError        = GetEquityEarlyStopError(self.AILevel, profile.EquityEarlyStopError);
        var minSamples       = Mathf.Max(24, sampleCount / 2);
        var winScore         = 0f;
        var completedSamples = 0;
        for (var s = 0; s < sampleCount; s++)
        {
            var candidate = PickEnemyHoleCandidate(enemyCandidates, totalEnemyWeight);
            var boardDrawA = needBoardCards > 0
                                 ? DrawDistinctDeckIndex(deck.Count, candidate.FirstIndex, candidate.SecondIndex, -1)
                                 : -1;
            var boardDrawB = needBoardCards > 1
                                 ? DrawDistinctDeckIndex(deck.Count, candidate.FirstIndex, candidate.SecondIndex,
                                                         boardDrawA)
                                 : -1;
            if ((needBoardCards > 0 && boardDrawA < 0) || (needBoardCards > 1 && boardDrawB < 0))
                continue;

            heroEvalCards.Clear();
            enemyEvalCards.Clear();

            heroEvalCards.Add(holeCards[0]);
            heroEvalCards.Add(holeCards[1]);
            enemyEvalCards.Add(deck[candidate.FirstIndex]);
            enemyEvalCards.Add(deck[candidate.SecondIndex]);

            for (var i = 0; i < board.Count; i++)
            {
                heroEvalCards.Add(board[i]);
                enemyEvalCards.Add(board[i]);
            }

            if (needBoardCards >= 1)
            {
                var card = deck[boardDrawA];
                heroEvalCards.Add(card);
                enemyEvalCards.Add(card);
            }

            if (needBoardCards >= 2)
            {
                var card = deck[boardDrawB];
                heroEvalCards.Add(card);
                enemyEvalCards.Add(card);
            }

            var heroScore  = EvaluateBestEncodedScore(heroEvalCards);
            var enemyScore = EvaluateBestEncodedScore(enemyEvalCards);
            if (heroScore > enemyScore)
                winScore += 1f;
            else if (heroScore == enemyScore)
                winScore += 0.5f;
            completedSamples++;

            if (completedSamples < minSamples)
                continue;

            var runningP = winScore / completedSamples;
            var variance = Mathf.Max(0f, runningP * (1f - runningP));
            var stderr   = Mathf.Sqrt(variance    / completedSamples);
            if (stderr <= stopError)
                break;
        }

        var equity   = completedSamples > 0 ? winScore / completedSamples : fallbackStrength;
        var clampedP = Mathf.Clamp01(equity);
        var stdErr = completedSamples > 0
                         ? Mathf.Sqrt(Mathf.Max(0f, clampedP * (1f - clampedP)) / completedSamples)
                         : 0.12f;
        return new ShowdownEstimate(Mathf.Clamp01(equity), stdErr, completedSamples);
    }

    private static int GetEquitySampleCount(AILevel level, int publicCount, float sampleMultiplier)
    {
        var baseCount = level switch
        {
            AILevel.Junior       => 40,
            AILevel.Intermediate => 58,
            AILevel.Senior       => 78,
            AILevel.Boss         => 102,
            _                    => 58
        };
        var scaled = Mathf.Max(18, Mathf.RoundToInt(baseCount * Mathf.Clamp(sampleMultiplier, 0.5f, 2f)));

        // River uses deterministic weighted evaluation; this branch is only a fallback.
        if (publicCount >= 5)
            return Mathf.Max(18, scaled / 3);
        if (publicCount == 4)
            return Mathf.Max(28, Mathf.RoundToInt(scaled * 0.8f));
        return scaled;
    }

    private static float GetEquityEarlyStopError(AILevel level, float tunedValue)
    {
        var fallback = level switch
        {
            AILevel.Junior       => 0.1f,
            AILevel.Intermediate => 0.082f,
            AILevel.Senior       => 0.068f,
            AILevel.Boss         => 0.056f,
            _                    => 0.082f
        };
        return Mathf.Clamp(tunedValue > 0f ? tunedValue : fallback, 0.03f, 0.15f);
    }

    private static List<EnemyHoleCandidate> BuildEnemyHoleCandidates(List<SaveSystemClass.CardInHand> deck,
                                                                     List<SaveSystemClass.CardInHand> board,
                                                                     float enemyAggression,
                                                                     float enemyFoldTendency,
                                                                     ActionType enemyAction,
                                                                     float rangeTightnessBias,
                                                                     out float totalWeight)
    {
        var comboCount = deck.Count * Mathf.Max(0, deck.Count - 1) / 2;
        var candidates = new List<EnemyHoleCandidate>(Mathf.Max(1, comboCount));
        var evalBuffer = new List<SaveSystemClass.CardInHand>(7);
        totalWeight = 0f;

        for (var a = 0; a < deck.Count - 1; a++)
        for (var b = a + 1; b < deck.Count; b++)
        {
            var comboStrength = EstimateComboStrengthForRange(deck[a], deck[b], board, evalBuffer);
            var weight = EvaluateEnemyRangeWeight(comboStrength,
                                                  enemyAggression,
                                                  enemyFoldTendency,
                                                  enemyAction,
                                                  board.Count,
                                                  rangeTightnessBias);
            if (weight <= 0.0001f)
                continue;

            candidates.Add(new EnemyHoleCandidate(a, b, weight));
            totalWeight += weight;
        }

        return candidates;
    }

    private static float EstimateComboStrengthForRange(SaveSystemClass.CardInHand       first,
                                                       SaveSystemClass.CardInHand       second,
                                                       List<SaveSystemClass.CardInHand> board,
                                                       List<SaveSystemClass.CardInHand> evalBuffer)
    {
        if (board == null || board.Count <= 0)
            return EvaluatePreFlop(new List<SaveSystemClass.CardInHand> { first, second });

        evalBuffer.Clear();
        evalBuffer.Add(first);
        evalBuffer.Add(second);
        for (var i = 0; i < board.Count; i++)
            evalBuffer.Add(board[i]);

        if (evalBuffer.Count < 5)
            return EvaluatePreFlop(evalBuffer);

        var madeStrength  = EvaluatePostFlop(evalBuffer);
        var drawPotential = madeStrength >= StrongHandThreshold ? 0f : EvaluateDrawPotential(evalBuffer);
        return Mathf.Clamp01(madeStrength + drawPotential * 0.35f);
    }

    private static float EvaluateEnemyRangeWeight(float      comboStrength,
                                                  float      enemyAggression,
                                                  float      enemyFoldTendency,
                                                  ActionType enemyAction,
                                                  int        publicCount,
                                                  float      rangeTightnessBias)
    {
        var tightness = DefaultEnemyRangeTightness;
        tightness += (enemyFoldTendency      - DefaultEnemyFoldTendency) * 0.9f;
        tightness += (DefaultEnemyAggression - enemyAggression)          * 0.65f;
        tightness += Mathf.Clamp(rangeTightnessBias, -0.35f, 0.35f);
        tightness += enemyAction switch
        {
            ActionType.Check => -0.06f,
            ActionType.Call  => 0.03f,
            ActionType.Raise => 0.09f,
            ActionType.AllIn => 0.16f,
            ActionType.Fold  => 0.22f,
            _                => 0f
        };
        tightness = Mathf.Clamp01(tightness);

        var targetStrength = Mathf.Lerp(0.36f, 0.8f,  tightness);
        var spread         = Mathf.Lerp(0.34f, 0.14f, tightness);
        var delta          = comboStrength - targetStrength;
        var gaussian       = Mathf.Exp(-(delta * delta) / Mathf.Max(0.02f, 2f * spread * spread));
        var baseline       = Mathf.Lerp(0.1f, 0.02f, tightness);

        var bluffBoost = Mathf.Clamp01(enemyAggression - enemyFoldTendency - 0.05f)
                         * Mathf.Clamp01(0.58f         - comboStrength)
                         * 0.5f;
        var trapBoost = Mathf.Clamp01(enemyFoldTendency - 0.48f)
                        * Mathf.Clamp01(comboStrength   - 0.74f)
                        * 0.35f;
        var streetMultiplier = publicCount >= 4 ? 1.06f : 1f;
        var weight           = (gaussian + baseline + bluffBoost + trapBoost) * streetMultiplier;
        return Mathf.Max(0.001f, weight);
    }

    private static EnemyHoleCandidate PickEnemyHoleCandidate(List<EnemyHoleCandidate> candidates, float totalWeight)
    {
        if (candidates == null || candidates.Count == 0)
            return default;

        var roll = Random.value * Mathf.Max(0.0001f, totalWeight);
        for (var i = 0; i < candidates.Count; i++)
        {
            roll -= candidates[i].Weight;
            if (roll <= 0f)
                return candidates[i];
        }

        return candidates[candidates.Count - 1];
    }

    private static int DrawDistinctDeckIndex(int deckCount, int blockedA, int blockedB, int blockedC)
    {
        if (deckCount <= 0)
            return -1;

        for (var i = 0; i < 16; i++)
        {
            var idx = Random.Range(0, deckCount);
            if (idx == blockedA || idx == blockedB || idx == blockedC)
                continue;
            return idx;
        }

        for (var idx = 0; idx < deckCount; idx++)
            if (idx != blockedA && idx != blockedB && idx != blockedC)
                return idx;
        return -1;
    }

    private static List<SaveSystemClass.CardInHand> BuildStandardDeck()
    {
        var deck = new List<SaveSystemClass.CardInHand>(52);
        for (var suit = 0; suit < 4; suit++)
        for (var rank = 2; rank <= 14; rank++)
            deck.Add(new SaveSystemClass.CardInHand
            {
                Suits  = (Suits)suit,
                Number = rank
            });
        return deck;
    }

    private static void RemoveKnownCards(List<SaveSystemClass.CardInHand> deck,
                                         List<SaveSystemClass.CardInHand> knownCards)
    {
        if (deck == null || knownCards == null || knownCards.Count == 0)
            return;

        for (var i = 0; i < knownCards.Count; i++)
        {
            var known     = knownCards[i];
            var knownRank = NormalizeCardRank(known.Number);
            for (var j = deck.Count - 1; j >= 0; j--)
            {
                if (deck[j].Suits                     != known.Suits) continue;
                if (NormalizeCardRank(deck[j].Number) != knownRank) continue;
                deck.RemoveAt(j);
                break;
            }
        }
    }

    private static bool HasFlushDraw(List<SaveSystemClass.CardInHand> cards)
    {
        if (cards == null || cards.Count == 0)
            return false;

        var suitCount = new Dictionary<Suits, int>();
        for (var i = 0; i < cards.Count; i++)
        {
            var suit = cards[i].Suits;
            if (suit == Suits.None) continue;
            if (!suitCount.ContainsKey(suit))
                suitCount[suit] = 0;
            suitCount[suit]++;
            if (suitCount[suit] >= 4)
                return true;
        }

        return false;
    }

    private static bool HasStraightDraw(List<SaveSystemClass.CardInHand> cards)
    {
        if (cards == null || cards.Count < 4)
            return false;

        var ranks = cards.Select(c => NormalizeCardRank(c.Number)).Distinct().OrderBy(v => v).ToList();
        if (ranks.Contains(14))
            ranks.Insert(0, 1);

        for (var i = 0; i <= ranks.Count - 4; i++)
        {
            var min = ranks[i];
            for (var j = i + 3; j < ranks.Count && j <= i + 4; j++)
                if (ranks[j] - min <= 4)
                    return true;
        }

        return false;
    }

    private static int EvaluateFiveCardScore(SaveSystemClass.CardInHand c1,
                                             SaveSystemClass.CardInHand c2,
                                             SaveSystemClass.CardInHand c3,
                                             SaveSystemClass.CardInHand c4,
                                             SaveSystemClass.CardInHand c5)
    {
        var ranks = new[]
        {
            NormalizeCardRank(c1.Number),
            NormalizeCardRank(c2.Number),
            NormalizeCardRank(c3.Number),
            NormalizeCardRank(c4.Number),
            NormalizeCardRank(c5.Number)
        };
        var suits = new[] { c1.Suits, c2.Suits, c3.Suits, c4.Suits, c5.Suits };

        Array.Sort(ranks);
        Array.Reverse(ranks);

        var isFlush    = suits[0] != Suits.None && suits.All(s => s == suits[0]);
        var isStraight = TryGetStraightHigh(ranks, out var straightHigh);

        var groups = ranks.GroupBy(v => v)
                          .Select(g => (Rank: g.Key, Count: g.Count()))
                          .OrderByDescending(g => g.Count)
                          .ThenByDescending(g => g.Rank)
                          .ToList();

        if (isStraight && isFlush)
            return EncodeHandScore(8, straightHigh);

        if (groups[0].Count == 4)
            return EncodeHandScore(7, groups[0].Rank, groups[1].Rank);

        if (groups[0].Count == 3 && groups[1].Count == 2)
            return EncodeHandScore(6, groups[0].Rank, groups[1].Rank);

        if (isFlush)
            return EncodeHandScore(5, ranks);

        if (isStraight)
            return EncodeHandScore(4, straightHigh);

        if (groups[0].Count == 3)
        {
            var kickers = groups.Where(g => g.Count == 1).Select(g => g.Rank).OrderByDescending(v => v).ToArray();
            return EncodeHandScore(3, groups[0].Rank, kickers[0], kickers[1]);
        }

        if (groups[0].Count == 2 && groups[1].Count == 2)
        {
            var highPair = Mathf.Max(groups[0].Rank, groups[1].Rank);
            var lowPair  = Mathf.Min(groups[0].Rank, groups[1].Rank);
            var kicker   = groups.First(g => g.Count == 1).Rank;
            return EncodeHandScore(2, highPair, lowPair, kicker);
        }

        if (groups[0].Count == 2)
        {
            var kickers = groups.Where(g => g.Count == 1).Select(g => g.Rank).OrderByDescending(v => v).ToArray();
            return EncodeHandScore(1, groups[0].Rank, kickers[0], kickers[1], kickers[2]);
        }

        return EncodeHandScore(0, ranks);
    }

    private static bool TryGetStraightHigh(IReadOnlyList<int> ranksDesc, out int high)
    {
        var unique = ranksDesc.Distinct().OrderBy(v => v).ToList();
        if (unique.Count < 5)
        {
            high = 0;
            return false;
        }

        if (unique.Contains(14))
            unique.Insert(0, 1);

        for (var i = unique.Count - 1; i >= 4; i--)
        {
            var run = true;
            for (var j = 0; j < 4; j++)
            {
                var expected = unique[i] - j - 1;
                if (unique[i - j - 1] != expected)
                {
                    run = false;
                    break;
                }
            }

            if (!run) continue;
            high = unique[i] == 1 ? 5 : unique[i];
            return true;
        }

        high = 0;
        return false;
    }

    private static int EncodeHandScore(int category, params int[] ranks)
    {
        var tieCode = 0;
        for (var i = 0; i < RankDigitCount; i++)
        {
            var rank = i < ranks.Length ? ranks[i] : 0;
            tieCode = tieCode * RankBase + Mathf.Clamp(rank, 0, 14);
        }

        return category * RankBasePow5 + tieCode;
    }

    private static float MapEncodedScoreToStrength(int encodedScore)
    {
        var category = Mathf.Clamp(encodedScore / RankBasePow5, 0, CategoryStrengthFloor.Length - 1);
        var tieCode  = encodedScore % RankBasePow5;
        var tieNorm  = tieCode      / (float)(RankBasePow5 - 1);
        return Mathf.Lerp(CategoryStrengthFloor[category], CategoryStrengthCeil[category], tieNorm);
    }

    private static int NormalizeCardRank(int raw)
    {
        if (raw <= 0)
            return 2;
        if (raw == 1)
            return 14;
        return Mathf.Clamp(raw, 2, 14);
    }

    private void RecordBetDecision(Character self, BettingDecisionContext context, ActionType action, int raiseAmount)
    {
        if (self == null)
            return;

        var level = self.AILevel;
        _decisionTelemetryByLevel.TryGetValue(level, out var stats);

        stats.Decisions++;
        stats.SumHandStrength   += Mathf.Clamp01(context.HandStrength);
        stats.SumShowdownEquity += Mathf.Clamp01(context.ShowdownEquity);
        stats.SumPotOdds        += Mathf.Clamp01(context.PotOdds);

        switch (action)
        {
            case ActionType.Check:
                stats.CheckCount++;
                break;
            case ActionType.Call:
                stats.CallCount++;
                break;
            case ActionType.Fold:
                stats.FoldCount++;
                break;
            case ActionType.Raise:
                stats.RaiseCount++;
                if (raiseAmount > 0)
                {
                    stats.RaiseSamples++;
                    stats.SumRaiseAmount += raiseAmount;
                }

                break;
            case ActionType.AllIn:
                stats.AllInCount++;
                break;
        }

        var commitAction = action == ActionType.Call || action == ActionType.Raise || action == ActionType.AllIn;
        if (context.ToCall > 0 && commitAction)
        {
            var edge = context.ShowdownEquity - context.PotOdds;
            if (edge >= 0f)
                stats.EquityEdgePositiveCommitCount++;
            else
                stats.EquityEdgeNegativeCommitCount++;
        }

        _decisionTelemetryByLevel[level] = stats;
        TryLogDecisionSummary(level, stats);
    }

    private void TryLogDecisionSummary(AILevel level, DecisionTelemetry stats)
    {
        if (!EnableDecisionSummaryLog || stats.Decisions <= 0)
            return;

        if (stats.Decisions % DecisionSummaryInterval != 0)
            return;

        var total       = Mathf.Max(1, stats.Decisions);
        var avgRaise    = stats.RaiseSamples > 0 ? stats.SumRaiseAmount / stats.RaiseSamples : 0f;
        var avgHand     = stats.SumHandStrength   / total;
        var avgEq       = stats.SumShowdownEquity / total;
        var avgPotOdds  = stats.SumPotOdds        / total;
        var commitTotal = stats.EquityEdgePositiveCommitCount + stats.EquityEdgeNegativeCommitCount;
        var commitEdgeGoodRate = commitTotal > 0
                                     ? stats.EquityEdgePositiveCommitCount / (float)commitTotal
                                     : 0f;

        Debug.Log(
                  $"[AI-Summary] level={level} n={stats.Decisions} actionRate(check/call/fold/raise/allin)=" +
                  $"{stats.CheckCount / (float)total:F2}/{stats.CallCount / (float)total:F2}/{stats.FoldCount / (float)total:F2}/{stats.RaiseCount / (float)total:F2}/{stats.AllInCount / (float)total:F2} " +
                  $"avg(hand/eq/potOdds)={avgHand:F2}/{avgEq:F2}/{avgPotOdds:F2} avgRaise={avgRaise:F1} commitEdgeGoodRate={commitEdgeGoodRate:F2}");
    }

    private void OnGameFlowEndRound()
    {
        if (!EnableLongTermMemory)
            return;

        EnsureLongTermMemoryBootstrapped();
        var ds    = DataStream.I;
        var enemy = ds?.Player;
        if (enemy == null)
            return;

        if (!_opponentReads.TryGetValue(enemy.GetInstanceID(), out var state) || state.Samples <= 0)
            return;

        var key = ResolveCharacterIdentityKey(enemy);
        if (string.IsNullOrWhiteSpace(key))
            return;

        var totalActions = state.CheckCount + state.CallCount + state.FoldCount + state.RaiseCount + state.AllInCount;
        var aggressiveActions = state.RaiseCount + state.AllInCount;
        var localRaiseRate = SmoothedRate(aggressiveActions, totalActions, 0.22f, 6f);
        var localCallRate = SmoothedRate(state.CallCount, totalActions, 0.26f, 6f);
        var localCommitRate = SmoothedRate(state.CommitCount, totalActions, 0.42f, 8f);
        var localAggroCommitRate = SmoothedRate(state.AggressiveCommitCount, state.CommitCount, 0.45f, 5f);

        OpponentLongTermMemoryByKey.TryGetValue(key, out var memory);
        var hadHistory          = memory.Rounds > 0;
        var blend               = hadHistory ? 0.18f : 1f;
        var baseAggression      = hadHistory ? memory.Aggression : DefaultEnemyAggression;
        var baseFold            = hadHistory ? memory.FoldTendency : DefaultEnemyFoldTendency;
        var baseRaiseRate       = hadHistory ? memory.RaiseRate : 0.22f;
        var baseCallRate        = hadHistory ? memory.CallRate : 0.26f;
        var baseCommitRate      = hadHistory ? memory.VoluntaryCommitRate : 0.42f;
        var baseAggroCommitRate = hadHistory ? memory.AggroCommitRate : 0.45f;

        memory.Aggression          = Mathf.Lerp(baseAggression,      state.Aggression,     blend);
        memory.FoldTendency        = Mathf.Lerp(baseFold,            state.FoldTendency,   blend);
        memory.RaiseRate           = Mathf.Lerp(baseRaiseRate,       localRaiseRate,       blend);
        memory.CallRate            = Mathf.Lerp(baseCallRate,        localCallRate,        blend);
        memory.VoluntaryCommitRate = Mathf.Lerp(baseCommitRate,      localCommitRate,      blend);
        memory.AggroCommitRate     = Mathf.Lerp(baseAggroCommitRate, localAggroCommitRate, blend);
        memory.Rounds              = Mathf.Min(5000, memory.Rounds + 1);
        if ((ds?.WorldProgress?.LastRoundIndex ?? 0) <= 1)
            memory.Matches = Mathf.Min(1000, memory.Matches + 1);
        OpponentLongTermMemoryByKey[key] = memory;
        UpsertLongTermMemoryToMetaProgress(key, memory);

        if (EnableDecisionLog && memory.Rounds % 6 == 0)
            Debug.Log(
                      $"[AI-Memory] key={key} rounds={memory.Rounds} matches={memory.Matches} agg={memory.Aggression:F2} fold={memory.FoldTendency:F2} raise={memory.RaiseRate:F2} call={memory.CallRate:F2} commit={memory.VoluntaryCommitRate:F2} aggroCommit={memory.AggroCommitRate:F2}");
    }

    private static string ResolveCharacterIdentityKey(Character character)
    {
        var cid = character?.Attribute?.SelfSaveData?.CID;
        if (!string.IsNullOrWhiteSpace(cid))
            return cid.Trim();

        cid = character?.Data?.f_CID;
        if (!string.IsNullOrWhiteSpace(cid))
            return cid.Trim();

        var name = character?.CharacterName;
        return string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim();
    }

    private void EnsureLongTermMemoryBootstrapped()
    {
        if (_longTermMemoryBootstrapped)
            return;
        if (!EnableLongTermMemory)
        {
            _longTermMemoryBootstrapped = true;
            return;
        }

        var meta = DataStream.I?.MetaProgress;
        if (meta == null)
            return;

        meta.EnsureValid();
        OpponentLongTermMemoryByKey.Clear();
        var list = meta.OpponentMemoryStats;
        if (list != null)
            for (var i = 0; i < list.Count; i++)
            {
                var item = list[i];
                if (item == null || string.IsNullOrWhiteSpace(item.OpponentKey))
                    continue;

                var key = item.OpponentKey.Trim();
                OpponentLongTermMemoryByKey[key] = new OpponentLongTermMemory
                {
                    Aggression          = Mathf.Clamp01(item.Aggression),
                    FoldTendency        = Mathf.Clamp01(item.FoldTendency),
                    RaiseRate           = Mathf.Clamp01(item.RaiseRate),
                    CallRate            = Mathf.Clamp01(item.CallRate),
                    VoluntaryCommitRate = Mathf.Clamp01(item.VoluntaryCommitRate),
                    AggroCommitRate     = Mathf.Clamp01(item.AggroCommitRate),
                    Rounds              = Mathf.Max(0, item.Rounds),
                    Matches             = Mathf.Max(0, item.Matches)
                };
            }

        _longTermMemoryBootstrapped = true;
    }

    private static void UpsertLongTermMemoryToMetaProgress(string key, OpponentLongTermMemory memory)
    {
        if (string.IsNullOrWhiteSpace(key))
            return;

        var meta = DataStream.I?.MetaProgress;
        if (meta == null)
            return;

        meta.OpponentMemoryStats ??= new List<SaveSystemClass.MetaProgressSaveData.OpponentMemoryStat>();
        var list    = meta.OpponentMemoryStats;
        var safeKey = key.Trim();
        var existing = list.FirstOrDefault(item =>
                                               item != null &&
                                               string.Equals(item.OpponentKey,
                                                             safeKey,
                                                             StringComparison.OrdinalIgnoreCase));
        if (existing == null)
        {
            existing = new SaveSystemClass.MetaProgressSaveData.OpponentMemoryStat
            {
                OpponentKey = safeKey
            };
            list.Add(existing);
        }

        existing.Aggression          = Mathf.Clamp01(memory.Aggression);
        existing.FoldTendency        = Mathf.Clamp01(memory.FoldTendency);
        existing.RaiseRate           = Mathf.Clamp01(memory.RaiseRate);
        existing.CallRate            = Mathf.Clamp01(memory.CallRate);
        existing.VoluntaryCommitRate = Mathf.Clamp01(memory.VoluntaryCommitRate);
        existing.AggroCommitRate     = Mathf.Clamp01(memory.AggroCommitRate);
        existing.Rounds              = Mathf.Max(0, memory.Rounds);
        existing.Matches             = Mathf.Max(0, memory.Matches);
        SaveSystemSever.I?.MarkDirty();
    }

    private void SetAction(Character self, int call, int raise, ActionType action)
    {
        switch (action)
        {
            case ActionType.Check:
                GlobalEventCenter.BettingSystemCheck.Invoke(self);
                break;
            case ActionType.Call:
                self.WantToBet = call;
                GlobalEventCenter.BettingSystemCall.Invoke(self);
                break;
            case ActionType.Raise:
                self.WantToBet = raise;
                GlobalEventCenter.BettingSystemRaise.Invoke(self);
                break;
            case ActionType.Fold:
                GlobalEventCenter.BettingSystemFold.Invoke(self);
                break;
            case ActionType.AllIn:
                GlobalEventCenter.BettingSystemAllIn.Invoke(self);
                break;
            case ActionType.None:
            default:
                Debug.LogError("AI produced an invalid betting action.");
                break;
        }
    }

    protected override void EventListener()
    {
        GlobalEventCenter.AIBet.RemoveListener(AIBet);
        GlobalEventCenter.AIBet.AddListener(AIBet);
        GlobalEventCenter.AIUseDice.RemoveListener(AIUseDice);
        GlobalEventCenter.AIUseDice.AddListener(AIUseDice);
        GlobalEventCenter.GameFlowEndRound.RemoveListener(OnGameFlowEndRound);
        GlobalEventCenter.GameFlowEndRound.AddListener(OnGameFlowEndRound);
    }

    private readonly struct HandEvaluation
    {
        public HandEvaluation(float strength,
                              float drawPotential,
                              float showdownEquity,
                              float equityUncertainty,
                              float confidence)
        {
            Strength          = strength;
            DrawPotential     = drawPotential;
            ShowdownEquity    = showdownEquity;
            EquityUncertainty = equityUncertainty;
            Confidence        = confidence;
        }

        public float Strength          { get; }
        public float DrawPotential     { get; }
        public float ShowdownEquity    { get; }
        public float EquityUncertainty { get; }
        public float Confidence        { get; }
    }

    private struct OpponentReadState
    {
        public float         Aggression;
        public float         FoldTendency;
        public float         Volatility;
        public float         LastAggressionSignal;
        public float         AggressionDeltaEma;
        public int           Samples;
        public int           CheckCount;
        public int           CallCount;
        public int           FoldCount;
        public int           RaiseCount;
        public int           AllInCount;
        public int           CommitCount;
        public int           AggressiveCommitCount;
        public ActionType    LastObservedAction;
        public int           LastObservedRoundContribution;
        public int           LastObservedPot;
        public OpponentStyle LastStyle;
        public float         LastStyleConfidence;
        public float         StyleStability;
    }

    private struct OpponentLongTermMemory
    {
        public float Aggression;
        public float FoldTendency;
        public float RaiseRate;
        public float CallRate;
        public float VoluntaryCommitRate;
        public float AggroCommitRate;
        public int   Rounds;
        public int   Matches;
    }

    private enum RaiseSizingBucket
    {
        Probe,
        Pressure,
        Value,
        Polarized
    }

    private enum StreetPhase
    {
        Preflop,
        Flop,
        Turn,
        River
    }

    private enum MatchPhase
    {
        Opening,
        Midgame,
        Endgame
    }

    private enum BossStage
    {
        None,
        Opening,
        Midfight,
        Finisher
    }

    private enum BossLinePackage
    {
        None,
        OpeningTrap,
        MidfightPressure,
        FinisherKill
    }

    private enum DestinyMemoryModel
    {
        Default,
        MadSpike,
        CheatExploit,
        DebtSurvival,
        FateBalanced
    }

    private readonly struct DestinyMemoryWeights
    {
        public DestinyMemoryWeights(DestinyMemoryModel model,
                                    float              blendScale,
                                    float              aggressionWeight,
                                    float              foldWeight,
                                    float              raiseWeight,
                                    float              callWeight,
                                    float              commitWeight,
                                    float              aggroCommitWeight)
        {
            Model             = model;
            BlendScale        = blendScale;
            AggressionWeight  = aggressionWeight;
            FoldWeight        = foldWeight;
            RaiseWeight       = raiseWeight;
            CallWeight        = callWeight;
            CommitWeight      = commitWeight;
            AggroCommitWeight = aggroCommitWeight;
        }

        public DestinyMemoryModel Model             { get; }
        public float              BlendScale        { get; }
        public float              AggressionWeight  { get; }
        public float              FoldWeight        { get; }
        public float              RaiseWeight       { get; }
        public float              CallWeight        { get; }
        public float              CommitWeight      { get; }
        public float              AggroCommitWeight { get; }
    }

    private readonly struct DifficultyDecisionLayer
    {
        public DifficultyDecisionLayer(float baseScoreScale,
                                       float exploitLineBiasScale,
                                       float phaseReadBiasScale,
                                       float bossBiasScale,
                                       float randomnessScale,
                                       float checkOffset,
                                       float callOffset,
                                       float foldOffset,
                                       float raiseOffset,
                                       float allInOffset,
                                       float pressureFoldBonus)
        {
            BaseScoreScale       = baseScoreScale;
            ExploitLineBiasScale = exploitLineBiasScale;
            PhaseReadBiasScale   = phaseReadBiasScale;
            BossBiasScale        = bossBiasScale;
            RandomnessScale      = randomnessScale;
            CheckOffset          = checkOffset;
            CallOffset           = callOffset;
            FoldOffset           = foldOffset;
            RaiseOffset          = raiseOffset;
            AllInOffset          = allInOffset;
            PressureFoldBonus    = pressureFoldBonus;
        }

        public float BaseScoreScale       { get; }
        public float ExploitLineBiasScale { get; }
        public float PhaseReadBiasScale   { get; }
        public float BossBiasScale        { get; }
        public float RandomnessScale      { get; }
        public float CheckOffset          { get; }
        public float CallOffset           { get; }
        public float FoldOffset           { get; }
        public float RaiseOffset          { get; }
        public float AllInOffset          { get; }
        public float PressureFoldBonus    { get; }
    }

    private enum ExploitMode
    {
        Balanced,
        PunishOverFold,
        PunishOverCall,
        BluffCatchAggro,
        TightValueVsNit
    }

    private enum LineIntent
    {
        Neutral,
        BluffPressure,
        ThinValue,
        TrapControl,
        HeroCallDown
    }

    private enum OpponentStyle
    {
        Unknown,
        Balanced,
        Nit,
        CallingStation,
        Lag,
        Maniac
    }

    private readonly struct ShowdownEstimate
    {
        public ShowdownEstimate(float equity, float stdError, int samplesUsed)
        {
            Equity      = equity;
            StdError    = stdError;
            SamplesUsed = samplesUsed;
        }

        public float Equity      { get; }
        public float StdError    { get; }
        public int   SamplesUsed { get; }
    }

    private readonly struct EnemyHoleCandidate
    {
        public EnemyHoleCandidate(int firstIndex, int secondIndex, float weight)
        {
            FirstIndex  = firstIndex;
            SecondIndex = secondIndex;
            Weight      = weight;
        }

        public int   FirstIndex  { get; }
        public int   SecondIndex { get; }
        public float Weight      { get; }
    }

    private struct DecisionTelemetry
    {
        public int   Decisions;
        public int   CheckCount;
        public int   CallCount;
        public int   FoldCount;
        public int   RaiseCount;
        public int   AllInCount;
        public int   EquityEdgePositiveCommitCount;
        public int   EquityEdgeNegativeCommitCount;
        public int   RaiseSamples;
        public float SumRaiseAmount;
        public float SumHandStrength;
        public float SumShowdownEquity;
        public float SumPotOdds;
    }

    private struct AIProfile
    {
        public float Aggression;
        public float BluffRate;
        public float RandomJitter;
        public float DiceUseBase;
        public float DiceRiskTolerance;
        public float AllInThreshold;
        public float RaisePotFactorMin;
        public float RaisePotFactorMax;
        public float MagicUseBaseChance;
        public float JokerUseBaseChance;
        public float EquitySampleMultiplier;
        public float EquityEarlyStopError;
        public float EnemyRangeTightnessBias;
        public float RaiseProbeScale;
        public float RaisePressureScale;
        public float RaiseValueScale;
        public float RaisePolarizedScale;
        public float LineBluffRate;
        public float LineTrapRate;
        public float LineThinValueRate;
        public float LineHeroCallRate;
    }

    private struct BettingDecisionContext
    {
        public Character          Self;
        public Character          Enemy;
        public float              HandStrength;
        public string             EnemyIdentityKey;
        public int                MatchRoundIndex;
        public int                ToCall;
        public int                MinRaise;
        public int                Pot;
        public int                PublicCount;
        public StreetPhase        Street;
        public MatchPhase         Phase;
        public BossStage          BossStage;
        public float              BossStagePressure;
        public float              PotOdds;
        public float              Spr;
        public float              ChipPressure;
        public float              DrawPotential;
        public float              ShowdownEquity;
        public float              EquityUncertainty;
        public float              DecisionConfidence;
        public float              BoardWetness;
        public float              TrapPotential;
        public float              PotControlPreference;
        public float              EnemyAggression;
        public float              EnemyFoldTendency;
        public float              EnemyRaiseRate;
        public float              EnemyCallRate;
        public float              EnemyVoluntaryCommitRate;
        public float              EnemyAggroCommitRate;
        public float              EnemyReadConfidence;
        public float              EnemyVolatility;
        public float              EnemyActionPressure;
        public OpponentStyle      EnemyStyle;
        public float              EnemyStyleConfidence;
        public float              LongTermReadWeight;
        public float              DestinyMemoryWeight;
        public DestinyMemoryModel DestinyMemoryModel;
        public float              EnemyRangeTightness;
        public bool               OnlyCall;
        public bool               EnemyAllIn;
        public bool               EnemyFolded;
        public List<ActionType>   LegalActions;
    }
}
