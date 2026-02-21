using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CharacterIcon : BaseUI
{
    public                   Image    Icon;
    public                   Image    icon_chips;
    public                   Image    icon_dices;
    public                   TMP_Text magic;
    public                   TMP_Text joker;
    public                   TMP_Text status;
    [SerializeField] private TMP_Text statusBadge;
    [Header("Status Icon Strip")]
    [SerializeField] private RectTransform   statusIconStripRoot;
    [SerializeField] private StatusIconStrip statusIconStrip;
    [SerializeField] private bool            hideStatusBadgeTextWhenStripReady = true;
    [HideInInspector] public string   characterName;
    [HideInInspector] public string   characterCid;
    public                   TMP_Text chips;
    public                   TMP_Text dice;
    private                  bool     _isPlayer;
    private                  int      _tempChips = 0;

    private SaveSystemClass.CharacterSaveData characterData
    {
        get
        {
            var ds = DataStream.I;
            if (ds == null) return null;
            return _isPlayer ? ds.PlayerSaveData : ds.NpcSaveData;
        }
    }

    public void Init(string name, string id, bool _isPlayer)
    {
        characterName  = name;
        characterCid   = id;
        this._isPlayer = _isPlayer;
        RefreshUI();
    }

    public override void Show()
    {
        base.Show();
        RefreshData();
    }

    public void RefreshUI()
    {
        if (Icon != null)
            Icon.sprite = ToolBag.GetCharacterHeadImage(characterCid);
        RefreshData();
    }

    public void RefreshData()
    {
        var ds = DataStream.I;
        if (ds == null)
        {
            if (chips != null) chips.text = "0";
            if (dice != null) dice.text = "0";
            if (magic != null) magic.text = "0";
            if (joker != null) joker.text = "S0/B0/+0";
            RefreshStatusVisual(null);
            return;
        }

        var data = characterData;
        var attr = _isPlayer ? ds.PlayerAtt : ds.NpcAtt;

        if (chips != null)
            chips.text = (data?.Chips ?? 0).ToString();
        if (dice != null)
            dice.text = (data?.DiceCount ?? 0).ToString();

        if (magic != null)
            magic.text = (attr?.MagicCardCount ?? 0).ToString();

        if (joker != null)
        {
            if (attr == null) joker.text = "S0/B0/+0";
            else joker.text = $"S{attr.SmallJokerCharges}/B{attr.BigJokerCharges}/+{attr.ExtraJokerCount}";
        }

        RefreshStatusVisual(attr);
    }

    public void RefreshChips(int _chips)
    {
        var data = characterData;
        _tempChips = (data?.Chips ?? 0) - _chips;
        if (chips != null)
            chips.text = _tempChips.ToString();
    }

    private void RefreshStatusVisual(CharacterAttribute attr)
    {
        if (status != null)
            status.text = UIStatusTokenBuilder.BuildDetail(attr);

        if (statusBadge != null)
            statusBadge.text = UIStatusTokenBuilder.BuildBadge(attr);

        EnsureStatusIconStripIfNeeded();
        if (statusIconStrip == null) return;

        statusIconStrip.SetTokens(UIStatusTokenBuilder.BuildTokens(attr));
        if (statusBadge != null)
            statusBadge.gameObject.SetActive(!hideStatusBadgeTextWhenStripReady);
    }

    private void EnsureStatusIconStripIfNeeded()
    {
        if (statusIconStrip != null) return;
        if (statusIconStripRoot == null)
            statusIconStripRoot = ResolveStatusIconStripRoot();
        if (statusIconStripRoot == null) return;

        statusIconStrip = statusIconStripRoot.GetComponent<StatusIconStrip>();
        if (statusIconStrip == null)
            statusIconStrip = statusIconStripRoot.gameObject.AddComponent<StatusIconStrip>();
        statusIconStrip.SetShowEmptyPlaceholder(false);
    }

    private RectTransform ResolveStatusIconStripRoot()
    {
        if (statusIconStripRoot != null) return statusIconStripRoot;

        if (statusBadge != null && statusBadge.rectTransform.parent != null)
        {
            var badgeParent = statusBadge.rectTransform.parent;
            var existing = badgeParent.Find("StatusIconStrip");
            if (existing is RectTransform existingRect)
                return existingRect;

            var rootGo = new GameObject("StatusIconStrip", typeof(RectTransform));
            var rect = (RectTransform)rootGo.transform;
            rect.SetParent(badgeParent, false);
            ConfigureStatusStripRootLayout(rect);
            rect.SetSiblingIndex(statusBadge.rectTransform.GetSiblingIndex());
            return rect;
        }

        RectTransform fallback = status != null ? status.rectTransform : null;
        if (fallback == null || fallback.parent == null) return null;
        var existingFallback = fallback.parent.Find("StatusIconStrip");
        if (existingFallback is RectTransform existingFallbackRect) return existingFallbackRect;

        var fallbackGo = new GameObject("StatusIconStrip", typeof(RectTransform));
        var fallbackRect = (RectTransform)fallbackGo.transform;
        fallbackRect.SetParent(fallback.parent, false);
        CopyRectTransform(fallback, fallbackRect);
        return fallbackRect;
    }

    private static void ConfigureStatusStripRootLayout(RectTransform target)
    {
        if (target == null) return;
        target.anchorMin = new Vector2(0f, 0f);
        target.anchorMax = new Vector2(1f, 0f);
        target.pivot = new Vector2(0.5f, 0f);
        target.anchoredPosition = new Vector2(0f, 2f);
        target.sizeDelta = new Vector2(-12f, 24f);
        target.localScale = Vector3.one;
    }

    private static void CopyRectTransform(RectTransform source, RectTransform target)
    {
        if (source == null || target == null) return;
        target.anchorMin = source.anchorMin;
        target.anchorMax = source.anchorMax;
        target.pivot = source.pivot;
        target.anchoredPosition = source.anchoredPosition;
        target.sizeDelta = source.sizeDelta;
        target.localRotation = Quaternion.identity;
        target.localScale = Vector3.one;
    }
}

