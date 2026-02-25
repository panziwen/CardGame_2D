using System.Collections;
using UnityEngine;

// 简单示例：演示如何使用 AudioSystem（键盘控制）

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
//         // 示例：尝试播放名为 "Music/MainTheme" 的 Resources 音乐（如果存在）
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
//             // 播放一次性音效, 资源路径示例: Resources/SFX/Click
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
