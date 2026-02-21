using System.Linq;
using System.Text;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

public class DicePanel : BaseUI
{
    public Transform content;
    public DiceBtn   diceBtn;

    [FormerlySerializedAs("\u4F7F\u7528Btn")]
    public TitleBtn UseBtn;

    [FormerlySerializedAs("\u53D6\u6D88Btn")]
    public TitleBtn CancelBtn;

    [Header("Dice Detail")]
    [SerializeField] private TMP_Text diceDetailText;
    [SerializeField] private TMP_Text diceBlockedReasonText;
    [SerializeField] private TMP_Text diceSummaryText;
    [SerializeField] private Color    diceDetailTextColor        = new(0.92f, 0.96f, 1f, 1f);
    [SerializeField] private Color    diceBlockedReasonTextColor = new(0.97f, 0.84f, 0.55f, 1f);
    [SerializeField] private Color    diceDetailPanelColor       = new(0.07f, 0.11f, 0.17f, 0.86f);

    private DiceAttribute curDice;

    public void SetDice(List<DiceAttribute> diceList)
    {
        content.DestroyAllChildren();
        curDice = null;
        if (diceList == null || diceList.Count == 0)
        {
            RefreshDiceDetailAndState();
            return;
        }

        foreach (var o in diceList)
        {
            var dice = Instantiate(diceBtn, content, true);
            dice.Init(o, this);
        }

        // Default to first option to avoid stale selection from previous open.
        curDice = diceList[0];
        RefreshDiceDetailAndState();
    }

    public void SetChooseDice(DiceAttribute dice)
    {
        curDice = dice;
        RefreshDiceDetailAndState();
    }

    public override void Show()
    {
        base.Show();
        ApplyRuntimeLayout();
        RefreshDiceDetailAndState();
    }

    protected override void Init()
    {
        base.Init();
        ApplyRuntimeLayout();
        CancelBtn.self.onClick.RemoveAllListeners();
        UseBtn.self.onClick.RemoveAllListeners();
        UseBtn.self.onClick.AddListener(UseDice);
        CancelBtn.self.onClick.AddListener(() =>
        {
            var player = DataStream.I.PlayerAtt;
            if (player != null)
            {
                player.HasUsedDice = true;
                GlobalEventCenter.TurnActionCompleted.Invoke(player);
            }

            GlobalUIManager.I.gamePanel_InGame?.DisableDiceBtn();
            Hide();
        });
        RefreshDiceDetailAndState();
    }

    private void UseDice()
    {
        var player = DataStream.I.PlayerAtt;
        if (player == null || player.HasUsedDice || curDice == null)
        {
            RefreshDiceDetailAndState();
            return;
        }

        player.ExecuteUseDice(curDice);
        player.HasUsedDice = true;

        GlobalUIManager.I.gamePanel_InGame?.DisableDiceBtn();
        Hide();
    }

    private void RefreshDiceDetailAndState()
    {
        ApplyRuntimeLayout();
        var blockedReason = GetBlockedReason();
        if (diceBlockedReasonText != null)
        {
            diceBlockedReasonText.text = blockedReason;
            diceBlockedReasonText.raycastTarget = false;
        }

        if (UseBtn?.self != null)
            UseBtn.self.interactable = string.IsNullOrWhiteSpace(blockedReason) && curDice != null;

        var detail = BuildDiceDetail(curDice);
        if (diceDetailText != null)
        {
            diceDetailText.text = detail;
            diceDetailText.raycastTarget = false;
        }

        var hasSplitHints = diceDetailText != null && diceBlockedReasonText != null;
        if (hasSplitHints)
        {
            if (diceSummaryText != null)
                diceSummaryText.gameObject.SetActive(false);
        }
        else
        {
            EnsureSummaryTextIfNeeded();
            if (diceSummaryText != null)
            {
                diceSummaryText.gameObject.SetActive(true);
                diceSummaryText.text = string.IsNullOrWhiteSpace(blockedReason) ? detail : $"{detail}\n{blockedReason}";
            }
        }
    }

