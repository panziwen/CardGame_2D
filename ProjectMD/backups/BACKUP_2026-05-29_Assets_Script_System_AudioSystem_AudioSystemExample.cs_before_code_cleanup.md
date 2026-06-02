# Backup 2026-05-29 before code cleanup

Source: Assets/Script/System/AudioSystem/AudioSystemExample.cs

```csharp
using System.Collections;
using UnityEngine;

// 绠€鍗曠ず渚嬶細婕旂ず濡備綍浣跨敤 AudioSystem锛堥敭鐩樻帶鍒讹級

// public class AudioSystemExample : MonoBehaviour
// {
//     void Start()
//     {
//         if (AudioSystem.Instance == null)
//         {
//             var go = new GameObject("AudioSystem");
//             go.AddComponent<AudioSystem>();
//         }
//
//         // 绀轰緥锛氬皾璇曟挱鏀惧悕涓?"Music/MainTheme" 鐨?Resources 闊充箰锛堝鏋滃瓨鍦級
//         AudioSystem.Instance.PlayMusic("Music/MainTheme", 1f);
//     }
//
//     void Update()
//     {
//         if (Input.GetKeyDown(KeyCode.M))
//         {
//             AudioSystem.Instance.SetMute(!AudioSystem.Instance.IsMuted());
//         }
//
//         if (Input.GetKeyDown(KeyCode.Space))
//         {
//             // 鎾斁涓€娆℃€ч煶鏁? 璧勬簮璺緞绀轰緥: Resources/SFX/Click
//             AudioSystem.Instance.PlaySFX("SFX/Click");
//         }
//
//         if (Input.GetKeyDown(KeyCode.UpArrow))
//         {
//             AudioSystem.Instance.SetMusicVolume(Mathf.Clamp01(AudioSystem.Instance.GetMusicVolume() + 0.1f));
//         }
//
//         if (Input.GetKeyDown(KeyCode.DownArrow))
//         {
//             AudioSystem.Instance.SetMusicVolume(Mathf.Clamp01(AudioSystem.Instance.GetMusicVolume() - 0.1f));
//         }
//
//         if (Input.GetKeyDown(KeyCode.RightArrow))
//         {
//             AudioSystem.Instance.SetSFXVolume(Mathf.Clamp01(AudioSystem.Instance.GetSFXVolume() + 0.1f));
//         }
//
//         if (Input.GetKeyDown(KeyCode.LeftArrow))
//         {
//             AudioSystem.Instance.SetSFXVolume(Mathf.Clamp01(AudioSystem.Instance.GetSFXVolume() - 0.1f));
//         }
//     }
// }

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

```
