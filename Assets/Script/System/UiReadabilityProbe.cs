using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class UiReadabilityProbe : MonoBehaviour
{
    [Header("Trigger")] [SerializeField] private KeyCode triggerHotkey = KeyCode.F9;

    [SerializeField] private bool runOnStart;

    [Header("Safety")] [SerializeField] private bool requireGameManagerDebugMode = true;

    [SerializeField] private bool allowManualTriggerWithoutDebug;
    [SerializeField] private bool logBlockedTrigger = true;

    [Header("Resolutions")] [SerializeField]
    private Vector2Int[] testResolutions =
    {
        new(1920, 1080),
        new(1600, 900),
        new(1280, 720)
    };

    [Header("Sampling")] [SerializeField] [Min(0.01f)]
    private float settleDelaySeconds = 0.12f;

    [SerializeField] [Min(1)]  private int   overlapSampleFrames = 24;
    [SerializeField] [Min(1)]  private int   maxDetailEntries    = 12;
    [SerializeField]           private bool  includeInactiveText;
    [SerializeField]           private bool  includeWorldSpaceCanvasText;
    [SerializeField] [Min(0f)] private float offscreenPaddingPixels = 4f;

    private readonly Vector3[] worldCorners4 = new Vector3[4];
    private readonly Vector3[] worldCorners8 = new Vector3[8];
    private          Coroutine running;

    private void Start()
    {
        if (runOnStart)
            StartProbeInternal(ProbeTriggerSource.Startup);
    }

    private void Update()
    {
        if (Input.GetKeyDown(triggerHotkey))
            StartProbeInternal(ProbeTriggerSource.Hotkey);
    }

    [ContextMenu("Run UI Readability Probe")]
    public void StartProbe()
    {
        StartProbeInternal(ProbeTriggerSource.Manual);
    }

    private void StartProbeInternal(ProbeTriggerSource source)
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[UiReadabilityProbe] Component is not active.");
            return;
        }

        if (!CanRunProbe(source))
            return;

        if (running != null)
            StopCoroutine(running);
        running = StartCoroutine(RunProbeRoutine());
    }

    private bool CanRunProbe(ProbeTriggerSource source)
    {
        if (!requireGameManagerDebugMode)
            return true;

        if (GameManager.IsDebugMode)
            return true;

        if (allowManualTriggerWithoutDebug && source == ProbeTriggerSource.Manual)
            return true;

        if (logBlockedTrigger)
            Debug.LogWarning($"[UiReadabilityProbe] Blocked ({source}): GameManager.IsDebugMode is false.");

        return false;
    }

    private IEnumerator RunProbeRoutine()
    {
        var originalWidth      = Screen.width;
        var originalHeight     = Screen.height;
        var originalFullscreen = Screen.fullScreen;
        var originalMode       = Screen.fullScreenMode;

        var resolutions = BuildResolutionList();
        if (resolutions.Count == 0)
        {
            Debug.LogWarning("[UiReadabilityProbe] No valid resolutions configured.");
            running = null;
            yield break;
        }

        for (var i = 0; i < resolutions.Count; i++)
        {
            var res = resolutions[i];
            Screen.SetResolution(res.x, res.y, originalMode);
            Screen.fullScreen = originalFullscreen;

            yield return new WaitForSecondsRealtime(Mathf.Max(0.01f, settleDelaySeconds));
            Canvas.ForceUpdateCanvases();

            var trackedTexts = CollectTrackedTexts();
            var offscreen    = CollectOffscreen(trackedTexts);

            var overlapRatio = 0f;
            if (overlapSampleFrames > 0)
            {
                var overlapHits = 0;
                for (var s = 0; s < overlapSampleFrames; s++)
                {
                    overlapHits += CountOverlapTexts(trackedTexts) > 0 ? 1 : 0;
                    yield return null;
                }

                overlapRatio = overlapHits / (float)overlapSampleFrames;
            }

            Debug.Log(
                      $"[UiReadabilityProbe] {res.x}x{res.y} texts={trackedTexts.Count}, offscreen={offscreen.Count}, " +
                      $"fxOverlapFrames={overlapRatio * 100f:0}%.");

            if (offscreen.Count > 0)
            {
                var count = Mathf.Min(maxDetailEntries, offscreen.Count);
                for (var n = 0; n < count; n++)
                    Debug.LogWarning($"[UiReadabilityProbe] Offscreen: {offscreen[n]}");
            }
        }

        Screen.SetResolution(originalWidth, originalHeight, originalMode);
        Screen.fullScreen = originalFullscreen;

        Debug.Log("[UiReadabilityProbe] Done.");
        running = null;
    }

    private List<Vector2Int> BuildResolutionList()
    {
        var list = new List<Vector2Int>(4);
        if (testResolutions == null) return list;

        for (var i = 0; i < testResolutions.Length; i++)
        {
            var res = testResolutions[i];
            if (res.x < 320 || res.y < 180) continue;
            if (!list.Contains(res))
                list.Add(res);
        }

        return list;
    }

    private List<TrackedText> CollectTrackedTexts()
    {
        var list         = new List<TrackedText>(128);
        var inactiveMode = includeInactiveText ? FindObjectsInactive.Include : FindObjectsInactive.Exclude;

        var tmps = FindObjectsByType<TMP_Text>(inactiveMode, FindObjectsSortMode.None);
        for (var i = 0; i < tmps.Length; i++)
            TryAddText(tmps[i], list);

        var legacy = FindObjectsByType<Text>(inactiveMode, FindObjectsSortMode.None);
        for (var i = 0; i < legacy.Length; i++)
            TryAddText(legacy[i], list);

        return list;
    }

    private void TryAddText(Graphic graphic, List<TrackedText> list)
    {
        if (graphic == null || !graphic.enabled) return;
        if (!includeInactiveText && !graphic.gameObject.activeInHierarchy) return;

        var rect = graphic.rectTransform;
        if (rect == null) return;
        var canvas = graphic.canvas;
        if (canvas == null) return;
        if (!includeWorldSpaceCanvasText && IsInWorldSpaceCanvasHierarchy(graphic.transform)) return;

        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                      ? null
                      : canvas.worldCamera != null
                          ? canvas.worldCamera
                          : Camera.main;

        list.Add(new TrackedText
        {
            Rect   = rect,
            Name   = BuildHierarchyPath(rect),
            Camera = cam
        });
    }

    private static bool IsInWorldSpaceCanvasHierarchy(Transform target)
    {
        if (target == null) return false;

        var canvases = target.GetComponentsInParent<Canvas>(true);
        for (var i = 0; i < canvases.Length; i++)
        {
            var c = canvases[i];
            if (c != null && c.renderMode == RenderMode.WorldSpace)
                return true;
        }

        return false;
    }

    private List<string> CollectOffscreen(List<TrackedText> texts)
    {
        var result = new List<string>(32);
        for (var i = 0; i < texts.Count; i++)
            if (IsRectOffscreen(texts[i]))
                result.Add(texts[i].Name);

        return result;
    }

    private bool IsRectOffscreen(TrackedText tracked)
    {
        if (tracked.Rect == null) return false;

        tracked.Rect.GetWorldCorners(worldCorners4);
        var minX = -offscreenPaddingPixels;
        var maxX = Screen.width + offscreenPaddingPixels;
        var minY = -offscreenPaddingPixels;
        var maxY = Screen.height + offscreenPaddingPixels;

        for (var i = 0; i < 4; i++)
        {
            var p = RectTransformUtility.WorldToScreenPoint(tracked.Camera, worldCorners4[i]);
            if (p.x < minX || p.x > maxX || p.y < minY || p.y > maxY)
                return true;
        }

        return false;
    }

    private int CountOverlapTexts(List<TrackedText> texts)
    {
        if (texts.Count == 0) return 0;

        var renderers =
            FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        if (renderers == null || renderers.Length == 0) return 0;

        var textRects = new Rect[texts.Count];
        for (var i = 0; i < texts.Count; i++)
            textRects[i] = BuildScreenRect(texts[i].Rect, texts[i].Camera);

        var overlapCount = 0;
        for (var i = 0; i < renderers.Length; i++)
        {
            var renderer = renderers[i];
            if (renderer == null || !renderer.enabled) continue;

            var ps = renderer.GetComponent<ParticleSystem>();
            if (ps == null || !ps.IsAlive(true)) continue;

            var fxRect = BuildScreenRect(renderer.bounds);
            if (fxRect.width <= 0f || fxRect.height <= 0f) continue;

            for (var t = 0; t < textRects.Length; t++)
            {
                if (textRects[t].width <= 0f || textRects[t].height <= 0f) continue;
                if (!fxRect.Overlaps(textRects[t])) continue;
                overlapCount++;
                break;
            }
        }

        return overlapCount;
    }

    private Rect BuildScreenRect(RectTransform rect, Camera cam)
    {
        if (rect == null) return new Rect();

        rect.GetWorldCorners(worldCorners4);
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);

        for (var i = 0; i < 4; i++)
        {
            var p = RectTransformUtility.WorldToScreenPoint(cam, worldCorners4[i]);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private Rect BuildScreenRect(Bounds bounds)
    {
        worldCorners8[0] = new Vector3(bounds.min.x, bounds.min.y, bounds.min.z);
        worldCorners8[1] = new Vector3(bounds.max.x, bounds.min.y, bounds.min.z);
        worldCorners8[2] = new Vector3(bounds.min.x, bounds.max.y, bounds.min.z);
        worldCorners8[3] = new Vector3(bounds.max.x, bounds.max.y, bounds.min.z);
        worldCorners8[4] = new Vector3(bounds.min.x, bounds.min.y, bounds.max.z);
        worldCorners8[5] = new Vector3(bounds.max.x, bounds.min.y, bounds.max.z);
        worldCorners8[6] = new Vector3(bounds.min.x, bounds.max.y, bounds.max.z);
        worldCorners8[7] = new Vector3(bounds.max.x, bounds.max.y, bounds.max.z);

        var cam = Camera.main;
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);

        for (var i = 0; i < 8; i++)
        {
            var p = cam != null
                        ? RectTransformUtility.WorldToScreenPoint(cam,  worldCorners8[i])
                        : RectTransformUtility.WorldToScreenPoint(null, worldCorners8[i]);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static string BuildHierarchyPath(Transform target)
    {
        if (target == null) return "<null>";

        var stack = new Stack<string>(8);
        var cur   = target;
        while (cur != null)
        {
            stack.Push(cur.name);
            cur = cur.parent;
        }

        return string.Join("/", stack);
    }

    private enum ProbeTriggerSource
    {
        Startup,
        Hotkey,
        Manual
    }

    private struct TrackedText
    {
        public RectTransform Rect;
        public string        Name;
        public Camera        Camera;
    }
}
