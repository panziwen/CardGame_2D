using System.Collections.Generic;
using System.Linq;

public static class DBTool
{
    public static void GetAllData()
    {
        AllCardNoJoker         = PokerData.FindEntities(d => d.f_Number != 0 && d.f_Number != 999);
        Joker                  = PokerData.FindEntities(d => d.f_Number is 0 or 999);
        SpadesCard             = PokerData.FindEntities(d => d.f_Suits                         == "Spade");
        Hearts                 = PokerData.FindEntities(d => d.f_Suits                         == "Heart");
        Diamonds               = PokerData.FindEntities(d => d.f_Suits                         == "Diamond");
        Clubs                  = PokerData.FindEntities(d => d.f_Suits                         == "Club");
        AllPositiveSkillData   = SkillData.FindEntities(d => d.f_EventType                     == "Positive");
        AllNegativeSkillData   = SkillData.FindEntities(d => d.f_EventType                     == "Negative");
        AllNeutralSkillData    = SkillData.FindEntities(d => d.f_EventType                     == "Neutral");
        AllMagicSkillSkillData = SkillData.FindEntities(d => d.f_EventType                     == "Magic");
        AllDiceSkillSkillData  = SkillData.FindEntities(d => d.f_EventType                     == "Dice");
        AllCharacterData       = CharacterData.FindEntities(d => string.IsNullOrEmpty(d.f_CID) == false);

        // Rule Modifier Table 相关数据表
        AllRuleModifierData      = RuleModifierData.FindEntities(d => true);
        AllRuleConflictData      = RuleConflictData.FindEntities(d => true);
        AllRuleChapterWeightData = RuleChapterWeightData.FindEntities(d => true);
        AllRuleGenPolicyData     = RuleGenPolicyData.FindEntities(d => true);
        LocalizationDatas        = LocalizationData.FindEntities(d => true);
        AudioDatas               = AudioData.FindEntities(d => true);
        StringExpand.RebuildCache();
        AudioUtility.RebuildCache();
    }

    public static List<PokerData>     AllCardNoJoker         = new List<PokerData>();
    public static List<PokerData>     SpadesCard             = new List<PokerData>();
    public static List<PokerData>     Hearts                 = new List<PokerData>();
    public static List<PokerData>     Diamonds               = new List<PokerData>();
    public static List<PokerData>     Clubs                  = new List<PokerData>();
    public static List<PokerData>     Joker                  = new List<PokerData>();
    public static List<SkillData>     AllPositiveSkillData   = new List<SkillData>();
    public static List<SkillData>     AllNegativeSkillData   = new List<SkillData>();
    public static List<SkillData>     AllNeutralSkillData    = new List<SkillData>();
    public static List<SkillData>     AllMagicSkillSkillData = new List<SkillData>();
    public static List<SkillData>     AllDiceSkillSkillData  = new List<SkillData>();
    public static List<CharacterData> AllCharacterData       = new List<CharacterData>();

    // Rule Modifier Table 数据集
    public static List<RuleModifierData> AllRuleModifierData = new List<RuleModifierData>();
    public static List<RuleConflictData> AllRuleConflictData = new List<RuleConflictData>();
    public static List<RuleChapterWeightData> AllRuleChapterWeightData = new List<RuleChapterWeightData>();
    public static List<RuleGenPolicyData> AllRuleGenPolicyData = new List<RuleGenPolicyData>();
    public static List<LocalizationData> LocalizationDatas = new List<LocalizationData>();
    public static List<AudioData> AudioDatas = new List<AudioData>();
    public static List<CharacterData> AllPlayerData => AllCharacterData.FindAll(d => d.f_CharacterType == "Player");
    public static List<CharacterData> AllUnlockedPlayerData => AllPlayerData.FindAll(d => d.f_Unlocked);
    public static List<CharacterData> AllUnlockedNpcData => AllNpcData.FindAll(d => d.f_Unlocked);
    public static List<CharacterData> AllCanUseCharacterData => AllCharacterData.FindAll(d => d.f_UseInGame);
    public static List<CharacterData> AllNpcData => AllCharacterData.FindAll(d => d.f_CharacterType == "Npc");

    public static CardPointData GetCardPointData(CardPoints cardPoints)
    {
        var result = CardPointData.FindEntity(d => d.f_CardType == cardPoints.ToString());
        return result;
    }

    public static SkillData GetSkillData(string skillName)
    {
        var result = SkillData.FindEntity(d => d.f_SkillName == skillName);
        return result;
    }

    public static CharacterData GetCharacterData(string CID)
    {
        var result = CharacterData.FindEntity(d => d.f_CID == CID);
        return result;
    }

    public static List<SkillData> GetRandomPositiveSkillData(int count)
    {
        var result = new List<SkillData>();
        for (int i = 0; i < count; i++)
        {
            result.Add(AllPositiveSkillData.RandomList().FirstOrDefault());
        }

        return result;
    }

    public static List<SkillData> GetRandomNegativeSkillData(int count)
    {
        var result = new List<SkillData>();
        for (int i = 0; i < count; i++)
        {
            result.Add(AllNegativeSkillData.RandomList().FirstOrDefault());
        }

        return result;
    }

    public static List<SkillData> GetRandomNeutralSkillData(int count)
    {
        var result = new List<SkillData>();
        for (int i = 0; i < count; i++)
        {
            result.Add(AllNeutralSkillData.RandomList().FirstOrDefault());
        }

        return result;
    }

    public static Suits GetSuits(this PokerData origin)
    {
        var list = CSharpExpand.EnumToList<Suits>();
        foreach (var o in list.Where(o => o.ToString() == origin.f_Suits))
        {
            return o;
        }

        return Suits.None;
    }
}
