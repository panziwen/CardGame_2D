using System.Linq;
using System.Text;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class DicePanel : BaseUI
{
    public Transform content;
    public DiceBtn   diceBtn;

    [FormerlySerializedAs("\u4F7F\u7528Btn")]
    public TitleBtn UseBtn;

    public TitleBtn RerollBtn;

    [FormerlySerializedAs("\u53D6\u6D88Btn")]
    public TitleBtn CancelBtn;

    [Header("Dice Detail")]
    [SerializeField] private TMP_Text diceDetailText;
    [SerializeField] private TMP_Text diceBlockedReasonText;
    [SerializeField] private TMP_Text diceSummaryText;
    [SerializeField] private Color    diceDetailTextColor        = new(0.92f, 0.96f, 1f, 1f);
    [SerializeField] private Color    diceBlockedReasonTextColor = new(0.97f, 0.84f, 0.55f, 1f);
    [SerializeField] private Color    diceDetailPanelColor       = new(0.07f, 0.11f, 0.17f, 0.86f);
    [SerializeField] private float    diceDetailMaxSize          = 26f;
    [SerializeField] private float    diceDetailMinSize          = 14f;
    [SerializeField] private int      diceFacePreviewCount       = 3;
    [SerializeField] private int      rerollMomentumCost         = 1;
    private bool _loggedMissingDiceSummaryBinding;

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
        RefreshDiceDetailAndState();
    }

    protected override void Init()
    {
        base.Init();
        CancelBtn.self.onClick.RemoveAllListeners();
        UseBtn.self.onClick.RemoveAllListeners();
        if (RerollBtn?.self != null)
            RerollBtn.self.onClick.RemoveAllListeners();
        UseBtn.self.onClick.AddListener(UseDice);
        if (RerollBtn?.self != null)
            RerollBtn.self.onClick.AddListener(RerollDice);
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
        ConfigureDetailPresentation();
        var blockedReason = GetUseBlockedReason();
        var rerollBlockedReason = GetRerollBlockedReason();
        if (diceBlockedReasonText != null)
        {
            diceBlockedReasonText.text = BuildActionHint(blockedReason, rerollBlockedReason);
            diceBlockedReasonText.raycastTarget = false;
        }

        if (UseBtn?.self != null)
            UseBtn.self.interactable = string.IsNullOrWhiteSpace(blockedReason) && curDice != null;
        if (RerollBtn?.self != null)
            RerollBtn.self.interactable = string.IsNullOrWhiteSpace(rerollBlockedReason);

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

    private void RerollDice()
    {
        var player = DataStream.I?.PlayerAtt;
        if (player == null || curDice == null)
        {
            RefreshDiceDetailAndState();
            return;
        }

        var blockedReason = GetRerollBlockedReason();
        if (!string.IsNullOrWhiteSpace(blockedReason))
        {
            RefreshDiceDetailAndState();
            return;
        }

        var cost = Mathf.Max(1, rerollMomentumCost);
        if (!player.TrySpendMomentum(cost, "DiceReroll"))
        {
            RefreshDiceDetailAndState();
            return;
        }

        DataStream.I?.RemoveCharacterDice(player.IsPlayer, curDice);
        curDice.InitDice(player.Self);
        DataStream.I?.AddCharacterDice(player.IsPlayer, curDice);
        GlobalUIManager.I?.gamePanel_InGame?.RequestRefresh();
        RefreshDiceDetailAndState();
    }

    private string GetUseBlockedReason()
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

    private string GetRerollBlockedReason()
    {
        var ds = DataStream.I;
        var player = ds?.PlayerAtt;
        if (player == null) return "player runtime missing.";
        if (ds.CurrentTurnPhase != TurnPhaseExternal.Dice) return "not in dice phase.";
        if (!ds.IsCurrentTurnActor(player)) return "not your turn.";
        if (player.HasUsedDice) return "dice already used this round.";
        if (player.dicePackger == null || player.dicePackger.Count == 0) return "no dice left.";
        if (curDice == null) return "select a dice first.";

        var cost = Mathf.Max(1, rerollMomentumCost);
        if (player.Momentum < cost) return $"need {cost} Momentum.";
        return string.Empty;
    }

    private string BuildActionHint(string useBlockedReason, string rerollBlockedReason)
    {
        if (!string.IsNullOrWhiteSpace(useBlockedReason))
            return useBlockedReason;

        if (string.IsNullOrWhiteSpace(rerollBlockedReason))
            return $"Action: reroll selected dice (-{Mathf.Max(1, rerollMomentumCost)} Momentum), then Use.";

        return $"Reroll unavailable: {rerollBlockedReason}";
    }

    private string BuildDiceDetail(DiceAttribute dice)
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
                      .Take(Mathf.Max(1, diceFacePreviewCount))
                      .Select(face =>
                              {
                                  var skill = face.SkillData;
                                  if (skill == null || string.IsNullOrWhiteSpace(skill.f_SkillName))
                                      return $"{face.FaceValue}: Neutral";
                                  return $"{face.FaceValue}: {ClampSkillName(skill.f_SkillName)}";
                              });

        sb.Append("Preview: ").Append(string.Join("\n", preview));
        return sb.ToString();
    }

    private void ConfigureDetailPresentation()
    {
        ConfigureDetailText(diceDetailText, diceDetailTextColor, TextAlignmentOptions.TopLeft);
        ConfigureDetailText(diceBlockedReasonText, diceBlockedReasonTextColor, TextAlignmentOptions.TopLeft);
        ConfigureDetailText(diceSummaryText, diceDetailTextColor, TextAlignmentOptions.TopLeft);

        var panelRoot = diceSummaryText != null ? diceSummaryText.transform.parent : diceDetailText?.transform.parent;
        if (panelRoot == null) return;
        var image = panelRoot.GetComponent<UnityEngine.UI.Image>();
        if (image != null)
            image.color = diceDetailPanelColor;
    }

    private void ConfigureDetailText(TMP_Text text, Color color, TextAlignmentOptions alignment)
    {
        if (text == null) return;
        text.color = color;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Min(diceDetailMinSize, diceDetailMaxSize);
        text.fontSizeMax = Mathf.Max(diceDetailMinSize, diceDetailMaxSize);
        text.raycastTarget = false;
    }

    private static string ClampSkillName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return "Neutral";
        var normalized = raw.Trim();
        if (normalized.Length <= 22)
            return normalized;
        return normalized.Substring(0, 19) + "...";
    }

    private void EnsureSummaryTextIfNeeded()
    {
        if (diceSummaryText != null || diceDetailText != null || diceBlockedReasonText != null)
            return;

        if (_loggedMissingDiceSummaryBinding) return;
        _loggedMissingDiceSummaryBinding = true;
        Debug.LogError("[DicePanel] Missing detail text bindings. Runtime UI creation/layout is disabled.");
    }
}
