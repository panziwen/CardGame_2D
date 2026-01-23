using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// 使用 Feel 插件中的 MMFeedbacks 播放音效（如果存在）
using MoreMountains.Feedbacks;

public class AudioSystem : BaseSystem
{
    private static AudioSystem _instance;

    public static AudioSystem Instance
    {
        get
        {
            if (_instance == null) _instance = new AudioSystem();
            return _instance;
        }
    }

    private AudioSource                   _musicSource;
    private AudioSource                   _sfxSource;
    private AudioSystemRunner             _runner;
    private Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();

    private       float     _musicVolume = 1f;
    private       float     _sfxVolume   = 1f;
    private       bool      _isMuted     = false;
    private       Coroutine _musicFadeCoroutine;
    private const string    PREF_MUSIC_VOL = "Audio_MusicVolume";
    private const string    PREF_SFX_VOL   = "Audio_SFXVolume";
    private const string    PREF_MUTE      = "Audio_IsMuted";

    // 确保运行器存在（在需要时创建带有 AudioSource 的 GameObject）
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

    // 播放背景音乐（Resources 路径），支持淡入切换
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

    // 停止音乐（可淡出）
    public void StopMusic(float fadeTime = 0.5f)
    {
        EnsureRunner();
        if (_musicFadeCoroutine != null)
            _runner.StopRunnerCoroutine(_musicFadeCoroutine);
        _musicFadeCoroutine = _runner.StartRunnerCoroutine(FadeOutAndStop(fadeTime));
    }

    // 播放一次性音效（Resources 路径）
    public void PlaySFX(string resourcesPath, float volume = 1f)
    {
        EnsureRunner();
        var clip = LoadClip(resourcesPath);
        if (clip == null) return;

        if (_isMuted) return;

        // 如果 MMFeedbacks 可用，优先使用其播放逻辑（支持随机、音量/音高等）
        try
        {
            // 创建一个临时 MMF_Player 来播放该音效
            var playerGo    = new GameObject("MMF_Player_SFX");
            var audioSource = playerGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;

            var mmfPlayer = playerGo.AddComponent<MMF_Player>();
            mmfPlayer.FeedbacksList = new System.Collections.Generic.List<MMF_Feedback>();

            var audioFeedback = new MMF_AudioSource();
            audioFeedback.TargetAudioSource = audioSource;
            audioFeedback.RandomSfx         = new AudioClip[] { clip };
            audioFeedback.MinVolume         = _sfxVolume * Mathf.Clamp01(volume);
            audioFeedback.MaxVolume         = audioFeedback.MinVolume;
            audioFeedback.MinPitch          = 1f;
            audioFeedback.MaxPitch          = 1f;

            mmfPlayer.FeedbacksList.Add(audioFeedback);
            mmfPlayer.Initialization();
            mmfPlayer.PlayFeedbacks();

            // 销毁临时对象（延迟至音频长度后）
            Object.Destroy(playerGo, clip.length + 0.5f);
            return;
        }
        catch
        {
            // 回退到原生播放方式
        }

        _sfxSource.PlayOneShot(clip, _sfxVolume * Mathf.Clamp01(volume));
    }

    // 加载并缓存 AudioClip（从 Resources）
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
        float startVol = _musicSource.volume;
        float t        = 0f;

        if (duration <= 0f)
        {
            _musicSource.clip   = newClip;
            _musicSource.volume = _isMuted ? 0f : _musicVolume;
            _musicSource.Play();
            yield break;
        }

        // 淡出当前
        while (t < duration)
        {
            t                   += Time.deltaTime;
            _musicSource.volume =  Mathf.Lerp(startVol, 0f, t / duration);
            yield return null;
        }

        _musicSource.Stop();
        _musicSource.clip = newClip;
        _musicSource.Play();

        // 淡入新曲目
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
        float startVol = _musicSource.volume;
        float t        = 0f;
        while (t < duration)
        {
            t                   += Time.deltaTime;
            _musicSource.volume =  Mathf.Lerp(startVol, 0f, t / duration);
            yield return null;
        }

        _musicSource.Stop();
    }

    // 音量与静音控制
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

    // 读取状态
    public float GetMusicVolume() => _musicVolume;
    public float GetSFXVolume()   => _sfxVolume;
    public bool  IsMuted()        => _isMuted;
}