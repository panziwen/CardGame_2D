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

    [FormerlySerializedAs("\u53D6\u6D88Btn")]
    public TitleBtn CancelBtn;

    [Header("Dice Detail")]
    [SerializeField] private TMP_Text diceDetailText;
    [SerializeField] private TMP_Text diceBlockedReasonText;
    [SerializeField] private TMP_Text diceSummaryText;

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

        EnsureSummaryTextIfNeeded();
        if (diceSummaryText != null)
            diceSummaryText.text = string.IsNullOrWhiteSpace(blockedReason) ? detail : $"{detail}\n{blockedReason}";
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
}
