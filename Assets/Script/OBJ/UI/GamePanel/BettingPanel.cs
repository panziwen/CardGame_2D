using System;
using UnityEngine;

public class BettingPanel : BaseUI
{
    [SerializeField] private TitleBtn  Check;
    [SerializeField] private TitleBtn  Call;
    [SerializeField] private TitleBtn  Raise;
    [SerializeField] private TitleBtn  Fold;
    [SerializeField] private TitleBtn  AllIn;
    private                  Character self => DataStream.I.Player;
    // private                  BettingSystem _bettingSystem;

    protected override void Init()
    {
        base.Init();
        Check.self.onClick.RemoveListener(CheckEvent);
        Call.self.onClick.RemoveListener(CallEvent);
        Raise.self.onClick.RemoveListener(RaiseEvent);
        Fold.self.onClick.RemoveListener(FoldEvent);
        AllIn.self.onClick.RemoveListener(AllInEvent);
        Check.self.onClick.AddListener(CheckEvent);
        Call.self.onClick.AddListener(CallEvent);
        Raise.self.onClick.AddListener(RaiseEvent);
        Fold.self.onClick.AddListener(FoldEvent);
        AllIn.self.onClick.AddListener(AllInEvent);
    }

    private void CheckEvent()
    {
        SetAction(ActionType.Check);
    }

    private void CallEvent()
    {
        SetAction(ActionType.Call);
    }

    private void RaiseEvent()
    {
        SetAction(ActionType.Raise);
    }

    private void FoldEvent()
    {
        SetAction(ActionType.Fold);
    }

    private void AllInEvent()
    {
        SetAction(ActionType.AllIn);
    }

    private void ClosePanel()
    {
        GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
    }

    private void SetAction(ActionType action)
    {
        switch (action)
        {
            case ActionType.Check:
                GlobalEventCenter.BettingSystemCheck.Invoke(self);
                // _bettingSystem.Check(self);
                break;
            case ActionType.Call:
                self.WantToBet = DataStream.I.CurGameSaveData.LastBet;
                GlobalEventCenter.BettingSystemCall.Invoke(self);
                // _bettingSystem.Call(self);
                break;
            case ActionType.Raise:
                ClosePanel();
                GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingRaise);
                break;
            case ActionType.Fold:
                GlobalEventCenter.BettingSystemFold.Invoke(self);
                // _bettingSystem.Fold(self);
                break;
            case ActionType.AllIn:
                GlobalEventCenter.BettingSystemAllIn.Invoke(self);
                // _bettingSystem.AllIn(self);
                break;
            case ActionType.None:
            default:
                break;
        }

        if (self.HasActed)
        {
            ClosePanel();
            if (DataStream.I.NextState)
                DataStream.I.EventCenter.OnPhaseCompleted.Invoke();
            else
                DataStream.I.EventCenter.RotateAction.Invoke();
        }
    }
}