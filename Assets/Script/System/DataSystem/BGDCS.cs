using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public abstract class BaseEntity<T> where T : BaseEntity<T>, new()
{
    public static List<string> 全名称Cache  = new();
    public static List<T>      _entities = new();
    public static Action       附表生成Action;
    protected     GameManager  GM => GameManager.I;

    private static void 赋值(List<T> input, Action 完成后)
    {
        _entities = input;
        Setup();
        完成后?.Invoke();
    }

    public static Task Initialize__TASK()
    {
        return ExcelReader.ReadExcelSheet_TASK<T>(Path.Combine(Application.dataPath, "DataBase",
                                                               typeof(T).Name + ".xlsx")).ContinueWith
            (task => { 赋值(task.Result, null); }
            );
    }

    public static void Initialize__()
    {
        _entities = ExcelReader.ReadSingleXlsxFile<T>(Path.Combine(Application.dataPath, "DataBase",
                                                                   typeof(T).Name + ".xlsx"));


        if (_entities == null) Debug.Log("没有数据被加载::" + typeof(T).Name);

        Setup();
    }

    private static void Setup()
    {
        附表生成Action?.Invoke();
        // ExcleCenter.RegisterData(typeof(T), _entities);
    }

    // public static void Initialize_Package()
    // {
    //     _entities = ExcelReader.ReadExcelSheet<T>(        Path.Combine( Application.dataPath,"RuneCardData.xlsx") );
    //     Setup();
    // }

    /// <summary>
    ///     按条件查找单个实体对象
    /// </summary>
    /// <param name="filter">过滤条件</param>
    /// <returns>匹配的实体对象</returns>
    public static T FindEntity(Predicate<T> filter)
    {
        if (filter == null) throw new ArgumentNullException(nameof(filter));
        return _entities.Find(filter);
    }

    /// <summary>
    ///     按条件查找多个实体对象
    /// </summary>
    /// <param name="filter">过滤条件</param>
    /// <returns>匹配的实体对象集合</returns>
    public static List<T> FindEntities(Predicate<T> filter)
    {
        if (filter == null) throw new ArgumentNullException(nameof(filter));
        return _entities.FindAll(filter);
    }

    public static List<T> FindEntitiesAll()
    {
        return _entities.FindAll(o => o != null);
    }

    public static void ForEach(Action<T> action) //需要测试 TODO
    {
        _entities.ForEach(action.Invoke);
    }

    public void Delete()
    {
        //没写 TODO
    }

    /// <summary>
    ///     创建一个新的实体对象并添加到实体列表中
    /// </summary>
    /// <returns>返回新创建的实体对象</returns>
    public static T NewEntity()
    {
        var entity = new T();
        _entities.Add(entity);
        return entity;
    }
}

public class PokerData : BaseEntity<PokerData>
{
    public static List<PokerData> _AllCard        = new();
    public static List<PokerData> _AllCardNoJoker = new();
    public static List<PokerData> _SpadesCard     = new();
    public static List<PokerData> _Hearts         = new();
    public static List<PokerData> _Diamonds       = new();
    public static List<PokerData> _Clubs          = new();
    public static List<PokerData> _Joker          = new();
    public        string          f_ID;
    public        int             f_Number;
    public        Suits           f_Suits;

    static PokerData()
    {
        附表生成Action = 附表生成;
    }

    public static void 附表生成()
    {
        foreach (var o in _entities.Where(o => !string.IsNullOrEmpty(o.f_ID)))
        {
            _AllCard.Add(o);
            if (o.f_Suits != Suits.None) _AllCardNoJoker.Add(o);

            switch (o.f_Suits)
            {
                case Suits.Spade:
                    _SpadesCard.Add(o);
                    break;
                case Suits.Heart:
                    _Hearts.Add(o);
                    break;
                case Suits.Diamond:
                    _Diamonds.Add(o);
                    break;
                case Suits.Club:
                    _Clubs.Add(o);
                    break;
                default:
                    _Joker.Add(o);
                    break;
            }
        }
    }

