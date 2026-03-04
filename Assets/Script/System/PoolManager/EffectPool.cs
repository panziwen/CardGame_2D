using System;
using UnityEngine;

public sealed class EffectParticleCache : MonoBehaviour
{
    public ParticleSystem[] Particles         = Array.Empty<ParticleSystem>();
    public float            EstimatedLifetime = 0.25f;

    public void EnsureBuilt()
    {
        if (Particles != null && Particles.Length > 0) return;

        Particles         = GetComponentsInChildren<ParticleSystem>(true);
        EstimatedLifetime = EffectPool.EstimateLifeTime(Particles, 0.25f);
    }
}

public static class EffectPool
{
    public static GameObject Play(GameObject effectPrefab,  Vector3 position, Quaternion rotation,
                                  Transform  parent = null, float   recycleDelay = -1f)
    {
        if (!FxSwitch.AllowVfx()) return null;
        if (effectPrefab == null) return null;

        var go = PoolManager.Spawn(effectPrefab, parent);
        if (go == null) return null;

        var tr = go.transform;
        tr.position = position;
        tr.rotation = rotation;

        var cache     = GetOrBuildCache(go);
        var particles = cache.Particles;
        for (var i = 0; i < particles.Length; i++)
        {
            var ps = particles[i];
            if (ps == null) continue;
            ps.Clear(true);
            ps.Play(true);
        }

        if (recycleDelay < 0f)
            recycleDelay = cache.EstimatedLifetime;

        PoolManager.RecycleAfter(go, recycleDelay);
        return go;
    }

    public static GameObject PlayAttached(GameObject effectPrefab,  Transform parent, Vector3 localPosition,
                                          Quaternion localRotation, float     recycleDelay = -1f)
    {
        if (!FxSwitch.AllowVfx()) return null;
        if (effectPrefab == null || parent == null) return null;

        var go = PoolManager.Spawn(effectPrefab, parent);
        if (go == null) return null;

        var tr = go.transform;
        tr.localPosition = localPosition;
        tr.localRotation = localRotation;
        tr.localScale    = Vector3.one;

        var cache     = GetOrBuildCache(go);
        var particles = cache.Particles;
        for (var i = 0; i < particles.Length; i++)
        {
            var ps = particles[i];
            if (ps == null) continue;
            ps.Clear(true);
            ps.Play(true);
        }

        if (recycleDelay < 0f)
            recycleDelay = cache.EstimatedLifetime;

        PoolManager.RecycleAfter(go, recycleDelay);
        return go;
    }

    private static EffectParticleCache GetOrBuildCache(GameObject go)
    {
        var cache = go.GetComponent<EffectParticleCache>();
        if (cache == null)
            cache = go.AddComponent<EffectParticleCache>();

        cache.EnsureBuilt();
        return cache;
    }

    public static float EstimateLifeTime(ParticleSystem[] particles, float fallback)
    {
        if (particles == null || particles.Length == 0) return fallback;

        var maxLife = 0f;
        for (var i = 0; i < particles.Length; i++)
        {
            var ps = particles[i];
            if (ps == null) continue;
            var main                    = ps.main;
            var life                    = main.duration + main.startLifetime.constantMax;
            if (life > maxLife) maxLife = life;
        }

        return maxLife > 0f ? maxLife : fallback;
    }
}

public static class FxSwitch
{
    private static GameOperation _gameOperation;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInjectedReferences()
    {
        _gameOperation = null;
    }

    public static void Configure(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
    }

    public static bool AllowVfx()
    {
        var op = ResolveOperation();
        return op == null || op.EnableVfx;
    }

    public static bool AllowTextFx()
    {
        var op = ResolveOperation();
        return op == null || op.EnableTextFx;
    }

    private static GameOperation ResolveOperation()
    {
        if (_gameOperation != null)
            return _gameOperation;

        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.gameOperation != null)
            return manager.gameOperation;
        return null;
    }
}
