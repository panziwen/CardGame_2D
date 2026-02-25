using System;
using PixelCrushers;
using PixelCrushers.DialogueSystem;
using UnityEngine;
using Object = UnityEngine.Object;

// Keeps localization default on first run, but respects player-selected language afterwards.
public static class DefaultChineseLocalization
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void SetDefaultLanguage()
    {
        const string fallbackLanguage = "zh";
        try
        {
            var preferred = ResolvePreferredLanguage(fallbackLanguage);

            Localization.language = preferred;

            var uiManager = Object.FindObjectOfType<UILocalizationManager>();
            if (uiManager != null)
                uiManager.currentLanguage = preferred;

            PlayerPrefs.SetString("Language", preferred);
            PlayerPrefs.Save();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[DefaultChineseLocalization] Set language failed: {e.Message}");
        }
    }

    private static string ResolvePreferredLanguage(string fallback)
    {
        if (DataStream.TryGetExisting(out var ds) && ds != null && ds.GameSetting != null)
            return ToLanguageCode(ds.GameSetting.LanguageCode);

        if (PlayerPrefs.HasKey("Language"))
            return PlayerPrefs.GetString("Language", fallback);

        return fallback;
    }

    private static string ToLanguageCode(Language language)
    {
        return language switch
        {
            Language.English => "en",
            _                => "zh"
        };
    }
}
