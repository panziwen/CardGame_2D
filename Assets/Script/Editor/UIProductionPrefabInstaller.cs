#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UObj = UnityEngine.Object;

[InitializeOnLoad]
public static class UIProductionPrefabInstaller
{
    private const string PrefabPath        = "Assets/Resources/Prefab/UI/GameSceneInterface.prefab";
    private const string AutoRunSessionKey = "CardGame.UI.NotInGameLoadout.AutoRun";
    private const string MenuPath          = "Tools/CardGame/UI/Apply Production UI Wiring";
    private const string MenuPathLoadout   = "Tools/CardGame/UI/Complete NotInGame Loadout Prefab";
    private const string MenuPathStyle     = "Tools/CardGame/UI/Apply Settings Style To All UI Prefabs";

    static UIProductionPrefabInstaller()
    {
        EditorApplication.delayCall += AutoCompleteNotInGameLoadoutIfMissing;
    }

    private static void AutoCompleteNotInGameLoadoutIfMissing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (SessionState.GetBool(AutoRunSessionKey, false))
            return;

        SessionState.SetBool(AutoRunSessionKey, true);
        try
        {
            if (!HasMissingNotInGameLoadoutBindings())
                return;

            CompleteNotInGameLoadoutPrefab();
            Debug.Log("[UIInstaller] Auto-completed missing NotInGame loadout prefab bindings.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UIInstaller] Auto-complete failed: {ex.Message}");
        }
    }

    [MenuItem(MenuPath)]
    public static void ApplyProductionUIWiring()
    {
        CompleteNotInGameLoadoutPrefab();
    }

    [MenuItem(MenuPathLoadout)]
    public static void CompleteNotInGameLoadoutPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (root == null)
        {
            Debug.LogError($"[UIInstaller] Cannot open prefab: {PrefabPath}");
            return;
        }

        try
        {
            var ui = root.GetComponentInChildren<GameSceneInterfaceNotInGame>(true);
            if (ui == null)
            {
                Debug.LogError("[UIInstaller] GameSceneInterfaceNotInGame not found.");
                return;
            }

            var template = root.GetComponentInChildren<TextMeshProUGUI>(true);

            var loadoutPanel = EnsureImagePanel(ui.transform,            "PreBattleLoadoutPanel",
                                                new Vector2(1f,   0.5f), new Vector2(1f,   0.5f), new Vector2(1f, 0.5f),
                                                new Vector2(-24f, 0f),   new Vector2(560f, 500f),
                                                new Color(0.06f, 0.10f, 0.18f, 0.94f));
            loadoutPanel.gameObject.SetActive(false);

            var loadoutTitle = EnsureTmpText(loadoutPanel, "LoadoutTitleText", template, 28f,
                                             TextAlignmentOptions.Midline,
                                             new Vector2(0f,  0.86f), new Vector2(1f,   1f),  new Vector2(0.5f, 0.5f),
                                             new Vector2(12f, 0f),    new Vector2(-12f, -4f), "Pre-Battle Loadout");
            var loadoutCharacter = EnsureTmpText(loadoutPanel, "LoadoutCharacterText", template, 22f,
                                                 TextAlignmentOptions.TopLeft,
                                                 new Vector2(0f,  0.66f), new Vector2(1f,   0.86f), new Vector2(0f, 1f),
                                                 new Vector2(16f, -4f),   new Vector2(-16f, 0f),
                                                 "Character: not selected");
            var loadoutDice = EnsureTmpText(loadoutPanel, "LoadoutDiceText", template, 20f,
                                            TextAlignmentOptions.TopLeft,
                                            new Vector2(0f,  0.46f), new Vector2(1f,   0.66f), new Vector2(0f, 1f),
                                            new Vector2(16f, -4f),   new Vector2(-16f, 0f),    "Dice Focus: -");
            var loadoutMagic = EnsureTmpText(loadoutPanel, "LoadoutMagicText", template, 20f,
                                             TextAlignmentOptions.TopLeft,
                                             new Vector2(0f,  0.26f), new Vector2(1f,   0.46f), new Vector2(0f, 1f),
                                             new Vector2(16f, -4f),   new Vector2(-16f, 0f),    "Magic Focus: -");
            var loadoutHint = EnsureTmpText(loadoutPanel, "LoadoutHintText", template, 18f,
                                            TextAlignmentOptions.TopLeft,
                                            new Vector2(0f,  0.13f), new Vector2(1f,   0.26f), new Vector2(0f, 1f),
                                            new Vector2(16f, -2f),   new Vector2(-16f, 0f),
                                            "Select character then start.");

            var loadoutPrevDiceBtn = EnsureTitleBtn(loadoutPanel,              "LoadoutPrevDiceBtn", template, "< Dice",
                                                    new Vector2(0.03f, 0.04f), new Vector2(0.17f, 0.12f),
                                                    UIRuntimeTheme.ButtonNeutralColor);
            var loadoutNextDiceBtn = EnsureTitleBtn(loadoutPanel,              "LoadoutNextDiceBtn", template, "Dice >",
                                                    new Vector2(0.18f, 0.04f), new Vector2(0.32f, 0.12f),
                                                    UIRuntimeTheme.ButtonSuccessColor);
            var loadoutPrevMagicBtn = EnsureTitleBtn(loadoutPanel, "LoadoutPrevMagicBtn", template, "< Magic",
                                                     new Vector2(0.34f, 0.04f), new Vector2(0.50f, 0.12f),
                                                     UIRuntimeTheme.ButtonNeutralColor);
            var loadoutNextMagicBtn = EnsureTitleBtn(loadoutPanel, "LoadoutNextMagicBtn", template, "Magic >",
                                                     new Vector2(0.51f, 0.04f), new Vector2(0.67f, 0.12f),
                                                     UIRuntimeTheme.ButtonPrimaryColor);
            var loadoutStartWorldBtn = EnsureTitleBtn(loadoutPanel, "LoadoutStartWorldBtn", template, "Enter World",
                                                      new Vector2(0.69f, 0.04f), new Vector2(0.97f, 0.12f),
                                                      UIRuntimeTheme.ButtonSuccessColor);

            var backFromMetaBtn = FindByName<TitleBtn>(ui.transform, "BackFromMetaBtn");
            var metaPanel       = FindByName<RectTransform>(ui.transform, "MetaUnlockPanel");
            metaPanel ??= FindByName<RectTransform>(ui.transform, "MetaUnlockPanel_Auto");
            if (backFromMetaBtn == null && metaPanel != null)
                backFromMetaBtn = EnsureTitleBtn(metaPanel,                 "BackFromMetaBtn", template, "Back",
                                                 new Vector2(0.84f, 0.80f), new Vector2(0.98f, 0.96f),
                                                 UIRuntimeTheme.ButtonDangerColor);

            SetSerializedRefs(ui, new Dictionary<string, UObj>
            {
                { "preBattleLoadoutPanelRoot", loadoutPanel },
                { "loadoutTitleText", loadoutTitle },
                { "loadoutCharacterText", loadoutCharacter },
                { "loadoutDiceText", loadoutDice },
                { "loadoutMagicText", loadoutMagic },
                { "loadoutHintText", loadoutHint },
                { "loadoutPrevDiceBtn", loadoutPrevDiceBtn },
                { "loadoutNextDiceBtn", loadoutNextDiceBtn },
                { "loadoutPrevMagicBtn", loadoutPrevMagicBtn },
                { "loadoutNextMagicBtn", loadoutNextMagicBtn },
                { "loadoutStartWorldBtn", loadoutStartWorldBtn },
                { "backFromMetaBtn", backFromMetaBtn }
            });

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[UIInstaller] Completed NotInGame loadout prefab wiring.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem(MenuPathStyle)]
    public static void ApplySettingsStyleToAllUiPrefabs()
    {
        var prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[]
        {
            "Assets/Resources/Prefab/UI",
            "Assets/Resources/Prefab/OBJ"
        });

        var changedCount = 0;
        for (var i = 0; i < prefabGuids.Length; i++)
        {
            var path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".prefab"))
                continue;

            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null)
                continue;

            try
            {
                UIRuntimeTheme.ApplyPanelTheme(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                changedCount++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[UIInstaller] Applied settings style to {changedCount} prefabs.");
    }

    private static bool HasMissingNotInGameLoadoutBindings()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
            return false;

        var ui = prefab.GetComponentInChildren<GameSceneInterfaceNotInGame>(true);
        if (ui == null)
            return false;

        var so = new SerializedObject(ui);
        return IsMissingRef(so, "backFromMetaBtn")           ||
               IsMissingRef(so, "preBattleLoadoutPanelRoot") ||
               IsMissingRef(so, "loadoutTitleText")          ||
               IsMissingRef(so, "loadoutCharacterText")      ||
               IsMissingRef(so, "loadoutDiceText")           ||
               IsMissingRef(so, "loadoutMagicText")          ||
               IsMissingRef(so, "loadoutHintText")           ||
               IsMissingRef(so, "loadoutPrevDiceBtn")        ||
               IsMissingRef(so, "loadoutNextDiceBtn")        ||
               IsMissingRef(so, "loadoutPrevMagicBtn")       ||
               IsMissingRef(so, "loadoutNextMagicBtn")       ||
               IsMissingRef(so, "loadoutStartWorldBtn");
    }

    private static bool IsMissingRef(SerializedObject so, string propertyName)
    {
        if (so == null || string.IsNullOrWhiteSpace(propertyName))
            return false;

        var prop = so.FindProperty(propertyName);
        if (prop == null)
            return false;

        return prop.objectReferenceValue == null;
    }

    private static RectTransform EnsureRect(Transform parent, string name)
    {
        var existing = FindByName<RectTransform>(parent, name);
        if (existing != null) return existing;

        var go   = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    private static RectTransform EnsureImagePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
                                                  Vector2   pivot,
                                                  Vector2   anchoredPos, Vector2 sizeDelta, Color color)
    {
        var rect = EnsureRect(parent, name);
        rect.anchorMin        = anchorMin;
        rect.anchorMax        = anchorMax;
        rect.pivot            = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta        = sizeDelta;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var image                = rect.GetComponent<Image>();
        if (image == null) image = rect.gameObject.AddComponent<Image>();
        image.color         = color;
        image.raycastTarget = true;
        return rect;
    }

    private static TMP_Text EnsureTmpText(Transform parent, string name, TMP_Text template, float fontSize,
                                          TextAlignmentOptions alignment,
                                          Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 offsetMin,
                                          Vector2 offsetMax, string defaultText)
    {
        var rect = EnsureRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot     = pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var text               = rect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = rect.gameObject.AddComponent<TextMeshProUGUI>();

        if (template != null)
        {
            text.font               = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
            text.color              = template.color;
        }
        else
        {
            text.color = UIRuntimeTheme.TextColor;
        }

        text.fontSize           = fontSize;
        text.alignment          = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget      = false;
        if (string.IsNullOrWhiteSpace(text.text))
            text.text = defaultText;
        return text;
    }

    private static TitleBtn EnsureTitleBtn(Transform parent, string name, TMP_Text template, string label,
                                           Vector2   anchorMin,
                                           Vector2   anchorMax, Color color)
    {
        var rect = EnsureRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot     = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var image                = rect.GetComponent<Image>();
        if (image == null) image = rect.gameObject.AddComponent<Image>();
        image.color = color;

        var button                 = rect.GetComponent<Button>();
        if (button == null) button = rect.gameObject.AddComponent<Button>();

        var titleBtn                   = rect.GetComponent<TitleBtn>();
        if (titleBtn == null) titleBtn = rect.gameObject.AddComponent<TitleBtn>();
        titleBtn.self = button;
        titleBtn.Text = EnsureButtonText(rect, template, label);
        return titleBtn;
    }

    private static TMP_Text EnsureButtonText(RectTransform buttonRect, TMP_Text template, string label)
    {
        var textRect = FindByName<RectTransform>(buttonRect, "Text");
        if (textRect == null)
        {
            var textGo = new GameObject("Text", typeof(RectTransform));
            textRect = textGo.GetComponent<RectTransform>();
            textRect.SetParent(buttonRect, false);
        }

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(4f,  2f);
        textRect.offsetMax = new Vector2(-4f, -2f);

        if (textRect.GetComponent<CanvasRenderer>() == null)
            textRect.gameObject.AddComponent<CanvasRenderer>();
        var text               = textRect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = textRect.gameObject.AddComponent<TextMeshProUGUI>();

        if (template != null)
        {
            text.font               = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
            text.color              = template.color;
        }
        else
        {
            text.color = UIRuntimeTheme.TextColor;
        }

        text.text               = label;
        text.fontSize           = 20f;
        text.alignment          = TextAlignmentOptions.Midline;
        text.enableWordWrapping = false;
        text.raycastTarget      = false;
        return text;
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

    private static void SetSerializedRefs(UObj target, Dictionary<string, UObj> refs)
    {
        if (target == null || refs == null || refs.Count == 0) return;
        var so = new SerializedObject(target);
        foreach (var kv in refs)
        {
            var prop = so.FindProperty(kv.Key);
            if (prop == null) continue;
            prop.objectReferenceValue = kv.Value;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }
}
#endif
