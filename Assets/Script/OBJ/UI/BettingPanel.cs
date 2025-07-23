using System;
using UnityEngine;

public class BettingPanel : BaseUI
{
    [SerializeField] private BaseBtn       Check;
    [SerializeField] private BaseBtn       Call;
    [SerializeField] private BaseBtn       Raise;
    [SerializeField] private BaseBtn       Fold;
    [SerializeField] private BaseBtn       AllIn;
    private                  Character     self;
    private                  BettingSystem _bettingSystem;

    protected override void Init()
    {
        base.Init();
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
        _bettingSystem.Check(self);
        ClosePanel();
    }

    private void CallEvent()
    {
        _bettingSystem.Call(self, _bettingSystem.MinBet);
        ClosePanel();
    }

    private void RaiseEvent()
    {
        GlobalUIManager.I.ShowOnly(SceneInterfacePanel.BettingRaise);
        ClosePanel();
    }

    private void FoldEvent()
    {
        ClosePanel();
    }

    private void AllInEvent()
    {
        ClosePanel();
    }

    private void ClosePanel()
    {
        GlobalUIManager.I.ShowOnly(SceneInterfacePanel.BettingPanel);
    }

    private void SetAction(ActionType action)
    {
        switch (action)
        {
            case ActionType.Check:
                _bettingSystem.Check(self);
                break;
            case ActionType.Call:
                _bettingSystem.Check(self);
                break;
            case ActionType.Raise:
                _bettingSystem.Check(self);
                break;
            case ActionType.Fold:
                _bettingSystem.Check(self);
                break;
            case ActionType.AllIn:
                _bettingSystem.Check(self);
                break;
            case ActionType.None:
            default:
                break;
        }
    }
}