    private string GetBlockedReason()
    {
        var ds = DataStream.I;
        var player = ds?.PlayerAtt;
        if (player == null) return "Unavailable: player runtime missing.";
        if (ds.CurrentTurnPhase != TurnPhaseExternal.Dice) return "Unavailable: not in dice phase.";
        if (!ds.IsCurrentTurnActor(player)) return "Unavailable: not your turn.";
        if (player.HasUsedDice) return "Unavailable: dice already used this round.";
        if (player.dicePackger == null || player.dicePackger.Count == 0) return "Unavailable: no dice left.";
        if (curDice == null) return "Select a dice first.";
        return string.Empty;
    }

    private static string BuildDiceDetail(DiceAttribute dice)
    {
        if (dice == null) return "Dice: <none>";

        var sb = new StringBuilder();
        sb.AppendLine($"Dice: {dice.DiceType}");
        sb.AppendLine($"Sides: {Mathf.Max(0, dice.Sides)}");

        var faces = dice.DiceFaces;
        if (faces == null || faces.Count == 0)
        {
            sb.Append("No face data.");
            return sb.ToString();
        }

        var preview = faces
                      .Where(face => face != null)
                      .Take(3)
                      .Select(face =>
                              {
                                  var skill = face.SkillData;
                                  if (skill == null || string.IsNullOrWhiteSpace(skill.f_SkillName))
                                      return $"{face.FaceValue}: Neutral";
                                  return $"{face.FaceValue}: {skill.f_SkillName}";
                              });

        sb.Append("Preview: ").Append(string.Join(" | ", preview));
        return sb.ToString();
    }

    private void EnsureSummaryTextIfNeeded()
    {
        if (diceSummaryText != null) return;
        if (diceDetailText != null || diceBlockedReasonText != null) return;

        var textGo = new GameObject("DiceDetailSummary_Auto", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(transform, false);
        var rect = (RectTransform)textGo.transform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -28f);
        rect.sizeDelta = new Vector2(700f, 110f);

        diceSummaryText = textGo.GetComponent<TextMeshProUGUI>();
        diceSummaryText.alignment = TextAlignmentOptions.Midline;
        diceSummaryText.fontSize = 20f;
        diceSummaryText.enableWordWrapping = true;
        diceSummaryText.raycastTarget = false;
    }

    private void ApplyRuntimeLayout()
    {
        if (transform is RectTransform rootRect)
        {
            rootRect.anchorMin = new Vector2(1f, 0.5f);
            rootRect.anchorMax = new Vector2(1f, 0.5f);
            rootRect.pivot = new Vector2(1f, 0.5f);
            rootRect.anchoredPosition = new Vector2(-22f, -12f);
            rootRect.sizeDelta = new Vector2(336f, 508f);
            rootRect.SetAsLastSibling();
        }

        var scrollViewRect = ResolveScrollViewRect();
        if (scrollViewRect != null)
        {
            scrollViewRect.anchorMin = new Vector2(0f, 0f);
            scrollViewRect.anchorMax = new Vector2(1f, 1f);
            scrollViewRect.pivot = new Vector2(0.5f, 0.5f);
            scrollViewRect.offsetMin = new Vector2(12f, 150f);
            scrollViewRect.offsetMax = new Vector2(-12f, -12f);
        }

        ConfigureScrollRect(scrollViewRect);

        LayoutActionButton(CancelBtn, true);
        LayoutActionButton(UseBtn, false);

        var detailPanel = ResolveDetailPanelRoot();
        if (detailPanel != null)
        {
            detailPanel.anchorMin = new Vector2(0f, 0f);
            detailPanel.anchorMax = new Vector2(1f, 0f);
            detailPanel.pivot = new Vector2(0.5f, 0f);
            detailPanel.offsetMin = new Vector2(12f, 58f);
            detailPanel.offsetMax = new Vector2(-12f, 142f);
            DisablePanelRaycast(detailPanel);
            EnsureDetailPanelBackground(detailPanel);
            detailPanel.SetAsLastSibling();
        }

        ConfigureText(diceDetailText, new Vector2(0f, 0.52f), new Vector2(1f, 1f), new Vector2(10f, 2f), new Vector2(-10f, -4f),
                      TextAlignmentOptions.TopLeft, 17f, diceDetailTextColor);
        ConfigureText(diceBlockedReasonText, new Vector2(0f, 0f), new Vector2(1f, 0.52f), new Vector2(10f, 4f), new Vector2(-10f, -4f),
                      TextAlignmentOptions.BottomLeft, 17f, diceBlockedReasonTextColor);
        ConfigureText(diceSummaryText, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(10f, 8f), new Vector2(-10f, -8f),
                      TextAlignmentOptions.TopLeft, 17f, diceDetailTextColor);
    }

