using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class RuleModifierUIBuilder : Editor
{
    [MenuItem("Tools/Rule Modifier/Build UI Prefabs")]
    public static void BuildPrefabs()
    {
        var folderPath = "Assets/Resources/Prefabs/UI";
        if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

        // 1. Create RuleCardUI Prefab
        var cardGo   = new GameObject("RuleCardUI", typeof(RectTransform));
        var cardRect = cardGo.GetComponent<RectTransform>();
        cardRect.sizeDelta                 = new Vector2(400, 150);
        cardGo.AddComponent<Image>().color = new Color(0, 0, 0, 0.7f); // Dark background

        var cardComp = cardGo.AddComponent<RuleCardUI>();

        // Name Text
        var nameGo = CreateText(cardGo.transform, "NameText", "Rule Name", 24, TextAlignmentOptions.TopLeft);
        ((RectTransform)nameGo.transform).anchoredPosition = new Vector2(0, 50);
        ReflectionSetField(cardComp, "nameText", nameGo.GetComponent<TMP_Text>());

        // Category Text
        var catGo = CreateText(cardGo.transform, "CategoryText", "[Base]", 18, TextAlignmentOptions.TopRight);
        ((RectTransform)catGo.transform).anchoredPosition = new Vector2(0, 50);
        ReflectionSetField(cardComp, "categoryText", catGo.GetComponent<TMP_Text>());

        // Desc Text
        var descGo = CreateText(cardGo.transform, "DescText", "Rule description goes here.", 16,
                                TextAlignmentOptions.Left);
        ((RectTransform)descGo.transform).sizeDelta        = new Vector2(380, 60);
        ((RectTransform)descGo.transform).anchoredPosition = new Vector2(0,   -10);
        ReflectionSetField(cardComp, "descText", descGo.GetComponent<TMP_Text>());

        // Stability Image (Star placeholder)
        var starGo = new GameObject("StabilityStar", typeof(RectTransform), typeof(Image));
        starGo.transform.SetParent(cardGo.transform);
        var starRect = starGo.GetComponent<RectTransform>();
        starRect.sizeDelta        = new Vector2(30,   30);
        starRect.anchoredPosition = new Vector2(-160, -55);
        ReflectionSetField(cardComp, "stabilityImage", starGo.GetComponent<Image>());

        // Stability Text
        var stabTextGo = CreateText(cardGo.transform, "StabilityText", "Stability: 3/5", 14, TextAlignmentOptions.Left);
        ((RectTransform)stabTextGo.transform).anchoredPosition = new Vector2(-70, -55);
        ReflectionSetField(cardComp, "stabilityText", stabTextGo.GetComponent<TMP_Text>());

        var cardPrefabPath = folderPath + "/RuleCardUI.prefab";
        var cardPrefab     = PrefabUtility.SaveAsPrefabAsset(cardGo, cardPrefabPath);
        DestroyImmediate(cardGo);

        // 2. Create RuleDisplayPanel Prefab
        var panelGo   = new GameObject("RuleDisplayPanel", typeof(RectTransform));
        var panelRect = panelGo.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(500,  800);
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot     = new Vector2(0.5f, 0.5f);

        var panelComp = panelGo.AddComponent<RuleDisplayPanel>();

        // Root for animation/visibility
        var rootGo = new GameObject("PanelRoot", typeof(RectTransform), typeof(Image));
        rootGo.transform.SetParent(panelGo.transform);
        var rootRect = rootGo.GetComponent<RectTransform>();
        rootRect.anchorMin                 = Vector2.zero;
        rootRect.anchorMax                 = Vector2.one;
        rootRect.offsetMin                 = Vector2.zero;
        rootRect.offsetMax                 = Vector2.zero;
        rootGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.4f);
        ReflectionSetField(panelComp, "panelRoot", rootGo);

        // Container with layout
        var containerGo = new GameObject("CardContainer", typeof(RectTransform), typeof(VerticalLayoutGroup),
                                         typeof(ContentSizeFitter));
        containerGo.transform.SetParent(rootGo.transform);
        var containerRect = containerGo.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.1f, 0.1f);
        containerRect.anchorMax = new Vector2(0.9f, 0.9f);
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        var vlg = containerGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing                = 10;
        vlg.childAlignment         = TextAnchor.UpperCenter;
        vlg.childControlHeight     = false;
        vlg.childForceExpandHeight = false;

        var csf = containerGo.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ReflectionSetField(panelComp, "cardContainer",  containerGo.transform);
        ReflectionSetField(panelComp, "ruleCardPrefab", cardPrefab.GetComponent<RuleCardUI>());
        ReflectionSetField(panelComp, "autoHideTime",   4f);

        var panelPrefabPath = folderPath + "/RuleDisplayPanel.prefab";
        PrefabUtility.SaveAsPrefabAsset(panelGo, panelPrefabPath);
        DestroyImmediate(panelGo);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[RuleModifierUIBuilder] Prefabs created successfully at {folderPath}");
    }

    private static GameObject CreateText(Transform            parent, string name, string content, int fontSize,
                                         TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(380, 40);

        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text          = content;
        tmp.fontSize      = fontSize;
        tmp.alignment     = align;
        tmp.color         = Color.white;
        tmp.raycastTarget = false;

        return go;
    }

    private static void ReflectionSetField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        if (field != null) field.SetValue(target, value);
        else Debug.LogError($"Field {fieldName} not found on {target.GetType().Name}");
    }
}
