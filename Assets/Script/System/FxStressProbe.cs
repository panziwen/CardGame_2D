using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class FxStressProbe : MonoBehaviour
{
    private static readonly Func<long> ManagedAllocReader = BuildManagedAllocReader();

    [Header("Refs")] [SerializeField] private AllGameUseDataSet dataSet;

    [SerializeField] private Transform[] anchors;

    [Header("Trigger")] [SerializeField] [Min(1)]
    private int triggerCount = 240;

    [SerializeField] [Min(0.01f)] private float   triggerInterval = 0.03f;
    [SerializeField] [Min(0)]     private int     warmupCount     = 60;
    [SerializeField]              private bool    runOnStart;
    [SerializeField]              private KeyCode triggerHotkey = KeyCode.F8;

    [Header("Safety")] [SerializeField] private bool requireGameManagerDebugMode = true;

    [SerializeField] private bool allowManualTriggerWithoutDebug;
    [SerializeField] private bool logBlockedTrigger = true;

    [Header("GC Metrics")] [SerializeField] [Min(1)]
    private int sampleEveryNTriggers = 4;

    [SerializeField] [Min(1)] private int allocSpikeThresholdKb = 192;

    private readonly List<GameObject> fxPrefabs = new();
    private          Coroutine        running;

    private void Awake()
    {
        if (dataSet == null && GameManager.TryGetExisting(out var manager) && manager != null)
            dataSet = manager.allGameUseDataSet;
    }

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

    [ContextMenu("Run FX Stress Probe")]
    public void StartProbe()
    {
        StartProbeInternal(ProbeTriggerSource.Manual);
    }

    private void StartProbeInternal(ProbeTriggerSource source)
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[FxStressProbe] Component is not active.");
            return;
        }

        if (!CanRunProbe(source))
            return;

        if (running != null)
            StopCoroutine(running);

        running = StartCoroutine(RunProbe());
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
            Debug.LogWarning($"[FxStressProbe] Blocked ({source}): GameManager.IsDebugMode is false.");

        return false;
    }

    private IEnumerator RunProbe()
    {
        BuildFxList();
        if (fxPrefabs.Count == 0)
        {
            Debug.LogWarning("[FxStressProbe] No FX prefabs found in dataset.");
            running = null;
            yield break;
        }

        var anchorList   = BuildAnchors();
        var threshold    = allocSpikeThresholdKb * 1024L;
        var sampleStep   = Mathf.Max(1,     sampleEveryNTriggers);
        var loopCount    = Mathf.Max(1,     triggerCount);
        var warmupLoops  = Mathf.Max(0,     warmupCount);
        var waitInterval = Mathf.Max(0.01f, triggerInterval);
        var wait         = new WaitForSecondsRealtime(waitInterval);

        Debug.Log(
                  $"[FxStressProbe] Start warmup={warmupLoops}, count={loopCount}, interval={waitInterval:0.###}, fx={fxPrefabs.Count}, anchors={anchorList.Length}.");

        for (var i = 0; i < warmupLoops; i++)
        {
            var warmupPrefab = fxPrefabs[i % fxPrefabs.Count];
            var warmupAnchor = anchorList[Random.Range(0, anchorList.Length)];
            if (warmupAnchor != null)
                EffectPool.PlayAttached(warmupPrefab, warmupAnchor, Vector3.zero, Quaternion.identity);
            yield return wait;
        }

        var beforeGc0   = GC.CollectionCount(0);
        var beforeBytes = ManagedAllocReader();
        var maxDelta    = 0L;
        var totalDelta  = 0L;
        var sampleCount = 0;
        var spikeCount  = 0;

        for (var i = 0; i < loopCount; i++)
        {
            var prefab = fxPrefabs[i % fxPrefabs.Count];
            var anchor = anchorList[Random.Range(0, anchorList.Length)];
            if (anchor != null)
                EffectPool.PlayAttached(prefab, anchor, Vector3.zero, Quaternion.identity);

            if ((i + 1) % sampleStep == 0)
            {
                var currentBytes      = ManagedAllocReader();
                var delta             = currentBytes - beforeBytes;
                if (delta < 0L) delta = 0L;
                if (delta > maxDelta)
                    maxDelta = delta;

                totalDelta += delta;
                sampleCount++;

                if (delta > threshold)
                    spikeCount++;
                beforeBytes = currentBytes;
            }

            yield return wait;
        }

        var gc0Delta   = Mathf.Max(0, GC.CollectionCount(0) - beforeGc0);
        var avgDeltaKb = sampleCount > 0 ? totalDelta / (float)sampleCount / 1024f : 0f;
        Debug.Log(
                  "[FxStressProbe] Done. "                    +
                  $"gen0Collections+={gc0Delta}, "            +
                  $"avgAllocDelta={avgDeltaKb:0.0}KB, "       +
                  $"maxAllocDelta={maxDelta / 1024f:0.0}KB, " +
                  $"spikes(>{allocSpikeThresholdKb}KB)={spikeCount}/{Mathf.Max(1, sampleCount)}.");

        running = null;
    }

    private Transform[] BuildAnchors()
    {
        var list = new List<Transform>(8);
        if (anchors != null)
            for (var i = 0; i < anchors.Length; i++)
                if (anchors[i] != null)
                    list.Add(anchors[i]);

        if (list.Count == 0)
            list.Add(transform);

        return list.ToArray();
    }

    private void BuildFxList()
    {
        fxPrefabs.Clear();
        if (dataSet == null)
            return;

        AddFx(dataSet.FxCardPlayed);
        AddFx(dataSet.FxMagicCardPlayed);
        AddFx(dataSet.FxJokerCardPlayed);
        AddFx(dataSet.FxDiceSkill);
        AddFx(dataSet.FxBettingAction);
        AddFx(dataSet.FxBettingAllIn);
        AddFx(dataSet.FxBettingFold);
        AddFx(dataSet.FxBurnCard);
        AddFx(dataSet.FxTurnPhaseChange);
        AddFx(dataSet.FxTurnTimeoutWarning);
        AddFx(dataSet.FxRoundVictory);
        AddFx(dataSet.FxRoundDefeat);
        AddFx(dataSet.FxRoundDraw);
        AddFx(dataSet.FxCardDealTrail);
        AddFx(dataSet.FxCardFlipFlash);
        AddFx(dataSet.FxDiceSettle);
        AddFx(dataSet.FxStreetStamp);
        AddFx(dataSet.FxWorldHudGain);
        AddFx(dataSet.FxWorldRewardPopup);
        AddFx(dataSet.FxWorldBankruptcyPopup);
        AddFx(dataSet.FxCharacterTableHover);
        AddFx(dataSet.FxCharacterTableBossAmbient);
    }

    private void AddFx(GameObject prefab)
    {
        if (prefab != null)
            fxPrefabs.Add(prefab);
    }

    private static Func<long> BuildManagedAllocReader()
    {
        try
        {
            var method = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread",
                                              BindingFlags.Public | BindingFlags.Static,
                                              null,
                                              Type.EmptyTypes,
                                              null);
            if (method != null && method.ReturnType == typeof(long))
            {
                var del = Delegate.CreateDelegate(typeof(Func<long>), method) as Func<long>;
                if (del != null)
                    return del;
            }
        }
        catch
        {
            // Fallback below.
        }

        return () => GC.GetTotalMemory(false);
    }

    private enum ProbeTriggerSource
    {
        Startup,
        Hotkey,
        Manual
    }
}
