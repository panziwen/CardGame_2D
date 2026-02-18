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
    [HideInInspector] public string   characterName;
    [HideInInspector] public string   characterCid;
    public                   TMP_Text chips;
    public                   TMP_Text dice;
    private                  bool     _isPlayer;
    private                  int      _tempChips = 0;

    private SaveSystemClass.CharacterSaveData characterData =>
        _isPlayer ? DataStream.I.PlayerSaveData : DataStream.I.NpcSaveData;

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
        Icon.sprite = ToolBag.GetCharacterHeadImage(characterCid);
        RefreshData();
    }

    public void RefreshData()
    {
        var data = characterData;
        var attr = _isPlayer ? DataStream.I?.PlayerAtt : DataStream.I?.NpcAtt;

        chips.text = (data?.Chips ?? 0).ToString();
        dice.text  = (data?.DiceCount ?? 0).ToString();

        if (magic != null)
            magic.text = (attr?.MagicCardCount ?? 0).ToString();

        if (joker != null)
        {
            if (attr == null) joker.text = "S0/B0/+0";
            else joker.text = $"S{attr.SmallJokerCharges}/B{attr.BigJokerCharges}/+{attr.ExtraJokerCount}";
        }

        if (status != null)
            status.text = BuildStatusText(attr);
    }

    public void RefreshChips(int _chips)
    {
        var data = characterData;
        _tempChips = (data?.Chips ?? 0) - _chips;
        chips.text = _tempChips.ToString();
    }

    private static string BuildStatusText(CharacterAttribute attr)
    {
        if (attr == null) return "-";

        var sb = new System.Text.StringBuilder();
        void Add(string v)
        {
            if (string.IsNullOrEmpty(v)) return;
            if (sb.Length > 0) sb.Append(" | ");
            sb.Append(v);
        }

        if (attr.IsSilenced || attr.SilenceRoundsPending > 0 || attr.SilenceRoundsRemaining > 0)
            Add($"Silence:{Mathf.Max(attr.SilenceRoundsRemaining, attr.SilenceRoundsPending)}");
        if (attr.OnlyCall) Add("OnlyCall");
        if (attr.LockedGame || attr.LockedGamePending) Add("Locked");
        if (attr.IsSkipNextTurn || attr.SkipNextTurnPending) Add("SkipTurn");
        if (attr.ForceNextDiceBad || attr.ForceNextDiceBadPending) Add("ForcedBadDice");
        if (attr.ConvertBadToGood) Add("Bad->Good");
        if (attr.LoseVision || attr.LoseVisionPending) Add("LoseVision");
        if (attr.LuckBonus != 0) Add($"Luck:{attr.LuckBonus:+#;-#;0}");
        if (attr.NextDiceBonus > 0) Add($"Dice+{attr.NextDiceBonus}");
        if (attr.MisfortuneImmunityRate > 0f) Add($"Immune:{attr.MisfortuneImmunityRate:P0}");

        return sb.Length == 0 ? "-" : sb.ToString();
    }
}
