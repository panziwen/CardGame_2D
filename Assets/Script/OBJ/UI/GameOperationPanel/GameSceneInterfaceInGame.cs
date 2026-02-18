using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GameSceneInterfaceInGame : BaseUI
{
    public  CharacterIcon PlayerIcon;
    public  CharacterIcon NpcIcon;
    private int           _totalOperation;
    private bool          _refreshQueued;
    public  TitleBtn      dice;
    public  TitleBtn      magicCard;
    public  TitleBtn      betting;
    public  BetDis        BetDis;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        InitBtn();
        CharacterIconInit();
        DataStream.I?.EndResumeFromSave();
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
        DisableDiceBtn();
        RefreshMagicBtn();
        RefreshBettingBtn();
    }

    public void RefreshData()
    {
        _refreshQueued = false;
        BetDis.Refresh();
        PlayerIcon.RefreshData();
        NpcIcon.RefreshData();
        RefreshMagicBtn();
        RefreshBettingBtn();
    }

    public void RequestRefresh()
    {
        if (_refreshQueued) return;

        if (!isActiveAndEnabled)
        {
            RefreshData();
            return;
        }

        _refreshQueued = true;
        StartCoroutine(RefreshNextFrame());
    }

    private IEnumerator RefreshNextFrame()
    {
        yield return null;
        if (this == null) yield break;
        if (!isActiveAndEnabled)
        {
            _refreshQueued = false;
            yield break;
        }

        RefreshData();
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
        var player = DataStream.I?.PlayerAtt;
        if (player == null) return;
        if (dice == null || dice.self == null) return;
        if (!dice.self.enabled || !dice.self.interactable) return;
        if (player.HasUsedDice) return;
        if (player.dicePackger == null || player.dicePackger.Count == 0) return;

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
        var player = DataStream.I?.PlayerAtt;
        if (player == null) return;

        if (player.TryUseJokerCard())
        {
            RefreshMagicBtn();
            return;
        }

        if (!player.CanUseMagicCardNow())
        {
            Debug.Log("No usable joker or magic card right now.");
            return;
        }

        if (!player.TryUseMagicCard())
        {
            Debug.Log("Failed to use magic card.");
        }

        RefreshMagicBtn();
    }

    private void RefreshMagicBtn()
    {
        if (magicCard == null || magicCard.self == null) return;
        var player = DataStream.I?.PlayerAtt;
        var canUse = player != null && (player.CanUseAnyJoker() || player.CanUseMagicCardNow());
        magicCard.self.interactable = canUse;
        magicCard.self.enabled      = canUse;
    }

    private void BettingEvent()
    {
        var canUse = CanOpenBettingPanel();
        if (!canUse)
        {
            if (GlobalUIManager.bettingPanel.IsOpen)
                GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
            RefreshBettingBtn();
            return;
        }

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
        if (dice == null || dice.self == null) return;
        dice.self.enabled = true;
        dice.self.interactable = true;
    }

    public void DisableDiceBtn()
    {
        if (dice == null || dice.self == null) return;
        dice.self.interactable = false;
        dice.self.enabled = false;
    }

    private bool CanOpenBettingPanel()
    {
        var player = DataStream.I?.PlayerAtt;
        if (player == null || betting == null || betting.self == null) return false;
        if (DataStream.I.CurrentTurnPhase != TurnPhaseExternal.Betting) return false;
        if (!DataStream.I.IsCurrentTurnActor(player)) return false;
        if (player.HasActed) return false;
        if (player.ActionType is ActionType.Fold or ActionType.AllIn) return false;
        return true;
    }

    private void RefreshBettingBtn()
    {
        if (betting == null || betting.self == null) return;
        var canUse = CanOpenBettingPanel();
        betting.self.interactable = canUse;
        betting.self.enabled      = canUse;
        if (!canUse && GlobalUIManager.bettingPanel.IsOpen)
            GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
    }
}
