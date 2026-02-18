using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class GameSceneInterfaceNotInGame : BaseUI
{
    private CharacterAttribute _self;
    public  CharacterIcon      PlayerIcon;
    public  Image              ProgressBar;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        Show();
        if (DataStream.I?.PlayerAtt != null)
            Init(DataStream.I.PlayerAtt);
        else
            Debug.LogWarning("[WorldUI] Player runtime missing when entering world scene.");
        PlayerIcon.Show();
        PlayerIcon.RefreshData();
    }

    public void Init(CharacterAttribute self)
    {
        _self = self;
        PlayerIcon.Init(_self.CharacterName, self.Data.f_CID, self.IsPlayer);
        PlayerIcon.RefreshData();
    }

    public void RefreshProgress()
    {
        ProgressBar.fillAmount = DataStream.I.WorldProgress.BossPoint / DataStream.I.WorldProgress.BossPointThreshold;
    }
}
