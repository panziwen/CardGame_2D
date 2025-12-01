using UnityEngine;
using PixelCrushers.DialogueSystem;

// 设置默认对话语言为中文（在游戏启动时执行）
public static class DefaultChineseLocalization
{
    // 在场景加载后尽快设置语言，避免需要在场景中手动挂载组件
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void SetDefaultLanguage()
    {
        const string chineseLangCode = "zh"; // Pixel Crushers 对应 SystemLanguage.Chinese 的代码
        try
        {
            // 1) 设置 Dialogue System 全局语言
            Localization.language = chineseLangCode;

            // 2) 同步 UI 文字本地化管理器（如果存在）
            var uiManager = Object.FindObjectOfType<PixelCrushers.UILocalizationManager>();
            if (uiManager != null)
            {
                uiManager.currentLanguage = chineseLangCode;
            }

            // 3) 记录到 PlayerPrefs（UILocalizationManager 的默认 key 为 "Language"）
            PlayerPrefs.SetString("Language", chineseLangCode);
            PlayerPrefs.Save();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[DefaultChineseLocalization] 设置默认语言失败: {e.Message}");
        }
    }
}
