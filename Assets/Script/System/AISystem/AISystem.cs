using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class AISystem : BaseSystem
{
    private const float         InvalidScore        = -999f;
    private const float         WeakHandThreshold   = 0.45f;
    private const float         StrongHandThreshold = 0.75f;
    private       GameOperation _gameOperation;
    private       bool          EnableDecisionLog => _gameOperation != null && _gameOperation.EnableAIDecisionLog;

    public void Init(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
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
        if (!TryBuildBettingContext(self, out var context))
            return;

        if (context.EnemyFolded)
        {
            SetAction(self, context.ToCall, 0, context.ToCall > 0 ? ActionType.Call : ActionType.Check);
            return;
        }

        var profile = GetProfile(self.AILevel);
        profile = ApplyWorldBehaviorModifiers(profile, self, true, context);

        // Encourage cross-system chaining: betting AI may use both joker and magic in one betting window.
        var usedJoker = TryUseJokerCard(self, context, profile);
        var usedMagic = TryUseMagicCard(self, context, profile);
        if (EnableDecisionLog && (usedJoker || usedMagic))
            Debug.Log(
                      $"[AI-Linkage] {self.CharacterName}/{self.AILevel} pre-bet used: joker={(usedJoker ? "Y" : "N")}, magic={(usedMagic ? "Y" : "N")}");

        if (!TryBuildBettingContext(self, out context))
            return;

        var action = ChooseBettingAction(context, profile, out var raiseAmount);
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
                      $"[AI-Bet] {self.CharacterName}/{self.AILevel} hand={context.HandStrength:F2} toCall={context.ToCall} pot={context.Pot} spr={context.Spr:F2} legal=[{string.Join(",", context.LegalActions)}] action={action} raise={raiseAmount}");

        SetAction(self, context.ToCall, raiseAmount, action);
    }

    private bool TryBuildBettingContext(Character self, out BettingDecisionContext context)
    {
        context = new BettingDecisionContext
        {
            LegalActions = new List<ActionType>()
        };

        if (self == null || self.Attribute == null || self.Enemy == null || self.Enemy.Attribute == null)
            return false;

        context.Self         = self;
        context.Enemy        = self.Enemy;
        context.HandStrength = EvaluateHandStrength(self);
        context.ToCall       = Mathf.Max(0, context.Enemy.CurrentBet - self.CurrentBet);
        context.MinRaise     = Mathf.Max(1, DataStream.I?.CurGameSaveData?.MinRaise ?? 1);
        context.Pot          = Mathf.Max(0, DataStream.I?.CurGameSaveData?.MainPot  ?? 0);
        context.PublicCount  = DataStream.I?.CurGameSaveData?.PublicCard?.Count ?? 0;
        context.PotOdds = context.ToCall > 0
                              ? context.ToCall / (float)Mathf.Max(1, context.Pot + context.ToCall)
                              : 0f;
        var effectiveStack = Mathf.Min(self.Chips, context.Enemy.Chips);
        context.Spr = context.Pot > 0 ? effectiveStack / (float)context.Pot : 4f;
        context.ChipPressure = context.ToCall > 0
                                   ? Mathf.Clamp01(context.ToCall / (float)Mathf.Max(1, self.Chips))
                                   : 0f;
        context.OnlyCall     = self.Attribute.OnlyCall;
        context.EnemyAllIn   = context.Enemy.ActionType == ActionType.AllIn;
        context.EnemyFolded  = context.Enemy.ActionType == ActionType.Fold;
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

    private ActionType ChooseBettingAction(BettingDecisionContext context, AIProfile profile, out int raiseAmount)
    {
        raiseAmount = 0;
        if (context.LegalActions == null || context.LegalActions.Count == 0)
            return ActionType.None;

        var scoreMap = new Dictionary<ActionType, float>();
        foreach (var action in context.LegalActions)
        {
            var score = ScoreAction(action, context, profile);
            score            += Random.Range(-profile.RandomJitter, profile.RandomJitter);
            scoreMap[action] =  score;
        }

        var ordered = scoreMap.OrderByDescending(pair => pair.Value).ToList();
        var chosen  = ordered[0].Key;

        if (ordered.Count > 1)
        {
            var scoreGap     = ordered[0].Value - ordered[1].Value;
            var switchChance = Mathf.Clamp01(profile.RandomJitter * 1.3f - scoreGap * 0.85f);
            if (switchChance > 0f && Random.value < switchChance)
                chosen = ordered[1].Key;
        }

        if (chosen == ActionType.Raise)
        {
            raiseAmount = CalculateRaiseAmount(context, profile);
            if (raiseAmount <= 0)
                chosen = context.ToCall > 0 && context.LegalActions.Contains(ActionType.Call)
                             ? ActionType.Call
                             : ActionType.Check;
        }

        if (chosen == ActionType.AllIn && context.OnlyCall && context.Self.Chips > context.ToCall)
            chosen = context.ToCall > 0 ? ActionType.Call : ActionType.Check;

        return chosen;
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

        var score = 0.48f;
        score += (1f - context.HandStrength) * 0.25f;
        score += (1f - profile.Aggression)   * 0.12f;
        score += context.PublicCount >= 4 ? 0.06f : 0f;
        return score;
    }

    private static float ScoreCall(BettingDecisionContext context, AIProfile profile)
    {
        if (context.ToCall <= 0) return InvalidScore;

        var score = 0.28f;
        score += context.HandStrength      * 0.95f;
        score -= context.PotOdds           * 0.45f;
        score -= context.ChipPressure      * 0.22f;
        score += (1f - profile.Aggression) * 0.06f;
        if (context.EnemyAllIn) score += context.HandStrength * 0.12f;
        if (context.Spr < 1.2f) score += 0.05f;
        return score;
    }

    private static float ScoreFold(BettingDecisionContext context, AIProfile profile)
    {
        if (context.ToCall <= 0) return InvalidScore;

        var danger = context.PotOdds + context.ChipPressure * 0.8f;
        var score  = 0.32f           + danger;
        score -= context.HandStrength * 1.15f;
        score -= profile.Aggression   * 0.18f;
        if (context.HandStrength < 0.22f) score += 0.18f;
        return score;
    }

    private static float ScoreRaise(BettingDecisionContext context, AIProfile profile)
    {
        if (context.OnlyCall) return InvalidScore;

        var score = 0.34f;
        score += context.HandStrength * 1.1f;
        score += profile.Aggression   * 0.4f;
        score -= context.ChipPressure * 0.34f;
        score -= context.PotOdds      * 0.16f;

        var bluffWindow = Mathf.Clamp01((0.55f - context.HandStrength) / 0.55f);
        score += profile.BluffRate * bluffWindow * (context.ToCall == 0 ? 0.55f : 0.25f);

        if (context.Spr         > 2.0f) score += 0.08f;
        if (context.Spr         < 1.0f) score -= 0.1f;
        if (context.PublicCount >= 4) score   += 0.04f;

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

        var score = 0.2f;
        score += (context.HandStrength - profile.AllInThreshold) * 2.4f;
        score += emergency                                       * 0.58f;
        score += profile.Aggression                              * 0.25f;

        if (context.HandStrength < profile.AllInThreshold - 0.2f)
            score -= 0.4f;
        if (context.ToCall == 0 && context.HandStrength < 0.78f)
            score -= 0.24f;

        return score;
    }

    private static int CalculateRaiseAmount(BettingDecisionContext context, AIProfile profile)
    {
        var maxRaiseByStack = context.Self.Chips - context.ToCall;
        if (maxRaiseByStack < context.MinRaise)
            return 0;

        var handWeight   = Mathf.Clamp01((context.HandStrength - WeakHandThreshold) / (1f - WeakHandThreshold));
        var streetWeight = Mathf.Clamp01(context.PublicCount                        / 5f);
        var potFactor    = Mathf.Lerp(profile.RaisePotFactorMin, profile.RaisePotFactorMax, handWeight);
        potFactor += streetWeight * 0.12f * profile.Aggression;

        if (context.Self.Chips < context.Enemy.Chips)
            potFactor += 0.08f;
        if (context.Spr < 1f)
            potFactor -= 0.12f;

        var baseline = Mathf.Max(context.MinRaise,
                                 Mathf.RoundToInt((context.Pot + context.ToCall) * Mathf.Max(0.25f, potFactor)));
        var bigBlind = Mathf.Max(1, DataStream.I?.CurGameSaveData?.BigBlind ?? 1);
        var step     = Mathf.Max(1, bigBlind / 2);
        baseline = Mathf.CeilToInt(baseline / (float)step) * step;

        return Mathf.Clamp(baseline, context.MinRaise, maxRaiseByStack);
    }

    private bool TryUseJokerCard(Character self, BettingDecisionContext context, AIProfile profile)
    {
        if (self?.Attribute == null || !self.Attribute.CanUseAnyJoker())
            return false;

        var archetype    = GetArchetype(self);
        var weakNeed     = Mathf.Clamp01((0.58f - context.HandStrength) / 0.58f);
        var pressureNeed = Mathf.Clamp01(context.ChipPressure + context.PotOdds * 0.6f);
        var lateStreet   = context.PublicCount >= 4 ? 0.1f : context.PublicCount >= 3 ? 0.05f : 0f;
        var hasAnyTag = self.Attribute.HasLinkageTag(LinkageTagType.Insight)  ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Pressure) ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Chaos)    ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Guard);

        var useChance = profile.JokerUseBaseChance + weakNeed * 0.45f + pressureNeed * 0.32f + lateStreet;
        useChance += (1f                           - context.HandStrength) * 0.1f;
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

        var archetype  = GetArchetype(self);
        var weakNeed   = Mathf.Clamp01((0.62f - context.HandStrength) / 0.62f);
        var callStress = Mathf.Clamp01(context.ToCall                 / (float)Mathf.Max(1, self.Chips));
        var lateStreet = context.PublicCount >= 3 ? 0.06f : 0f;
        var hasAnyTag = self.Attribute.HasLinkageTag(LinkageTagType.Insight)  ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Pressure) ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Chaos)    ||
                        self.Attribute.HasLinkageTag(LinkageTagType.Guard);

        var useChance = profile.MagicUseBaseChance + weakNeed * 0.55f + callStress * 0.3f + lateStreet;
        useChance += (1f                           - context.HandStrength) * 0.08f;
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
        var handStrength = EvaluateHandStrength(character);

        if (!ShouldUseDice(character, handStrength, profile))
        {
            Debug.Log($"{character.CharacterName} AI({character.AILevel}) keeps dice this turn.");
            GlobalEventCenter.TurnActionCompleted.Invoke(character.Attribute);
            return;
        }

        var dice = SelectBestDice(character, handStrength, profile);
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

    private static bool ShouldUseDice(Character self, float handStrength, AIProfile profile)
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

        useScore = Mathf.Clamp01(useScore);
        return Random.value < useScore;
    }

    private static DiceAttribute SelectBestDice(Character self, float handStrength, AIProfile profile)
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
            JokerUseBaseChance = ClampOrFallback01(tuning.JokerUseBaseChance, fallback.JokerUseBaseChance)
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

        adjusted.Aggression         = Mathf.Clamp01(adjusted.Aggression);
        adjusted.BluffRate          = Mathf.Clamp01(adjusted.BluffRate);
        adjusted.RandomJitter       = Mathf.Clamp(adjusted.RandomJitter, 0f, 0.5f);
        adjusted.DiceUseBase        = Mathf.Clamp01(adjusted.DiceUseBase);
        adjusted.DiceRiskTolerance  = Mathf.Clamp01(adjusted.DiceRiskTolerance);
        adjusted.AllInThreshold     = Mathf.Clamp01(adjusted.AllInThreshold);
        adjusted.RaisePotFactorMin  = Mathf.Clamp(adjusted.RaisePotFactorMin, 0.1f, 2f);
        adjusted.RaisePotFactorMax  = Mathf.Clamp(adjusted.RaisePotFactorMax, 0.1f, 2.5f);
        adjusted.MagicUseBaseChance = Mathf.Clamp01(adjusted.MagicUseBaseChance);
        adjusted.JokerUseBaseChance = Mathf.Clamp01(adjusted.JokerUseBaseChance);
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
        return profile;
    }

    private static AIProfile ApplyDestinyBehaviorModifiers(AIProfile profile, string destinyTag, bool hasContext,
                                                           BettingDecisionContext context)
    {
        if (ContainsAnyDestinyKeyword(destinyTag, "疯子", "mad"))
        {
            profile.Aggression        += 0.05f;
            profile.BluffRate         += 0.08f;
            profile.RandomJitter      += 0.12f;
            profile.DiceRiskTolerance += 0.14f;
            profile.AllInThreshold    -= 0.06f;
        }
        else if (ContainsAnyDestinyKeyword(destinyTag, "老千", "cheat"))
        {
            profile.Aggression         += 0.04f;
            profile.BluffRate          += 0.16f;
            profile.RandomJitter       -= 0.05f;
            profile.RaisePotFactorMin  += 0.06f;
            profile.RaisePotFactorMax  += 0.08f;
            profile.MagicUseBaseChance += 0.1f;
            profile.JokerUseBaseChance += 0.08f;
        }
        else if (ContainsAnyDestinyKeyword(destinyTag, "借债", "debt"))
        {
            profile.Aggression         += 0.06f;
            profile.BluffRate          += 0.04f;
            profile.DiceUseBase        += 0.08f;
            profile.DiceRiskTolerance  += 0.09f;
            profile.AllInThreshold     -= 0.09f;
            profile.MagicUseBaseChance += 0.06f;
            profile.JokerUseBaseChance += 0.06f;

            if (hasContext && context.ChipPressure >= 0.3f)
            {
                profile.Aggression     += 0.05f;
                profile.AllInThreshold -= 0.05f;
            }
        }
        else if (ContainsAnyDestinyKeyword(destinyTag, "宿命", "fate"))
        {
            profile.RandomJitter       -= 0.08f;
            profile.DiceUseBase        += 0.1f;
            profile.DiceRiskTolerance  += 0.05f;
            profile.MagicUseBaseChance += 0.07f;
            profile.JokerUseBaseChance += 0.04f;
            profile.RaisePotFactorMin  += 0.05f;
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
            },
            AILevel.Intermediate => new AIProfile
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
            },
            AILevel.Senior => new AIProfile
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
            },
            AILevel.Boss => new AIProfile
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
            },
            _ => new AIProfile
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

    private float EvaluateHandStrength(Character self)
    {
        var allCards = BuildEvaluationCards(self);
        if (allCards.Count <= 0) return 0.1f;

        return allCards.Count <= 2
                   ? EvaluatePreFlop(allCards)
                   : EvaluatePostFlop(allCards);
    }

    private static List<SaveSystemClass.CardInHand> BuildEvaluationCards(Character self)
    {
        var allCards = new List<SaveSystemClass.CardInHand>();
        if (self?.Attribute?.HandCards != null && self.Attribute.HandCards.Count > 0)
        {
            foreach (var card in self.Attribute.HandCards)
            {
                if (card == null) continue;
                allCards.Add(new SaveSystemClass.CardInHand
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
                allCards.AddRange(fromSave);
        }

        if (DataStream.I?.CurGameSaveData?.PublicCard != null)
            allCards.AddRange(DataStream.I.CurGameSaveData.PublicCard);

        return allCards;
    }

    private static float EvaluatePreFlop(List<SaveSystemClass.CardInHand> cards)
    {
        if (cards == null || cards.Count < 2) return 0.1f;

        var card1    = cards[0].Number;
        var card2    = cards[1].Number;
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
        if (allCards == null || allCards.Count == 0) return 0.1f;

        var hasPair         = false;
        var hasTrips        = false;
        var hasStraightDraw = false;
        var hasFlushDraw    = false;

        var valueCount = new Dictionary<int, int>();
        foreach (var card in allCards)
        {
            if (!valueCount.ContainsKey(card.Number))
                valueCount[card.Number] = 0;
            valueCount[card.Number]++;
        }

        var pairCount = 0;
        foreach (var count in valueCount.Values)
        {
            if (count == 2) pairCount++;
            if (count == 3) hasTrips = true;
            if (count == 4) return 0.95f;
        }

        hasPair = pairCount > 0;

        var suitCount = new Dictionary<Suits, int>();
        foreach (var card in allCards)
        {
            if (card.Suits == Suits.None) continue;
            if (!suitCount.ContainsKey(card.Suits))
                suitCount[card.Suits] = 0;
            suitCount[card.Suits]++;
        }

        foreach (var count in suitCount.Values)
        {
            if (count >= 5) return 0.9f;
            if (count == 4) hasFlushDraw = true;
        }

        var sortedValues = allCards.Select(c => c.Number).Distinct().OrderBy(v => v).ToList();

        for (var i = 0; i <= sortedValues.Count - 5; i++)
            if (sortedValues[i + 4] - sortedValues[i] == 4)
                return 0.85f;

        for (var i = 0; i <= sortedValues.Count - 4; i++)
            if (sortedValues[i + 3] - sortedValues[i] == 3)
            {
                hasStraightDraw = true;
                break;
            }

        if (hasTrips && hasPair) return 0.88f;
        if (hasTrips) return 0.8f;
        if (pairCount >= 2) return 0.75f;
        if (hasPair) return 0.6f;

        if (hasFlushDraw && hasStraightDraw) return 0.7f;
        if (hasFlushDraw) return 0.65f;
        if (hasStraightDraw) return 0.6f;

        if (sortedValues.Count == 0) return 0.3f;
        if (sortedValues.Max() >= 13) return 0.45f;
        if (sortedValues.Max() >= 10) return 0.4f;
        return 0.3f;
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
    }

    private struct BettingDecisionContext
    {
        public Character        Self;
        public Character        Enemy;
        public float            HandStrength;
        public int              ToCall;
        public int              MinRaise;
        public int              Pot;
        public int              PublicCount;
        public float            PotOdds;
        public float            Spr;
        public float            ChipPressure;
        public bool             OnlyCall;
        public bool             EnemyAllIn;
        public bool             EnemyFolded;
        public List<ActionType> LegalActions;
    }
}
