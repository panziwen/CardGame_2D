using System;
using System.Collections;
using System.Threading;
using UnityEngine;

public class CoroutineHost : CustomSingleton<CoroutineHost>
{
    private static int _mainThreadId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CaptureMainThreadId()
    {
        _mainThreadId = Thread.CurrentThread.ManagedThreadId;
    }

    protected override void __init__()
    {
        base.__init__();
        if (_mainThreadId == 0)
            _mainThreadId = Thread.CurrentThread.ManagedThreadId;
    }

    public Coroutine Run(IEnumerator routine)
    {
        if (routine == null)
        {
            Debug.LogWarning("[CoroutineHost] Run aborted: routine is null.");
            return null;
        }

        if (!IsMainThreadCall())
        {
            Debug.LogError("[CoroutineHost] Run must be called from Unity main thread.");
            return null;
        }

        return StartCoroutine(routine);
    }

    public Coroutine Run(Action ac, float time = 0)
    {
        if (ac == null)
        {
            Debug.LogWarning("[CoroutineHost] Run aborted: action is null.");
            return null;
        }

        if (!IsMainThreadCall())
        {
            Debug.LogError("[CoroutineHost] Run must be called from Unity main thread.");
            return null;
        }

        if (time < 0f)
            time = 0f;

        return StartCoroutine(SelfIEnumerator(ac, time));
    }

    public void StopRunning(Coroutine coroutine)
    {
        if (!IsMainThreadCall())
        {
            Debug.LogError("[CoroutineHost] StopRunning must be called from Unity main thread.");
            return;
        }

        if (coroutine != null)
            StopCoroutine(coroutine);
    }

    public void StopAll()
    {
        if (!IsMainThreadCall())
        {
            Debug.LogError("[CoroutineHost] StopAll must be called from Unity main thread.");
            return;
        }

        StopAllCoroutines();
    }

    private IEnumerator SelfIEnumerator(Action ac, float time)
    {
        yield return new WaitForSeconds(time);
        ac?.Invoke();
    }

    private bool IsMainThreadCall()
    {
        if (_mainThreadId == 0)
            _mainThreadId = Thread.CurrentThread.ManagedThreadId;
        return Thread.CurrentThread.ManagedThreadId == _mainThreadId;
    }
}
