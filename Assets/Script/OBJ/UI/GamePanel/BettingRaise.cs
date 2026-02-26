using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class BettingRaise : BaseUI
{
    [SerializeField] private TMP_Text txt;
    [SerializeField] private TitleBtn Add;
    [SerializeField] private TitleBtn Sub;
    [SerializeField] private TitleBtn QuickAdd10;
    [SerializeField] private TitleBtn QuickAdd50;
    [SerializeField] private TitleBtn QuickAdd100;
    [SerializeField] private TitleBtn Confirm;
    [SerializeField] private TitleBtn Back;

    [Header("Raise Hints")] [SerializeField]
    private TMP_Text raiseRuleText;

    [SerializeField] private TMP_Text raiseReasonText;
    [SerializeField] private TMP_Text raiseSummaryText;
    private                  int      _curBet;
    private                  bool     _loggedMissingRaiseSummaryBinding;

    private int       _minBet;
    private Character self => DataStream.I.Player;

    private bool CanRaiseNow()
    {
        var player = DataStream.I?.PlayerAtt;
        if (self == null || player == null || self.Enemy == null) return false;
        if (DataStream.I.CurrentTurnPhase != TurnPhaseExternal.Betting) return false;
        if (!DataStream.I.IsCurrentTurnActor(player)) return false;
        if (player.HasActed) return false;
        if (player.ActionType is ActionType.Fold or ActionType.AllIn) return false;
        if (player.OnlyCall) return false;
        return player.Chips > Mathf.Max(0, self.Enemy.CurrentBet - self.CurrentBet);
    }

    private int GetToCall()
    {
        if (self == null || self.Enemy == null) return 0;
        return Mathf.Max(0, self.Enemy.CurrentBet - self.CurrentBet);
    }

    private int GetMaxRaiseAmount()
    {
        if (self == null) return 0;
        return Mathf.Max(0, self.Chips - GetToCall());
    }

    protected override void Init()
    {
        base.Init();
        RebindButton(Add,         AddEvent);
        RebindButton(Sub,         SubEvent);
        RebindButton(QuickAdd10,  QuickAdd10Event);
        RebindButton(QuickAdd50,  QuickAdd50Event);
        RebindButton(QuickAdd100, QuickAdd100Event);
        RebindButton(Confirm,     ConfirmEvent);
        RebindButton(Back,        BackEvent);
        SetBet();
    }

    public override void Show()
    {
        base.Show();
        SetBet();
    }

    public void SetBet()
    {
        if (!CanRaiseNow())
        {
            UpdateRaiseHint();
            ClosePanel();
            return;
        }

        _minBet = Mathf.Max(1, DataStream.I.CurGameSaveData.MinRaise);
        var maxRaise = GetMaxRaiseAmount();
        _curBet = Mathf.Clamp(_curBet <= 0 ? _minBet : _curBet, _minBet, Mathf.Max(_minBet, maxRaise));
        UpdateRaiseUI();
    }

    private void AddEvent()
    {
        if (!CanRaiseNow()) return;
        var maxRaise = GetMaxRaiseAmount();
        _curBet = Mathf.Min(maxRaise, _curBet + _minBet);
        UpdateRaiseUI();
    }

    private void SubEvent()
    {
        if (!CanRaiseNow()) return;
        _curBet = Mathf.Max(_minBet, _curBet - _minBet);
        UpdateRaiseUI();
    }

    private void QuickAdd10Event()
    {
        QuickAddEvent(10);
    }

    private void QuickAdd50Event()
    {
        QuickAddEvent(50);
    }

    private void QuickAdd100Event()
    {
        QuickAddEvent(100);
    }

    private void QuickAddEvent(int amount)
    {
        if (!CanRaiseNow()) return;
        var maxRaise = GetMaxRaiseAmount();
        _curBet = Mathf.Min(maxRaise, _curBet + amount);
        UpdateRaiseUI();
    }

    private void ConfirmEvent()
    {
        if (!CanRaiseNow())
        {
            ClosePanel();
            return;
        }

        var player = DataStream.I.PlayerAtt.Self;
        ClosePanel();
        player.WantToBet = _curBet;
        GlobalEventCenter.BettingSystemRaise.Invoke(player);
    }

    private void BackEvent()
    {
        ClosePanel();
        GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingPanel);
    }

    private void ClosePanel()
    {
        GlobalUIManager?.gamePanel_InGame?.PlayerIcon?.RefreshData();
        GlobalUIManager.Close(SceneInterfacePanel.BettingRaise);
        GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
    }

    private void UpdateRaiseUI()
    {
        var maxRaise = Mathf.Max(_minBet, GetMaxRaiseAmount());
        _curBet = Mathf.Clamp(_curBet, _minBet, maxRaise);
        if (txt != null)
            txt.text = _curBet.ToString().Trans();

        if (Add?.self != null)
            Add.self.interactable = _curBet + _minBet <= maxRaise;
        if (Sub?.self != null)
            Sub.self.interactable = _curBet - _minBet >= _minBet;
        var canQuickAdd = _curBet < maxRaise;
        if (QuickAdd10?.self != null)
            QuickAdd10.self.interactable = canQuickAdd;
        if (QuickAdd50?.self != null)
            QuickAdd50.self.interactable = canQuickAdd;
        if (QuickAdd100?.self != null)
            QuickAdd100.self.interactable = canQuickAdd;
        if (Confirm?.self != null)
            Confirm.self.interactable = _curBet > 0;

        UpdateRaiseHint();
        GlobalUIManager?.gamePanel_InGame?.PlayerIcon?.RefreshChips(_curBet);
    }

    private void UpdateRaiseHint()
    {
        var toCall   = GetToCall();
        var minRaise = Mathf.Max(1, DataStream.I?.CurGameSaveData?.MinRaise ?? 1);
        var maxRaise = Mathf.Max(0, GetMaxRaiseAmount());
        var rule     = $"ToCall: {toCall} | MinRaise: {minRaise} | MaxRaise: {maxRaise}";
        var reason   = CanRaiseNow() ? "Raise available." : BuildCannotRaiseReason();

        if (raiseRuleText != null)
        {
            raiseRuleText.text          = rule;
            raiseRuleText.raycastTarget = false;
        }

        if (raiseReasonText != null)
        {
            raiseReasonText.text          = reason;
            raiseReasonText.raycastTarget = false;
        }

        var hasSplitHints = raiseRuleText != null && raiseReasonText != null;
        if (hasSplitHints)
        {
            if (raiseSummaryText != null)
                raiseSummaryText.gameObject.SetActive(false);
        }
        else
        {
            EnsureRaiseSummaryIfNeeded();
            if (raiseSummaryText != null)
            {
                raiseSummaryText.gameObject.SetActive(true);
                raiseSummaryText.text          = $"{rule}\n{reason}";
                raiseSummaryText.raycastTarget = false;
            }
        }
    }

    private string BuildCannotRaiseReason()
    {
        var ds     = DataStream.I;
        var player = ds?.PlayerAtt;
        if (self == null || self.Enemy == null || player == null) return "Unavailable: runtime actor missing.";
        if (ds.CurrentTurnPhase != TurnPhaseExternal.Betting) return "Unavailable: not in betting phase.";
        if (!ds.IsCurrentTurnActor(player)) return "Unavailable: not your turn.";
        if (player.HasActed) return "Unavailable: action already used.";
        if (player.ActionType is ActionType.Fold or ActionType.AllIn) return "Unavailable: already fold/all-in.";
        if (player.OnlyCall) return "Unavailable: only-call status.";
        if (player.Chips <= GetToCall()) return "Unavailable: not enough chips after call.";
        return "Unavailable.";
    }

    private void EnsureRaiseSummaryIfNeeded()
    {
        if (raiseSummaryText != null || raiseRuleText != null || raiseReasonText != null)
            return;

        if (_loggedMissingRaiseSummaryBinding) return;
        _loggedMissingRaiseSummaryBinding = true;
        Debug.LogError("[BettingRaise] Missing raise hint bindings. Runtime UI creation/layout is disabled.");
    }

    private static void RebindButton(TitleBtn btn, UnityAction action)
    {
        if (btn?.self == null)
            return;

        btn.self.onClick.RemoveListener(action);
        btn.self.onClick.AddListener(action);
    }
}
