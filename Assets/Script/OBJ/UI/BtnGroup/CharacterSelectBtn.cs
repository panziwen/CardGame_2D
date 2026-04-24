using UnityEngine;
using UnityEngine.UI;

public class CharacterSelectBtn : BaseBtn
{
    [SerializeField] private Image          image;
    private                  CharacterData  _curData;
    public                   ParticleSystem particle;

    public void Init(CharacterData data)
    {
        _curData     = data;
        Text.text    = _curData.f_CharacterName;
        image.sprite = ToolBag.GetCharacterImage_ByID(_curData.f_CID);
        AddListener();
    }

    private void AddListener()
    {
        self.onClick.RemoveAllListeners();
        self.onClick.AddListener(OnClickSelectCharacter);
    }

    private void OnClickSelectCharacter()
    {
        if (_curData == null) return;

        var ds = DataStream.I;
        if (ds != null && ds.Player != null)
            Destroy(ds.Player.gameObject);

        CharacterUtility.CreateCharacter(_curData, _curData.IsPlayer());

        var panel = GlobalUIManager.gamePanel_NotInGame;
        if (panel != null)
            panel.NotifyPreBattleCharacterSelected();

        var sceneFlow = GlobalUIManager.SceneFlow;
        if (sceneFlow != null && sceneFlow.CurrentScene == AppScene.CharacterSelect && panel != null)
            return;

        panel?.Init(DataStream.I.PlayerAtt);
        sceneFlow?.LoadScene(AppScene.World);
    }

    public void RemoveAddListener()
    {
        self.onClick.RemoveAllListeners();
    }

    public override void Connect(GameFlow gameFlow)
    {
        GameFlow = gameFlow;
    }

    protected override void OnPEnter()
    {
        if (particle != null)
            particle.Play();
    }

    protected override void OnPExit()
    {
        if (particle != null)
            particle.Stop();
    }
}
