using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class CustomSingleton<T> : Mono
    where T : Component
{
    private static T                                 _instance;
    private static Dictionary<Type, List<Component>> _SceneTypeMapCache;

    public static T I
    {
        get
        {
            if (_instance == null)
            {
                if (_SceneTypeMapCache == null) _SceneTypeMapCache = CSharpExpand.GetSceneTypeMap();

                if (_SceneTypeMapCache.TryGetValue(typeof(T), out var components))
                {
                    foreach (var o in components)
                    {
                        _instance = (T)o;
                        break;
                    }
                }
                else
                {
                    _SceneTypeMapCache = CSharpExpand.GetSceneTypeMap(true);
                    if (_SceneTypeMapCache.TryGetValue(typeof(T), out var refreshComponents))
                        foreach (var o in refreshComponents)
                        {
                            _instance = (T)o;
                            break;
                        }
                }
            }

            return _instance;
        }
        set => _instance = value;
    }

    protected virtual void __init__()
    {
    }

    public virtual string PrName()
    {
        return typeof(T).Name;
    }

    public string PrSName()
    {
        throw new NotImplementedException();
    }
}