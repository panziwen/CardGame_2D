using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameSceneInterfaceNotInGame : BaseUI
{
    public                   Image    playerIcon;
    public                   Image    icon_chips;
    public                   Image    icon_dices;
    [HideInInspector] public string   playerName;
    [HideInInspector] public string   playerCID;
    public                   TMP_Text chips;
    public                   TMP_Text dice;

    private CharacterAttribute _self;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        RefreshUI();
        Show();
    }

    public void Init(CharacterAttribute self)
    {
        _self      = self;
        playerName = self.CharacterName;
        playerCID  = self.Self.Data.f_CID;
    }

    public void RefreshUI()
    {
        playerIcon.sprite = ToolBag.GetCharacterHeadImage(playerCID);
    }
}