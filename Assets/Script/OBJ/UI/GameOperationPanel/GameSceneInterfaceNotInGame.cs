using UnityEngine.UI;

public class GameSceneInterfaceNotInGame : BaseUI
{
    public  Image              playerIcon;
    public  string             playerName;
    public  string             playerCID;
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