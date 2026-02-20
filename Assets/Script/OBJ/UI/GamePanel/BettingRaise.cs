using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BettingRaise : BaseUI
{
    private Character self => DataStream.I.Player;

    [SerializeField] private TMP_Text txt;
    [SerializeField] private TitleBtn Add;
    [SerializeField] private TitleBtn Sub;
    [SerializeField] private TitleBtn Confirm;
    [SerializeField] private TitleBtn Back;

    [Header("Raise Hints")]
    [SerializeField] private TMP_Text raiseRuleText;
    [SerializeField] private TMP_Text raiseReasonText;
    [SerializeField] private TMP_Text raiseSummaryText;

    private int _minBet;
    private int _curBet;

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
        ApplyRuntimeLayout();
        Add.self.onClick.RemoveListener(AddEvent);
        Sub.self.onClick.RemoveListener(SubEvent);
        Confirm.self.onClick.RemoveListener(ConfirmEvent);
        Back.self.onClick.RemoveListener(BackEvent);
        Add.self.onClick.AddListener(AddEvent);
        Sub.self.onClick.AddListener(SubEvent);
        Confirm.self.onClick.AddListener(ConfirmEvent);
        Back.self.onClick.AddListener(BackEvent);
        SetBet();
    }

    public override void Show()
    {
        base.Show();
        ApplyRuntimeLayout();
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
            txt.text = _curBet.ToString();

        if (Add?.self != null)
            Add.self.interactable = _curBet + _minBet <= maxRaise;
        if (Sub?.self != null)
            Sub.self.interactable = _curBet - _minBet >= _minBet;
        if (Confirm?.self != null)
            Confirm.self.interactable = _curBet > 0;

        UpdateRaiseHint();
        GlobalUIManager?.gamePanel_InGame?.PlayerIcon?.RefreshChips(_curBet);
    }

    private void UpdateRaiseHint()
    {
        var toCall = GetToCall();
        var minRaise = Mathf.Max(1, DataStream.I?.CurGameSaveData?.MinRaise ?? 1);
        var maxRaise = Mathf.Max(0, GetMaxRaiseAmount());
        var rule = $"ToCall: {toCall} | MinRaise: {minRaise} | MaxRaise: {maxRaise}";
        var reason = CanRaiseNow() ? "Raise available." : BuildCannotRaiseReason();

        if (raiseRuleText != null)
        {
            raiseRuleText.text = rule;
            raiseRuleText.raycastTarget = false;
        }

        if (raiseReasonText != null)
        {
            raiseReasonText.text = reason;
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
                raiseSummaryText.text = $"{rule}\n{reason}";
                raiseSummaryText.raycastTarget = false;
            }
        }

        ApplyRuntimeLayout();
    }

    private string BuildCannotRaiseReason()
    {
        var ds = DataStream.I;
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
        if (raiseSummaryText != null) return;
        if (raiseRuleText != null || raiseReasonText != null) return;

        var textGo = new GameObject("RaiseHintSummary_Auto", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(transform, false);
        var rect = (RectTransform)textGo.transform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 18f);
        rect.sizeDelta = new Vector2(760f, 88f);

        raiseSummaryText = textGo.GetComponent<TextMeshProUGUI>();
        raiseSummaryText.alignment = TextAlignmentOptions.Midline;
        raiseSummaryText.fontSize = 22f;
        raiseSummaryText.enableWordWrapping = true;
        raiseSummaryText.raycastTarget = false;
    }

    private void ApplyRuntimeLayout()
    {
        if (transform is RectTransform rootRect)
        {
            rootRect.anchorMin = new Vector2(1f, 0.5f);
            rootRect.anchorMax = new Vector2(1f, 0.5f);
            rootRect.pivot = new Vector2(1f, 0.5f);
            rootRect.anchoredPosition = new Vector2(-28f, -80f);
            rootRect.sizeDelta = new Vector2(390f, 228f);
        }

        var hintPanel = ResolveHintPanelRoot();
        if (hintPanel != null)
        {
            hintPanel.anchorMin = new Vector2(1f, 1f);
            hintPanel.anchorMax = new Vector2(1f, 1f);
            hintPanel.pivot = new Vector2(1f, 0f);
            hintPanel.anchoredPosition = new Vector2(-6f, 8f);
            hintPanel.sizeDelta = new Vector2(360f, 84f);
            DisablePanelRaycast(hintPanel);
        }

        ConfigureHintText(raiseRuleText, new Vector2(0f, 0.52f), new Vector2(1f, 1f), new Vector2(10f, 4f), new Vector2(-10f, -6f),
                          TextAlignmentOptions.Left, 18f);
        ConfigureHintText(raiseReasonText, new Vector2(0f, 0f), new Vector2(1f, 0.52f), new Vector2(10f, 6f), new Vector2(-10f, -4f),
                          TextAlignmentOptions.BottomLeft, 18f);
        ConfigureHintText(raiseSummaryText, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(10f, 8f), new Vector2(-10f, -8f),
                          TextAlignmentOptions.TopLeft, 18f);
    }

    private RectTransform ResolveHintPanelRoot()
    {
        if (raiseRuleText != null && raiseRuleText.rectTransform.parent is RectTransform rt)
            return rt;
        if (raiseReasonText != null && raiseReasonText.rectTransform.parent is RectTransform rt2)
            return rt2;
        if (raiseSummaryText != null && raiseSummaryText.rectTransform.parent is RectTransform rt3)
            return rt3;
        return null;
    }

    private static void ConfigureHintText(TMP_Text text, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
                                          TextAlignmentOptions alignment, float fontSize)
    {
        if (text == null) return;
        var rect = text.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        text.alignment = alignment;
        text.fontSize = fontSize;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
    }

    private static void DisablePanelRaycast(RectTransform panelRoot)
    {
        if (panelRoot == null) return;
        var image = panelRoot.GetComponent<Image>();
        if (image != null)
            image.raycastTarget = false;
    }
}
