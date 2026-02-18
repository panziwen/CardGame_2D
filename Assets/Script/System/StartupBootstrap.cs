using UnityEngine;

public static class StartupBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureCameraExists();

        if (!GameManager.TryGetExisting(out _))
            _ = GameManager.I;

        if (!GlobalUIManager.TryGetExisting(out _))
            _ = GlobalUIManager.I;
    }

    private static void EnsureCameraExists()
    {
        var camera = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
        if (camera != null)
        {
            if (!camera.gameObject.activeSelf) camera.gameObject.SetActive(true);
            if (!camera.enabled) camera.enabled = true;
            return;
        }

        var go = new GameObject("MainCamera");
        var cam = go.AddComponent<Camera>();
        go.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        Object.DontDestroyOnLoad(go);
        Debug.LogWarning("[Bootstrap] Auto-created MainCamera.");
    }
}
