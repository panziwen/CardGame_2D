using System.Runtime.InteropServices.WindowsRuntime;
using NPOI.SS.Formula.Atp;
using NPOI.SS.Formula.Functions;
using TMPro;

namespace ExcleTool
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Threading.Tasks;
    using UnityEngine;

    public abstract class BaseEntity<T> where T : BaseEntity<T>, new()
    {
        public static List<string> 全名称Cache  = new List<string>();
        public static List<T>      _entities = new List<T>();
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


            if (_entities == null)
            {
                Debug.Log("没有数据被加载::" + typeof(T).Name);
            }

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
        /// 按条件查找单个实体对象
        /// </summary>
        /// <param name="filter">过滤条件</param>
        /// <returns>匹配的实体对象</returns>
        public static T FindEntity(Predicate<T> filter)
        {
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            return _entities.Find(filter);
        }

        /// <summary>
        /// 按条件查找多个实体对象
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
        /// 创建一个新的实体对象并添加到实体列表中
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
        public string f_ID;
        public int    f_Number;
        public Suits  f_Suits;

        public static List<PokerData> _AllCard        = new List<PokerData>();
        public static List<PokerData> _AllCardNoJoker = new List<PokerData>();
        public static List<PokerData> _SpadesCard     = new List<PokerData>();
        public static List<PokerData> _Hearts         = new List<PokerData>();
        public static List<PokerData> _Diamonds       = new List<PokerData>();
        public static List<PokerData> _Clubs          = new List<PokerData>();
        public static List<PokerData> _Joker          = new List<PokerData>();

        public static void 附表生成()
        {
            foreach (var o in _entities.Where(o => !string.IsNullOrEmpty(o.f_ID)))
            {
                _AllCard.Add(o);
                if (o.f_Suits != Suits.None)
                {
                    _AllCardNoJoker.Add(o);
                }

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

        static PokerData()
        {
            附表生成Action = 附表生成;
        }

        public static PokerData GetData(Suits __suit, int __number)
        {
            return __suit switch
            {
                Suits.Spade   => _SpadesCard.Find(o => o.f_Number == __number),
                Suits.Heart   => _Hearts.Find(o => o.f_Number     == __number),
                Suits.Diamond => _Diamonds.Find(o => o.f_Number   == __number),
                Suits.Club    => _Clubs.Find(o => o.f_Number      == __number),
                _             => _Joker.RandomList().First(),
            };
        }

        public static PokerData GetDataNoJoker(Suits __suit, int __number)
        {
            return __suit switch
            {
                Suits.Spade   => _SpadesCard.Find(o => o.f_Number == __number),
                Suits.Heart   => _Hearts.Find(o => o.f_Number     == __number),
                Suits.Diamond => _Diamonds.Find(o => o.f_Number   == __number),
                Suits.Club    => _Clubs.Find(o => o.f_Number      == __number),
            };
        }

        public static PokerData GetData(string __id)
        {
            return _AllCard.Find(o => o.f_ID == __id);
        }
    }


    public class CardPointData : BaseEntity<CardPointData>
    {
        public        CardPoints          f_CardType;
        public        int                 f_Point;
        public static List<CardPointData> _AllPoints = new List<CardPointData>();

        public static void 附表生成()
        {
            foreach (var o in _entities.Where(o => !string.IsNullOrEmpty(o.f_CardType.ToString()) && o.f_Point >= 0))
            {
                _AllPoints.Add(o);
            }
        }

        static CardPointData()
        {
            附表生成Action = 附表生成;
        }

        public static CardPointData GetData(CardPoints __cardType)
        {
            return _AllPoints.Find(o => o.f_CardType == __cardType);
        }
    }

    public class BuffData : BaseEntity<BuffData>
    {
        public BuffEnum      f_BuffName;
        public BuffType      f_Type;
        public TriggerTiming f_Effect;
        public TriggerTiming f_Unlock;

        public static List<BuffData> _AllBuffData = new List<BuffData>();

        public static void 附表生成()
        {
            foreach (var o in _entities.Where(o => !string.IsNullOrEmpty(o.f_BuffName.ToString())))
            {
                _AllBuffData.Add(o);
            }
        }

        static BuffData()
        {
            附表生成Action = 附表生成;
        }

        public static BuffData GetData(BuffEnum __buff)
        {
            return _AllBuffData.Find(d => d.f_BuffName == __buff);
        }
    }
}