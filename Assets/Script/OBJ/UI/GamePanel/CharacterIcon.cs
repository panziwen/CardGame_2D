using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CharacterIcon : BaseUI
{
    public                   Image    Icon;
    public                   Image    icon_chips;
    public                   Image    icon_dices;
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
        chips.text = (data?.Chips ?? 0).ToString();
        dice.text  = (data?.DiceCount ?? 0).ToString();
    }

    public void RefreshChips(int _chips)
    {
        var data = characterData;
        _tempChips = (data?.Chips ?? 0) - _chips;
        chips.text = _tempChips.ToString();
    }
}
