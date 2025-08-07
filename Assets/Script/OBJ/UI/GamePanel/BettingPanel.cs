using System;
using UnityEngine;

public class BettingPanel : BaseUI
{
    [SerializeField] private TitleBtn      Check;
    [SerializeField] private TitleBtn      Call;
    [SerializeField] private TitleBtn      Raise;
    [SerializeField] private TitleBtn      Fold;
    [SerializeField] private TitleBtn      AllIn;
    private                  Character     self;
    private                  BettingSystem _bettingSystem;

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

    public void Connect(BettingSystem bettingSystem)
    {
        _bettingSystem = bettingSystem;
    }

    public void SetCharacter(Character character)
    {
        self = character;
    }

    private void CheckEvent()
    {
        SetAction(ActionType.Check);
        ClosePanel();
    }

    private void CallEvent()
    {
        SetAction(ActionType.Call);
        ClosePanel();
    }

    private void RaiseEvent()
    {
        SetAction(ActionType.Call);
        ClosePanel();
    }

    private void FoldEvent()
    {
        SetAction(ActionType.Call);
        ClosePanel();
    }

    private void AllInEvent()
    {
        SetAction(ActionType.Call);
        ClosePanel();
    }

    private void ClosePanel()
    {
        GlobalUIManager.ShowOnly(SceneInterfacePanel.BettingPanel);
    }

    private void SetAction(ActionType action)
    {
        switch (action)
        {
            case ActionType.Check:
                _bettingSystem.Check(self);
                break;
            case ActionType.Call:
                _bettingSystem.Call(self, _bettingSystem.MinBet);
                break;
            case ActionType.Raise:
                GlobalUIManager.ShowOnly(SceneInterfacePanel.BettingRaise);
                break;
            case ActionType.Fold:
                _bettingSystem.Fold(self);
                break;
            case ActionType.AllIn:
                _bettingSystem.AllIn(self);
                break;
            case ActionType.None:
            default:
                break;
        }
    }
}