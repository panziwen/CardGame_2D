using System.Collections.Generic;
using System.Linq;

public static class DBTool
{
    public static List<PokerData> AllCardNoJoker
    {
        get
        {
            var result = PokerData.FindEntities(d => d.f_Number != 0 && d.f_Number != 999);
            return result;
        }
    }

    public static List<PokerData> SpadesCard
    {
        get
        {
            var result = PokerData.FindEntities(d => d.f_Suits == "Spade");
            return result;
        }
    }

    public static List<PokerData> Hearts
    {
        get
        {
            var result = PokerData.FindEntities(d => d.f_Suits == "Heart");
            return result;
        }
    }

    public static List<PokerData> Diamonds
    {
        get
        {
            var result = PokerData.FindEntities(d => d.f_Suits == "Diamond");
            return result;
        }
    }

    public static List<PokerData> Clubs
    {
        get
        {
            var result = PokerData.FindEntities(d => d.f_Suits == "Club");
            return result;
        }
    }

    public static List<PokerData> Joker
    {
        get
        {
            var result = PokerData.FindEntities(d => d.f_Suits == "");
            return result;
        }
    }

    public static List<SkillData> AllPositiveSkillData
    {
        get
        {
            var result = SkillData.FindEntities(d => d.f_EventType == "Positive");
            return result;
        }
    }

    public static List<SkillData> AllNegativeSkillData
    {
        get
        {
            var result = SkillData.FindEntities(d => d.f_EventType == "Negative");
            return result;
        }
    }

    public static List<SkillData> AllNeutralSkillData
    {
        get
        {
            var result = SkillData.FindEntities(d => d.f_EventType == "Neutral");
            return result;
        }
    }

    public static List<SkillData> AllMagicSkillSkillData
    {
        get
        {
            var result = SkillData.FindEntities(d => d.f_EventType == "Magic");
            return result;
        }
    }

    public static List<SkillData> AllDiceSkillSkillData
    {
        get
        {
            var result = SkillData.FindEntities(d => d.f_EventType == "Dice");
            return result;
        }
    }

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