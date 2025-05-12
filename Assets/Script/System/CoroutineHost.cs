using System.Collections;
using UnityEngine;

public class CoroutineHost : CustomSingleton<CoroutineHost>
{
    public Coroutine Run(IEnumerator routine)
    {
        return StartCoroutine(routine);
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
}