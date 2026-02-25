#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UObj = UnityEngine.Object;

public static class UiPrefabBindingGuard
{
    private const string PrefabPath = "Assets/Resources/Prefab/UI/GameSceneInterface.prefab";
    private const string SessionKey = "CardGame.UiPrefabBindingGuard.AutoRan";

    [InitializeOnLoadMethod]
    private static void AutoFixOncePerSession()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (SessionState.GetBool(SessionKey, false))
            return;
        SessionState.SetBool(SessionKey, true);

        var issues = ValidateInternal(false);
        if (issues.Count == 0)
            return;

        if (AutoFixInternal(false, out var fixedCount) && fixedCount > 0)
            Debug.Log($"[UiBindingGuard] Auto-fixed {fixedCount} critical UI binding issues.");
    }

    [MenuItem("Tools/CardGame/UI/Validate Critical Prefab Bindings")]
    public static void ValidateCriticalBindings()
    {
        var issues = ValidateInternal(true);
        if (issues.Count == 0)
            Debug.Log("[UiBindingGuard] Critical prefab bindings look good.");
    }

    [MenuItem("Tools/CardGame/UI/Auto Fix Critical Prefab Bindings")]
    public static void AutoFixCriticalBindings()
    {
        if (!AutoFixInternal(true, out var fixedCount))
            return;
        Debug.Log($"[UiBindingGuard] Auto-fix completed. fixed={fixedCount}");
        ValidateCriticalBindings();
    }

    // Batchmode entry point.
    public static void ValidateCriticalBindingsBatch()
    {
        var issues = ValidateInternal(true);
        if (issues.Count > 0)
            throw new Exception($"[UiBindingGuard] Found {issues.Count} critical binding issues.");
    }

    private static List<string> ValidateInternal(bool log)
    {
        var issues = new List<string>();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            issues.Add($"Prefab missing: {PrefabPath}");
            if (log)
                Debug.LogError($"[UiBindingGuard] {issues[0]}");
            return issues;
        }

        ValidateStartSettingsPanel(prefab.transform, issues);
        ValidateTurnIndicatorCanvasGroup(prefab.transform, issues);
        ValidateBetDisCanvasGroup(prefab.transform, issues);

        if (log && issues.Count > 0)
            Debug.LogError("[UiBindingGuard] Critical UI binding issues:\n- " + string.Join("\n- ", issues));

        return issues;
    }

    private static void ValidateStartSettingsPanel(Transform root, List<string> issues)
    {
        var panel = root.GetComponentInChildren<StartSettingsPanel>(true);
        if (panel == null)
        {
            issues.Add("StartSettingsPanel missing in GameSceneInterface prefab.");
            return;
        }

        var so = new SerializedObject(panel);
        CheckRequiredRef(so, "windowRoot",          issues, "StartSettingsPanel.windowRoot");
        CheckRequiredRef(so, "languageValueText",   issues, "StartSettingsPanel.languageValueText");
        CheckRequiredRef(so, "resolutionValueText", issues, "StartSettingsPanel.resolutionValueText");
        CheckRequiredRef(so, "fullscreenValueText", issues, "StartSettingsPanel.fullscreenValueText");
        CheckRequiredRef(so, "musicValueText",      issues, "StartSettingsPanel.musicValueText");
        CheckRequiredRef(so, "sfxValueText",        issues, "StartSettingsPanel.sfxValueText");
        CheckRequiredRef(so, "muteValueText",       issues, "StartSettingsPanel.muteValueText");
        CheckRequiredRef(so, "autoSaveValueText",   issues, "StartSettingsPanel.autoSaveValueText");
        CheckRequiredRef(so, "resolutionPrevBtn",   issues, "StartSettingsPanel.resolutionPrevBtn");
        CheckRequiredRef(so, "resolutionNextBtn",   issues, "StartSettingsPanel.resolutionNextBtn");
        CheckRequiredRef(so, "fullscreenBtn",       issues, "StartSettingsPanel.fullscreenBtn");
        CheckRequiredRef(so, "musicDownBtn",        issues, "StartSettingsPanel.musicDownBtn");
        CheckRequiredRef(so, "musicUpBtn",          issues, "StartSettingsPanel.musicUpBtn");
        CheckRequiredRef(so, "sfxDownBtn",          issues, "StartSettingsPanel.sfxDownBtn");
        CheckRequiredRef(so, "sfxUpBtn",            issues, "StartSettingsPanel.sfxUpBtn");
        CheckRequiredRef(so, "muteBtn",             issues, "StartSettingsPanel.muteBtn");
        CheckRequiredRef(so, "autoSaveBtn",         issues, "StartSettingsPanel.autoSaveBtn");
        CheckRequiredRef(so, "closeBtn",            issues, "StartSettingsPanel.closeBtn");

        var languageBtn     = so.FindProperty("languageBtn");
        var languagePrevBtn = so.FindProperty("languagePrevBtn");
        var languageNextBtn = so.FindProperty("languageNextBtn");
        var hasLanguageSwitch =
            (languageBtn != null && languageBtn.objectReferenceValue != null) ||
            (languagePrevBtn != null && languagePrevBtn.objectReferenceValue != null &&
             languageNextBtn != null && languageNextBtn.objectReferenceValue != null);
        if (!hasLanguageSwitch)
            issues.Add("StartSettingsPanel language switch binding missing.");
    }

    private static void ValidateTurnIndicatorCanvasGroup(Transform root, List<string> issues)
    {
        var inGame = root.GetComponentInChildren<GameSceneInterfaceInGame>(true);
        if (inGame == null)
        {
            issues.Add("GameSceneInterfaceInGame missing in GameSceneInterface prefab.");
            return;
        }

        var indicator = FindByName<RectTransform>(inGame.transform, "TurnPhaseIndicator");
        if (indicator == null)
        {
            issues.Add("TurnPhaseIndicator missing under GameSceneInterfaceInGame.");
            return;
        }

        if (indicator.GetComponent<CanvasGroup>() == null)
            issues.Add("TurnPhaseIndicator missing CanvasGroup.");
    }

    private static void ValidateBetDisCanvasGroup(Transform root, List<string> issues)
    {
        var betDis = root.GetComponentInChildren<BetDis>(true);
        if (betDis == null)
        {
            issues.Add("BetDis missing in GameSceneInterface prefab.");
            return;
        }

        if (betDis.GetComponent<CanvasGroup>() == null)
            issues.Add("BetDis root missing CanvasGroup.");
    }

    private static bool AutoFixInternal(bool log, out int fixedCount)
    {
        fixedCount = 0;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            if (log)
                Debug.LogError($"[UiBindingGuard] Prefab missing: {PrefabPath}");
            return false;
        }

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (root == null)
            return false;

        try
        {
            fixedCount += AutoFixStartSettingsPanel(root.transform);
            fixedCount += AutoFixTurnIndicatorCanvasGroup(root.transform);
            fixedCount += AutoFixBetDisCanvasGroup(root.transform);

            if (fixedCount > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return true;
    }

    private static int AutoFixStartSettingsPanel(Transform root)
    {
        var fixedCount = 0;
        var panel      = root.GetComponentInChildren<StartSettingsPanel>(true);
        if (panel == null)
            return fixedCount;

        var panelRoot = panel.transform;
        var so        = new SerializedObject(panel);

        fixedCount += SetIfMissing(so, "backdrop", FindByName<Image>(panelRoot, "Backdrop")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "windowRoot",
                                   FindByName<RectTransform>(panelRoot, "Window") ?? panelRoot as RectTransform)
                          ? 1
                          : 0;
        fixedCount += SetIfMissing(so, "titleText",   FindByName<TMP_Text>(panelRoot, "Title")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "summaryText", FindByName<TMP_Text>(panelRoot, "Summary")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "languageValueText", FindByName<TMP_Text>(panelRoot, "LanguageValueText"))
                          ? 1
                          : 0;
        fixedCount += SetIfMissing(so, "resolutionValueText", FindByName<TMP_Text>(panelRoot, "ResolutionValueText"))
                          ? 1
                          : 0;
        fixedCount += SetIfMissing(so, "fullscreenValueText", FindByName<TMP_Text>(panelRoot, "FullscreenValueText"))
                          ? 1
                          : 0;
        fixedCount += SetIfMissing(so, "musicValueText", FindByName<TMP_Text>(panelRoot, "MusicValueText")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "sfxValueText",   FindByName<TMP_Text>(panelRoot, "SfxValueText")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "muteValueText",  FindByName<TMP_Text>(panelRoot, "MuteValueText")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "autoSaveValueText", FindByName<TMP_Text>(panelRoot, "AutoSaveValueText"))
                          ? 1
                          : 0;
        fixedCount += SetIfMissing(so, "languageBtn",     FindByName<TitleBtn>(panelRoot, "LanguageBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "languagePrevBtn", FindByName<TitleBtn>(panelRoot, "LanguagePrevBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "languageNextBtn", FindByName<TitleBtn>(panelRoot, "LanguageNextBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "resolutionPrevBtn", FindByName<TitleBtn>(panelRoot, "ResolutionPrevBtn"))
                          ? 1
                          : 0;
        fixedCount += SetIfMissing(so, "resolutionNextBtn", FindByName<TitleBtn>(panelRoot, "ResolutionNextBtn"))
                          ? 1
                          : 0;
        fixedCount += SetIfMissing(so, "fullscreenBtn", FindByName<TitleBtn>(panelRoot, "FullscreenBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "musicDownBtn",  FindByName<TitleBtn>(panelRoot, "MusicDownBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "musicUpBtn",    FindByName<TitleBtn>(panelRoot, "MusicUpBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "sfxDownBtn",    FindByName<TitleBtn>(panelRoot, "SfxDownBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "sfxUpBtn",      FindByName<TitleBtn>(panelRoot, "SfxUpBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "muteBtn",       FindByName<TitleBtn>(panelRoot, "MuteBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "autoSaveBtn",   FindByName<TitleBtn>(panelRoot, "AutoSaveBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "closeBtn",      FindByName<TitleBtn>(panelRoot, "CloseBtn")) ? 1 : 0;
        fixedCount += SetIfMissing(so, "metaUnlockBtn", FindByName<TitleBtn>(panelRoot, "MetaUnlockBtn")) ? 1 : 0;

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(panel);

        var titleBtns = panelRoot.GetComponentsInChildren<TitleBtn>(true);
        for (var i = 0; i < titleBtns.Length; i++)
        {
            var btn = titleBtns[i];
            if (btn == null) continue;
            if (btn.self == null)
            {
                btn.self = btn.GetComponent<Button>();
                fixedCount++;
            }

            if (btn.Text == null)
            {
                btn.Text = btn.GetComponentInChildren<TMP_Text>(true);
                fixedCount++;
            }
        }

        return fixedCount;
    }

    private static int AutoFixTurnIndicatorCanvasGroup(Transform root)
    {
        var inGame = root.GetComponentInChildren<GameSceneInterfaceInGame>(true);
        if (inGame == null)
            return 0;

        var indicator = FindByName<RectTransform>(inGame.transform, "TurnPhaseIndicator");
        if (indicator == null)
            return 0;

        if (indicator.GetComponent<CanvasGroup>() != null)
            return 0;

        indicator.gameObject.AddComponent<CanvasGroup>();
        EditorUtility.SetDirty(indicator.gameObject);
        return 1;
    }

    private static int AutoFixBetDisCanvasGroup(Transform root)
    {
        var betDis = root.GetComponentInChildren<BetDis>(true);
        if (betDis == null)
            return 0;

        if (betDis.GetComponent<CanvasGroup>() != null)
            return 0;

        betDis.gameObject.AddComponent<CanvasGroup>();
        EditorUtility.SetDirty(betDis.gameObject);
        return 1;
    }

    private static void CheckRequiredRef(SerializedObject so, string propertyName, List<string> issues, string title)
    {
        if (so == null || string.IsNullOrWhiteSpace(propertyName))
            return;
        var prop = so.FindProperty(propertyName);
        if (prop == null || prop.objectReferenceValue != null)
            return;
        issues.Add($"{title} missing.");
    }

    private static bool SetIfMissing(SerializedObject so, string propertyName, UObj value)
    {
        if (so == null || string.IsNullOrWhiteSpace(propertyName) || value == null)
            return false;
        var prop = so.FindProperty(propertyName);
        if (prop == null || prop.objectReferenceValue != null)
            return false;
        prop.objectReferenceValue = value;
        return true;
    }

    private static T FindByName<T>(Transform root, string objectName) where T : Component
    {
        if (root == null || string.IsNullOrWhiteSpace(objectName))
            return null;

        var all = root.GetComponentsInChildren<Transform>(true);
        for (var i = 0; i < all.Length; i++)
        {
            var tr = all[i];
            if (tr == null) continue;
            if (!string.Equals(tr.name, objectName, StringComparison.Ordinal)) continue;
            return tr.GetComponent<T>();
        }

        return null;
    }
}
#endif
