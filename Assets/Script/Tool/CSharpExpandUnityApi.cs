using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public static partial class CSharpExpand
{
    #region UnityAPI Extensions

    public static Vector3 GetNavMeshRandomPos(this GameObject obj)
    {
        var navMeshData = NavMesh.CalculateTriangulation();

        var t = Random.Range(0, navMeshData.indices.Length - 3);

        // 利用插值取三个点构成的三角形内的随机点
        var point = Vector3.Lerp(navMeshData.vertices[navMeshData.indices[t]],
                                 navMeshData.vertices[navMeshData.indices[t + 1]], Random.value);
        point = Vector3.Lerp(point, navMeshData.vertices[navMeshData.indices[t + 2]], Random.value);

        return point;
    }

    public static void AddMaterial(this MeshRenderer original, Material targetMaterial)
    {
        var materials = original.materials.ToList();
        materials.Add(targetMaterial);
        original.materials = materials.ToArray();
    }

    public static void RemoveMater(this MeshRenderer original, Material targetMaterial)
    {
        var materials = original.materials.ToList();
        materials.Remove(targetMaterial);
        original.materials = materials.ToArray();
    }

    public static void ResetLocalTrans(this Transform original)
    {
        original.localRotation = Quaternion.identity;
        original.localPosition = Vector3.zero;
        original.localScale    = Vector3.one;
    }

    public static void SetAllChildrenLayer(this GameObject original, int layer)
    {
        foreach (var o in original.GetComponentsInChildren<Transform>()) o.gameObject.layer = layer;
    }

    public static Vector3 GetRelativeRandomPos(this Bounds bounds, int randomSeed = 0)
    {
        var dis = bounds.max - bounds.min;
        var min = -dis / 2;
        var max = dis  / 2;
        if (randomSeed == 0)
            return new Vector3(Random.Range(min.x, max.x), Random.Range(min.y, max.y),
                               Random.Range(min.z, max.z));

        var seededRandom = new System.Random(randomSeed);
        return new Vector3(
                           Mathf.Lerp(min.x, max.x, (float)seededRandom.NextDouble()),
                           Mathf.Lerp(min.y, max.y, (float)seededRandom.NextDouble()),
                           Mathf.Lerp(min.z, max.z, (float)seededRandom.NextDouble()));
    }

    public static Vector3 GetWorldRandomPos(this Bounds bounds, int randomSeed = 0)
    {
        var min = bounds.min;
        var max = bounds.max;
        if (randomSeed == 0)
            return new Vector3(Random.Range(min.x, max.x), Random.Range(min.y, max.y),
                               Random.Range(min.z, max.z));

        var seededRandom = new System.Random(randomSeed);
        return new Vector3(
                           Mathf.Lerp(min.x, max.x, (float)seededRandom.NextDouble()),
                           Mathf.Lerp(min.y, max.y, (float)seededRandom.NextDouble()),
                           Mathf.Lerp(min.z, max.z, (float)seededRandom.NextDouble()));
    }


    public static Vector3Int ToInt(this Vector3 origin)
    {
        var x = origin.x;
        var y = origin.y;
        var z = origin.z;

        // 获取整数部分
        var xInt = Value(x);
        var yInt = Value(y);
        var zInt = Value(z);
        return new Vector3Int(xInt, yInt, zInt);

        int Value(float __v)
        {
            var integerPart                     = Mathf.FloorToInt(__v);
            var decimalPart                     = __v - integerPart;
            if (decimalPart > 0.5f) integerPart += 1;

            return integerPart;
        }
    }

    public static void PS(this RectTransform original, List<GameObject> all = null)
    {
        if (all == null)
        {
            all = new List<GameObject>();
            for (var i = 0; i < original.childCount; i++) all.Add(original.GetChild(i).gameObject);
        }

        if (all.Count <= 0) return;
        var cellTrans = (RectTransform)all[0].transform;
        original.sizeDelta = new Vector2(original.sizeDelta.x, cellTrans.sizeDelta.y * (all.Count + 1));
    }

    // 判断两个列表内容是否相同（无序）
    public static bool AreListsEqual<T>(this List<T> origin, List<T> list2)
    {
        // 如果列表长度不一致，则必定不相同
        if (origin.Count != list2.Count) return false;

        // 转换为 HashSet 比较，无序去重比较
        var set1 = new HashSet<T>(origin);
        var set2 = new HashSet<T>(list2);

        return set1.SetEquals(set2);
    }

    public static List<T> EnumToList<T>() where T : Enum
    {
        return new List<T>(Enum.GetValues(typeof(T)) as T[]);
    }

    private static List<Vector2Int> GetShortestPath(Dictionary<Vector2Int, Vector2Int> parent, Vector2Int start,
                                                    Vector2Int                         end)
    {
        var path    = new List<Vector2Int>();
        var current = end;

        while (current != start)
        {
            path.Add(current);
            current = parent[current];
        }

        path.Reverse(); // 路径需要反转，从起点到终点
        return path;
    }

    private static readonly Dictionary<Type, List<Component>> _SceneTypeMap = new();

    public static string GetScenePath(GameObject obj)
    {
        if (obj == null) Debug.LogWarning("Input object is null. Cannot find path.");

        var tempTimes  = 0;
        var parents    = new List<Transform>();
        var targetObj  = obj.transform;
        var tempTarget = targetObj;
        if (tempTarget == null) return string.Empty;

        while (tempTarget.parent != null && tempTimes < 100)
        {
            parents.Insert(0, tempTarget.parent);
            tempTarget = tempTarget.parent;
            tempTimes++;
        }

        if (tempTimes == 100) Debug.LogError("Infinite loop detected.");

        var stringBuilder = new StringBuilder();
        foreach (var parent in parents)
        {
            stringBuilder.Append(parent.name);
            stringBuilder.Append("/");
        }

        stringBuilder.Append(targetObj.name);
        return stringBuilder.ToString();
    }

    public static Dictionary<Type, List<Component>> GetSceneTypeMap(bool refresh = false, bool findInactive = true)
    {
        if (refresh || _SceneTypeMap.Count == 0)
        {
            _SceneTypeMap.Clear();

            foreach (var monoObj in Object.FindObjectsOfType<Transform>(findInactive))
            foreach (var component in monoObj.GetComponents<Component>())
            {
                if (component == null)
                {
                    Debug.LogWarning($"Object {monoObj.name} has no component. Path: {GetScenePath(monoObj.gameObject)}",
                                     monoObj.gameObject);
                    continue;
                }

                if (!_SceneTypeMap.ContainsKey(component.GetType()))
                    _SceneTypeMap.Add(component.GetType(), new List<Component>());

                _SceneTypeMap[component.GetType()].Add(component);
            }
        }

        return _SceneTypeMap;
    }

    public static void AddSceneTypeMap(Type type, Component ins)
    {
        if (!_SceneTypeMap.ContainsKey(type)) _SceneTypeMap.Add(type, new List<Component>());

        _SceneTypeMap[type].Add(ins);
    }

    public static List<Type> GetAllSingletonTypes()
    {
        var baseSingle = typeof(CustomSingleton<>);
        var types = baseSingle.Assembly.GetTypes().ToList()
                              .FindAll(data => data.BaseType != null && data.BaseType.Name == baseSingle.Name);

        return types;
    }

    // [MenuItem("工具集/单例帮助/刷新场景中的所有单例组件，过时", priority = 1)]
    // public static void CopyAllSingletonScripts()
    // {
    //     // 将场景中的所有单例脚本刷新，用于使其Awake函数优先调用，防止其他模块调用单例时单例脚本还没有赋值
    //     List<Type> types = GetAllSingletonTypes();
    //
    //     var typeMap = GetSceneTypeMap();
    //     foreach (Type type in types)
    //     {
    //         typeMap.TryGetValue(type, out List<Component> components);
    //
    //         if (components.IsNullOrEmpty())
    //         {
    //             // Debug.Log($"场景中没有类型为【{type.Name}】的单例");
    //         }
    //         else
    //         {
    //             if (components.Count > 1)
    //             {
    //                 Debug.LogError($"场景中存在【{components.Count}】个类型为【{type}】的单例对象");
    //                 foreach (Component component in components)
    //                 {
    //                     Debug.LogError($"类型为【{type.Name}】的单例，路径为【{GetScenePath(component.gameObject)}】",
    //                         component.gameObject);
    //                 }
    //             }
    //             else
    //             {
    //                 Debug.Log($"场景中存在类型为【{type.Name}】的单例", components[0].gameObject);
    //             }
    //
    //             foreach (Component component in components)
    //             {
    //                 GameObject target = component.gameObject;
    //                 ComponentUtility.CopyComponent(component);
    //                 ComponentUtility.PasteComponentAsNew(target);
    //                 UnityEngine.Object.DestroyImmediate(component);
    //                 EditorUtility.SetDirty(target);
    //             }
    //         }
    //     }
    // }
    //
    // [MenuItem("工具集/单例帮助/查找场景中含有单例类的公共字段的组件", priority = 1)]
    // public static void FindClassHasSingleVariableInScene()
    // {
    //     List<Type> types = GetAllSingletonTypes();
    //
    //     var typeMap = GetSceneTypeMap();
    //     foreach (Type type in typeMap.Keys)
    //     {
    //         FieldInfo[] allFieldInfos =
    //             type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
    //
    //         List<FieldInfo> allSingletonFieldInfos =
    //             allFieldInfos.ToList().FindAll(data => types.Contains(data.FieldType));
    //         if (allSingletonFieldInfos.IsNullOrEmpty() == false)
    //         {
    //             foreach (FieldInfo fieldInfo in allSingletonFieldInfos)
    //             {
    //                 Debug.Log($"类【{type.Name}】中含有单例类的公有字段，字段名称为【{fieldInfo.Name}】，对应单例类为【{fieldInfo.FieldType}】");
    //             }
    //         }
    //     }
    // }

    public static void OutputRunFuncTime(Action func)
    {
        var timer = Stopwatch.StartNew();

        func.Invoke();

        timer.Stop();

        Debug.Log($"Method time: {timer.Elapsed.TotalMilliseconds} ms.");
    }

    public static void SafeWhile(Func<bool> condition, Action content, int maxCount = 100)
    {
        var curCount = 0;
        while (curCount < maxCount && (condition == null ? true : condition.Invoke()))
        {
            content?.Invoke();
            curCount++;
        }
    }

    #endregion
}
