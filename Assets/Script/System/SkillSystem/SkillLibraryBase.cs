using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public abstract partial class SkillLibrary
{
    private static readonly Dictionary<string, Type> SkillTypeCache = new();

    public static Skill GenSKillByCellName(string cellName)
    {
        var skillCellData = DBTool.GetSkillData(cellName);
        if (skillCellData == null)
            return null;

        return GenSKillByCellName(skillCellData);
    }

    public static Skill GenSKillByCellName(SkillData skillData)
    {
        if (skillData == null)
            return null;

        var skillClass = GetSkillClassTypeByName(skillData.f_SkillName);
        if (skillClass != null)
            try
            {
                var skill = Activator.CreateInstance(skillClass) as Skill;
                return skill;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to instantiate skill: {skillData.f_SkillName}. Error: {e.Message}");
            }

        return null;
    }

    public static bool HasSkillImplementation(SkillData skillData)
    {
        if (skillData                                                == null) return false;
        return GetSkillClassTypeByName(skillData.f_SkillName, false) != null;
    }

    private static Type GetSkillClassTypeByName(string skillName)
    {
        return GetSkillClassTypeByName(skillName, true);
    }

    private static Type GetSkillClassTypeByName(string skillName, bool logIfMissing)
    {
        if (string.IsNullOrEmpty(skillName))
        {
            if (logIfMissing)
                Debug.LogError("Skill name is empty.");
            return null;
        }

        if (SkillTypeCache.TryGetValue(skillName, out var cachedType)) return cachedType;

        // 先尝试从 SkillLibrary 的内部类中查找
        var result = typeof(SkillLibrary).GetNestedType(skillName,
                                                        BindingFlags.Public   | BindingFlags.NonPublic |
                                                        BindingFlags.Instance | BindingFlags.DeclaredOnly);

        // 如果内部类没找到，尝试在当前程序集中查找同名的类
        if (result == null) result = Assembly.GetExecutingAssembly().GetType(skillName);

        if (result != null)
            SkillTypeCache[skillName] = result;
        else if (logIfMissing)
            Debug.LogError($"No skill class found for name: {skillName}.");

        return result;
    }
}

public static class SkillChapterGate
{
    public static bool AllowsChapter(SkillData skill, int chapter)
    {
        if (skill == null) return false;
        var tag = skill.f_SkillType ?? string.Empty;
        if (ContainsTag(tag, "CH3")) return chapter >= 3;
        if (ContainsTag(tag, "CH2")) return chapter >= 2;
        return true;
    }

    public static List<SkillData> Filter(List<SkillData> source, int chapter)
    {
        if (source == null || source.Count == 0) return source ?? new List<SkillData>();
        var result = new List<SkillData>(source.Count);
        for (var i = 0; i < source.Count; i++)
        {
            var skill = source[i];
            if (skill == null) continue;
            if (!AllowsChapter(skill, chapter)) continue;
            result.Add(skill);
        }

        return result.Count > 0 ? result : new List<SkillData>(source);
    }

    private static bool ContainsTag(string source, string tag)
    {
        return !string.IsNullOrWhiteSpace(source) &&
               source.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}

public static class SkillContentBootstrap
{
    private static bool _injected;

