using System;
using TMPro;
using UnityEngine;

public class BettingPanel : BaseUI
{
    [SerializeField] private TitleBtn Check;
    [SerializeField] private TitleBtn Call;
    [SerializeField] private TitleBtn Raise;
    [SerializeField] private TitleBtn Fold;
    [SerializeField] private TitleBtn AllIn;

    [Header("Rule Hints")] [SerializeField]
    private TMP_Text toCallHintText;

    [SerializeField] private TMP_Text minRaiseHintText;
    [SerializeField] private TMP_Text unavailableReasonText;
    [SerializeField] private TMP_Text bettingHintSummaryText;
    private                  bool     _loggedMissingHintSummaryBinding;

    private Character self => DataStream.I.Player;

    public override void Show()
    {
        base.Show();
        UpdateButtonsByState();
    }

    private bool CanActNow()
    {
        var ds         = DataStream.I;
        var playerAttr = ds?.PlayerAtt;
        if (self == null || self.Enemy == null || playerAttr == null) return false;
        if (ds.CurrentTurnPhase != TurnPhaseExternal.Betting) return false;
        if (!ds.IsCurrentTurnActor(playerAttr)) return false;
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
            SetHintTexts("Call:-", "Min:-", BuildCannotActReason());
            return;
        }

        var myBet    = self.Attribute.CurrentBet;
        var enemyBet = self.Enemy.Attribute.CurrentBet;
        var toCall   = Math.Max(0, enemyBet - myBet);
        var minRaise = Math.Max(1, DataStream.I?.CurGameSaveData?.MinRaise ?? 1);

        var hasNoRaise  = RuleModifierManager.I != null && RuleModifierManager.I.HasRule("Proc_NoRaise");
        var hasForceBet = RuleModifierManager.I != null && RuleModifierManager.I.HasRule("Proc_ForceBet");

        Check.gameObject.SetActive(toCall <= 0 && !hasForceBet);
        Call.gameObject.SetActive(toCall > 0                    && self.Chips > 0);
        Raise.gameObject.SetActive(!hasNoRaise && !self.Attribute.OnlyCall && self.Chips > toCall);
        Fold.gameObject.SetActive(true);
        AllIn.gameObject.SetActive(!hasNoRaise && self.Chips > 0 && !self.Attribute.OnlyCall);

        SetHintTexts(
                     $"Call:{toCall}",
                     $"Min:{minRaise}",
                     BuildActionHintReason(toCall)
                    );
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
                break;
            case ActionType.Call:
                ClosePanel();
                GlobalEventCenter.BettingSystemCall.Invoke(self);
                break;
            case ActionType.Raise:
                ClosePanel();
                GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingRaise);
                break;
            case ActionType.Fold:
                ClosePanel();
                GlobalEventCenter.BettingSystemFold.Invoke(self);
                break;
            case ActionType.AllIn:
                ClosePanel();
                GlobalEventCenter.BettingSystemAllIn.Invoke(self);
                break;
            case ActionType.None:
            default:
                break;
        }
    }

    private string BuildCannotActReason()
    {
        var ds         = DataStream.I;
        var playerAttr = ds?.PlayerAtt;
        if (self == null || self.Enemy == null || playerAttr == null) return "Unavailable: missing runtime actor.";
        if (ds.CurrentTurnPhase != TurnPhaseExternal.Betting) return "Unavailable: not in betting phase.";
        if (!ds.IsCurrentTurnActor(playerAttr)) return "Unavailable: not your turn.";
        if (playerAttr.HasActed) return "Unavailable: action already used.";
        if (playerAttr.ActionType is ActionType.Fold or ActionType.AllIn)
            return "Unavailable: actor already fold/all-in.";
        return "Unavailable.";
    }

    private string BuildActionHintReason(int toCall)
    {
        if (self == null || self.Enemy == null) return "Unavailable.";
        if (self.Attribute.OnlyCall) return "Raise disabled: OnlyCall status.";
        if (self.Chips <= toCall) return "Raise disabled: chips not enough after call.";
        if (toCall     > 0) return $"Need {toCall} chips to call.";
        return "You can check or raise now.";
    }

    private void SetHintTexts(string toCall, string minRaise, string reason)
    {
        if (toCallHintText        != null) toCallHintText.text                 = toCall;
        if (minRaiseHintText      != null) minRaiseHintText.text               = minRaise;
        if (unavailableReasonText != null) unavailableReasonText.text          = reason;
        if (toCallHintText        != null) toCallHintText.raycastTarget        = false;
        if (minRaiseHintText      != null) minRaiseHintText.raycastTarget      = false;
        if (unavailableReasonText != null) unavailableReasonText.raycastTarget = false;

        var hasSplitHints = toCallHintText != null && minRaiseHintText != null && unavailableReasonText != null;
        if (hasSplitHints)
        {
            if (bettingHintSummaryText != null)
                bettingHintSummaryText.gameObject.SetActive(false);
        }
        else
        {
            EnsureHintSummaryIfNeeded();
            if (bettingHintSummaryText != null)
            {
                bettingHintSummaryText.gameObject.SetActive(true);
                bettingHintSummaryText.text = $"{toCall} | {minRaise}\n{reason}";
            }
        }
    }

    private void EnsureHintSummaryIfNeeded()
    {
        if (bettingHintSummaryText != null || toCallHintText != null || minRaiseHintText != null ||
            unavailableReasonText  != null)
            return;

        if (_loggedMissingHintSummaryBinding) return;
        _loggedMissingHintSummaryBinding = true;
        Debug.LogError("[BettingPanel] Missing hint text bindings. Runtime UI creation/layout is disabled.");
    }
}
