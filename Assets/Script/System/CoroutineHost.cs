using System;
using System.Collections;
using UnityEngine;

public class CoroutineHost : CustomSingleton<CoroutineHost>
{
    public Coroutine Run(IEnumerator routine)
    {
        return StartCoroutine(routine);
    }

    public Coroutine Run(Action ac, float time = 0)
    {
        return StartCoroutine(SelfIEnumerator(ac, time));
    }

    public void StopRunning(Coroutine coroutine)
    {
        if (coroutine != null)
            StopCoroutine(coroutine);
    }

    public void StopAll()
    {
        StopAllCoroutines();
    }

    private IEnumerator SelfIEnumerator(Action ac, float time)
    {
        yield return new WaitForSeconds(time);
        ac.Invoke();
    }
}