    public static PokerData GetData(Suits __suit, int __number)
    {
        return __suit switch
        {
            Suits.Spade   => _SpadesCard.Find(o => o.f_Number == __number),
            Suits.Heart   => _Hearts.Find(o => o.f_Number     == __number),
            Suits.Diamond => _Diamonds.Find(o => o.f_Number   == __number),
            Suits.Club    => _Clubs.Find(o => o.f_Number      == __number),
            _             => _Joker.RandomList().First()
        };
    }

    public static PokerData GetDataNoJoker(Suits __suit, int __number)
    {
        return __suit switch
        {
            Suits.Spade   => _SpadesCard.Find(o => o.f_Number == __number),
            Suits.Heart   => _Hearts.Find(o => o.f_Number     == __number),
            Suits.Diamond => _Diamonds.Find(o => o.f_Number   == __number),
            Suits.Club    => _Clubs.Find(o => o.f_Number      == __number)
        };
    }

    public static PokerData GetData(string __id)
    {
        return _AllCard.Find(o => o.f_ID == __id);
    }
}

public class CardPointData : BaseEntity<CardPointData>
{
    public static List<CardPointData> _AllPoints = new();
    public        CardPoints          f_CardType;
    public        int                 f_Point;

    static CardPointData()
    {
        附表生成Action = 附表生成;
    }

    public static void 附表生成()
    {
        foreach (var o in _entities.Where(o => !string.IsNullOrEmpty(o.f_CardType.ToString()) && o.f_Point >= 0))
            _AllPoints.Add(o);
    }

    public static CardPointData GetData(CardPoints __cardType)
    {
        return _AllPoints.Find(o => o.f_CardType == __cardType);
    }
}

public class SkillData : BaseEntity<SkillData>
{
    public static List<SkillData> AllSkillData           = new();
    public static List<SkillData> AllPositiveSkillData   = new();
    public static List<SkillData> AllNegativeSkillData   = new();
    public static List<SkillData> AllNeutralSkillData    = new();
    public static List<SkillData> AllMagicSkillSkillData = new();
    public static List<SkillData> AllDiceSkillSkillData  = new();
    public        string          f_ID;
    public        string          f_SkillName;
    public        string          f_SkillType;
    public        string          f_EventType;
    public        string          f_SkillDis;
    public        bool            PositiveSkill => f_EventType == "Positive";
    public        bool            NegativeSkill => f_EventType == "Negative";
    public        bool            NeutralSkill  => f_EventType == "Neutral";
    public        bool            MagicSkill    => f_SkillType == "Magic";
    public        bool            DiceSkill     => f_SkillType == "Dice";

    static SkillData()
    {
        附表生成Action = 附表生成;
    }

    public static void 附表生成()
    {
        foreach (var o in _entities.Where(o => !string.IsNullOrEmpty(o.f_SkillName)))
        {
            AllSkillData.Add(o);
            if (o.PositiveSkill)
            {
                AllPositiveSkillData.Add(o);
            }

            if (o.NegativeSkill)
            {
                AllNegativeSkillData.Add(o);
            }

            if (o.NeutralSkill)
            {
                AllNeutralSkillData.Add(o);
            }

            if (o.NeutralSkill)
            {
                AllNeutralSkillData.Add(o);
            }

            if (o.MagicSkill)
            {
                AllMagicSkillSkillData.Add(o);
            }

            if (o.DiceSkill)
            {
                AllDiceSkillSkillData.Add(o);
            }
        }
    }

    public static SkillData GetData(string __skill)
    {
        return AllSkillData.Find(d => d.f_SkillName == __skill);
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
}

public class CharacterData : BaseEntity<CharacterData>
{
    public string f_ID;
    public string f_CID;
    public string f_CharacterName;
    public int    f_Chips;
    public string f_CharacterType;
    public string f_Dis;

    public static CharacterData GetData(string cid)
    {
        return _entities.Find(d => d.f_CID == cid);
    }
}