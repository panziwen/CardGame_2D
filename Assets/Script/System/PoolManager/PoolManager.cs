using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

public static class PoolManager
{
    private sealed class PoolBucket
    {
        public readonly Stack<Component> Items = new();
        public          Transform        Root;
    }

    private sealed class PoolRuntime : MonoBehaviour
    {
        private struct DelayedRecycleEntry
        {
            public Component Instance;
            public float     DueTime;
        }

        private readonly List<DelayedRecycleEntry> delayedRecycles = new(128);

        public void ScheduleRecycle(Component instance, float delaySeconds)
        {
            if (instance == null) return;

            if (delaySeconds <= 0f)
            {
                Recycle(instance);
                return;
            }

            var due = Time.unscaledTime + delaySeconds;
            var id  = instance.GetInstanceID();
            for (var i = 0; i < delayedRecycles.Count; i++)
            {
                var entry = delayedRecycles[i];
                if (entry.Instance == null) continue;
                if (entry.Instance.GetInstanceID() != id) continue;
                entry.DueTime       = due;
                delayedRecycles[i]  = entry;
                return;
            }

            delayedRecycles.Add(new DelayedRecycleEntry
            {
                Instance = instance,
                DueTime  = due
            });
        }

        private void Update()
        {
            if (delayedRecycles.Count == 0) return;

            var now = Time.unscaledTime;
            for (var i = delayedRecycles.Count - 1; i >= 0; i--)
            {
                var entry = delayedRecycles[i];
                if (entry.Instance == null || now < entry.DueTime) continue;

                delayedRecycles.RemoveAt(i);
                if (entry.Instance != null &&
                    entry.Instance.gameObject != null &&
                    entry.Instance.gameObject.activeInHierarchy)
                {
                    Recycle(entry.Instance);
                }
            }
        }
    }

    private static readonly Dictionary<int, PoolBucket> _buckets = new();
    private static          PoolRuntime                  _runtime;
    private static          Transform                    _root;

    private static void EnsureRuntime()
    {
        if (_runtime != null) return;

        var go = new GameObject("[PoolManager]");
        Object.DontDestroyOnLoad(go);
        _runtime = go.AddComponent<PoolRuntime>();
        _root    = go.transform;
    }

    private static PoolBucket GetOrCreateBucket(Component prefab)
    {
        EnsureRuntime();
        var key = prefab.GetInstanceID();
        if (_buckets.TryGetValue(key, out var bucket))
            return bucket;

        bucket = new PoolBucket
        {
            Root = CreateBucketRoot(prefab.name)
        };
        _buckets[key] = bucket;
        return bucket;
    }

    private static Transform CreateBucketRoot(string prefabName)
    {
        var go = new GameObject($"Pool<{prefabName}>");
        go.transform.SetParent(_root, false);
        return go.transform;
    }

    private static void BindPoolIdentity(Component instance, Component prefab)
    {
        if (instance == null || prefab == null) return;
        var identity = instance.GetComponent<PooledObject>();
        if (identity == null)
            identity = instance.gameObject.AddComponent<PooledObject>();
        identity.PrefabId = prefab.GetInstanceID();
    }

    private static bool TryGetBucket(Component instance, out PoolBucket bucket)
    {
        bucket = null;
        if (instance == null) return false;
        var identity = instance.GetComponent<PooledObject>();
        if (identity == null) return false;
        return _buckets.TryGetValue(identity.PrefabId, out bucket);
    }

    public static T Spawn<T>(T prefab, Transform parent = null, bool worldPositionStays = false)
        where T : Component
    {
        if (prefab == null) return null;

        var bucket = GetOrCreateBucket(prefab);
        T   item   = null;
        while (bucket.Items.Count > 0 && item == null)
            item = bucket.Items.Pop() as T;

        if (item == null)
        {
            item = Object.Instantiate(prefab);
            BindPoolIdentity(item, prefab);
        }

        item.transform.SetParent(parent, worldPositionStays);
        item.gameObject.SetActive(true);
        if (item is IPoolable poolable)
            poolable.OnSpawnedFromPool();
        return item;
    }

    public static GameObject Spawn(GameObject prefab, Transform parent = null, bool worldPositionStays = false)
    {
        if (prefab == null) return null;
        var tr = Spawn(prefab.transform, parent, worldPositionStays);
        return tr != null ? tr.gameObject : null;
    }

    public static void Recycle(Component instance)
    {
        if (instance == null) return;
        EnsureRuntime();

        if (!TryGetBucket(instance, out var bucket))
        {
            Object.Destroy(instance.gameObject);
            return;
        }

        if (instance is IPoolable poolable)
            poolable.OnRecycledToPool();

        instance.transform.SetParent(bucket.Root, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale    = Vector3.one;
        instance.gameObject.SetActive(false);
        bucket.Items.Push(instance);
    }

    public static void Recycle(GameObject instance)
    {
        if (instance == null) return;
        Recycle(instance.transform);
    }

    public static void RecycleAfter(Component instance, float delaySeconds)
    {
        if (instance == null) return;
        EnsureRuntime();
        _runtime.ScheduleRecycle(instance, delaySeconds);
    }

    public static void RecycleAfter(GameObject instance, float delaySeconds)
    {
        if (instance == null) return;
        RecycleAfter(instance.transform, delaySeconds);
    }

    public static void Prewarm<T>(T prefab, int count) where T : Component
    {
        if (prefab == null || count <= 0) return;
        var bucket = GetOrCreateBucket(prefab);
        for (var i = 0; i < count; i++)
        {
            var item = Object.Instantiate(prefab);
            BindPoolIdentity(item, prefab);
            if (item is IPoolable poolable)
                poolable.OnRecycledToPool();
            item.transform.SetParent(bucket.Root, false);
            item.gameObject.SetActive(false);
            bucket.Items.Push(item);
        }
    }

    public static void Prewarm(GameObject prefab, int count)
    {
        if (prefab == null || count <= 0) return;
        Prewarm(prefab.transform, count);
    }

}
