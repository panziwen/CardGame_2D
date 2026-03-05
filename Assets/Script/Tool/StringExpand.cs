using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public static class StringExpand
{
    public static readonly Dictionary<string, LocalizationData> DictionaryKey =
        new(StringComparer.OrdinalIgnoreCase);

    public static readonly Dictionary<string, LocalizationData> DictionaryZh =
        new(StringComparer.OrdinalIgnoreCase);

    public static readonly Dictionary<string, LocalizationData> DictionaryEn =
        new(StringComparer.OrdinalIgnoreCase);

    private static List<LocalizationData> _cachedSource;
    private static int                    _cachedCount = -1;

    public static void RebuildCache()
    {
        DictionaryKey.Clear();
        DictionaryZh.Clear();
        DictionaryEn.Clear();

        var source = DBTool.LocalizationDatas;
        _cachedSource = source;
        _cachedCount  = source?.Count ?? 0;

        if (source == null || source.Count == 0) return;

        for (var i = 0; i < source.Count; i++)
        {
            var data = source[i];
            if (data == null) continue;

            TryRegister(DictionaryKey, data.f_Key, data);
            TryRegister(DictionaryZh,  data.f_zh,  data);
            TryRegister(DictionaryEn,  data.f_en,  data);
        }
    }

    public static string Trans(this string origin)
    {
        if (string.IsNullOrWhiteSpace(origin)) return origin;
        if (IsNumericLike(origin)) return origin;

        EnsureCache();

        var key = origin.Trim();
        if (DictionaryKey.TryGetValue(key, out var byKey)) return SetValue(byKey, origin);
        if (DictionaryEn.TryGetValue(key, out var byEn)) return SetValue(byEn,    origin);
        if (DictionaryZh.TryGetValue(key, out var byZh)) return SetValue(byZh,    origin);

        return origin;
    }

    public static void ApplyTransToChildren(this Transform root, bool includeInactive = true)
    {
        if (root == null) return;

        var texts = root.GetComponentsInChildren<TMP_Text>(includeInactive);
        if (texts == null || texts.Length == 0) return;

        for (var i = 0; i < texts.Length; i++)
        {
            var text = texts[i];
            if (text == null) continue;
            if (string.IsNullOrWhiteSpace(text.text)) continue;
            text.text = text.text.Trans();
        }
    }

    public static void ApplyTransToChildren(this GameObject root, bool includeInactive = true)
    {
        if (root == null) return;
        root.transform.ApplyTransToChildren(includeInactive);
    }

    private static void EnsureCache()
    {
        var source      = DBTool.LocalizationDatas;
        var sourceCount = source?.Count ?? 0;
        if (ReferenceEquals(_cachedSource, source) && _cachedCount == sourceCount && DictionaryKey.Count > 0)
            return;

        RebuildCache();
    }

    private static void TryRegister(Dictionary<string, LocalizationData> map, string rawKey, LocalizationData data)
    {
        if (map == null || data == null || string.IsNullOrWhiteSpace(rawKey)) return;
        var key = rawKey.Trim();
        if (map.ContainsKey(key)) return;
        map.Add(key, data);
    }

    private static bool IsNumericLike(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true;

        var hasDigit = false;
        for (var i = 0; i < value.Length; i++)
        {
            var ch = value[i];
            if (char.IsDigit(ch))
            {
                hasDigit = true;
                continue;
            }

            if (char.IsWhiteSpace(ch) ||
                ch is '-' or '+' or '.' or ',' or ':' or '/' or '%' or '(' or ')' or '[' or ']')
                continue;

            return false;
        }

        return hasDigit;
    }

    private static string SetValue(LocalizationData data, string fallback)
    {
        if (data == null) return fallback;

        var language = Language.English;
        if (DataStream.TryGetExisting(out var ds) && ds != null && ds.GameSetting != null)
            language = ds.GameSetting.LanguageCode;

        var result = language switch
        {
            Language.Chinese => data.f_zh,
            Language.English => data.f_en,
            _                => data.f_en
        };

        if (string.IsNullOrWhiteSpace(result))
            result = !string.IsNullOrWhiteSpace(data.f_en)  ? data.f_en :
                     !string.IsNullOrWhiteSpace(data.f_zh)  ? data.f_zh :
                     !string.IsNullOrWhiteSpace(data.f_Key) ? data.f_Key :
                                                              fallback;

        return result;
    }
}
