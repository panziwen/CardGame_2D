# Backup 2026-05-29 before code cleanup

Source: Assets/Script/System/AudioSystem/AudioSystem.cs

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioSystem : BaseSystem
{
    private const    string                        PREF_MUSIC_VOL = "Audio_MusicVolume";
    private const    string                        PREF_SFX_VOL   = "Audio_SFXVolume";
    private const    string                        PREF_MUTE      = "Audio_IsMuted";
    private static   AudioSystem                   _instance;
    private readonly Dictionary<string, AudioClip> _clipCache = new();
    private          bool                          _isMuted;
    private          Coroutine                     _musicFadeCoroutine;

    private AudioSource _musicSource;

    private float             _musicVolume = 1f;
    private AudioSystemRunner _runner;
    private AudioSource       _sfxSource;
    private float             _sfxVolume = 1f;

    public static AudioSystem Instance
    {
        get
        {
            if (_instance == null) _instance = new AudioSystem();
            return _instance;
        }
    }

    // 纭繚杩愯鍣ㄥ瓨鍦紙鍦ㄩ渶瑕佹椂鍒涘缓甯︽湁 AudioSource 鐨?GameObject锛?
    public void Init()
    {
        EnsureRunner();
    }

    private void EnsureRunner()
    {
        if (_runner != null) return;
        var go = new GameObject("AudioSystemRunner");
        Object.DontDestroyOnLoad(go);
        _runner = go.AddComponent<AudioSystemRunner>();

        _musicSource             = go.AddComponent<AudioSource>();
        _musicSource.loop        = true;
        _musicSource.playOnAwake = false;
        _runner.MusicSource      = _musicSource;

        _sfxSource             = go.AddComponent<AudioSource>();
        _sfxSource.playOnAwake = false;
        _runner.SfxSource      = _sfxSource;

        // Load persisted settings
        _musicVolume        = PlayerPrefs.GetFloat(PREF_MUSIC_VOL, 1f);
        _sfxVolume          = PlayerPrefs.GetFloat(PREF_SFX_VOL,   1f);
        _isMuted            = PlayerPrefs.GetInt(PREF_MUTE, 0) == 1;
        _musicSource.volume = _isMuted ? 0f : _musicVolume;
    }

    protected override void EventListener()
    {
    }

    // 鎾斁鑳屾櫙闊充箰锛圧esources 璺緞锛夛紝鏀寔娣″叆鍒囨崲
    public void PlayMusic(string resourcesPath, float fadeTime = 0.5f)
    {
        EnsureRunner();
        var clip = LoadClip(resourcesPath);
        if (clip == null) return;

        if (_musicSource.clip == clip && _musicSource.isPlaying) return;

        if (_musicFadeCoroutine != null)
            _runner.StopRunnerCoroutine(_musicFadeCoroutine);
        _musicFadeCoroutine = _runner.StartRunnerCoroutine(FadeToClip(clip, fadeTime));
    }

    // 鍋滄闊充箰锛堝彲娣″嚭锛?
    public void StopMusic(float fadeTime = 0.5f)
    {
        EnsureRunner();
        if (_musicFadeCoroutine != null)
            _runner.StopRunnerCoroutine(_musicFadeCoroutine);
        _musicFadeCoroutine = _runner.StartRunnerCoroutine(FadeOutAndStop(fadeTime));
    }

    // 鎾斁涓€娆℃€ч煶鏁堬紙Resources 璺緞锛?
    public void PlaySFX(string resourcesPath, float volume = 1f)
    {
        EnsureRunner();
        var clip = LoadClip(resourcesPath);
        if (clip == null) return;
        if (_isMuted) return;

        _sfxSource.PlayOneShot(clip, _sfxVolume * Mathf.Clamp01(volume));
    }

    // 鍔犺浇骞剁紦瀛?AudioClip锛堜粠 Resources锛?
    private AudioClip LoadClip(string resourcesPath)
    {
        if (string.IsNullOrEmpty(resourcesPath)) return null;
        if (_clipCache.TryGetValue(resourcesPath, out var c)) return c;
        var clip                                    = Resources.Load<AudioClip>(resourcesPath);
        if (clip != null) _clipCache[resourcesPath] = clip;
        return clip;
    }

    private IEnumerator FadeToClip(AudioClip newClip, float duration)
    {
        var startVol = _musicSource.volume;
        var t        = 0f;

        if (duration <= 0f)
        {
            _musicSource.clip   = newClip;
            _musicSource.volume = _isMuted ? 0f : _musicVolume;
            _musicSource.Play();
            yield break;
        }

        // 娣″嚭褰撳墠
        while (t < duration)
        {
            t                   += Time.deltaTime;
            _musicSource.volume =  Mathf.Lerp(startVol, 0f, t / duration);
            yield return null;
        }

        _musicSource.Stop();
        _musicSource.clip = newClip;
        _musicSource.Play();

        // 娣″叆鏂版洸鐩?
        t = 0f;
        while (t < duration)
        {
            t                   += Time.deltaTime;
            _musicSource.volume =  Mathf.Lerp(0f, _isMuted ? 0f : _musicVolume, t / duration);
            yield return null;
        }

        _musicSource.volume = _isMuted ? 0f : _musicVolume;
    }

    private IEnumerator FadeOutAndStop(float duration)
    {
        var startVol = _musicSource.volume;
        var t        = 0f;
        while (t < duration)
        {
            t                   += Time.deltaTime;
            _musicSource.volume =  Mathf.Lerp(startVol, 0f, t / duration);
            yield return null;
        }

        _musicSource.Stop();
    }

    // 闊抽噺涓庨潤闊虫帶鍒?
    public void SetMusicVolume(float volume)
    {
        EnsureRunner();
        _musicVolume        = Mathf.Clamp01(volume);
        _musicSource.volume = _isMuted ? 0f : _musicVolume;
        PlayerPrefs.SetFloat(PREF_MUSIC_VOL, _musicVolume);
        PlayerPrefs.Save();
    }

    public void SetSFXVolume(float volume)
    {
        EnsureRunner();
        _sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PREF_SFX_VOL, _sfxVolume);
        PlayerPrefs.Save();
    }

    public void SetMute(bool mute)
    {
        EnsureRunner();
        _isMuted            = mute;
        _musicSource.volume = _isMuted ? 0f : _musicVolume;
        PlayerPrefs.SetInt(PREF_MUTE, _isMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    // 璇诲彇鐘舵€?
    public float GetMusicVolume()
    {
        return _musicVolume;
    }

    public float GetSFXVolume()
    {
        return _sfxVolume;
    }

    public bool IsMuted()
    {
        return _isMuted;
    }
}

```
