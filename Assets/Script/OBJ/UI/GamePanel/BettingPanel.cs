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

    public override void Show()
    {
        base.Show();
        UpdateButtonsByState();
    }

    private bool CanActNow()
    {
        var playerAttr = DataStream.I?.PlayerAtt;
        if (self == null || self.Enemy == null || playerAttr == null) return false;
        if (DataStream.I.CurrentTurnPhase != TurnPhaseExternal.Betting) return false;
        if (!DataStream.I.IsCurrentTurnActor(playerAttr)) return false;
        if (playerAttr.HasActed) return false;
        if (playerAttr.ActionType is ActionType.Fold or ActionType.AllIn) return false;
        return true;
    }

    private void UpdateButtonsByState()
    {
        if (!CanActNow())
        {
            Check.gameObject.SetActive(false);
            Call.gameObject.SetActive(false);
            Raise.gameObject.SetActive(false);
            Fold.gameObject.SetActive(false);
            AllIn.gameObject.SetActive(false);
            return;
        }

        var myBet    = self.Attribute.CurrentBet;
        var enemyBet = self.Enemy.Attribute.CurrentBet;
        var toCall   = Math.Max(0, enemyBet - myBet);

        // Check 仅在无需补注时可见
        Check.gameObject.SetActive(toCall <= 0);

        // Call 仅在需要补注且有筹码时可见
        Call.gameObject.SetActive(toCall > 0 && self.Chips > 0);

        // Raise 仅在有多于跟注筹码时可见（可加注）
        Raise.gameObject.SetActive(!self.Attribute.OnlyCall && self.Chips > toCall);

        // Fold 在轮到行动时始终可用
        Fold.gameObject.SetActive(true);

        // AllIn 仅在有筹码时可见
        AllIn.gameObject.SetActive(self.Chips > 0 && !self.Attribute.OnlyCall);
    }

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
        // 设置为需要补齐的注额（对手当前下注 - 我已下注）
        var toCall = Math.Max(0, self.Enemy.CurrentBet - self.CurrentBet);
        self.WantToBet = toCall;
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
        if (!CanActNow())
        {
            ClosePanel();
            return;
        }

        switch (action)
        {
            case ActionType.Check:
                ClosePanel();
                GlobalEventCenter.BettingSystemCheck.Invoke(self);
                // _bettingSystem.Check(self);
                break;
            case ActionType.Call:
                ClosePanel();
                GlobalEventCenter.BettingSystemCall.Invoke(self);
                // _bettingSystem.Call(self);
                break;
            case ActionType.Raise:
                ClosePanel();
                GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingRaise);
                break;
            case ActionType.Fold:
                ClosePanel();
                GlobalEventCenter.BettingSystemFold.Invoke(self);
                // _bettingSystem.Fold(self);
                break;
            case ActionType.AllIn:
                ClosePanel();
                GlobalEventCenter.BettingSystemAllIn.Invoke(self);
                // _bettingSystem.AllIn(self);
                break;
            case ActionType.None:
            default:
                break;
        }
    }
}
