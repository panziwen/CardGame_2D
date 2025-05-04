using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 通用单例基类：先尝试从场景组件缓存拿实例，找不到时动态创建并跨场景常驻。
/// 自动在首次就绪后调用 __init__()，并在场景切换时重置缓存。
/// </summary>
public abstract class CustomSingleton<T> : MonoBehaviour where T : Component
{
    // 静态实例引用
    private static T _instance;

    // 缓存：Type → 场景中所有同类型组件
    private static Dictionary<Type, List<Component>> _sceneTypeMapCache;

    // 锁对象，以防多线程并发访问
    private static readonly object _lock = new object();

    /// <summary>
    /// 访问器：拿到单例，可能触发场景扫描或动态创建。
    /// </summary>
    public static T I
    {
        get
        {
            // double-checked locking
            if (_instance == null)
            {
                lock (_lock)
                {
                    if (_instance == null)
                    {
                        // 确保缓存已加载
                        if (_sceneTypeMapCache == null)
                            _sceneTypeMapCache = CSharpExpand.GetSceneTypeMap();

                        // 尝试从缓存中取
                        if (_sceneTypeMapCache.TryGetValue(typeof(T), out var list) && list.Count > 0)
                        {
                            _instance = list[0] as T;
                        }
                        else
                        {
                            // 缓存不足，尝试刷新一次
                            _sceneTypeMapCache = CSharpExpand.GetSceneTypeMap(true);
                            if (_sceneTypeMapCache.TryGetValue(typeof(T), out var refreshed) && refreshed.Count > 0)
                                _instance = refreshed[0] as T;
                        }

                        // 如果依旧没找到，则动态创建
                        if (_instance == null)
                        {
                            var go = new GameObject(typeof(T).Name);
                            _instance = go.AddComponent<T>();
                        }

                        // 保证跨场景常驻
                        DontDestroyOnLoad(_instance.gameObject);

                        // 调用初始化钩子
                        if (_instance is CustomSingleton<T> singleton)
                        {
                            singleton.__init__();
                        }

                        // 订阅场景切换事件，用于清空缓存
                        SceneManager.sceneLoaded -= OnSceneChanged;
                        SceneManager.sceneUnloaded -= OnSceneChanged;
                        SceneManager.sceneLoaded += OnSceneChanged;
                        SceneManager.sceneUnloaded += OnSceneChanged;
                    }
                }
            }

            return _instance;
        }
        private set { _instance = value; }
    }

    /// <summary>
    /// 可被子类重写，用于在单例首次就绪后做自定义初始化。
    /// </summary>
    protected virtual void __init__()
    {
    }

    /// <summary>
    /// 场景加载/卸载时触发，清空类型缓存，下次访问 I 会重扫场景。
    /// </summary>
    private static void OnSceneChanged(Scene scene, LoadSceneMode mode)
    {
        _sceneTypeMapCache = null;
    }

    private static void OnSceneChanged(Scene scene) => OnSceneChanged(scene, LoadSceneMode.Single);

    /// <summary>
    /// 当该组件被销毁时，清理静态引用，避免残留死链。
    /// </summary>
    protected virtual void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
            // 同时取消订阅，避免内存泄漏
            SceneManager.sceneLoaded -= OnSceneChanged;
            SceneManager.sceneUnloaded -= OnSceneChanged;
        }
    }

    /// <summary>
    /// 默认返回类名，可在子类重写以提供自定义显示名。
    /// </summary>
    public virtual string PrName()
    {
        return typeof(T).Name;
    }

    // 其他工具方法可按需添加...
}