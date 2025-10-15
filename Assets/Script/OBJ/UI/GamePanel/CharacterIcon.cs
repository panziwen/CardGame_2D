using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CharacterIcon : BaseUI
{
    public                   Image    Icon;
    public                   Image    icon_chips;
    public                   Image    icon_dices;
    [HideInInspector] public string   CharacterName;
    [HideInInspector] public string   CharacterCID;
    public                   TMP_Text chips;
    public                   TMP_Text dice;
    private                  bool     isPlayer;

    public void Init(string name, string id, bool _isPlayer)
    {
        CharacterName = name;
        CharacterCID  = id;
        isPlayer      = _isPlayer;
        RefreshUI();
    }

    public override void Show()
    {
        base.Show();
        RefreshData();
    }

    public void RefreshUI()
    {
        Icon.sprite = ToolBag.GetCharacterHeadImage(CharacterCID);
        RefreshData();
    }

    public void RefreshData()
    {
        var characterData = isPlayer ? DataStream.I.PlayerSaveData : DataStream.I.NpcSaveData;
        chips.text = characterData.Chips.ToString();
        dice.text  = characterData.DiceCount.ToString();
    }
}