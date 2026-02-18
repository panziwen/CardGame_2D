using UnityEngine;

public static class EffectPool
{
    public static GameObject Play(GameObject effectPrefab, Vector3 position, Quaternion rotation,
                                  Transform  parent = null, float recycleDelay = -1f)
    {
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

