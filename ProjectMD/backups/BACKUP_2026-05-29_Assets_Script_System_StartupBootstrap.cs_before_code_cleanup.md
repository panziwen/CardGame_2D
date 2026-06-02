# Backup 2026-05-29 before code cleanup

Source: Assets/Script/System/StartupBootstrap.cs

```csharp
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UObject = UnityEngine.Object;

public static class StartupBootstrap
{
    // Keeps sceneLoaded hook idempotent across domain reloads / play mode transitions.
    private static bool _sceneHookInstalled;
#if UNITY_EDITOR
    // Avoid running bootstrap work during play-mode teardown in Editor.
    private static bool _isExitingPlayMode;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (ShouldSkipRuntimeBootstrap()) return;

        // Re-apply the same safety checks every time a new scene is loaded.
        InstallSceneHook();

        // Guarantees basic scene infrastructure before game flow starts.
        EnsureCameraExists();

        var activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid() && activeScene.isLoaded)
        {
            EnsureSingletons();
            EnsureSceneEventSystem(activeScene);
        }
    }

    private static void InstallSceneHook()
    {
        if (ShouldSkipRuntimeBootstrap()) return;
        if (_sceneHookInstalled) return;
        _sceneHookInstalled      =  true;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void UninstallSceneHook()
    {
        if (!_sceneHookInstalled) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        _sceneHookInstalled      =  false;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (ShouldSkipRuntimeBootstrap()) return;

        // Ensure globally required managers exist.
        EnsureSingletons();
        // Enforce a single active EventSystem for the loaded scene.
        EnsureSceneEventSystem(scene);
    }

    private static void EnsureSingletons()
    {
        if (ShouldSkipRuntimeBootstrap()) return;

        if (!GameManager.TryGetExisting(out _))
            _ = GameManager.I;
    }

    private static void EnsureSceneEventSystem(Scene scene)
    {
        if (ShouldSkipRuntimeBootstrap()) return;
        if (Application.isBatchMode) return;
        if (!scene.IsValid() || !scene.isLoaded) return;

        var sceneEventSystems = FindEventSystemsInScene(scene);
        var ddolEventSystems  = FindEventSystemsInDontDestroyOnLoad();
        var movedFromDdol     = false;

        EventSystem primary = null;
        if (sceneEventSystems.Count > 0)
            primary = sceneEventSystems[0];
        else if (ddolEventSystems.Count > 0)
            primary = ddolEventSystems[0];

        // If none exists, create one in-scene.
        if (primary == null)
        {
            var go = new GameObject("EventSystem");
            primary = go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
            SceneManager.MoveGameObjectToScene(go, scene);
            Debug.LogWarning($"[Bootstrap] Auto-created scene EventSystem in {scene.name}.");
        }
        // If primary exists in DDOL, move it back to the active scene.
        else if (primary.gameObject.scene != scene)
        {
            SceneManager.MoveGameObjectToScene(primary.gameObject, scene);
            movedFromDdol = true;
        }

        // Disable duplicate scene-local EventSystems.
        var disabledSceneDuplicates = 0;
        sceneEventSystems = FindEventSystemsInScene(scene);
        for (var i = 0; i < sceneEventSystems.Count; i++)
        {
            var es = sceneEventSystems[i];
            if (es == null || es == primary) continue;
            if (es.gameObject.activeSelf)
                es.gameObject.SetActive(false);
            disabledSceneDuplicates++;
        }

        // Disable duplicate EventSystems that still live in DDOL.
        var disabledDdolDuplicates = 0;
        ddolEventSystems = FindEventSystemsInDontDestroyOnLoad();
        for (var i = 0; i < ddolEventSystems.Count; i++)
        {
            var es = ddolEventSystems[i];
            if (es == null || es == primary) continue;
            if (es.gameObject.activeSelf)
                es.gameObject.SetActive(false);
            disabledDdolDuplicates++;
        }

        if (movedFromDdol || disabledSceneDuplicates > 0 || disabledDdolDuplicates > 0)
            Debug.LogWarning(
                             $"[Bootstrap] EventSystem normalized in {scene.name}: movedFromDDOL={movedFromDdol}, " +
                             $"disabledSceneDup={disabledSceneDuplicates}, disabledDDOLDup={disabledDdolDuplicates}");
    }

    private static bool ShouldSkipRuntimeBootstrap()
    {
        if (!Application.isPlaying) return true;
#if UNITY_EDITOR
        if (_isExitingPlayMode) return true;
        if (!EditorApplication.isPlaying) return true;
#endif
        return false;
    }

    private static List<EventSystem> FindEventSystemsInScene(Scene scene)
    {
        var result = new List<EventSystem>(2);
        if (!scene.IsValid() || !scene.isLoaded) return result;

        var allEventSystems =
            UObject.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (var i = 0; i < allEventSystems.Length; i++)
        {
            var eventSystem = allEventSystems[i];
            if (eventSystem == null || eventSystem.gameObject == null) continue;
            if (eventSystem.gameObject.scene == scene)
                result.Add(eventSystem);
        }

        return result;
    }

    private static List<EventSystem> FindEventSystemsInDontDestroyOnLoad()
    {
        var result = new List<EventSystem>(2);
        var allEventSystems =
            UObject.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (var i = 0; i < allEventSystems.Length; i++)
        {
            var eventSystem = allEventSystems[i];
            if (eventSystem == null || eventSystem.gameObject == null) continue;
            if (IsDontDestroyOnLoadScene(eventSystem.gameObject.scene))
                result.Add(eventSystem);
        }

        return result;
    }

    private static bool IsDontDestroyOnLoadScene(Scene scene)
    {
        // DDOL scene may appear invalid/unnamed on some editor/runtime paths.
        if (!scene.IsValid()) return true;
        if (string.IsNullOrWhiteSpace(scene.name)) return true;
        return scene.name == "DontDestroyOnLoad";
    }

    private static void EnsureCameraExists()
    {
        if (ShouldSkipRuntimeBootstrap()) return;

        // Reuse any existing camera, including inactive ones.
        var camera = UObject.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
        if (camera != null)
        {
            if (!camera.gameObject.activeSelf) camera.gameObject.SetActive(true);
            if (!camera.enabled) camera.enabled = true;
            return;
        }

        var go  = new GameObject("MainCamera");
        var cam = go.AddComponent<Camera>();
        go.tag              = "MainCamera";
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        UObject.DontDestroyOnLoad(go);
        Debug.LogWarning("[Bootstrap] Auto-created MainCamera.");
    }

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void InstallEditorPlayModeHook()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        // During teardown Unity destroys objects aggressively; stop injecting bootstrap work.
        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            _isExitingPlayMode = true;
            UninstallSceneHook();
            return;
        }

        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            _isExitingPlayMode = false;
            return;
        }

        if (state == PlayModeStateChange.EnteredEditMode)
        {
            _isExitingPlayMode = false;
            UninstallSceneHook();
        }
    }
#endif
}

```
