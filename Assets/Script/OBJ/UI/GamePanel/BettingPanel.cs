using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BettingPanel : BaseUI
{
    [SerializeField] private TitleBtn Check;
    [SerializeField] private TitleBtn Call;
    [SerializeField] private TitleBtn Raise;
    [SerializeField] private TitleBtn Fold;
    [SerializeField] private TitleBtn AllIn;

    [Header("Rule Hints")]
    [SerializeField] private TMP_Text toCallHintText;
    [SerializeField] private TMP_Text minRaiseHintText;
    [SerializeField] private TMP_Text unavailableReasonText;
    [SerializeField] private TMP_Text bettingHintSummaryText;

    private Character self => DataStream.I.Player;

    public override void Show()
    {
        base.Show();
        ApplyRuntimeLayout();
        UpdateButtonsByState();
    }

    private bool CanActNow()
    {
        var ds = DataStream.I;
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
            SetHintTexts("ToCall: -", "MinRaise: -", BuildCannotActReason());
            return;
        }

        var myBet = self.Attribute.CurrentBet;
        var enemyBet = self.Enemy.Attribute.CurrentBet;
        var toCall = Math.Max(0, enemyBet - myBet);
        var minRaise = Math.Max(1, DataStream.I?.CurGameSaveData?.MinRaise ?? 1);

        Check.gameObject.SetActive(toCall <= 0);
        Call.gameObject.SetActive(toCall > 0 && self.Chips > 0);
        Raise.gameObject.SetActive(!self.Attribute.OnlyCall && self.Chips > toCall);
        Fold.gameObject.SetActive(true);
        AllIn.gameObject.SetActive(self.Chips > 0 && !self.Attribute.OnlyCall);

        SetHintTexts(
            $"ToCall: {toCall}",
            $"MinRaise: {minRaise}",
            BuildActionHintReason(toCall)
        );
    }

    protected override void Init()
    {
        base.Init();
        ApplyRuntimeLayout();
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
        var ds = DataStream.I;
        var playerAttr = ds?.PlayerAtt;
        if (self == null || self.Enemy == null || playerAttr == null) return "Unavailable: missing runtime actor.";
        if (ds.CurrentTurnPhase != TurnPhaseExternal.Betting) return "Unavailable: not in betting phase.";
        if (!ds.IsCurrentTurnActor(playerAttr)) return "Unavailable: not your turn.";
        if (playerAttr.HasActed) return "Unavailable: action already used.";
        if (playerAttr.ActionType is ActionType.Fold or ActionType.AllIn) return "Unavailable: actor already fold/all-in.";
        return "Unavailable.";
    }

    private string BuildActionHintReason(int toCall)
    {
        if (self == null || self.Enemy == null) return "Unavailable.";
        if (self.Attribute.OnlyCall) return "Raise disabled: OnlyCall status.";
        if (self.Chips <= toCall) return "Raise disabled: chips not enough after call.";
        if (toCall > 0) return $"Need {toCall} chips to call.";
        return "You can check or raise now.";
    }

    private void SetHintTexts(string toCall, string minRaise, string reason)
    {
        if (toCallHintText != null) toCallHintText.text = toCall;
        if (minRaiseHintText != null) minRaiseHintText.text = minRaise;
        if (unavailableReasonText != null) unavailableReasonText.text = reason;
        if (toCallHintText != null) toCallHintText.raycastTarget = false;
        if (minRaiseHintText != null) minRaiseHintText.raycastTarget = false;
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

        ApplyRuntimeLayout();
    }

    private void EnsureHintSummaryIfNeeded()
    {
        if (bettingHintSummaryText != null) return;
        if (toCallHintText != null || minRaiseHintText != null || unavailableReasonText != null) return;

        var textGo = new GameObject("BettingHintSummary_Auto", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(transform, false);
        var rect = (RectTransform)textGo.transform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -24f);
        rect.sizeDelta = new Vector2(640f, 78f);

        bettingHintSummaryText = textGo.GetComponent<TextMeshProUGUI>();
        bettingHintSummaryText.alignment = TextAlignmentOptions.Midline;
        bettingHintSummaryText.fontSize = 20f;
        bettingHintSummaryText.enableWordWrapping = true;
        bettingHintSummaryText.raycastTarget = false;
    }

    private void ApplyRuntimeLayout()
    {
        if (transform is RectTransform rootRect)
        {
            rootRect.anchorMin = new Vector2(1f, 0.5f);
            rootRect.anchorMax = new Vector2(1f, 0.5f);
            rootRect.pivot = new Vector2(1f, 0.5f);
            rootRect.anchoredPosition = new Vector2(-28f, 24f);
            rootRect.sizeDelta = new Vector2(430f, 580f);
        }

        var hintPanel = ResolveHintPanelRoot();
        if (hintPanel != null)
        {
            hintPanel.anchorMin = new Vector2(1f, 0f);
            hintPanel.anchorMax = new Vector2(1f, 0f);
            hintPanel.pivot = new Vector2(1f, 0f);
            hintPanel.anchoredPosition = new Vector2(-10f, 12f);
            hintPanel.sizeDelta = new Vector2(360f, 96f);
            DisablePanelRaycast(hintPanel);
        }

        ConfigureHintText(toCallHintText, new Vector2(0f, 0.55f), new Vector2(0.5f, 1f), new Vector2(10f, 4f), new Vector2(-6f, -6f),
                          TextAlignmentOptions.Left, 19f);
        ConfigureHintText(minRaiseHintText, new Vector2(0.5f, 0.55f), new Vector2(1f, 1f), new Vector2(6f, 4f), new Vector2(-10f, -6f),
                          TextAlignmentOptions.Right, 19f);
        ConfigureHintText(unavailableReasonText, new Vector2(0f, 0f), new Vector2(1f, 0.55f), new Vector2(10f, 8f), new Vector2(-10f, -4f),
                          TextAlignmentOptions.BottomLeft, 18f);
        ConfigureHintText(bettingHintSummaryText, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(10f, 8f), new Vector2(-10f, -8f),
                          TextAlignmentOptions.TopLeft, 18f);
    }

    private RectTransform ResolveHintPanelRoot()
    {
        if (toCallHintText != null && toCallHintText.rectTransform.parent is RectTransform rt)
            return rt;
        if (minRaiseHintText != null && minRaiseHintText.rectTransform.parent is RectTransform rt2)
            return rt2;
        if (unavailableReasonText != null && unavailableReasonText.rectTransform.parent is RectTransform rt3)
            return rt3;
        if (bettingHintSummaryText != null && bettingHintSummaryText.rectTransform.parent is RectTransform rt4)
            return rt4;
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
