using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using JetBrains.Annotations;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;
#if UNITY_EDITOR
using UnityEditor;
#endif


public static partial class CSharpExpand
{
    public static string ReversePokerNumber(this int origin)
    {
        if (origin is > 1 and <= 10) return origin.ToString();

        return origin switch
        {
            11  => "J",
            12  => "Q",
            13  => "K",
            14  => "A",
            1   => "A",
            0   => "Joker",
            999 => "Joker",
            _   => throw new ArgumentOutOfRangeException(nameof(origin), origin, null)
        };
    }

    #region Extensions

    /// <summary>
    ///     使UI根据父对象自动填充
    /// </summary>
    /// <param name="original"></param>
    public static bool Approximately(this Vector3 original, Vector3 target, float errorRange = 0.1f)
    {
        return Mathf.Abs(original.x - target.x) <= errorRange &&
               Mathf.Abs(original.y - target.y) <= errorRange &&
               Mathf.Abs(original.z - target.z) <= errorRange;
    }

    /// <summary>
    ///     使UI根据父对象自动填充
    /// </summary>
    /// <param name="original"></param>
    public static Vector3 Mul(this Vector3 original, Vector3 target)
    {
        return new Vector3(original.x * target.x, original.y * target.y, original.z * target.z);
    }

    /// <summary>
    ///     单独设置X
    /// </summary>
    /// <param name="original"></param>
    public static Vector3 SetX(this Vector3 original, float newX)
    {
        return new Vector3(newX, original.y, original.z);
    }

    /// <summary>
    ///     单独设置Y
    /// </summary>
    /// <param name="original"></param>
    public static Vector3 SetY(this Vector3 original, float newY)
    {
        return new Vector3(original.x, newY, original.z);
    }

    /// <summary>
    ///     单独设置Z
    /// </summary>
    /// <param name="original"></param>
    public static Vector3 SetZ(this Vector3 original, float newZ)
    {
        return new Vector3(original.x, original.y, newZ);
    }

    /// <summary>
    ///     单独设置X
    /// </summary>
    /// <param name="original"></param>
    public static Vector3 OffsetX(this Vector3 original, float newX)
    {
        return new Vector3(original.x + newX, original.y, original.z);
    }

    /// <summary>
    ///     单独设置Y
    /// </summary>
    /// <param name="original"></param>
    public static Vector3 OffsetY(this Vector3 original, float newY)
    {
        return new Vector3(original.x, original.y + newY, original.z);
    }

    /// <summary>
    ///     单独设置Z
    /// </summary>
    /// <param name="original"></param>
    public static Vector3 OffsetZ(this Vector3 original, float newZ)
    {
        return new Vector3(original.x, original.y, original.z + newZ);
    }

