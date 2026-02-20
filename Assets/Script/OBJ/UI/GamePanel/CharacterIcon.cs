using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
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
            if (status != null) status.text = "-";
            if (statusBadge != null) statusBadge.text = "-";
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

        if (status != null)
            status.text = UIStatusTokenBuilder.BuildDetail(attr);

        if (statusBadge != null)
            statusBadge.text = UIStatusTokenBuilder.BuildBadge(attr);
    }

    public void RefreshChips(int _chips)
    {
        var data = characterData;
        _tempChips = (data?.Chips ?? 0) - _chips;
        if (chips != null)
            chips.text = _tempChips.ToString();
    }
}

internal static class UIStatusTokenBuilder
{
    public static string BuildBadge(CharacterAttribute attr, bool richText = true)
    {
        if (attr == null) return "-";

        var tokens = new List<string>(10);
        Add(tokens, IsSilenced(attr), "SIL", "FF7A7A", richText);
        Add(tokens, attr.OnlyCall, "CALL", "FFB86C", richText);
        Add(tokens, attr.LockedGame || attr.LockedGamePending, "LOCK", "D0D0D0", richText);
        Add(tokens, attr.IsSkipNextTurn || attr.SkipNextTurnPending, "SKIP", "FFC66D", richText);
        Add(tokens, attr.ForceNextDiceBad || attr.ForceNextDiceBadPending || attr.AllDiceBadThisRound, "BAD", "FF5C8A",
            richText);
        Add(tokens, attr.ConvertBadToGood, "B2G", "7FEA9A", richText);
        Add(tokens, attr.LoseVision || attr.LoseVisionPending, "BLIND", "B6A0FF", richText);
        Add(tokens, attr.LuckBonus > 0, "LUCK+", "6EE7FF", richText);
        Add(tokens, attr.LuckBonus < 0, "LUCK-", "8FB2FF", richText);
        Add(tokens, attr.NextDiceBonus > 0, "D+", "92F2C5", richText);
        Add(tokens, attr.MisfortuneImmunityRate > 0f, "IMM", "D6F56A", richText);

        return tokens.Count == 0 ? "-" : string.Join(" ", tokens);
    }

    public static string BuildDetail(CharacterAttribute attr)
    {
        if (attr == null) return "-";

        var sb = new StringBuilder();
        void Add(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            if (sb.Length > 0) sb.Append(" | ");
            sb.Append(value);
        }

        if (IsSilenced(attr))
            Add($"Silence:{Mathf.Max(attr.SilenceRoundsRemaining, attr.SilenceRoundsPending)}");
        if (attr.OnlyCall) Add("OnlyCall");
        if (attr.LockedGame || attr.LockedGamePending) Add("Locked");
        if (attr.IsSkipNextTurn || attr.SkipNextTurnPending) Add("SkipTurn");
        if (attr.ForceNextDiceBad || attr.ForceNextDiceBadPending || attr.AllDiceBadThisRound) Add("ForcedBadDice");
        if (attr.ConvertBadToGood) Add("Bad->Good");
        if (attr.LoseVision || attr.LoseVisionPending) Add("LoseVision");
        if (attr.LuckBonus != 0) Add($"Luck:{attr.LuckBonus:+#;-#;0}");
        if (attr.NextDiceBonus > 0) Add($"Dice+{attr.NextDiceBonus}");
        if (attr.MisfortuneImmunityRate > 0f) Add($"Immune:{attr.MisfortuneImmunityRate:P0}");

        return sb.Length == 0 ? "-" : sb.ToString();
    }

    private static bool IsSilenced(CharacterAttribute attr)
    {
        return attr != null && (attr.IsSilenced || attr.SilenceRoundsPending > 0 || attr.SilenceRoundsRemaining > 0);
    }

    private static void Add(List<string> tokens, bool condition, string label, string colorHex, bool richText)
    {
        if (!condition) return;
        tokens.Add(richText ? $"<color=#{colorHex}>[{label}]</color>" : $"[{label}]");
    }
}
