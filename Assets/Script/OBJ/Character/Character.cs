using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class Character : OBJ
{
    public Character Enemy;

    private readonly List<CharacterSkill> _passiveSkills = new();
    private          CharacterType        _type          = CharacterType.None;
    public           CharacterAttribute   Attribute;
    public           CharacterData        Data;
    public           List<CardAttribute>  AllPokers => Attribute.HandCards;

    public bool   IsPlayer      => _type == CharacterType.Player;
    public bool   IsNpc         => _type == CharacterType.Npc;
    public bool   IsBoss        => _type == CharacterType.Boss;
    public string CharacterName => Attribute.CharacterName;

    public ActionType ActionType
    {
        get => Attribute.ActionType;
        set => Attribute.ActionType = value;
    }

    public bool HasActed
    {
        get => Attribute.HasActed;
        set => Attribute.HasActed = value;
    }

    public int CurrentBet        => Attribute.CurrentBet;
    public int RoundContribution => Attribute.RoundContribution;

    public int WantToBet
    {
        get => Attribute.WantToBet;
        set => Attribute.WantToBet = value;
    }

    public int  Chips          => Attribute.Chips;
    public int  DiceCount      => Attribute.DiceCount;
    public int  MagicCardCount => Attribute.MagicCardCount;
    public bool HasUsedDice    => Attribute.HasUsedDice;

    public int LastBetAmount
    {
        get => Attribute.LastBetAmount;
        set => Attribute.LastBetAmount = value;
    }

    public AILevel AILevel
    {
        get => Attribute.AILevel;
        set => Attribute.AILevel = value;
    }

    public CharacterType CType
    {
        get
        {
            if (_type == CharacterType.None)
            {
                var data = CSharpExpand.EnumToList<CharacterType>();
                foreach (var o in data.Where(o => o.ToString() == Data.f_CharacterType))
                {
                    _type = o;
                    if (o == CharacterType.None)
                        Debug.LogException(new Exception("Character data is invalid. Please check the table."));

                    return _type;
                }
            }

            return _type;
        }
    }

    private void OnDestroy()
    {
        Attribute?.UnbindListeners();
        Event.CharacterConnectEnemy.RemoveListener(ConnectEnemy);

        if (DataStream.TryGetExisting(out var ds) && ds?.EventCenter != null)
            ds.EventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);

        foreach (var skill in _passiveSkills) skill.TriggerEnd();
        _passiveSkills.Clear();
    }

    public void CharacterInit(CharacterData characterData, GameOperation gameOperation)
    {
        Data = characterData;
        Debug.Log($"{CType} character initialized.");
        Attribute = new CharacterAttribute();
        Attribute.Init(Data, this, gameOperation);

        // 根据角色类型设置默认AI等级
        if (IsBoss)
            AILevel = AILevel.Boss;
        else if (IsNpc)
            // 这里可以根据Data中的某些字段进一步细分，目前默认为Junior
            AILevel = AILevel.Junior;

        DontDestroyOnLoad(gameObject);
        InitPassiveSkills();
        EventListener();
    }

    // Backward compatibility for old call sites.
    public void CharacterInit(CharacterData characterData)
    {
        CharacterInit(characterData, null);
    }

    private void InitPassiveSkills()
    {
        _passiveSkills.Clear();
        if (Data != null && !string.IsNullOrWhiteSpace(Data.f_PositiveEffect))
            foreach (var skillName in ExtractPassiveSkillNames(Data.f_PositiveEffect))
            {
                var skillData = DBTool.GetSkillData(skillName) ?? DBTool.GetSkillData(skillName.Replace(" ", ""));
                if (skillData == null) continue;

                var skill = SkillLibrary.GenSKillByCellName(skillData) as CharacterSkill;
                if (skill == null) continue;

                ConfigurePassiveSkillTiming(skill, skillData);
                skill.Setup(skillData, this, GlobalEventCenter);
                _passiveSkills.Add(skill);
                Debug.Log($"{CharacterName} loaded passive skill: {skillData.f_SkillName}");
            }

        TryAddBossPassives();
    }

    private void TryAddBossPassives()
    {
        if (!IsBoss) return;
        var chapter = Mathf.Max(1, DataStream.I?.WorldProgress?.Chapter ?? 1);
        if (chapter >= 2)
            TryAddPassiveSkillByName("BossMomentumOverclock");
        if (chapter >= 3)
            TryAddPassiveSkillByName("BossRelentlessRhythm");
        if (chapter >= 2)
            TryAddPassiveSkillByName("BossPredatoryRaise");
        if (chapter >= 3)
            TryAddPassiveSkillByName("BossFinaleBlitz");
        if (chapter >= 2)
            TryAddPassiveSkillByName("BossOpeningProbe");
        if (chapter >= 3)
            TryAddPassiveSkillByName("BossMidfightClamp");
    }

    private void TryAddPassiveSkillByName(string skillName)
    {
        if (string.IsNullOrWhiteSpace(skillName)) return;
        if (_passiveSkills.Any(s => s != null &&
                                    string.Equals(s.SkillDataEntity?.f_SkillName, skillName,
                                                  StringComparison.OrdinalIgnoreCase)))
            return;

        var skillData = DBTool.GetSkillData(skillName) ?? DBTool.GetSkillData(skillName.Replace(" ", ""));
        if (skillData == null) return;

        var skill = SkillLibrary.GenSKillByCellName(skillData) as CharacterSkill;
        if (skill == null) return;

        ConfigurePassiveSkillTiming(skill, skillData);
        skill.Setup(skillData, this, GlobalEventCenter);
        _passiveSkills.Add(skill);
        Debug.Log($"{CharacterName} injected boss passive skill: {skillData.f_SkillName}");
    }

    protected override void EventListener()
    {
        Event.CharacterConnectEnemy.RemoveListener(ConnectEnemy);
        Event.CharacterConnectEnemy.AddListener(ConnectEnemy);
        GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
    }

    private void ConnectEnemy(Character enemy)
    {
        Enemy = enemy;
        Attribute.SetEnemy(Enemy.Attribute);
    }

    private void OnSkillTrigger(SkillTriggerContext context)
    {
        if (context                 == null || _passiveSkills.Count    == 0) return;
        if (context.SourceCharacter != null && context.SourceCharacter != this) return;

        foreach (var skill in _passiveSkills)
        {
            if (!CanUseAutoTiming(skill)) continue;
            if (skill == null || !ShouldTriggerPassiveSkill(skill, context.Timing)) continue;

            var passiveContext = context.Clone();
            passiveContext.SourceType      = SkillSourceType.Passive;
            passiveContext.SourceCharacter = this;
            skill.Trigger(passiveContext);

            if (skill.UnloadTiming != TriggerTiming.None && skill.UnloadTiming == context.Timing)
                skill.TriggerEnd();
        }
    }

    private static bool ShouldTriggerPassiveSkill(CharacterSkill skill, TriggerTiming timing)
    {
        if (skill.TriggerTiming == TriggerTiming.None)
            return timing is TriggerTiming.OnRoundStart or TriggerTiming.OnTurnStart;

        return skill.TriggerTiming == timing;
    }

    private void ConfigurePassiveSkillTiming(CharacterSkill skill, SkillData skillData)
    {
        if (!CanUseAutoTiming(skill)) return;
        if (skill == null || skill.TriggerTiming != TriggerTiming.None) return;
        skill.ConfigureTiming(GuessPassiveTriggerTiming(skillData));
    }

    private static bool CanUseAutoTiming(CharacterSkill skill)
    {
        if (skill == null) return false;
        var onInit = skill.GetType().GetMethod("OnInit", BindingFlags.Instance | BindingFlags.NonPublic);
        return onInit == null || onInit.DeclaringType == typeof(CharacterSkill);
    }

    private static TriggerTiming GuessPassiveTriggerTiming(SkillData skillData)
    {
        var tag =
            $"{skillData?.f_SkillName} {skillData?.f_SkillType} {skillData?.f_EventType} {skillData?.f_SkillEffect} {skillData?.f_SkillDis}"
                .ToLowerInvariant();

        if (ContainsAny(tag, "burn")) return TriggerTiming.OnBurnCard;
        if (ContainsAny(tag, "bet", "raise", "call", "allin")) return TriggerTiming.OnBettingAction;
        if (ContainsAny(tag, "joker")) return TriggerTiming.OnJokerCardPlayed;
        if (ContainsAny(tag, "magic")) return TriggerTiming.OnMagicCardPlayed;
        if (ContainsAny(tag, "dice", "roll")) return TriggerTiming.OnDiceSkill;
        if (ContainsAny(tag, "card")) return TriggerTiming.OnCardPlayed;
        if (ContainsAny(tag, "turn end")) return TriggerTiming.OnTurnEnd;

        return TriggerTiming.OnTurnStart;
    }

    private static bool ContainsAny(string source, params string[] keys)
    {
        if (string.IsNullOrEmpty(source) || keys == null || keys.Length == 0) return false;
        foreach (var key in keys)
        {
            if (string.IsNullOrEmpty(key)) continue;
            if (source.Contains(key)) return true;
        }

        return false;
    }

    private static IEnumerable<string> ExtractPassiveSkillNames(string skillDescription)
    {
        if (string.IsNullOrWhiteSpace(skillDescription)) yield break;

        var normalized = skillDescription.Replace("，", ",")
                                         .Replace("；", ";")
                                         .Replace("|", ",");

        var skillToken = "Skill:";
        var idx        = normalized.IndexOf(skillToken, StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
            normalized = normalized.Substring(idx + skillToken.Length);

        var split = normalized.Split(new[] { ',', ';', '\n', '\r', '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var raw in split)
        {
            var trimmed = raw.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;
            yield return trimmed;
        }
    }
}