public readonly struct UIStatusToken
{
    public readonly string Label;
    public readonly string ColorHex;
    public readonly string Detail;

    public UIStatusToken(string label, string colorHex, string detail)
    {
        Label = string.IsNullOrWhiteSpace(label) ? "-" : label;
        ColorHex = string.IsNullOrWhiteSpace(colorHex) ? "8A8A8A" : colorHex.TrimStart('#');
        Detail = string.IsNullOrWhiteSpace(detail) ? Label : detail;
    }

    public string BuildBadgeText(bool richText)
    {
        return richText ? $"<color=#{ColorHex}>[{Label}]</color>" : $"[{Label}]";
    }
}

internal static class UIStatusTokenBuilder
{
    public static List<UIStatusToken> BuildTokens(CharacterAttribute attr)
    {
        var tokens = new List<UIStatusToken>(10);
        if (attr == null) return tokens;

        var silenceRounds = Mathf.Max(attr.SilenceRoundsPending, attr.SilenceRoundsRemaining);
        Add(tokens, IsSilenced(attr), silenceRounds > 0 ? $"SIL{silenceRounds}" : "SIL", "FF7A7A",
            silenceRounds > 0 ? $"Silence:{silenceRounds}" : "Silence");
        Add(tokens, attr.OnlyCall, "CALL", "FFB86C", "OnlyCall");
        Add(tokens, attr.LockedGame || attr.LockedGamePending, "LOCK", "D0D0D0", "Locked");
        Add(tokens, attr.IsSkipNextTurn || attr.SkipNextTurnPending, "SKIP", "FFC66D", "SkipTurn");
        Add(tokens, attr.ForceNextDiceBad || attr.ForceNextDiceBadPending || attr.AllDiceBadThisRound, "BAD", "FF5C8A",
            "ForcedBadDice");
        Add(tokens, attr.ConvertBadToGood, "B2G", "7FEA9A", "Bad->Good");
        Add(tokens, attr.LoseVision || attr.LoseVisionPending, "BLIND", "B6A0FF", "LoseVision");
        if (attr.LuckBonus > 0)
            Add(tokens, true, $"LU+{attr.LuckBonus}", "6EE7FF", $"Luck:+{attr.LuckBonus}");
        if (attr.LuckBonus < 0)
            Add(tokens, true, $"LU{attr.LuckBonus}", "8FB2FF", $"Luck:{attr.LuckBonus}");
        if (attr.NextDiceBonus > 0)
            Add(tokens, true, $"D+{attr.NextDiceBonus}", "92F2C5", $"Dice+{attr.NextDiceBonus}");
        if (attr.MisfortuneImmunityRate > 0f)
        {
            var immunePercent = Mathf.RoundToInt(attr.MisfortuneImmunityRate * 100f);
            Add(tokens, true, $"IMM{immunePercent}", "D6F56A", $"Immune:{immunePercent}%");
        }

        return tokens;
    }

    public static string BuildBadge(CharacterAttribute attr, bool richText = true)
    {
        var tokens = BuildTokens(attr);
        if (tokens.Count == 0) return "-";

        var badgeParts = new string[tokens.Count];
        for (var i = 0; i < tokens.Count; i++)
            badgeParts[i] = tokens[i].BuildBadgeText(richText);
        return string.Join(" ", badgeParts);
    }

    public static string BuildDetail(CharacterAttribute attr)
    {
        var tokens = BuildTokens(attr);
        if (tokens.Count == 0) return "-";

        var sb = new StringBuilder();
        void Add(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            if (sb.Length > 0) sb.Append(" | ");
            sb.Append(value);
        }

        foreach (var token in tokens)
            Add(token.Detail);

        return sb.Length == 0 ? "-" : sb.ToString();
    }

    private static bool IsSilenced(CharacterAttribute attr)
    {
        return attr != null && (attr.IsSilenced || attr.SilenceRoundsPending > 0 || attr.SilenceRoundsRemaining > 0);
    }

    private static void Add(List<UIStatusToken> tokens, bool condition, string label, string colorHex, string detail)
    {
        if (!condition) return;
        tokens.Add(new UIStatusToken(label, colorHex, detail));
    }
}