    public static void InjectChapterContent()
    {
        if (_injected) return;
        _injected = true;

        var added = false;
        added |= EnsureSkill("MAG_CH2_AETHER_SHIELD",
                             "AetherShield",
                             "Magic",
                             "Magic|CH2",
                             "Gain Guard and convert bad dice to good this round.",
                             "Stabilize luck and soften negative rolls.");
        added |= EnsureSkill("MAG_CH2_ORACLE_SEAL",
                             "OracleSeal",
                             "Magic",
                             "Magic|CH2",
                             "Clear vision loss and stabilize the next roll.",
                             "Seal fate and steady the tempo.");
        added |= EnsureSkill("MAG_CH2_MOMENTUM_SIPHON",
                             "MomentumSiphon",
                             "Magic",
                             "Magic|CH2",
                             "Steal momentum from the enemy.",
                             "A siphon that bends tempo in your favor.");
        added |= EnsureSkill("MAG_CH2_FORTUNE_VEIL",
                             "FortuneVeil",
                             "Magic",
                             "Magic|CH2",
                             "Shift tempo based on chip lead.",
                             "Fortune veils the next roll with guard or luck.");
        added |= EnsureSkill("MAG_CH3_TEMPORAL_EDGE",
                             "TemporalEdge",
                             "Magic",
                             "Magic|CH3",
                             "Rollback part of enemy last bet, gain momentum on pressure.",
                             "Temporal cutback that punishes overcommit.");
        added |= EnsureSkill("MAG_CH3_FATE_TETHER",
                             "FateTether",
                             "Magic",
                             "Magic|CH3",
                             "Pull advantage when behind or pressure when ahead.",
                             "A tether that bends the round's momentum.");
        added |= EnsureSkill("MAG_CH3_CHAOS_LOOP",
                             "ChaosLoop",
                             "Magic",
                             "Magic|CH3",
                             "Reforge both hands and gain chaos tempo.",
                             "A loop of fate that reshuffles outcomes.");
        added |= EnsureSkill("MAG_CH2_INSIGHT_BARGAIN",
                             "InsightBargain",
                             "Magic",
                             "Magic|CH2",
                             "If behind, gain momentum and dice tempo; if ahead, obscure enemy vision.",
                             "Bargain with insight to swing tempo.");
        added |= EnsureSkill("MAG_CH2_PRESSURE_EXCHANGE",
                             "PressureExchange",
                             "Magic",
                             "Magic|CH2",
                             "Drain or apply pressure tags to shift the round.",
                             "Swap pressure to bend the tempo.");
        added |= EnsureSkill("MAG_CH2_GUARDED_REFILL",
                             "GuardedRefill",
                             "Magic",
                             "Magic|CH2",
                             "Reforge the weakest card; guard grants an extra draw.",
                             "Refill the hand under guard.");
        added |= EnsureSkill("MAG_CH3_DOMINION_SHIFT",
                             "DominionShift",
                             "Magic",
                             "Magic|CH3",
                             "Lock enemy to call and break vision.",
                             "Seize tempo with a dominant shift.");
        added |= EnsureSkill("MAG_CH3_DREAD_REPRISAL",
                             "DreadReprisal",
                             "Magic",
                             "Magic|CH3",
                             "Behind: chip rebate; ahead: tax the enemy.",
                             "A reprisal that bends the chip gap.");
        added |= EnsureSkill("MAG_CH3_CHAOS_DIVIDEND",
                             "ChaosDividend",
                             "Magic",
                             "Magic|CH3",
                             "Force enemy bad dice; chaos grants momentum.",
                             "Dividends of chaos.");

        added |= EnsureSkill("POS_CH2_MOMENTUM_BLOOM",
                             "MomentumBloom",
                             "Positive",
                             "Dice|CH2",
                             "Gain momentum and set up a follow-up roll.",
                             "A surge of momentum fuels the next action.");
        added |= EnsureSkill("NEG_CH2_CRIPPLING_TAX",
                             "CripplingTax",
                             "Negative",
                             "Dice|CH2",
                             "Lose chips and suffer a forced bad roll.",
                             "A heavy tax slows your tempo.");
        added |= EnsureSkill("NEU_CH2_RISK_PIVOT",
                             "RiskPivot",
                             "Neutral",
                             "Dice|CH2",
                             "Pivot tempo based on chip lead.",
                             "Shift between guard and insight.");
        added |= EnsureSkill("NEU_CH3_TACTICAL_PAUSE",
                             "TacticalPause",
                             "Neutral",
                             "Dice|CH3",
                             "Adjust tempo and prepare the next roll.",
                             "A brief pause to reset odds.");
        added |= EnsureSkill("NEU_CH2_FATE_WEAVE",
                             "FateWeave",
                             "Neutral",
                             "Dice|CH2",
                             "Shift tempo based on chip lead.",
                             "Weave fate into guard or insight.");
        added |= EnsureSkill("NEG_CH3_DEBT_SPIRAL",
                             "DebtSpiral",
                             "Negative",
                             "Dice|CH3",
                             "Lose chips and trigger a bad roll.",
                             "Debt spirals into chaos.");
        added |= EnsureSkill("POS_CH3_PRESSURE_PULSE",
                             "PressurePulse",
                             "Positive",
                             "Dice|CH3",
                             "Convert pressure into momentum.",
                             "Pulse the round with pressure tempo.");
        added |= EnsureSkill("POS_CH2_LUCKY_SURGE",
                             "LuckySurge",
                             "Positive",
                             "Dice|CH2",
                             "Gain luck and dice tempo.",
                             "A lucky surge lifts the roll.");
        added |= EnsureSkill("NEG_CH2_RISK_FLICKER",
                             "RiskFlicker",
                             "Negative",
                             "Dice|CH2",
                             "Lose chips and trigger a bad roll.",
                             "Risk flickers into chaos.");
        added |= EnsureSkill("NEG_CH3_DEBT_DRAIN",
                             "DebtDrain",
                             "Negative",
                             "Dice|CH3",
                             "Lose chips and limit action.",
                             "Debt drains tempo.");
        added |= EnsureSkill("NEU_CH3_TRICK_SHIFT",
                             "TrickShift",
                             "Neutral",
                             "Dice|CH3",
                             "Disrupt enemy vision and regain tempo.",
                             "A trick shift of momentum.");

        added |= EnsureSkill("BOSS_CH2_MOMENTUM_OVERCLOCK",
                             "BossMomentumOverclock",
                             "Passive",
                             "Boss|CH2",
                             "Boss gains momentum and pressure each round.",
                             "Boss passive: pressure surge.");
        added |= EnsureSkill("BOSS_CH2_PREDATORY_RAISE",
                             "BossPredatoryRaise",
                             "Passive",
                             "Boss|CH2",
                             "Boss gains pressure after raises.",
                             "Boss passive: predatory raise.");
        added |= EnsureSkill("BOSS_CH3_RELENTLESS_RHYTHM",
                             "BossRelentlessRhythm",
                             "Passive",
                             "Boss|CH3",
                             "Boss gains tempo and dice edge on its turn.",
                             "Boss passive: relentless rhythm.");
        added |= EnsureSkill("BOSS_CH3_FINALE_BLITZ",
                             "BossFinaleBlitz",
                             "Passive",
                             "Boss|CH3",
                             "Boss accelerates in late rounds.",
                             "Boss passive: finale blitz.");
        added |= EnsureSkill("BOSS_CH2_OPENING_PROBE",
                             "BossOpeningProbe",
                             "Passive",
                             "Boss|CH2",
                             "Boss gains insight and dice tempo in opening.",
                             "Boss passive: opening probe.");
        added |= EnsureSkill("BOSS_CH3_MIDFIGHT_CLAMP",
                             "BossMidfightClamp",
                             "Passive",
                             "Boss|CH3",
                             "Boss gains pressure and momentum midfight.",
                             "Boss passive: midfight clamp.");
        added |= EnsureSkill("PAS_CH2_RHYTHM_GUARD",
                             "RhythmGuard",
                             "Passive",
                             "Passive|CH2",
                             "Gain guard tempo when behind.",
                             "Keep rhythm and guard against pressure.");
        added |= EnsureSkill("PAS_CH3_FINAL_STAND",
                             "FinalStand",
                             "Passive",
                             "Passive|CH3",
                             "Gain momentum when low on chips.",
                             "A final stand against collapse.");

        if (added)
            DBTool.GetAllData();
    }

    private static bool EnsureSkill(string id,
                                    string skillName,
                                    string eventType,
                                    string skillType,
                                    string effect,
                                    string description)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(skillName)) return false;
        var existing = SkillData.FindEntity(d => d != null && string.Equals(d.f_ID, id, StringComparison.Ordinal));
        if (existing != null) return false;
        existing = SkillData.FindEntity(d => d != null &&
                                             string.Equals(d.f_SkillName, skillName,
                                                           StringComparison.OrdinalIgnoreCase));
        if (existing != null) return false;

        var data = SkillData.NewEntity();
        data.f_name        = skillName;
        data.f_ID          = id;
        data.f_SkillName   = skillName;
        data.f_EventType   = eventType   ?? string.Empty;
        data.f_SkillType   = skillType   ?? string.Empty;
        data.f_SkillEffect = effect      ?? string.Empty;
        data.f_SkillDis    = description ?? string.Empty;
        return true;
    }
}
