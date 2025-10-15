using System;
using UnityEngine;
using UnityEngine.UI;

public class CharacterSelectBtn : BaseBtn
{
    private                  CharacterData _curData;
    [SerializeField] private Image         image;

    public void Init(CharacterData data)
    {
        _curData     = data;
        Text.text    = _curData.f_CharacterName;
        image.sprite = ToolBag.GetCharacterImage(_curData.f_CID);
        AddListener();
        ResetCurPosInPanel();
    }

    private void AddListener()
    {
        self.onClick.AddListener(() =>
        {
            CharacterUtility.CreateCharacter(_curData, _curData.IsPlayer());
            GlobalUIManager.gamePanel_NotInGame.Init(DataStream.I.PlayerAtt);
            GlobalUIManager.SceneFlow.LoadScene(AppScene.Table);
        });
    }

    public void RemoveAddListener()
    {
        self.onClick.RemoveAllListeners();
    }

    public override void Connect(GameFlowController gameFlow)
    {
        GameFlow = gameFlow;
    }

    private void ResetCurPosInPanel()
    {
        transform.localPosition = Vector3.zero;
    }
}