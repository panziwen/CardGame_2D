using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class GameSceneInterfaceNotInGame : BaseUI
{
    private CharacterAttribute _self;
    public  CharacterIcon      PlayerIcon;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        Show();
        PlayerIcon.Show();
    }

    public void Init(CharacterAttribute self)
    {
        _self = self;
        PlayerIcon.Init(_self.CharacterName, self.Data.f_CID, self.IsPlayer);
        PlayerIcon.RefreshData();
    }
}