    /// <summary>
    ///     使UI根据父对象自动填充
    /// </summary>
    /// <param name="original"></param>
    public static void FillParent(this RectTransform original)
    {
        original.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0, 0);
        original.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top,  0, 0);
        original.anchorMin = Vector2.zero;
        original.anchorMax = Vector2.one;
    }

    public static void SameSizeWithParent(this RectTransform original)
    {
        var parentRectTrans = original.parent as RectTransform;
        if (parentRectTrans == null) return;

        original.sizeDelta = parentRectTrans.sizeDelta;
    }

    /// <summary>
    ///     将UI变为正方形
    /// </summary>
    /// <param name="original"></param>
    public static void ToSquare(this RectTransform original)
    {
        var sizeDelta = original.sizeDelta;
        var length    = Mathf.Min(sizeDelta.x, sizeDelta.y);
        original.sizeDelta = new Vector2(length, length);
    }

    /// <summary>
    ///     对List类拓展，唯一性添加，添加前会检查数组中是否已经含有了指定的元素
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static void OnlyAdd<T>([NotNull] this List<T> original, T target)
    {
        // IList 拓展方法，属于IList的方法，直接调用即可，确保唯一性
        if (!original.Contains(target)) original.Add(target);
    }

    /// <summary>
    ///     对List类拓展，唯一性添加，添加前会检查数组中是否已经含有了指定的元素
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static void OnlyAddRange<T>([NotNull] this List<T> original, List<T> target)
    {
        foreach (var t in target) original.OnlyAdd(t);
    }


    /// <summary>
    ///     对List类拓展，唯一性添加，添加前会检查数组中是否已经含有了指定的元素
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static void AddRangeExceptNull<T>([NotNull] this List<T> original, List<T> target)
    {
        if (target.IsNullOrEmpty())
        {
            Debug.LogWarning("Data is null. AddRange is not allowed.");
            return;
        }

        foreach (var t in target) original.AddExceptNull(t);
    }

    /// <summary>
    ///     对List类拓展，唯一性添加，添加前会检查数组中是否已经含有了指定的元素
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static int GetCountOfItem<T>(this List<T> original, T target)
    {
        if (original.IsNullOrEmpty() || target == null) return 0;

        var result = 0;
        foreach (var item in original)
            if (item.Equals(target))
                result++;

        return result;
    }

    /// <summary>
    ///     对List类拓展，唯一性添加，添加前会检查数组中是否已经含有了指定的元素
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static void OnlyAddRangeExceptNull<T>([NotNull] this List<T> original, List<T> target)
    {
        if (target.IsNullOrEmpty())
        {
            Debug.LogWarning("Data is null. AddRange is not allowed.");
            return;
        }

        foreach (var t in target) original.OnlyAddExceptNull(t);
    }

    /// <summary>
    ///     对List类拓展，唯一性添加，添加前会检查数组中是否已经含有了指定的元素
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static List<T> RemoveFilter<T>([NotNull] this List<T> original, Func<T, T, bool> filter)
    {
        for (var i = original.Count - 1; i >= 0; i--)
        for (var j = i - 1; j >= 0; j--)
            if (filter(original[i], original[j]))
                original.RemoveAt(i);

        return original;
    }

    /// <summary>
    ///     对List类拓展，唯一性添加，添加前会检查数组中是否已经含有了指定的元素
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static List<T> RemoveExceptNull<T>([NotNull] this List<T> original, T target)
    {
        if (target == null) return original;

        if (original.Contains(target)) original.Remove(target);

        return original;
    }

    public static List<T> Remove<T>(this List<T> original, List<T> target)
    {
        if (target.IsNullOrEmpty()) return original;

        foreach (var o in target) original.Remove(o);

        return original;
    }

    public static bool Contains<T>([NotNull] this List<T> original, T target, Func<T, T, bool> containCondition)
    {
        foreach (var o in original)
            if (containCondition(o, target))
                return true;

        return false;
    }

    /// <summary>
    ///     对List类拓展，返回数据中某一字段的列表，筛选条件是由委托决定的
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    /// <typeparam name="TK"></typeparam>
    public static List<TK> GetList<T, TK>([NotNull] this List<T> original, Func<T, TK> target)
    {
        // IList 拓展方法，属于IList的方法，直接调用即可，确保唯一性
        var result = new List<TK>();

        if (original.IsNullOrEmpty())
            return result;

        foreach (var o in original) result.Add(target(o));

        return result;
    }

    /// <summary>
    ///     对List类拓展，按照指定条件获取第一个元素，筛选条件是由委托决定的
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    /// <typeparam name="TK"></typeparam>
    public static T Get<T>(this List<T> original, Func<T, bool> target) where T : class
    {
        foreach (var o in original)
            if (target(o))
                return o;

        Debug.LogError("No element matched the condition in the list.");
        return null;
    }

    /// <summary>
    ///     对List类拓展，有条件的添加
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static void Add<T>(this List<T> original, T target, Predicate<T> addCondition = null)
    {
        // IList 拓展方法，属于IList的方法，有条件的添加，条件可以不指定
        if (addCondition == null)
        {
            original.Add(target);
        }
        else
        {
            if (addCondition(target)) original.Add(target);
        }
    }

    /// <summary>
    ///     对List类拓展，多个添加
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static void Add<T>([NotNull] this List<T> original, params T[] target)
    {
        // IList 拓展方法，属于IList的方法，多个添加
        original.AddRange(target);
    }

    /// <summary>
    ///     对List类拓展，添加时排除空
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static void AddExceptNull<T>(this List<T> original, T target)
    {
        original.Add(target, data => data != null);
    }

    /// <summary>
    ///     对List类拓展，添加时排除空
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static void AddExceptNull(this List<string> original, string target)
    {
        original.Add(target, data => !string.IsNullOrEmpty(target));
    }

    /// <summary>
    ///     对List类拓展，添加时排除空
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static void OnlyAddExceptNull(this List<string> original, string target)
    {
        if (!string.IsNullOrEmpty(target)) original.OnlyAdd(target);
    }

    public static bool StringDataEquals(this List<string> original, List<string> target)
    {
        var tempOriginal = new List<string>();
        tempOriginal.AddRange(original);
        if (tempOriginal.Count == target.Count)
            foreach (var o in target)
            {
                var find = tempOriginal.Find(data => data == o);
                tempOriginal.Remove(find);
            }
        else
            return false;

        return tempOriginal.IsNullOrEmpty();
    }

    /// <summary>
    ///     对List类拓展，添加时排除空
    /// </summary>
    /// <param name="original"></param>
    /// <param name="target"></param>
    /// <typeparam name="T"></typeparam>
    public static void OnlyAddExceptNull<T>(this List<T> original, T target)
    {
        if (target != null) original.OnlyAdd(target);
    }

    /// <summary>
    ///     对List类拓展克隆
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static List<T> Clone<T>(this List<T> original)
    {
        if (original == null)
            return null;
        return new List<T>(original);
    }

    /// <summary>
    ///     对List类拓展，任意列表进行添加
    /// </summary>
    /// <param name="original"></param>
    /// <param name="addList"></param>
    /// <typeparam name="T"></typeparam>
    public static void AddRange<T>(this List<T> original, params List<T>[] addList)
    {
        foreach (var list in addList)
        {
            if (list.IsNullOrEmpty()) continue;

            original.AddRange(list);
        }
    }

    /// <summary>
    ///     对List类拓展，得到除了某几个元素的剩余元素
    /// </summary>
    /// <param name="original"></param>
    /// <param name="addList"></param>
    /// <typeparam name="T"></typeparam>
    public static List<T> GetRangeExcept<T>(this List<T> original, params T[] excepts)
    {
        var result = new List<T>();
        foreach (var o in original)
        {
            var findExcept = false;
            foreach (var except in excepts)
                if (o.Equals(except))
                    findExcept = true;

            if (!findExcept) result.Add(o);
        }

        return result;
    }

    /// <summary>
    ///     对List类拓展，依照排除条件对本列表进行剔除
    /// </summary>
    /// <param name="original"></param>
    /// <param name="addList"></param>
    /// <typeparam name="T"></typeparam>
    public static List<T> GetRangeExcept<T>(this List<T> original, Predicate<T> exceptCondition)
    {
        var result = new List<T>();
        foreach (var o in original)
            if (!exceptCondition(o))
                result.Add(o);

        return result;
    }

    /// <summary>
    ///     对List类拓展，依照排除条件对本列表进行剔除
    /// </summary>
    /// <param name="original"></param>
    /// <param name="addList"></param>
    /// <typeparam name="T"></typeparam>
    public static List<T> GetRange<T>(this List<T> original, Predicate<T> getCondition)
    {
        var result = new List<T>();
        foreach (var o in original)
            if (getCondition(o))
                result.Add(o);

        return result;
    }

    /// <summary>
    ///     对List类拓展，依照排除条件对本列表进行剔除
    /// </summary>
    /// <param name="original"></param>
    /// <param name="addList"></param>
    /// <typeparam name="T"></typeparam>
    public static List<T> Remove<T>(this List<T> original, Predicate<T> filter)
    {
        for (var i = original.Count - 1; i >= 0; i--)
            if (filter(original[i]))
                original.RemoveAt(i);

        return original;
    }

    /// <summary>
    ///     对List类拓展，依照排除条件对本列表进行剔除
    /// </summary>
    /// <param name="original"></param>
    /// <param name="addList"></param>
    /// <typeparam name="T"></typeparam>
    public static List<T> Except<T>(this List<T> original, Predicate<T> exceptCondition)
    {
        for (var i = original.Count - 1; i >= 0; i--)
            if (exceptCondition(original[i]))
                original.RemoveAt(i);

        return original;
    }


    /// <summary>
    ///     对List类拓展，得到最后一个列表元素
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static T GetLast<T>(this List<T> original) where T : class
    {
        return original.GetFromLast(0);
    }


    /// <summary>
    ///     对List类拓展，倒着寻找元素，需要为倒着的需要  0，1，2，3 =》 3，2，1，0
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static T GetFromLast<T>(this List<T> original, int lastIndex) where T : class
    {
        if (original == null || original.Count == 0 || original.Count - 1 - lastIndex < 0)
            return null;
        return original[original.Count - 1 - lastIndex];
    }

    public static List<T> _GetRange<T>(this List<T> original, int FirstIndex, int lastIndex) where T : class
    {
        return original.GetRange(FirstIndex, lastIndex - FirstIndex);
    }

    /// <summary>
    ///     对List类拓展，取最后x个元素
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static List<T> GetFromLastRange<T>(this List<T> original, int lastIndex) where T : class
    {
        if (original.Count < lastIndex)
        {
            Debug.LogError("Index out of range. Returning null.");
            return null;
        }

        var result = new List<T>();
        for (var i = 0; i < lastIndex; i++) result.Add(original.GetFromLast(i));

        return result;
    }

    public static GameObject Instance_cache(this Object original, GameObject o)
    {
        return Object.Instantiate(o);

        // return original;
    }

    /// <summary>
    ///     对List类拓展，取最后x个元素
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static List<T> GetDifferentList<T>(this List<T> original, List<T> Compare) where T : class
    {
        //
        var Output = new List<T>();
        //
        foreach (var o in original)
            if (!Compare.Contains(o))
                Output.Add(o);

        foreach (var o in Compare)
            if (!original.Contains(o))
                if (!Output.Contains(o))
                    Output.Add(o);

        return Output;
    }

    /// <summary>
    ///     对List类拓展，取得一个新的反序表，并不改动以前的表
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static List<T> GetReverse<T>(this List<T> original) where T : class
    {
        var result = new List<T>();
        result.AddRange(original);

        result.Reverse();
        return result;
    }


    public static int GetIndex<T>(this List<T> original, T Mark) where T : class
    {
        if (!original.Contains(Mark)) return -1;

        var count = 0;

        foreach (var o in original)
        {
            if (o == Mark) break;

            count++;
        }

        return count;
    }

    /// <summary>
    ///     对List类拓展，进行python方式切片
    /// </summary>
    /// <param name="Sorce"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static List<T> Slice<T>(this List<T> Sorce, int start, int end) where T : class
    {
        return Sorce.Skip(start).Take(end).ToList();
    }

    /// <summary>
    ///     对List类拓展，Take的时候不会超过最大长度
    /// </summary>
    /// <param name="Sorce"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static List<T> Take_safe<T>(this List<T> Sorce, int count) where T : class
    {
        if (Sorce == null) return new List<T>();

        if (count > Sorce.Count) count = Sorce.Count;

        return Sorce.Take(count).ToList();
    }

    /// <summary>
    ///     对List类拓展，Take的时候不会超过最大长度
    /// </summary>
    /// <param name="Sorce"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static List<T> TakeLast_safe<T>(this List<T> Sorce, int count) where T : class
    {
        if (count > Sorce.Count) count = Sorce.Count;

        return Sorce.TakeLast(count).ToList();
    }

    /// <summary>
    ///     给出一个列表,如果元数据包含其中任何一个元素,则返回true
    /// </summary>
    /// <param name="original"></param>
    /// <param name="targets"></param>
    /// <returns></returns>
    public static bool AnyContains(this string original, IEnumerable<string> targets)
    {
        return targets.Any(data => original.Contains(data));
    }

    /// <summary>
    ///     给出一个列表,如果元数据包含其中任何一个元素,则返回true
    /// </summary>
    /// <param name="original"></param>
    /// <param name="targets"></param>
    /// <returns></returns>
    public static bool AnyContains(this string original, params string[] targets)
    {
        return targets.Any(data => original.Contains(data));
    }

    //新拓展方法示意
    public class ExtendedList<T> : List<T>
    {
        public IEnumerable<T> this[int start, int end]
        {
            get => this.Skip(start).Take(end - start);
            set
            {
                var num = end - start;
                RemoveRange(start, Count - num > 0 ? num : 0);
                InsertRange(start, value);
            }
        }
    }

    /// <summary>
    ///     对List类拓展，查询此列表中有多少个该元素
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static int GetCountContains<T>(this List<T> original, T Same) where T : class
    {
        var output = 0;
        foreach (var o in original)
            if (o == Same)
                output++;

        return output;
    }

    /// <summary>
    ///     对List类拓展，合并其中相同的元素
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static List<T> MergeEqual<T>(this List<T> original) where T : class
    {
        var Output = new List<T>();

        foreach (var o in original.Where(o => !Output.Contains(o))) Output.Add(o);


        return Output;
    }

    /// <summary>
    ///     对List类拓展，合并其中相同的元素
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static void PrintS<T>(this List<T> original, string _Prefix = "") where T : class
    {
        var _output = _Prefix;

        foreach (var o in original)
            if (o != null)
                _output += "_" + o;

        //        Debug.Log(_output);
    }

    /// <summary>
    ///     判断该枚举是否在范围内  注意:该枚举类型需要有[Flags] 标注
    /// </summary>
    /// <param name="source">待比较的值</param>
    /// <param name="range">枚举范围</param>
    /// <returns></returns>
    public static bool IsIn(this Enum source, Enum range)
    {
        return (Convert.ToInt32(source) & Convert.ToInt32(range)) != 0;
        //也可写作return (Convert.ToInt32(source) & r) == Convert.ToInt32(source);
    }

    /// <summary>
    ///     对Transform类拓展，立即销毁所有子物体
    /// </summary>
    /// <param name="original"></param>
    public static void DestroyAllChildrenImmediate(this Transform original)
    {
        if (original == null)
        {
            Debug.LogErrorFormat("Parent object is null. Cannot destroy children.");
            return;
        }

#if UNITY_EDITOR
        var useDeferredDestroy = EditorApplication.isPlayingOrWillChangePlaymode;
#else
        var useDeferredDestroy = Application.isPlaying;
#endif

        for (var i = original.childCount - 1; i >= 0; i--)
        {
            if (original.GetChild(i) == null || original.GetChild(i).gameObject == null)
            {
                Debug.LogErrorFormat("Child {1} of parent {0} is null. Cannot destroy.", original.name, i);
                continue;
            }

            var child = original.GetChild(i).gameObject;
            if (useDeferredDestroy)
                Object.Destroy(child);
            else
                Object.DestroyImmediate(child);
        }
    }

    /// <summary>
    ///     对Transform类拓展，正常销毁所有子物体
    /// </summary>
    /// <param name="original"></param>
    public static void DestroyAllChildren(this Transform original)
    {
        if (original == null)
        {
            Debug.LogError("Input is null. Cannot destroy children.");
            return;
        }

        for (var i = original.childCount - 1; i >= 0; i--)
        {
            original.GetChild(i).gameObject.SetActive(false);
            Object.Destroy(original.GetChild(i).gameObject);
        }
    }

    /// <summary>
    ///     获得所有子对象
    /// </summary>
    /// <param name="original"></param>
    public static List<T> GetAllChildren<T>(this Transform original)
    {
        var list = new List<T>();
        for (var i = 0; i < original.childCount; i++)
            if (!list.Contains(original.GetChild(i).GetComponent<T>()))
                list.Add(original.GetChild(i).GetComponent<T>());

        return list;
    }

    public static void SetSiblingIndexIgnoreInActive(this Transform original, int index)
    {
        var temp = new List<Transform>();
        for (var i = 0; i < original.parent.childCount; i++)
        {
            if (!original.parent.GetChild(i).gameObject.activeSelf) continue;

            temp.Add(original.parent.GetChild(i));
        }

        temp.Remove(original);
        if (index >= temp.Count) index = temp.Count;

        temp.Insert(index, original);

        foreach (var transform in temp) transform.SetAsLastSibling();
    }

    /// <summary>
    ///     对Transform类拓展，设置所有子物体的父对象
    /// </summary>
    /// <param name="original"></param>
    public static void SetChildrenParent(this Transform original, Transform target)
    {
        for (var i = original.childCount - 1; i >= 0; i--) original.GetChild(i).SetParent(target);
    }

    /// <summary>
    ///     对Transform类拓展，在序号为Index的子物体上寻找指定组件
    /// </summary>
    /// <param name="original"></param>
    /// <param name="index"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static T GetComponentByChildIndex<T>(this Transform original, int index) where T : Component
    {
        if (original == null)
            return null;
        if (index > original.childCount - 1)
        {
            Debug.LogFormat("GameObject {0} has {1} children. Requested index {2} is out of range.", original.name,
                            original.childCount, index);
            return null;
        }

        return original.GetChild(index).GetComponent<T>();
    }

    /// <summary>
    ///     对List类进行拓展，判断List是否为空或数量为0
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static bool IsNullOrEmpty<T>(this IList<T> original)
    {
        if (original == null || original.Count == 0) return true;

        return false;
    }

    /// <summary>
    ///     对字符串进行缩进
    /// </summary>
    /// <param name="original"></param>
    /// <param name="count">缩进数量</param>
    /// <returns></returns>
    public static string Indent(this string original, int count)
    {
        var indent = "\u3000";
        var sb     = new StringBuilder();
        for (var i = 0; i < count; i++) sb.Append(indent);

        sb.Append(original);
        return sb.ToString();
    }

    /// <summary>
    ///     字符串反转
    /// </summary>
    /// <param name="original"></param>
    /// <returns></returns>
    public static string Reverse(this string original)
    {
        var temp                                            = "";
        for (var i = original.Length - 1; i >= 0; i--) temp += original[i];

        return temp;
    }

    /// <summary>
    ///     字符串反转
    /// </summary>
    /// <param name="original"></param>
    /// <returns></returns>
    public static string RemoveNumbers(this string original)
    {
        var temp = "";
        for (var i = original.Length - 1; i >= 0; i--)
            if (!(original[i] >= 48 && original[i] <= 57))
                temp += original[i];

        return temp;
    }


    /// <summary>
    ///     对List类进行拓展，分组并根据分组条件生成字典
    /// </summary>
    /// <param name="targetCardDatas"></param>
    /// <param name="d"></param>
    /// <typeparam name="T"></typeparam>
    /// <typeparam name="K"></typeparam>
    /// <returns></returns>
    public static Dictionary<K, List<T>> GroupByToDic<T, K>(this List<T> targetCardDatas, Func<T, K> d)
    {
        var groups = targetCardDatas.GroupBy(d);
        // 通过卡牌数据的NewCardName进行分组，以字典形式进行存储
        var result = new Dictionary<K, List<T>>();
        foreach (var group in groups)
        foreach (var data in group)
        {
            if (group.Key == null)
            {
                Debug.Log("Grouping failed: key selector returned null, cannot add null key to dictionary.");
                continue;
            }

            if (!result.ContainsKey(group.Key)) result.Add(group.Key, new List<T>());

            result[group.Key].Add(data);
        }

        return result;
    }


    public static Canvas FindCanvas(this RectTransform original)
    {
        // 从此UI向上寻找最远的Canvas
        var    parentTrans = original.parent;
        Canvas result      = null;

        while (parentTrans != null)
        {
            var canvasSelf                 = parentTrans.GetComponent<Canvas>();
            if (canvasSelf != null) result = canvasSelf;

            parentTrans = parentTrans.parent;
        }

        return result;
    }

    /// <summary>
    ///     对List类拓展乱序
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    public static List<T> RandomList<T>(this List<T> original)
    {
        if (original == null || original.Count <= 1) return original;
        for (var i = original.Count - 1; i > 0; i--)
        {
            var j = Random.Range(0, i + 1);
            (original[i], original[j]) = (original[j], original[i]);
        }

        return original;
    }

    /// <summary>
    ///     对List类拓展，交换两个Index上的元素
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    public static List<T> ChangeByIndex<T>(this List<T> original, int indexA, int indexB)
    {
        var a = original[indexA];
        var b = original[indexB];
        original[indexA] = b;
        original[indexB] = a;

        return original;
    }

    /// <summary>
    ///     对List类拓展乱序
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    public static T GetRandomElement<T>(this List<T> original)
    {
        if (original.IsNullOrEmpty()) return default;
        var randomValue = Random.Range(0, original.Count);
        return original[randomValue];
    }

    /// <summary>
    ///     对List类拓展乱序，并返回一个新的指定数量的数组
    /// </summary>
    /// <param name="original"></param>
    /// <typeparam name="T"></typeparam>
    public static List<T> GetRandomList<T>(this List<T> original, int returnCount)
    {
        var temp   = new List<T>(original);
        var result = temp.RandomList();
        if (returnCount == result.Count) return result;

        if (returnCount > result.Count)
        {
            Debug.LogWarning("Warning: requested more random elements than the array length.");
            return result;
        }

        return result.GetRange(0, returnCount);
    }

    public static T GetListMore<T>(this List<T> original) //获取list中出现最多的元素
    {
        if (original.IsNullOrEmpty()) return default;

        T   result   = default;
        var maxCount = 0;
        var tempDic  = new Dictionary<T, int>();
        if (original.Count == 1)
            return original[0];
        foreach (var o in original)
            if (tempDic.ContainsKey(o))
            {
                ++tempDic[o];
                if (maxCount < tempDic[o])
                {
                    maxCount = tempDic[o];
                    result   = o;
                }
            }
            else
            {
                tempDic.Add(o, 1);
            }

        var maxValue = int.MinValue;
        foreach (var o in tempDic)
            if (o.Value > maxValue)
            {
                result   = o.Key;
                maxValue = o.Value;
            }
            else if (o.Value == maxValue)
            {
                result = default;
            }

        return result;
    }


    #region Color Extensions

    /// <summary>
    ///     对Color类拓展，变灰
    /// </summary>
    /// <param name="original"></param>
    /// <returns></returns>
    public static Color GetGrayColor(this Color original)
    {
        var result = original * new Color(0.299f, 0.587f, 0.114f);
        return result;
    }

    /// <summary>
    ///     对Color类拓展，alpha变为0
    /// </summary>
    /// <param name="original"></param>
    /// <returns></returns>
    public static Color GetAlphaTo0(this Color original)
    {
        var result = new Color(original.r, original.g, original.b, 0);
        return result;
    }

    /// <summary>
    ///     对Color类拓展，alpha变为1
    /// </summary>
    /// <param name="original"></param>
    /// <returns></returns>
    public static Color GetAlphaTo1(this Color original)
    {
        var result = new Color(original.r, original.g, original.b, 1);
        return result;
    }

    /// <summary>
    ///     对Color类拓展，alpha变为1
    /// </summary>
    /// <param name="original"></param>
    /// <returns></returns>
    public static Color GetAlphaToDot5(this Color original)
    {
        var result = new Color(original.r, original.g, original.b, 0.5f);
        return result;
    }

    /// <summary>
    ///     设置颜色的R值
    /// </summary>
    public static Color SetR(this Color original, float r)
    {
        r = Mathf.Clamp01(r);
        var result = new Color(r, original.g, original.b, original.a);
        return result;
    }

    /// <summary>
    ///     设置颜色的R值
    /// </summary>
    public static Color SetG(this Color original, float g)
    {
        g = Mathf.Clamp01(g);
        var result = new Color(original.r, g, original.b, original.a);
        return result;
    }

    /// <summary>
    ///     设置颜色的R值
    /// </summary>
    public static Color SetB(this Color original, float b)
    {
        b = Mathf.Clamp01(b);
        var result = new Color(original.r, original.g, b, original.a);
        return result;
    }

    /// <summary>
    ///     设置颜色的R值
    /// </summary>
    public static Color SetA(this Color original, float a)
    {
        a = Mathf.Clamp01(a);
        var result = new Color(original.r, original.g, original.b, a);
        return result;
    }

    #endregion

    #region Project Extensions

    public static int ToInt(this string origin)
    {
        return int.Parse(origin);
    }

    /// <summary>
    ///     四舍五入
    /// </summary>
    public static int FloatToIntRounding(this float origin)
    {
        var str = origin.ToString(CultureInfo.InvariantCulture).Split('.');
        var t   = "";
        t = str.Length > 1 ? "0." + str[1] : "0";
        var num = Convert.ToDouble(t);
        if (num >= 0.5) return Convert.ToInt32(str[0]) + 1;

        return Convert.ToInt32(str[0]);
    }

    public static string SetLevel(this string origin, int n)
    {
        return $"Lv:{n}";
    }

    public static string[] CustomSplit(this string origin)
    {
        return origin.Split(new[] { '\n', ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
    }

    public static bool IsPlayer(this CharacterData origin)
    {
        return origin.f_CharacterType == "Player";
    }

    public static bool IsNpc(this CharacterData origin)
    {
        return origin.f_CharacterType == "Npc";
    }

    public static bool IsBoss(this CharacterData origin)
    {
        return origin.f_CharacterType == "Boss";
    }

    #endregion

    #endregion
}
