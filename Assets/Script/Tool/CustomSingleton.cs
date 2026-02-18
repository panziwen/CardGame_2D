using UnityEngine;

internal static class SingletonSessionState
{
    internal static int SessionToken { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void OnSubsystemRegistration()
    {
        SessionToken++;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void OnBeforeSceneLoad()
    {
        SessionToken++;
    }
}

public abstract class CustomSingleton<T> : MonoBehaviour where T : Component
{
    private static T _instance;
    private static readonly object _lock = new();
    private static bool _isShuttingDown;
    private static bool _quitHookRegistered;
    private static int _knownSessionToken = int.MinValue;

    public static T I
    {
        get
        {
            EnsureSessionState();

            if (_isShuttingDown && Application.isPlaying)
                _isShuttingDown = false;

            if (IsValid(_instance))
                return _instance;

            if (_isShuttingDown)
                return null;

            lock (_lock)
            {
                if (_isShuttingDown && Application.isPlaying)
                    _isShuttingDown = false;

                if (IsValid(_instance))
                    return _instance;

                if (_isShuttingDown)
                    return null;

                _instance = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
                if (!IsValid(_instance))
                {
                    if (!Application.isPlaying || ShouldBlockAutoCreate())
                        return null;

                    var go = new GameObject(typeof(T).Name);
                    _instance = go.AddComponent<T>();
                    LogAutoCreateIfNeeded();
                }

                if (IsValid(_instance))
                {
                    _isShuttingDown = false;

                    var go = _instance.gameObject;
                    if (Application.isPlaying &&
                        go != null &&
                        go.scene.IsValid() &&
                        go.scene.isLoaded &&
                        go.scene.name != "DontDestroyOnLoad")
                    {
                        DontDestroyOnLoad(_instance.gameObject);
                    }

                    if (_instance is CustomSingleton<T> singleton)
                        singleton.__init__();
                }
            }

            return _instance;
        }
    }

    public static bool TryGetExisting(out T instance)
    {
        EnsureSessionState();
        instance = IsValid(_instance) ? _instance : null;
        return instance != null;
    }

    protected virtual void OnApplicationQuit()
    {
        _isShuttingDown = true;
    }

    protected virtual void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    protected virtual void __init__()
    {
    }

    public virtual string PrName()
    {
        return typeof(T).Name;
    }

    private static bool IsValid(T target)
    {
        return target != null;
    }

    private static void EnsureSessionState()
    {
        var currentToken = SingletonSessionState.SessionToken;
        if (_knownSessionToken == currentToken) return;

        _knownSessionToken = currentToken;
        _instance = null;
        _isShuttingDown = false;

        RegisterQuitHook();
    }

    private static bool ShouldBlockAutoCreate()
    {
        if (_isShuttingDown) return true;

#if UNITY_EDITOR
        if (!UnityEditor.EditorApplication.isPlaying ||
            UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode == false)
            return true;
#endif
        return false;
    }

    private static void RegisterQuitHook()
    {
        if (_quitHookRegistered) return;
        _quitHookRegistered = true;
        Application.quitting += OnApplicationQuitting;
    }

    private static void OnApplicationQuitting()
    {
        _isShuttingDown = true;
    }

    private static void LogAutoCreateIfNeeded()
    {
#if UNITY_EDITOR
        if (typeof(T) == typeof(DataStream))
        {
            Debug.LogError("[SingletonTrace] DataStream was auto-created by CustomSingleton. Callstack:\n" +
                           System.Environment.StackTrace);
        }
#endif
    }
}
