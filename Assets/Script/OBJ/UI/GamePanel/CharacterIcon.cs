using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CharacterIcon : BaseUI
{
    private const            int      MomentumMax = 5;
    public                   Image    Icon;
    public                   Image    icon_chips;
    public                   Image    icon_dices;
    public                   TMP_Text magic;
    public                   TMP_Text joker;
    public                   TMP_Text status;
    [SerializeField] private TMP_Text statusBadge;

    [Header("Status Icon Strip")] [SerializeField]
    private RectTransform statusIconStripRoot;

    [SerializeField]  private StatusIconStrip statusIconStrip;
    [SerializeField]  private bool            hideStatusBadgeTextWhenStripReady = true;
    [HideInInspector] public  string          characterName;
    [HideInInspector] public  string          characterCid;
    public                    TMP_Text        chips;
    public                    TMP_Text        dice;
    private                   bool            _isPlayer;
    private                   bool            _loggedMissingStatusStripBindings;
    private                   int             _tempChips;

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
            if (dice  != null) dice.text  = "0";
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
            if (attr == null)
            {
                joker.text = "S0/B0/+0 | M0";
            }
            else
            {
                var linkageSummary = BuildLinkageSummary(attr, 1);
                joker.text =
                    $"S{attr.SmallJokerCharges}/B{attr.BigJokerCharges}/+{attr.ExtraJokerCount} | M{attr.Momentum}{linkageSummary}";
            }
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

        EnsureStatusIconStripIfNeeded();
        if (statusIconStrip != null)
            statusIconStrip.SetTokens(UIStatusTokenBuilder.BuildTokens(attr));

        if (statusBadge == null) return;
        var showBadge = !hideStatusBadgeTextWhenStripReady || statusIconStrip == null;
        statusBadge.gameObject.SetActive(showBadge);
        if (showBadge)
            statusBadge.text = BuildStatusBadgeComposite(attr);
    }

    private void EnsureStatusIconStripIfNeeded()
    {
        if (statusIconStripRoot == null)
        {
            if (statusBadge != null && statusBadge.rectTransform.parent != null)
            {
                var fromBadge = statusBadge.rectTransform.parent.Find("StatusIconStrip") as RectTransform;
                if (fromBadge != null)
                    statusIconStripRoot = fromBadge;
            }

            if (statusIconStripRoot == null && status != null && status.rectTransform.parent != null)
            {
                var fromStatus = status.rectTransform.parent.Find("StatusIconStrip") as RectTransform;
                if (fromStatus != null)
                    statusIconStripRoot = fromStatus;
            }
        }

        if (statusIconStrip == null && statusIconStripRoot != null)
            statusIconStrip = statusIconStripRoot.GetComponent<StatusIconStrip>();
        if (statusIconStrip == null)
            statusIconStrip = GetComponentInChildren<StatusIconStrip>(true);
        if (statusIconStrip != null && statusIconStripRoot == null)
            statusIconStripRoot = statusIconStrip.transform as RectTransform;

        if (statusIconStrip != null)
        {
            _loggedMissingStatusStripBindings = false;
            statusIconStrip.SetShowEmptyPlaceholder(false);
            return;
        }

        if (_loggedMissingStatusStripBindings) return;
        _loggedMissingStatusStripBindings = true;
        Debug.LogWarning("[CharacterIcon] Missing StatusIconStrip bindings. Fallback to text status only.");
    }

    private static string BuildLinkageSummary(CharacterAttribute attr, int maxTagCount)
    {
        if (attr == null || attr.LinkageTags == null || attr.LinkageTags.Count == 0 || maxTagCount <= 0)
            return string.Empty;

        var summary = new StringBuilder();
        summary.Append(" | ");
        var appended = 0;
        for (var i = 0; i < attr.LinkageTags.Count && appended < maxTagCount; i++)
        {
            var tag = attr.LinkageTags[i];
            if (tag      == LinkageTagType.None) continue;
            if (appended > 0) summary.Append("/");
            summary.Append(FormatLinkageTag(tag));
            appended++;
        }

        return appended > 0 ? summary.ToString() : string.Empty;
    }

    private static string BuildStatusBadgeComposite(CharacterAttribute attr)
    {
        var momentumSummary = BuildMomentumSummary(attr, 1);
        var statusSummary   = BuildCompactStatusSummary(attr, 1);
        if (string.IsNullOrWhiteSpace(statusSummary) || statusSummary == "-")
            return momentumSummary;
        return $"{momentumSummary}\n{statusSummary}";
    }

    private static string BuildCompactStatusSummary(CharacterAttribute attr, int maxTokens)
    {
        var tokens = UIStatusTokenBuilder.BuildTokens(attr);
        if (tokens == null || tokens.Count == 0 || maxTokens <= 0)
            return "-";

        var count   = Mathf.Min(maxTokens, tokens.Count);
        var summary = new StringBuilder();
        for (var i = 0; i < count; i++)
        {
            if (i > 0) summary.Append(' ');
            summary.Append(tokens[i].BuildBadgeText(false));
        }

        return summary.Length > 0 ? summary.ToString() : "-";
    }

    private static string BuildMomentumSummary(CharacterAttribute attr, int maxTagCount)
    {
        var momentum = Mathf.Clamp(attr?.Momentum ?? 0, 0, MomentumMax);
        var tags     = BuildLinkageTagList(attr, maxTagCount);
        return string.IsNullOrWhiteSpace(tags)
                   ? $"M{momentum}"
                   : $"M{momentum} {tags}";
    }

    private static string BuildLinkageTagList(CharacterAttribute attr, int maxTagCount)
    {
        if (attr == null || attr.LinkageTags == null || attr.LinkageTags.Count == 0 || maxTagCount <= 0)
            return string.Empty;

        var summary  = new StringBuilder();
        var appended = 0;
        for (var i = 0; i < attr.LinkageTags.Count && appended < maxTagCount; i++)
        {
            var tag = attr.LinkageTags[i];
            if (tag      == LinkageTagType.None) continue;
            if (appended > 0) summary.Append("/");
            summary.Append(FormatLinkageTag(tag));
            appended++;
        }

        return appended > 0 ? summary.ToString() : string.Empty;
    }

    private static string FormatLinkageTag(LinkageTagType tag)
    {
        return tag switch
        {
            LinkageTagType.Insight  => "INS",
            LinkageTagType.Pressure => "PRS",
            LinkageTagType.Chaos    => "CHS",
            LinkageTagType.Guard    => "GRD",
            _                       => "-"
        };
    }
}

