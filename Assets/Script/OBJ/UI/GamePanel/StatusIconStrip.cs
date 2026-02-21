using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatusIconStrip : MonoBehaviour
{
    [SerializeField] private RectTransform iconRoot;
    [SerializeField] private int           maxVisibleIcons = 8;
    [SerializeField] private float         iconMinWidth = 46f;
    [SerializeField] private float         iconHeight = 24f;
    [SerializeField] private float         iconSpacing = 4f;
    [SerializeField] private float         iconHorizontalPadding = 10f;
    [SerializeField] private bool          showEmptyPlaceholder = false;
    [SerializeField] private string        emptyLabel = "-";
    [SerializeField] private Color         fallbackIconColor = new(0.28f, 0.28f, 0.28f, 0.78f);
    [SerializeField] private Color         iconTextColor = Color.white;

    private HorizontalLayoutGroup _layout;
    private readonly List<IconItem> _items = new();

    private sealed class IconItem
    {
        public RectTransform  Rect;
        public Image          Bg;
        public TextMeshProUGUI Text;
        public LayoutElement  Layout;
    }

    private void Awake()
    {
        EnsureRoot();
    }

    public void SetShowEmptyPlaceholder(bool show)
    {
        showEmptyPlaceholder = show;
    }

    public void SetTokens(IReadOnlyList<UIStatusToken> tokens)
    {
        EnsureRoot();
        if (iconRoot == null) return;

        var tokenCount = tokens?.Count ?? 0;
        var showCount = Mathf.Min(tokenCount, Mathf.Max(1, maxVisibleIcons));
        var overflow = Mathf.Max(0, tokenCount - showCount);

        var requiredCount = showCount + (overflow > 0 ? 1 : 0);
        if (requiredCount == 0 && showEmptyPlaceholder)
            requiredCount = 1;

        EnsureItemCount(requiredCount);

        var index = 0;
        for (; index < showCount; index++)
            ApplyToken(_items[index], tokens[index]);

        if (overflow > 0)
        {
            ApplyLabel(_items[index], $"+{overflow}", fallbackIconColor);
            index++;
        }
        else if (showCount == 0 && showEmptyPlaceholder)
        {
            ApplyLabel(_items[index], emptyLabel, fallbackIconColor);
            index++;
        }

        for (; index < _items.Count; index++)
            _items[index].Rect.gameObject.SetActive(false);
    }

    private void EnsureRoot()
    {
        if (iconRoot == null)
            iconRoot = transform as RectTransform;
        if (iconRoot == null) return;

        _layout = iconRoot.GetComponent<HorizontalLayoutGroup>();
        if (_layout == null)
            _layout = iconRoot.gameObject.AddComponent<HorizontalLayoutGroup>();

        _layout.childAlignment = TextAnchor.MiddleLeft;
        _layout.childControlWidth = true;
        _layout.childControlHeight = true;
        _layout.childScaleWidth = false;
        _layout.childScaleHeight = false;
        _layout.childForceExpandWidth = false;
        _layout.childForceExpandHeight = false;
        _layout.spacing = Mathf.Max(0f, iconSpacing);
    }

    private void EnsureItemCount(int count)
    {
        while (_items.Count < count)
            _items.Add(CreateItem(_items.Count));
    }

    private IconItem CreateItem(int index)
    {
        var itemGo = new GameObject($"StatusIcon_{index}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
            typeof(LayoutElement));
        itemGo.transform.SetParent(iconRoot, false);

        var itemRect = (RectTransform)itemGo.transform;
        itemRect.anchorMin = new Vector2(0f, 0.5f);
        itemRect.anchorMax = new Vector2(0f, 0.5f);
        itemRect.pivot = new Vector2(0.5f, 0.5f);
        itemRect.sizeDelta = new Vector2(iconMinWidth, iconHeight);
        itemRect.localScale = Vector3.one;

        var bg = itemGo.GetComponent<Image>();
        bg.raycastTarget = false;

        var layout = itemGo.GetComponent<LayoutElement>();
        layout.minHeight = iconHeight;
        layout.preferredHeight = iconHeight;
        layout.flexibleHeight = 0f;
        layout.flexibleWidth = 0f;

        var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(itemRect, false);
        var textRect = (RectTransform)textGo.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(4f, 2f);
        textRect.offsetMax = new Vector2(-4f, -2f);

        var text = textGo.GetComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 14f;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        text.text = string.Empty;

        return new IconItem
        {
            Rect = itemRect,
            Bg = bg,
            Text = text,
            Layout = layout
        };
    }

    private void ApplyToken(IconItem item, UIStatusToken token)
    {
        var bgColor = fallbackIconColor;
        if (!string.IsNullOrWhiteSpace(token.ColorHex))
        {
            var parseInput = token.ColorHex.StartsWith("#") ? token.ColorHex : $"#{token.ColorHex}";
            if (ColorUtility.TryParseHtmlString(parseInput, out var parsed))
            {
                bgColor = parsed;
                if (bgColor.a < 0.45f)
                    bgColor.a = 0.78f;
            }
        }

        ApplyLabel(item, token.Label, bgColor);
    }

    private void ApplyLabel(IconItem item, string label, Color bgColor)
    {
        if (item == null || item.Rect == null) return;
        item.Rect.gameObject.SetActive(true);

        label ??= "-";
        if (item.Text != null)
        {
            item.Text.text = label;
            item.Text.color = iconTextColor;
        }

        if (item.Bg != null)
            item.Bg.color = bgColor;

        if (item.Layout != null)
        {
            var preferredTextWidth = item.Text != null ? item.Text.GetPreferredValues(label, 2048f, iconHeight).x : 0f;
            var width = Mathf.Max(iconMinWidth, preferredTextWidth + Mathf.Max(0f, iconHorizontalPadding) * 2f);
            item.Layout.minWidth = width;
            item.Layout.preferredWidth = width;
            item.Layout.minHeight = iconHeight;
            item.Layout.preferredHeight = iconHeight;
            item.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            item.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, iconHeight);
        }

        item.Rect.SetAsLastSibling();
    }
}
