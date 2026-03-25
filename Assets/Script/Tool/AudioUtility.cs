using System;
using System.Collections.Generic;

public static class AudioUtility
{
    public static readonly Dictionary<string, AudioData> DictionaryKey =
        new(StringComparer.OrdinalIgnoreCase);

    public static readonly Dictionary<string, AudioData> DictionaryPath =
        new(StringComparer.OrdinalIgnoreCase);

    private static List<AudioData> _cachedSource;
    private static int             _cachedCount = -1;

    public static void RebuildCache()
    {
        DictionaryKey.Clear();
        DictionaryPath.Clear();

        var source = DBTool.AudioDatas;
        _cachedSource = source;
        _cachedCount  = source?.Count ?? 0;

        if (source == null || source.Count == 0) return;

        for (var i = 0; i < source.Count; i++)
        {
            var data = source[i];
            if (data == null) continue;

            TryRegister(DictionaryKey,  data.f_Key,  data);
            TryRegister(DictionaryPath, data.f_Path, data);
        }
    }

    public static bool TryResolvePath(string keyOrPath, out string resolvedPath)
    {
        resolvedPath = keyOrPath;
        if (string.IsNullOrWhiteSpace(keyOrPath)) return false;

        EnsureCache();

        var token = keyOrPath.Trim();
        if (DictionaryKey.TryGetValue(token, out var byKey) && !string.IsNullOrWhiteSpace(byKey.f_Path))
        {
            resolvedPath = byKey.f_Path.Trim();
            return true;
        }

        if (DictionaryPath.TryGetValue(token, out var byPath) && !string.IsNullOrWhiteSpace(byPath.f_Path))
        {
            resolvedPath = byPath.f_Path.Trim();
            return true;
        }

        resolvedPath = token;
        return true;
    }

    public static bool TryGetAudioData(string keyOrPath, out AudioData data)
    {
        data = null;
        if (string.IsNullOrWhiteSpace(keyOrPath)) return false;

        EnsureCache();

        var token = keyOrPath.Trim();
        if (DictionaryKey.TryGetValue(token, out data)) return true;
        if (DictionaryPath.TryGetValue(token, out data)) return true;
        return false;
    }

    public static string ToAudioPath(this string keyOrPath)
    {
        return TryResolvePath(keyOrPath, out var resolvedPath) ? resolvedPath : keyOrPath;
    }

    public static void PlayMusic(string keyOrPath, float fadeTime = 0.5f)
    {
        if (!TryResolvePath(keyOrPath, out var path) || string.IsNullOrWhiteSpace(path)) return;
        AudioSystem.Instance.PlayMusic(path, fadeTime);
    }

    public static void StopMusic(float fadeTime = 0.5f)
    {
        AudioSystem.Instance.StopMusic(fadeTime);
    }

    public static void PlaySFX(string keyOrPath, float volume = 1f)
    {
        if (!TryResolvePath(keyOrPath, out var path) || string.IsNullOrWhiteSpace(path)) return;
        AudioSystem.Instance.PlaySFX(path, volume);
    }

    public static void PlayMusicByKey(this string keyOrPath, float fadeTime = 0.5f)
    {
        PlayMusic(keyOrPath, fadeTime);
    }

    public static void PlaySFXByKey(this string keyOrPath, float volume = 1f)
    {
        PlaySFX(keyOrPath, volume);
    }

    private static void EnsureCache()
    {
        var source      = DBTool.AudioDatas;
        var sourceCount = source?.Count ?? 0;
        if (ReferenceEquals(_cachedSource, source) && _cachedCount == sourceCount && DictionaryPath.Count > 0)
            return;

        RebuildCache();
    }

    private static void TryRegister(Dictionary<string, AudioData> map, string rawKey, AudioData data)
    {
        if (map == null || data == null || string.IsNullOrWhiteSpace(rawKey)) return;
        var key = rawKey.Trim();
        if (map.ContainsKey(key)) return;
        map.Add(key, data);
    }
}
