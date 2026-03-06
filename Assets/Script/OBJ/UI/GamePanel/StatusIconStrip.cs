using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatusIconStrip : MonoBehaviour
{
    [SerializeField] private RectTransform  iconRoot;
    [SerializeField] private RectTransform  iconItemTemplate;
    [SerializeField] private int            maxVisibleIcons = 8;
    [SerializeField] private bool           showEmptyPlaceholder;
    [SerializeField] private string         emptyLabel        = "-";
    [SerializeField] private Color          fallbackIconColor = new(0.28f, 0.28f, 0.28f, 0.78f);
    [SerializeField] private Color          iconTextColor     = Color.white;
    private readonly         List<IconItem> _items            = new();

    private HorizontalLayoutGroup _layout;
    private bool                  _loggedMissingLayout;
    private bool                  _loggedMissingTemplate;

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
        var showCount  = Mathf.Min(tokenCount, Mathf.Max(1, maxVisibleIcons));
        var overflow   = Mathf.Max(0, tokenCount - showCount);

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
        {
            var fallbackLayout = GetComponent<HorizontalLayoutGroup>();
            if (fallbackLayout == null)
                fallbackLayout = GetComponentInChildren<HorizontalLayoutGroup>(true);

            if (fallbackLayout != null)
            {
                _layout  = fallbackLayout;
                iconRoot = fallbackLayout.transform as RectTransform;
            }
        }

        if (_layout == null)
        {
            if (_loggedMissingLayout) return;
            _loggedMissingLayout = true;
            var rootName = iconRoot != null ? iconRoot.name : "<null>";
            Debug.LogWarning($"[StatusIconStrip] iconRoot '{rootName}' has no HorizontalLayoutGroup; status icons will still render but may overlap.");
            return;
        }

        _loggedMissingLayout = false;
    }

    private void EnsureItemCount(int count)
    {
        while (_items.Count < count)
            _items.Add(CreateItem(_items.Count));
    }

    private IconItem CreateItem(int index)
    {
        if (iconItemTemplate == null)
        {
            if (!_loggedMissingTemplate)
            {
                _loggedMissingTemplate = true;
                Debug.LogError("[StatusIconStrip] Missing iconItemTemplate. Runtime UI creation is disabled.");
            }

            return new IconItem();
        }

        _loggedMissingTemplate = false;
        var itemRect = Instantiate(iconItemTemplate, iconRoot, false);
        itemRect.name = $"StatusIcon_{index}";
        itemRect.gameObject.SetActive(true);

        var bg = itemRect.GetComponent<Image>();
        if (bg != null)
            bg.raycastTarget = false;

        var layout = itemRect.GetComponent<LayoutElement>();
        var text   = itemRect.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null)
        {
            text.raycastTarget = false;
            text.text          = string.Empty;
        }

        return new IconItem
        {
            Rect   = itemRect,
            Bg     = bg,
            Text   = text,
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
            item.Text.text  = label;
            item.Text.color = iconTextColor;
        }

        if (item.Bg != null)
            item.Bg.color = bgColor;
    }

    private sealed class IconItem
    {
        public Image           Bg;
        public LayoutElement   Layout;
        public RectTransform   Rect;
        public TextMeshProUGUI Text;
    }
}
