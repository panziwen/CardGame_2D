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

    private void UpdateButtonsByState()
    {
        if (self == null || self.Enemy == null) return;

        var myBet    = self.Attribute.CurrentBet;
        var enemyBet = self.Enemy.Attribute.CurrentBet;
        var toCall   = enemyBet - myBet;

        // Check 仅在无需补注时可见
        Check.gameObject.SetActive(toCall <= 0);

        // Call 仅在需要补注且有筹码时可见
        Call.gameObject.SetActive(toCall > 0 && self.Chips > 0);

        // Raise 仅在有多于跟注筹码时可见（可加注）
        Raise.gameObject.SetActive(self.Chips > Math.Max(0, toCall));

        // Fold 在有需要跟注时可见（也可视为始终可见，这里只在有下注需应对时显示）
        Fold.gameObject.SetActive(toCall > 0);

        // AllIn 仅在有筹码时可见
        AllIn.gameObject.SetActive(self.Chips > 0);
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
            GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Betting);
        }
    }
}