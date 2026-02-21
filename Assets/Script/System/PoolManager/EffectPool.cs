using UnityEngine;

public static class EffectPool
{
    public static GameObject Play(GameObject effectPrefab, Vector3 position, Quaternion rotation,
                                  Transform  parent = null, float recycleDelay = -1f)
    {
        if (!FxSwitch.AllowVfx()) return null;
        if (effectPrefab == null) return null;

        var go = PoolManager.Spawn(effectPrefab, parent);
        if (go == null) return null;

        var tr = go.transform;
        tr.position = position;
        tr.rotation = rotation;

        var particles = go.GetComponentsInChildren<ParticleSystem>(true);
        for (var i = 0; i < particles.Length; i++)
        {
            var ps = particles[i];
            if (ps == null) continue;
            ps.Clear(true);
            ps.Play(true);
        }

        if (recycleDelay < 0f)
            recycleDelay = EstimateLifeTime(particles, 1.0f);

        PoolManager.RecycleAfter(go, recycleDelay);
        return go;
    }

    public static GameObject PlayAttached(GameObject effectPrefab, Transform parent, Vector3 localPosition,
                                          Quaternion localRotation, float recycleDelay = -1f)
    {
        if (!FxSwitch.AllowVfx()) return null;
        if (effectPrefab == null || parent == null) return null;

        var go = PoolManager.Spawn(effectPrefab, parent);
        if (go == null) return null;

        var tr = go.transform;
        tr.localPosition = localPosition;
        tr.localRotation = localRotation;
        tr.localScale    = Vector3.one;

        var particles = go.GetComponentsInChildren<ParticleSystem>(true);
        for (var i = 0; i < particles.Length; i++)
        {
            var ps = particles[i];
            if (ps == null) continue;
            ps.Clear(true);
            ps.Play(true);
        }

        if (recycleDelay < 0f)
            recycleDelay = EstimateLifeTime(particles, 1.0f);

        PoolManager.RecycleAfter(go, recycleDelay);
        return go;
    }

    private static float EstimateLifeTime(ParticleSystem[] particles, float fallback)
    {
        if (particles == null || particles.Length == 0) return fallback;

        var maxLife = 0f;
        for (var i = 0; i < particles.Length; i++)
        {
            var ps = particles[i];
            if (ps == null) continue;
            var main = ps.main;
            var life = main.duration + main.startLifetime.constantMax;
            if (life > maxLife) maxLife = life;
        }

        return maxLife > 0f ? maxLife : fallback;
    }
}

public static class FxSwitch
{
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
        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.gameOperation != null)
            return manager.gameOperation;
        return GameOperation.I;
    }
}