    private RectTransform ResolveScrollViewRect()
    {
        if (content == null) return null;
        if (content.parent == null || content.parent.parent == null) return null;
        return content.parent.parent as RectTransform;
    }

    private static void LayoutActionButton(TitleBtn button, bool isLeft)
    {
        if (button == null || button.transform is not RectTransform rect) return;

        rect.anchorMin = new Vector2(isLeft ? 0f : 0.5f, 0f);
        rect.anchorMax = new Vector2(isLeft ? 0.5f : 1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(isLeft ? 12f : 6f, 10f);
        rect.offsetMax = new Vector2(isLeft ? -6f : -12f, 52f);
    }

    private static void ConfigureScrollRect(RectTransform scrollViewRect)
    {
        if (scrollViewRect == null) return;
        var scrollRect = scrollViewRect.GetComponent<ScrollRect>();
        if (scrollRect == null) return;

        if (scrollRect.viewport is RectTransform viewportRect)
        {
            viewportRect.anchorMin = new Vector2(0f, 0f);
            viewportRect.anchorMax = new Vector2(1f, 1f);
            viewportRect.offsetMin = new Vector2(0f, 0f);
            viewportRect.offsetMax = new Vector2(-18f, 0f);
        }

        if (scrollRect.content != null)
        {
            var contentRect = scrollRect.content;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            if (contentRect.sizeDelta.x != 0f)
                contentRect.sizeDelta = new Vector2(0f, contentRect.sizeDelta.y);
        }

        if (scrollRect.verticalScrollbar is Scrollbar verticalBar)
        {
            if (verticalBar.transform is RectTransform barRect)
            {
                barRect.anchorMin = new Vector2(1f, 0f);
                barRect.anchorMax = new Vector2(1f, 1f);
                barRect.pivot = new Vector2(1f, 1f);
                barRect.offsetMin = new Vector2(-16f, 0f);
                barRect.offsetMax = new Vector2(0f, 0f);
            }

            if (verticalBar.handleRect != null)
            {
                verticalBar.handleRect.anchorMin = new Vector2(0f, 0f);
                verticalBar.handleRect.anchorMax = new Vector2(1f, 1f);
                verticalBar.handleRect.offsetMin = Vector2.zero;
                verticalBar.handleRect.offsetMax = Vector2.zero;
            }
        }
    }

    private RectTransform ResolveDetailPanelRoot()
    {
        if (diceDetailText != null && diceDetailText.rectTransform.parent is RectTransform rt)
            return rt;
        if (diceBlockedReasonText != null && diceBlockedReasonText.rectTransform.parent is RectTransform rt2)
            return rt2;
        if (diceSummaryText != null && diceSummaryText.rectTransform.parent is RectTransform rt3)
            return rt3;
        return null;
    }

    private static void ConfigureText(TMP_Text text, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
                                      TextAlignmentOptions alignment, float fontSize, Color color)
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
        text.color = color;
        text.raycastTarget = false;
    }

    private static void DisablePanelRaycast(RectTransform panelRoot)
    {
        if (panelRoot == null) return;
        var image = panelRoot.GetComponent<Image>();
        if (image != null)
            image.raycastTarget = false;
    }

    private void EnsureDetailPanelBackground(RectTransform panelRoot)
    {
        if (panelRoot == null) return;
        var image = panelRoot.GetComponent<Image>();
        if (image == null)
            image = panelRoot.gameObject.AddComponent<Image>();
        image.color = diceDetailPanelColor;
        image.raycastTarget = false;
    }
}
