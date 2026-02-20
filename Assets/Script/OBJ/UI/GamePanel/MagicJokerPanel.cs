using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MagicJokerPanel : BaseUI
{
    [Header("Root")]
    [SerializeField] private RectTransform panelRoot;

    [Header("Texts")]
    [SerializeField] private TMP_Text selectedMagicText;
    [SerializeField] private TMP_Text selectedMagicDescText;
    [SerializeField] private TMP_Text magicListText;
    [SerializeField] private TMP_Text reasonText;
    [SerializeField] private TMP_Text summaryText;

    [Header("Buttons")]
    [SerializeField] private TitleBtn prevMagicBtn;
    [SerializeField] private TitleBtn nextMagicBtn;
    [SerializeField] private TitleBtn useMagicBtn;
    [SerializeField] private TitleBtn useSmallJokerBtn;
    [SerializeField] private TitleBtn useBigJokerBtn;
    [SerializeField] private TitleBtn closeBtn;

    private int _selectedMagicIndex;
    private bool _listenersBound;

    protected override void Init()
    {
        base.Init();
        EnsureRuntimeWiringIfNeeded();
        BindButtonListeners();
        Hide();
    }

    public override void Show()
    {
        EnsureRuntimeWiringIfNeeded();
        BindButtonListeners();
        base.Show();
        RefreshView();
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        UnbindButtonListeners();
    }

    public void RefreshView()
    {
        var player = DataStream.I?.PlayerAtt;
        if (player == null)
        {
            SetTexts(
                "Selected: -",
                "No player runtime.",
                "Magic Cards: none",
                "Unavailable: player runtime missing."
            );
            SetButtonState(false, false, false, false, false, true);
            return;
        }

        var cards = player.MagicCards;
        var cardCount = cards?.Count ?? 0;
        if (cardCount <= 0)
            _selectedMagicIndex = 0;
        else
            _selectedMagicIndex = Mathf.Clamp(_selectedMagicIndex, 0, cardCount - 1);

        var selectedTitle = BuildSelectedMagicTitle(cards, _selectedMagicIndex);
        var selectedDesc = BuildSelectedMagicDesc(cards, _selectedMagicIndex);
        var listText = BuildMagicList(cards, _selectedMagicIndex);
        var reason = BuildAvailabilityReason(player);
        SetTexts(selectedTitle, selectedDesc, listText, reason);

        var canMagic = player.CanUseMagicCardNow() && cardCount > 0;
        var canSmall = player.CanUseJoker(JokerKind.Small);
        var canBig = player.CanUseJoker(JokerKind.Big);
        var canSwitch = cardCount > 1;
        SetButtonState(canSwitch, canSwitch, canMagic, canSmall, canBig, true);
    }

    private void OnPrevMagicClicked()
    {
        var player = DataStream.I?.PlayerAtt;
        var count = player?.MagicCardCount ?? 0;
        if (count <= 0) return;
        _selectedMagicIndex = (_selectedMagicIndex - 1 + count) % count;
        RefreshView();
    }

    private void OnNextMagicClicked()
    {
        var player = DataStream.I?.PlayerAtt;
        var count = player?.MagicCardCount ?? 0;
        if (count <= 0) return;
        _selectedMagicIndex = (_selectedMagicIndex + 1) % count;
        RefreshView();
    }

    private void OnUseMagicClicked()
    {
        var player = DataStream.I?.PlayerAtt;
        if (player == null) return;
        if (!player.TryUseMagicCard(_selectedMagicIndex))
        {
            RefreshView();
            return;
        }

        var count = player.MagicCardCount;
        if (count <= 0) _selectedMagicIndex = 0;
        else _selectedMagicIndex = Mathf.Clamp(_selectedMagicIndex, 0, count - 1);

        RefreshView();
        GlobalUIManager?.gamePanel_InGame?.RequestRefresh();
    }

    private void OnUseSmallJokerClicked()
    {
        TryUseJoker(JokerKind.Small);
    }

    private void OnUseBigJokerClicked()
    {
        TryUseJoker(JokerKind.Big);
    }

    private void OnCloseClicked()
    {
        GlobalUIManager?.Close(SceneInterfacePanel.MagicJokerPanel);
    }

    private void TryUseJoker(JokerKind kind)
    {
        var player = DataStream.I?.PlayerAtt;
        if (player == null) return;
        if (!player.TryUseJokerCard(kind))
        {
            RefreshView();
            return;
        }

        RefreshView();
        GlobalUIManager?.gamePanel_InGame?.RequestRefresh();
    }

    private void SetTexts(string selectedTitle, string selectedDesc, string list, string reason)
    {
        if (selectedMagicText != null) selectedMagicText.text = selectedTitle;
        if (selectedMagicDescText != null) selectedMagicDescText.text = selectedDesc;
        if (magicListText != null) magicListText.text = list;
        if (reasonText != null) reasonText.text = reason;

        EnsureSummaryTextIfNeeded();
        if (summaryText != null)
            summaryText.text = $"{selectedTitle}\n{selectedDesc}\n{list}\n{reason}";
    }

    private void SetButtonState(bool canPrev, bool canNext, bool canMagic, bool canSmall, bool canBig, bool canClose)
    {
        SetButtonInteractable(prevMagicBtn, canPrev);
        SetButtonInteractable(nextMagicBtn, canNext);
        SetButtonInteractable(useMagicBtn, canMagic);
        SetButtonInteractable(useSmallJokerBtn, canSmall);
        SetButtonInteractable(useBigJokerBtn, canBig);
        SetButtonInteractable(closeBtn, canClose);
    }

    private static void SetButtonInteractable(TitleBtn btn, bool enabled)
    {
        if (btn?.self == null) return;
        btn.self.interactable = enabled;
        btn.self.enabled = true;
    }

    private static string BuildSelectedMagicTitle(List<SkillData> cards, int selectedIndex)
    {
        var count = cards?.Count ?? 0;
        if (count <= 0) return "Selected: none";

        var index = Mathf.Clamp(selectedIndex, 0, count - 1);
        var card = cards[index];
        var cardName = string.IsNullOrWhiteSpace(card?.f_SkillName) ? $"Card {index + 1}" : card.f_SkillName;
        return $"Selected [{index + 1}/{count}]: {cardName}";
    }

    private static string BuildSelectedMagicDesc(List<SkillData> cards, int selectedIndex)
    {
        var count = cards?.Count ?? 0;
        if (count <= 0) return "No magic card in hand.";

        var index = Mathf.Clamp(selectedIndex, 0, count - 1);
        var card = cards[index];
        var desc = card?.f_SkillDis;
        if (string.IsNullOrWhiteSpace(desc))
            desc = card?.f_SkillEffect;
        if (string.IsNullOrWhiteSpace(desc))
            desc = "No description.";
        return desc;
    }

    private static string BuildMagicList(List<SkillData> cards, int selectedIndex)
    {
        var count = cards?.Count ?? 0;
        if (count <= 0) return "Magic Cards: none";

        var sb = new StringBuilder();
        for (var i = 0; i < count; i++)
        {
            var marker = i == selectedIndex ? ">" : " ";
            var card = cards[i];
            var cardName = string.IsNullOrWhiteSpace(card?.f_SkillName) ? $"Card {i + 1}" : card.f_SkillName;
            sb.Append(marker).Append(i + 1).Append(". ").Append(cardName);
            if (i < count - 1) sb.Append('\n');
        }
        return sb.ToString();
    }

    private static string BuildAvailabilityReason(CharacterAttribute player)
    {
        var ds = DataStream.I;
        if (player == null || ds == null) return "Unavailable: runtime missing.";
        if (ds.CurrentTurnPhase != TurnPhaseExternal.Betting) return "Unavailable: not in betting phase.";
        if (!ds.IsCurrentTurnActor(player)) return "Unavailable: not your turn.";
        if (player.ActionType is ActionType.Fold or ActionType.AllIn) return "Unavailable: already fold/all-in.";

        var canMagic = player.CanUseMagicCardNow();
        var canSmall = player.CanUseJoker(JokerKind.Small);
        var canBig = player.CanUseJoker(JokerKind.Big);
        if (canMagic || canSmall || canBig)
        {
            var available = new List<string>(3);
            if (canMagic) available.Add("Magic");
            if (canSmall) available.Add("Small Joker");
            if (canBig) available.Add("Big Joker");
            return $"Available: {string.Join(", ", available)}.";
        }

        if (player.IsSilenced)
            return "Unavailable: silenced (magic blocked).";

        if (player.MagicCardCount <= 0 && player.SmallJokerCharges <= 0 && player.BigJokerCharges <= 0 && player.ExtraJokerCount <= 0)
            return "Unavailable: no magic card or joker charge.";

        if (player.MagicUsedThisBettingTurn >= player.MagicCardUsePerBettingTurn)
            return "Unavailable: magic cap reached this betting turn.";

        return "Unavailable.";
    }

    private void EnsureRuntimeWiringIfNeeded()
    {
        if (panelRoot == null)
        {
            panelRoot = transform as RectTransform;
            if (panelRoot == null)
                panelRoot = gameObject.AddComponent<RectTransform>();
        }

        if (panelRoot.anchorMin == Vector2.zero && panelRoot.anchorMax == Vector2.zero && panelRoot.sizeDelta == Vector2.zero)
        {
            panelRoot.anchorMin = new Vector2(0.5f, 0.5f);
            panelRoot.anchorMax = new Vector2(0.5f, 0.5f);
            panelRoot.pivot = new Vector2(0.5f, 0.5f);
            panelRoot.anchoredPosition = new Vector2(0f, -10f);
            panelRoot.sizeDelta = new Vector2(980f, 360f);
        }

        var bg = GetComponent<Image>();
        if (bg == null) bg = gameObject.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.74f);

        var template = GetComponentInParent<TextMeshProUGUI>(true);
        magicListText ??= EnsureText("MagicListText", template,
                                     new Vector2(0f, 0.26f), new Vector2(0.34f, 0.96f), new Vector2(0f, 1f),
                                     new Vector2(10f, -10f), new Vector2(-8f, 8f),
                                     20f, TextAlignmentOptions.TopLeft, "Magic Cards: none");

        selectedMagicText ??= EnsureText("SelectedMagicText", template,
                                         new Vector2(0.34f, 0.78f), new Vector2(0.98f, 0.96f), new Vector2(0f, 1f),
                                         new Vector2(10f, -10f), new Vector2(-8f, 8f),
                                         23f, TextAlignmentOptions.TopLeft, "Selected: none");

        selectedMagicDescText ??= EnsureText("SelectedMagicDescText", template,
                                             new Vector2(0.34f, 0.40f), new Vector2(0.98f, 0.78f), new Vector2(0f, 1f),
                                             new Vector2(10f, -4f), new Vector2(-8f, 8f),
                                             20f, TextAlignmentOptions.TopLeft, "No description.");

        reasonText ??= EnsureText("ReasonText", template,
                                  new Vector2(0f, 0.18f), new Vector2(1f, 0.40f), new Vector2(0f, 0.5f),
                                  new Vector2(10f, 2f), new Vector2(-8f, -2f),
                                  20f, TextAlignmentOptions.MidlineLeft, "Unavailable.");

        prevMagicBtn ??= EnsureButton("PrevMagicBtn", template, "Prev",
                                      new Vector2(0.02f, 0.02f), new Vector2(0.20f, 0.16f),
                                      new Color(0.30f, 0.30f, 0.30f, 0.92f));

        nextMagicBtn ??= EnsureButton("NextMagicBtn", template, "Next",
                                      new Vector2(0.22f, 0.02f), new Vector2(0.40f, 0.16f),
                                      new Color(0.30f, 0.30f, 0.30f, 0.92f));

        useMagicBtn ??= EnsureButton("UseMagicBtn", template, "Use Magic",
                                     new Vector2(0.42f, 0.02f), new Vector2(0.60f, 0.16f),
                                     new Color(0.22f, 0.38f, 0.52f, 0.92f));

        useSmallJokerBtn ??= EnsureButton("UseSmallJokerBtn", template, "Small Joker",
                                          new Vector2(0.62f, 0.02f), new Vector2(0.80f, 0.16f),
                                          new Color(0.34f, 0.26f, 0.52f, 0.92f));

        useBigJokerBtn ??= EnsureButton("UseBigJokerBtn", template, "Big Joker",
                                        new Vector2(0.82f, 0.02f), new Vector2(0.98f, 0.16f),
                                        new Color(0.52f, 0.24f, 0.24f, 0.92f));

        closeBtn ??= EnsureButton("CloseBtn", template, "X",
                                  new Vector2(0.92f, 0.90f), new Vector2(0.98f, 0.98f),
                                  new Color(0.24f, 0.24f, 0.24f, 0.92f));
    }

    private TMP_Text EnsureText(string name, TMP_Text template, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                Vector2 offsetMin, Vector2 offsetMax, float size, TextAlignmentOptions alignment, string defaultText)
    {
        var rect = EnsureRect(name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var text = rect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = rect.gameObject.AddComponent<TextMeshProUGUI>();

        if (template != null)
        {
            text.font = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
            text.color = template.color;
        }
        else
        {
            text.color = Color.white;
        }

        text.text = defaultText;
        text.fontSize = size;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    private TitleBtn EnsureButton(string name, TMP_Text template, string label, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        var rect = EnsureRect(name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(0f, 0f);
        rect.offsetMax = new Vector2(0f, 0f);

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var image = rect.GetComponent<Image>();
        if (image == null) image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        var button = rect.GetComponent<Button>();
        if (button == null) button = rect.gameObject.AddComponent<Button>();

        var titleBtn = rect.GetComponent<TitleBtn>();
        if (titleBtn == null) titleBtn = rect.gameObject.AddComponent<TitleBtn>();
        titleBtn.self = button;
        titleBtn.Text = EnsureButtonText(rect, template, label);
        return titleBtn;
    }

    private static TMP_Text EnsureButtonText(RectTransform buttonRect, TMP_Text template, string label)
    {
        var child = buttonRect.Find("Text") as RectTransform;
        if (child == null)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            child = go.GetComponent<RectTransform>();
            child.SetParent(buttonRect, false);
        }

        child.anchorMin = Vector2.zero;
        child.anchorMax = Vector2.one;
        child.offsetMin = new Vector2(4f, 2f);
        child.offsetMax = new Vector2(-4f, -2f);

        if (child.GetComponent<CanvasRenderer>() == null)
            child.gameObject.AddComponent<CanvasRenderer>();
        var text = child.GetComponent<TextMeshProUGUI>();
        if (text == null) text = child.gameObject.AddComponent<TextMeshProUGUI>();

        if (template != null)
        {
            text.font = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
            text.color = template.color;
        }
        else
        {
            text.color = Color.white;
        }

        text.text = label;
        text.fontSize = 20f;
        text.alignment = TextAlignmentOptions.Midline;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        return text;
    }

    private RectTransform EnsureRect(string name)
    {
        var found = panelRoot.Find(name) as RectTransform;
        if (found != null) return found;

        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(panelRoot, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    private void EnsureSummaryTextIfNeeded()
    {
        if (summaryText != null) return;
        if (selectedMagicText != null || selectedMagicDescText != null || magicListText != null || reasonText != null)
            return;

        summaryText = EnsureText("MagicJokerSummary_Auto", null,
                                 new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                                 new Vector2(12f, 12f), new Vector2(-12f, -12f),
                                 20f, TextAlignmentOptions.TopLeft, string.Empty);
    }

    private void BindButtonListeners()
    {
        if (_listenersBound) return;
        _listenersBound = true;

        BindButton(prevMagicBtn, OnPrevMagicClicked);
        BindButton(nextMagicBtn, OnNextMagicClicked);
        BindButton(useMagicBtn, OnUseMagicClicked);
        BindButton(useSmallJokerBtn, OnUseSmallJokerClicked);
        BindButton(useBigJokerBtn, OnUseBigJokerClicked);
        BindButton(closeBtn, OnCloseClicked);
    }

    private void UnbindButtonListeners()
    {
        if (!_listenersBound) return;
        _listenersBound = false;

        UnbindButton(prevMagicBtn, OnPrevMagicClicked);
        UnbindButton(nextMagicBtn, OnNextMagicClicked);
        UnbindButton(useMagicBtn, OnUseMagicClicked);
        UnbindButton(useSmallJokerBtn, OnUseSmallJokerClicked);
        UnbindButton(useBigJokerBtn, OnUseBigJokerClicked);
        UnbindButton(closeBtn, OnCloseClicked);
    }

    private static void BindButton(TitleBtn btn, UnityEngine.Events.UnityAction onClick)
    {
        if (btn?.self == null) return;
        btn.self.onClick.RemoveListener(onClick);
        btn.self.onClick.AddListener(onClick);
    }

    private static void UnbindButton(TitleBtn btn, UnityEngine.Events.UnityAction onClick)
    {
        if (btn?.self == null) return;
        btn.self.onClick.RemoveListener(onClick);
    }
}