public readonly struct UIStatusToken
{
    public readonly string Label;
    public readonly string ColorHex;
    public readonly string Detail;

    public UIStatusToken(string label, string colorHex, string detail)
    {
        Label    = string.IsNullOrWhiteSpace(label) ? "-" : label;
        ColorHex = string.IsNullOrWhiteSpace(colorHex) ? "8A8A8A" : colorHex.TrimStart('#');
        Detail   = string.IsNullOrWhiteSpace(detail) ? Label : detail;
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
            silenceRounds                           > 0 ? $"Silence:{silenceRounds}" : "Silence");
        Add(tokens, attr.OnlyCall,                                   "CALL", "FFB86C", "OnlyCall");
        Add(tokens, attr.LockedGame     || attr.LockedGamePending,   "LOCK", "D0D0D0", "Locked");
        Add(tokens, attr.IsSkipNextTurn || attr.SkipNextTurnPending, "SKIP", "FFC66D", "SkipTurn");
        Add(tokens, attr.ForceNextDiceBad || attr.ForceNextDiceBadPending || attr.AllDiceBadThisRound, "BAD", "FF5C8A",
            "ForcedBadDice");
        Add(tokens, attr.ConvertBadToGood,                     "B2G",   "7FEA9A", "Bad->Good");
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
