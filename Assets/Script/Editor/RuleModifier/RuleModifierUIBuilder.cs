using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using System.IO;

public class RuleModifierUIBuilder : Editor
{
    [MenuItem("Tools/Rule Modifier/Build UI Prefabs")]
    public static void BuildPrefabs()
    {
        string folderPath = "Assets/Resources/Prefabs/UI";
        if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

        // 1. Create RuleCardUI Prefab
        GameObject cardGo = new GameObject("RuleCardUI", typeof(RectTransform));
        RectTransform cardRect = cardGo.GetComponent<RectTransform>();
        cardRect.sizeDelta = new Vector2(400, 150);
        cardGo.AddComponent<Image>().color = new Color(0, 0, 0, 0.7f); // Dark background
        
        RuleCardUI cardComp = cardGo.AddComponent<RuleCardUI>();

        // Name Text
        GameObject nameGo = CreateText(cardGo.transform, "NameText", "Rule Name", 24, TextAlignmentOptions.TopLeft);
        ((RectTransform)nameGo.transform).anchoredPosition = new Vector2(0, 50);
        ReflectionSetField(cardComp, "nameText", nameGo.GetComponent<TMP_Text>());

        // Category Text
        GameObject catGo = CreateText(cardGo.transform, "CategoryText", "[Base]", 18, TextAlignmentOptions.TopRight);
        ((RectTransform)catGo.transform).anchoredPosition = new Vector2(0, 50);
        ReflectionSetField(cardComp, "categoryText", catGo.GetComponent<TMP_Text>());

        // Desc Text
        GameObject descGo = CreateText(cardGo.transform, "DescText", "Rule description goes here.", 16, TextAlignmentOptions.Left);
        ((RectTransform)descGo.transform).sizeDelta = new Vector2(380, 60);
        ((RectTransform)descGo.transform).anchoredPosition = new Vector2(0, -10);
        ReflectionSetField(cardComp, "descText", descGo.GetComponent<TMP_Text>());

        // Stability Image (Star placeholder)
        GameObject starGo = new GameObject("StabilityStar", typeof(RectTransform), typeof(Image));
        starGo.transform.SetParent(cardGo.transform);
        RectTransform starRect = starGo.GetComponent<RectTransform>();
        starRect.sizeDelta = new Vector2(30, 30);
        starRect.anchoredPosition = new Vector2(-160, -55);
        ReflectionSetField(cardComp, "stabilityImage", starGo.GetComponent<Image>());

        // Stability Text
        GameObject stabTextGo = CreateText(cardGo.transform, "StabilityText", "Stability: 3/5", 14, TextAlignmentOptions.Left);
        ((RectTransform)stabTextGo.transform).anchoredPosition = new Vector2(-70, -55);
        ReflectionSetField(cardComp, "stabilityText", stabTextGo.GetComponent<TMP_Text>());

        string cardPrefabPath = folderPath + "/RuleCardUI.prefab";
        GameObject cardPrefab = PrefabUtility.SaveAsPrefabAsset(cardGo, cardPrefabPath);
        DestroyImmediate(cardGo);

        // 2. Create RuleDisplayPanel Prefab
        GameObject panelGo = new GameObject("RuleDisplayPanel", typeof(RectTransform));
        RectTransform panelRect = panelGo.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(500, 800);
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);

        RuleDisplayPanel panelComp = panelGo.AddComponent<RuleDisplayPanel>();

        // Root for animation/visibility
        GameObject rootGo = new GameObject("PanelRoot", typeof(RectTransform), typeof(Image));
        rootGo.transform.SetParent(panelGo.transform);
        RectTransform rootRect = rootGo.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        rootGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.4f);
        ReflectionSetField(panelComp, "panelRoot", rootGo);

        // Container with layout
        GameObject containerGo = new GameObject("CardContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        containerGo.transform.SetParent(rootGo.transform);
        RectTransform containerRect = containerGo.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.1f, 0.1f);
        containerRect.anchorMax = new Vector2(0.9f, 0.9f);
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;
        
        VerticalLayoutGroup vlg = containerGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 10;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlHeight = false;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = containerGo.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ReflectionSetField(panelComp, "cardContainer", containerGo.transform);
        ReflectionSetField(panelComp, "ruleCardPrefab", cardPrefab.GetComponent<RuleCardUI>());
        ReflectionSetField(panelComp, "autoHideTime", 4f);

        string panelPrefabPath = folderPath + "/RuleDisplayPanel.prefab";
        PrefabUtility.SaveAsPrefabAsset(panelGo, panelPrefabPath);
        DestroyImmediate(panelGo);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log($"[RuleModifierUIBuilder] Prefabs created successfully at {folderPath}");
    }

    private static GameObject CreateText(Transform parent, string name, string content, int fontSize, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(380, 40);
        
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        
        return go;
    }

    private static void ReflectionSetField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null) field.SetValue(target, value);
        else Debug.LogError($"Field {fieldName} not found on {target.GetType().Name}");
    }
}
