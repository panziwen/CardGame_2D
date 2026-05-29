using System.Collections;
using UnityEngine;

public class AudioSystemRunner : MonoBehaviour
{
    public AudioSource MusicSource { get; set; }
    public AudioSource SfxSource   { get; set; }

    public Coroutine StartRunnerCoroutine(IEnumerator routine)
    {
        return StartCoroutine(routine);
    }

    public void StopRunnerCoroutine(Coroutine c)
    {
        if (c != null) StopCoroutine(c);
    }
}
