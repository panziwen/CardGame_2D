using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class GameSceneInterfaceInGame : BaseUI
{
    public  CharacterIcon PlayerIcon;
    public  CharacterIcon NpcIcon;
    private int           _totalOperation;
    public  TitleBtn      dice;
    public  TitleBtn      magicCard;
    public  TitleBtn      betting;
    public  BetDis        BetDis;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        InitBtn();
        CharacterIconInit();
        GlobalEventCenter.GameStart.Invoke();
        BetDis.InitTxt();
        RefreshData();
    }

    private void InitBtn()
    {
        dice.self.onClick.RemoveListener(DiceEvent);
        magicCard.self.onClick.RemoveListener(MagicCardEvent);
        betting.self.onClick.RemoveListener(BettingEvent);
        dice.self.onClick.AddListener(DiceEvent);
        magicCard.self.onClick.AddListener(MagicCardEvent);
        betting.self.onClick.AddListener(BettingEvent);
        GlobalEventCenter.OnPhaseCompleted.RemoveListener(DisableDiceBtn);
        GlobalEventCenter.OnPhaseCompleted.AddListener(DisableDiceBtn);
    }

    public void RefreshData()
    {
        BetDis.Refresh();
        PlayerIcon.RefreshData();
        NpcIcon.RefreshData();
    }

    private void CharacterIconInit()
    {
        PlayerIcon.Init(DataStream.I.PlayerAtt.CharacterName, DataStream.I.PlayerAtt.Data.f_CID, true);
        NpcIcon.Init(DataStream.I.NpcAtt.CharacterName, DataStream.I.NpcAtt.Data.f_CID, false);
        PlayerIcon.Show();
        NpcIcon.Show();
    }

    private void DiceEvent()
    {
        if (GlobalUIManager.dicePanel.IsOpen)
        {
            GlobalUIManager.Close(SceneInterfacePanel.DicePanel);
        }
        else
        {
            GlobalUIManager.ShowPanel(SceneInterfacePanel.DicePanel);
        }
    }

    private void MagicCardEvent()
    {
    }

    private void BettingEvent()
    {
        if (GlobalUIManager.bettingPanel.IsOpen)
        {
            GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
        }
        else
        {
            GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingPanel);
        }
    }

    public void EnableDiceBtn()
    {
        dice.self.enabled = true;
    }

    private void DisableDiceBtn()
    {
        dice.self.enabled = false;
    }
}