using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class BetDis : BaseUI
{
    private const string MainPotLabel = "\u5F53\u524D\u4E3B\u6C60:";

    public TMP_Text total;
    public TMP_Text dealerName;
    public TMP_Text dealerBet;
    public TMP_Text notDealerName;
    public TMP_Text notDealerBet;
    public TMP_Text diceCount;
    public TMP_Text skillTrace;
    public TMP_Text dealerState;
    public TMP_Text notDealerState;
    [Header("Status Icon Strip")]
    [SerializeField] private RectTransform   dealerStatusIconStripRoot;
    [SerializeField] private RectTransform   notDealerStatusIconStripRoot;
    [SerializeField] private StatusIconStrip dealerStatusIconStrip;
    [SerializeField] private StatusIconStrip notDealerStatusIconStrip;
    [SerializeField] private bool            hideStatusTextWhenStripReady = true;
    [Header("Skill Toast")]
    [SerializeField] private RectTransform skillToastRoot;
    [SerializeField] private TMP_Text      skillToastText;
    [SerializeField] private float         skillToastDuration = 1.4f;
    [SerializeField] private int           skillToastMaxQueue = 10;
    [SerializeField] private float         skillToastEnterDuration = 0.12f;
    [SerializeField] private float         skillToastExitDuration = 0.1f;
    [SerializeField] private float         skillToastLiftOffset = 12f;
    [Header("Phase Visibility")]
    [SerializeField] private bool          onlyShowInBettingPhase = true;
    [SerializeField] private bool          hideInShowdownAndEndRound = true;
    [SerializeField] private float         panelFadeDuration = 0.22f;
    [SerializeField] private float         panelHiddenOffsetX = -24f;
    [SerializeField] private float         bettingPhaseScale = 0.92f;
    public int      skillTraceMaxLines = 6;
    [Header("Skill Trace Readability")]
    [SerializeField] private int   skillTraceMaxCharsPerLine = 88;
    [SerializeField] private bool  skillTraceUseRichText = true;
    [SerializeField] private Color skillTraceNewestColor = new Color(0.93f, 0.97f, 1f, 1f);
    [SerializeField] private Color skillTraceOlderColor = new Color(0.70f, 0.80f, 0.92f, 0.88f);
    [SerializeField] private float skillTraceFlashDuration = 0.12f;
    private readonly Queue<string> _skillLines = new();
    private readonly Queue<string> _skillToastQueue = new();
    private Coroutine _skillToastRoutine;
    private Tween _skillToastMoveTween;
    private Tween _skillToastScaleTween;
    private Vector2 _skillToastBasePos;
    private bool _skillToastBasePosCached;
    private CanvasGroup _panelCanvasGroup;
    private RectTransform _panelRect;
    private Tween _panelAlphaTween;
    private Tween _panelMoveTween;
    private Tween _panelScaleTween;
    private Tween _skillTraceFlashTween;
    private Vector2 _shownAnchoredPosition;
    private bool _visibilityInitialized;
    private bool _loggedMissingSkillToastBindings;
    private bool _loggedMissingStatusStripBindings;
    private bool _loggedMissingPanelCanvasGroup;

    private void OnEnable()
    {
        GlobalEventCenter.TableSetAllDice.RemoveListener(OnTableSetAllDice);
        GlobalEventCenter.TableSetAllDice.AddListener(OnTableSetAllDice);
        GlobalEventCenter.DS_CurGameSaveDataReset.RemoveListener(RefreshDice);
        GlobalEventCenter.DS_CurGameSaveDataReset.AddListener(RefreshDice);
        GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        GlobalEventCenter.OnPublicJokerTriggered.RemoveListener(OnPublicJokerTriggered);
        GlobalEventCenter.OnPublicJokerTriggered.AddListener(OnPublicJokerTriggered);
        GlobalEventCenter.BeforeSkillEffect.RemoveListener(OnBeforeSkillEffect);
        GlobalEventCenter.BeforeSkillEffect.AddListener(OnBeforeSkillEffect);
        GlobalEventCenter.OnSkillEffect.RemoveListener(OnSkillEffect);
        GlobalEventCenter.OnSkillEffect.AddListener(OnSkillEffect);
        GlobalEventCenter.AfterSkillEffect.RemoveListener(OnAfterSkillEffect);
        GlobalEventCenter.AfterSkillEffect.AddListener(OnAfterSkillEffect);
        GlobalEventCenter.TurnActionCompleted.RemoveListener(OnTurnActionCompleted);
        GlobalEventCenter.TurnActionCompleted.AddListener(OnTurnActionCompleted);
        GlobalEventCenter.GameFlowEndRound.RemoveListener(OnGameFlowEndRound);
        GlobalEventCenter.GameFlowEndRound.AddListener(OnGameFlowEndRound);
        EnsureStatusIconStripsIfNeeded();
        EnsureSkillToastIfNeeded();
        ConfigureSkillTracePresentation();
        if (skillToastRoot != null)
            skillToastRoot.gameObject.SetActive(false);
        RefreshDice();
    }

    private void OnDisable()
    {
        StopPanelVisibilityTweens();
        StopSkillToastTweens();
        StopToastRoutine();
        if (skillToastRoot != null)
            skillToastRoot.gameObject.SetActive(false);
        if (_skillTraceFlashTween != null)
        {
            _skillTraceFlashTween.Kill();
            _skillTraceFlashTween = null;
        }
        if (!DataStream.TryGetExisting(out var ds) || ds?.EventCenter == null) return;
        var ec = ds.EventCenter;
        ec.TableSetAllDice.RemoveListener(OnTableSetAllDice);
        ec.DS_CurGameSaveDataReset.RemoveListener(RefreshDice);
        ec.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        ec.OnPublicJokerTriggered.RemoveListener(OnPublicJokerTriggered);
        ec.BeforeSkillEffect.RemoveListener(OnBeforeSkillEffect);
        ec.OnSkillEffect.RemoveListener(OnSkillEffect);
        ec.AfterSkillEffect.RemoveListener(OnAfterSkillEffect);
        ec.TurnActionCompleted.RemoveListener(OnTurnActionCompleted);
        ec.GameFlowEndRound.RemoveListener(OnGameFlowEndRound);
    }

    public void InitTxt()
    {
        total.text         = MainPotLabel + "0";
        dealerName.text    = "";
        dealerBet.text     = "0";
        notDealerName.text = "";
        notDealerBet.text  = "0";
        diceCount.text     = "0";
        if (dealerState != null) dealerState.text = "-";
        if (notDealerState != null) notDealerState.text = "-";
        RefreshStatusIconStrips(null, null);
        ClearSkillTrace();
        ConfigureSkillTracePresentation();
    }

    public void ApplyPhaseVisibility(GameState state, TurnPhaseExternal phase, bool instant = false)
    {
        EnsurePanelVisibilityRuntime();
        if (_panelRect == null) return;

        var shouldShow = ShouldShowPanel(state, phase);
        var targetAlpha = shouldShow ? 1f : 0f;
        var targetPos = shouldShow ? _shownAnchoredPosition : _shownAnchoredPosition + new Vector2(panelHiddenOffsetX, 0f);
        var targetScale = shouldShow ? Mathf.Max(0.6f, bettingPhaseScale) : 0.84f;
        var duration = instant ? 0f : Mathf.Max(0f, panelFadeDuration);
        if (!FxSwitch.AllowTextFx())
            duration = 0f;
        if (_panelCanvasGroup == null && shouldShow && !_panelRect.gameObject.activeSelf)
            _panelRect.gameObject.SetActive(true);

        StopPanelVisibilityTweens();

        if (duration <= 0f)
        {
            if (_panelCanvasGroup != null)
                _panelCanvasGroup.alpha = targetAlpha;
            else if (_panelRect.gameObject.activeSelf != shouldShow)
                _panelRect.gameObject.SetActive(shouldShow);
            _panelRect.anchoredPosition = targetPos;
            _panelRect.localScale = new Vector3(targetScale, targetScale, 1f);
            return;
        }

        if (_panelCanvasGroup != null)
            _panelAlphaTween = _panelCanvasGroup.DOFade(targetAlpha, duration).SetEase(Ease.OutQuad);
        _panelMoveTween = _panelRect.DOAnchorPos(targetPos, duration).SetEase(Ease.OutQuad);
        _panelScaleTween = _panelRect.DOScale(targetScale, duration).SetEase(Ease.OutQuad);
        if (_panelCanvasGroup == null && !shouldShow)
        {
            if (_panelScaleTween != null)
                _panelScaleTween.OnComplete(() =>
                {
                    if (_panelRect != null)
                        _panelRect.gameObject.SetActive(false);
                });
            else if (_panelMoveTween != null)
                _panelMoveTween.OnComplete(() =>
                {
                    if (_panelRect != null)
                        _panelRect.gameObject.SetActive(false);
                });
            else
                _panelRect.gameObject.SetActive(false);
        }
    }

    public void Refresh()
    {
        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        if (player == null || npc == null)
        {
            InitTxt();
            return;
        }

        CharacterAttribute dealerAttr;
        CharacterAttribute notDealerAttr;
        if (player.SelfSaveData.IsDealer)
        {
            dealerName.text    = BuildDisplayName(player);
            dealerBet.text     = player.CurrentBet.ToString();
            notDealerName.text = BuildDisplayName(npc);
            notDealerBet.text  = npc.CurrentBet.ToString();
            if (dealerState != null) dealerState.text       = UIStatusTokenBuilder.BuildBadge(player);
            if (notDealerState != null) notDealerState.text = UIStatusTokenBuilder.BuildBadge(npc);
            dealerAttr = player;
            notDealerAttr = npc;
        }
        else
        {
            notDealerName.text = BuildDisplayName(player);
            notDealerBet.text  = player.CurrentBet.ToString();
            dealerName.text    = BuildDisplayName(npc);
            dealerBet.text     = npc.CurrentBet.ToString();
            if (dealerState != null) dealerState.text       = UIStatusTokenBuilder.BuildBadge(npc);
            if (notDealerState != null) notDealerState.text = UIStatusTokenBuilder.BuildBadge(player);
            dealerAttr = npc;
            notDealerAttr = player;
        }

        RefreshStatusIconStrips(dealerAttr, notDealerAttr);
        total.text = MainPotLabel + $"{DataStream.I.CurGameSaveData.MainPot}";
        RefreshDice();
    }

    public void RefreshDice()
    {
        if (diceCount == null) return;
        var pool = DataStream.I?.CurGameSaveData?.PublicDicePool;
        diceCount.text = (pool?.Count ?? 0).ToString();
    }

    private void OnTableSetAllDice(List<DiceAttribute> _)
    {
        RefreshDice();
    }

    private void OnSkillTrigger(SkillTriggerContext context)
    {
        AppendSkillTrace("TRG", context);
    }

    private void OnPublicJokerTriggered(JokerKind kind)
    {
        AppendTraceLine($"EVT:PublicJoker/{kind} | 双方鬼牌次数+1");
        PushSkillToast($"Public Joker: {kind}");
    }

    private void OnBeforeSkillEffect(SkillTriggerContext context)
    {
        AppendSkillTrace("BEF", context);
    }

    private void OnSkillEffect(SkillTriggerContext context)
    {
        AppendSkillTrace("EFF", context);
    }

    private void OnAfterSkillEffect(SkillTriggerContext context)
    {
        AppendSkillTrace("AFT", context);
    }

    private void OnTurnActionCompleted(CharacterAttribute actor)
    {
        if (skillTrace == null || actor == null || DataStream.I == null) return;
        if (DataStream.I.CurrentTurnPhase != TurnPhaseExternal.Betting) return;

        var enemy     = actor.Enemy;
        var toCall    = enemy == null ? 0 : Math.Max(0, enemy.CurrentBet - actor.CurrentBet);
        var minRaise  = DataStream.I.CurGameSaveData?.MinRaise ?? 0;
        var pot       = DataStream.I.CurGameSaveData?.MainPot ?? 0;
        var actionPay = Math.Max(0, actor.LastBetAmount);
        var line =
            $"BET:{actor.CharacterName}/{actor.ActionType} pay={actionPay} bet={actor.CurrentBet} contrib={actor.RoundContribution} toCall={toCall} minR={minRaise} pot={pot}";
        AppendTraceLine(line);
    }

    private void OnGameFlowEndRound()
    {
        if (skillTrace == null || DataStream.I == null) return;
        var player = DataStream.I.PlayerAtt;
        var npc    = DataStream.I.NpcAtt;
        if (player == null || npc == null) return;

        var pot = DataStream.I.CurGameSaveData?.MainPot ?? 0;
        var line =
            $"END:{player.CharacterName}/{npc.CharacterName} chips={player.Chips}/{npc.Chips} contrib={player.RoundContribution}/{npc.RoundContribution} pot={pot}";
        AppendTraceLine(line);

        var analytics = BattleAnalyticsSystem.I;
        if (analytics == null) return;

        var recap = analytics.GetLastRoundRecapLines(3);
        if (recap.Count > 0)
        {
            AppendTraceLine("RECAP: Top 3 linkages");
            for (var i = 0; i < recap.Count; i++)
                AppendTraceLine($"RECAP#{i + 1}: {recap[i]}");
        }

        var failures = analytics.GetLastRoundFailureReasons(2);
        for (var i = 0; i < failures.Count; i++)
            AppendTraceLine($"RECAP_FAIL#{i + 1}: {failures[i]}");
    }

    private void AppendSkillTrace(string stage, SkillTriggerContext context)
    {
        if (skillTrace == null || context == null) return;

        var actor = context.SourceCharacter != null ? context.SourceCharacter.CharacterName : "-";
        var source = context.SourceType.ToString();
        if (context.BettingAction != ActionType.None)
            source += "/" + context.BettingAction;
        if (context.SourceCard != null)
            source += "/" + context.SourceCard.CardType;
        if (context.DiceSkill != null)
            source += "/DiceSkill";
        if (context.JokerKind != JokerKind.None)
            source += "/" + context.JokerKind;

        var linkage = BuildLinkageSegment(context);
        var line = string.IsNullOrWhiteSpace(linkage)
                       ? $"{stage}:{context.Timing} | {source} | {actor} | {context.GameState}"
                       : $"{stage}:{context.Timing} | {source} | {actor} | {context.GameState} | {linkage}";
        AppendTraceLine(line);
        if (stage is "TRG" or "EFF")
            PushSkillToast(BuildToastMessage(context, actor, source));
    }

    private void AppendTraceLine(string line)
    {
        if (skillTrace == null || string.IsNullOrWhiteSpace(line)) return;

        var normalized = NormalizeTraceLine(line);
        _skillLines.Enqueue(normalized);
        while (_skillLines.Count > skillTraceMaxLines)
            _skillLines.Dequeue();

        RenderSkillTrace();
        PlaySkillTraceFeedback();
    }

    public void AppendExternalTrace(string line)
    {
        AppendTraceLine(line);
    }

    private void ClearSkillTrace()
    {
        _skillLines.Clear();
        RenderSkillTrace();
    }

    private void ConfigureSkillTracePresentation()
    {
        if (skillTrace == null) return;
        skillTrace.enableWordWrapping = false;
        skillTrace.overflowMode = TextOverflowModes.Overflow;
        skillTrace.raycastTarget = false;
        skillTrace.richText = skillTraceUseRichText;
    }

    private string NormalizeTraceLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return string.Empty;
        var normalized = line.Replace('\n', ' ').Replace('\r', ' ').Trim();
        var maxChars = Mathf.Max(28, skillTraceMaxCharsPerLine);
        if (normalized.Length <= maxChars)
            return normalized;
        return normalized.Substring(0, maxChars - 3) + "...";
    }

    private void RenderSkillTrace()
    {
        if (skillTrace == null) return;
        if (_skillLines.Count == 0)
        {
            skillTrace.text = string.Empty;
            return;
        }

        var lines = _skillLines.ToArray();
        var sb = new StringBuilder();
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
                sb.Append('\n');

            var line = lines[i];
            if (!skillTraceUseRichText)
            {
                sb.Append(line);
                continue;
            }

            var lerp = lines.Length <= 1 ? 1f : i / (float)(lines.Length - 1);
            var color = Color.Lerp(skillTraceOlderColor, skillTraceNewestColor, lerp);
            sb.Append("<color=#");
            sb.Append(ColorUtility.ToHtmlStringRGBA(color));
            sb.Append(">");
            sb.Append(line);
            sb.Append("</color>");
        }

        skillTrace.text = sb.ToString();
    }

    private void PlaySkillTraceFeedback()
    {
        if (skillTrace == null || !FxSwitch.AllowTextFx()) return;
        UITextTweenFx.Pulse(skillTrace, 0.08f, 0.12f);
        if (_skillTraceFlashTween != null)
        {
            _skillTraceFlashTween.Kill();
            _skillTraceFlashTween = null;
        }

        var duration = Mathf.Max(0.06f, skillTraceFlashDuration);
        var baseColor = skillTrace.color;
        _skillTraceFlashTween = skillTrace.DOColor(skillTraceNewestColor, duration * 0.5f)
            .OnComplete(() =>
            {
                if (skillTrace == null) return;
                _skillTraceFlashTween = skillTrace.DOColor(baseColor, duration * 0.5f);
            });
    }

    private static string BuildToastMessage(SkillTriggerContext context, string actor, string source)
    {
        if (context == null) return "Skill triggered";
        var timing = context.Timing.ToString();
        var linkage = BuildLinkageSegment(context);
        return string.IsNullOrWhiteSpace(linkage)
                   ? $"{actor}: {source} ({timing})"
                   : $"{actor}: {source} ({timing}) | {linkage}";
    }

    private static string BuildLinkageSegment(SkillTriggerContext context)
    {
        if (context == null) return string.Empty;

        var parts = new List<string>(4);
        if (context.ProducedLinkageTag != LinkageTagType.None)
            parts.Add($"+Tag:{FormatLinkageTag(context.ProducedLinkageTag)}");
        if (context.ConsumedLinkageTag != LinkageTagType.None)
            parts.Add($"-Tag:{FormatLinkageTag(context.ConsumedLinkageTag)}");
        if (context.MomentumDelta != 0)
        {
            var sign = context.MomentumDelta > 0 ? "+" : string.Empty;
            parts.Add($"M:{sign}{context.MomentumDelta}");
        }

        if (!string.IsNullOrWhiteSpace(context.LinkageNote))
            parts.Add(context.LinkageNote);

        return parts.Count == 0 ? string.Empty : string.Join(" ", parts);
    }

    private static string FormatLinkageTag(LinkageTagType tag)
    {
        return tag switch
        {
            LinkageTagType.Insight => "INS",
            LinkageTagType.Pressure => "PRS",
            LinkageTagType.Chaos => "CHS",
            LinkageTagType.Guard => "GRD",
            _ => "-"
        };
    }

    private void PushSkillToast(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        EnsureSkillToastIfNeeded();
        if (skillToastRoot == null || skillToastText == null) return;

        _skillToastQueue.Enqueue(message);
        while (_skillToastQueue.Count > Mathf.Max(1, skillToastMaxQueue))
            _skillToastQueue.Dequeue();

        if (_skillToastRoutine == null)
            _skillToastRoutine = StartCoroutine(DrainToastQueue());
    }

    public void PushExternalToast(string message)
    {
        PushSkillToast(message);
    }

    private System.Collections.IEnumerator DrainToastQueue()
    {
        while (_skillToastQueue.Count > 0)
        {
            var message = _skillToastQueue.Dequeue();
            if (skillToastRoot == null || skillToastText == null)
            {
                yield return null;
                continue;
            }

            skillToastText.text = message;
            if (!_skillToastBasePosCached)
            {
                _skillToastBasePos = skillToastRoot.anchoredPosition;
                _skillToastBasePosCached = true;
            }
            StopSkillToastTweens();
            var enterDuration = Mathf.Max(0.06f, skillToastEnterDuration);
            var exitDuration = Mathf.Max(0.06f, skillToastExitDuration);
            skillToastRoot.anchoredPosition = _skillToastBasePos + new Vector2(0f, skillToastLiftOffset);
            skillToastRoot.localScale = new Vector3(0.94f, 0.94f, 1f);
            skillToastRoot.gameObject.SetActive(true);
            if (FxSwitch.AllowTextFx())
            {
                _skillToastMoveTween = skillToastRoot.DOAnchorPos(_skillToastBasePos, enterDuration).SetEase(Ease.OutQuad);
                _skillToastScaleTween = skillToastRoot.DOScale(1f, enterDuration).SetEase(Ease.OutBack);
                FlashText(skillToastText, new Color(1f, 0.96f, 0.72f, 1f), enterDuration);
            }
            else
            {
                skillToastRoot.anchoredPosition = _skillToastBasePos;
                skillToastRoot.localScale = Vector3.one;
            }
            yield return new WaitForSeconds(Mathf.Max(0.4f, skillToastDuration));
            StopSkillToastTweens();
            if (FxSwitch.AllowTextFx())
            {
                _skillToastMoveTween = skillToastRoot.DOAnchorPos(_skillToastBasePos + new Vector2(0f, skillToastLiftOffset * 0.45f), exitDuration)
                    .SetEase(Ease.InQuad);
                _skillToastScaleTween = skillToastRoot.DOScale(0.97f, exitDuration).SetEase(Ease.InQuad);
                yield return new WaitForSeconds(exitDuration);
            }
        }

        if (skillToastRoot != null)
        {
            StopSkillToastTweens();
            skillToastRoot.gameObject.SetActive(false);
            if (_skillToastBasePosCached)
                skillToastRoot.anchoredPosition = _skillToastBasePos;
            skillToastRoot.localScale = Vector3.one;
        }
        _skillToastRoutine = null;
    }

    private void StopToastRoutine()
    {
        if (_skillToastRoutine != null)
        {
            StopCoroutine(_skillToastRoutine);
            _skillToastRoutine = null;
        }

        _skillToastQueue.Clear();
    }

    private void StopSkillToastTweens()
    {
        if (_skillToastMoveTween != null)
        {
            _skillToastMoveTween.Kill();
            _skillToastMoveTween = null;
        }

        if (_skillToastScaleTween != null)
        {
            _skillToastScaleTween.Kill();
            _skillToastScaleTween = null;
        }
    }

    private static void FlashText(TMP_Text text, Color flashColor, float duration)
    {
        if (!FxSwitch.AllowTextFx()) return;
        if (text == null) return;
        text.DOKill();
        var baseColor = text.color;
        var sequence = DOTween.Sequence();
        sequence.Append(text.DOColor(flashColor, duration * 0.5f));
        sequence.Append(text.DOColor(baseColor, duration * 0.5f));
    }

    private void EnsureSkillToastIfNeeded()
    {
        if (skillToastRoot != null && skillToastText != null)
        {
            _loggedMissingSkillToastBindings = false;
            return;
        }

        if (_loggedMissingSkillToastBindings) return;
        _loggedMissingSkillToastBindings = true;
        Debug.LogWarning("[BetDis] Missing skill toast bindings. Skill toast will stay disabled.");
    }

    private void RefreshStatusIconStrips(CharacterAttribute dealerAttr, CharacterAttribute notDealerAttr)
    {
        EnsureStatusIconStripsIfNeeded();
        if (dealerStatusIconStrip != null)
            dealerStatusIconStrip.SetTokens(UIStatusTokenBuilder.BuildTokens(dealerAttr));
        if (notDealerStatusIconStrip != null)
            notDealerStatusIconStrip.SetTokens(UIStatusTokenBuilder.BuildTokens(notDealerAttr));

        if (hideStatusTextWhenStripReady)
        {
            if (dealerState != null)
                dealerState.gameObject.SetActive(dealerStatusIconStrip == null);
            if (notDealerState != null)
                notDealerState.gameObject.SetActive(notDealerStatusIconStrip == null);
        }
    }

    private void EnsureStatusIconStripsIfNeeded()
    {
        var hasAnyStatusStripBinding =
            dealerStatusIconStripRoot != null ||
            notDealerStatusIconStripRoot != null ||
            dealerStatusIconStrip != null ||
            notDealerStatusIconStrip != null;
        if (!hasAnyStatusStripBinding)
        {
            _loggedMissingStatusStripBindings = false;
            return;
        }

        if (dealerStatusIconStrip == null && dealerStatusIconStripRoot != null)
            dealerStatusIconStrip = dealerStatusIconStripRoot.GetComponent<StatusIconStrip>();
        if (notDealerStatusIconStrip == null && notDealerStatusIconStripRoot != null)
            notDealerStatusIconStrip = notDealerStatusIconStripRoot.GetComponent<StatusIconStrip>();

        if (dealerStatusIconStrip != null)
            dealerStatusIconStrip.SetShowEmptyPlaceholder(false);
        if (notDealerStatusIconStrip != null)
            notDealerStatusIconStrip.SetShowEmptyPlaceholder(false);

        if (dealerStatusIconStrip != null && notDealerStatusIconStrip != null)
        {
            _loggedMissingStatusStripBindings = false;
            return;
        }

        if (_loggedMissingStatusStripBindings) return;
        _loggedMissingStatusStripBindings = true;
        Debug.LogWarning("[BetDis] Missing status icon strip bindings. Fallback to text status only.");
    }

    private static string BuildDisplayName(CharacterAttribute attr)
    {
        if (attr == null) return "-";
        return
            $"{attr.CharacterName} [M{attr.MagicCardCount} J(S{attr.SmallJokerCharges}/B{attr.BigJokerCharges}/+{attr.ExtraJokerCount})]";
    }

    private bool ShouldShowPanel(GameState state, TurnPhaseExternal phase)
    {
        if (hideInShowdownAndEndRound && (state == GameState.Showdown || state == GameState.EndRound))
            return false;

        if (!onlyShowInBettingPhase)
            return true;

        return phase == TurnPhaseExternal.Betting;
    }

    private void EnsurePanelVisibilityRuntime()
    {
        if (_visibilityInitialized) return;
        _visibilityInitialized = true;

        _panelRect = transform as RectTransform;
        if (_panelRect == null) return;

        _shownAnchoredPosition = _panelRect.anchoredPosition;

        _panelCanvasGroup = GetComponent<CanvasGroup>();
        if (_panelCanvasGroup == null)
        {
            if (!_loggedMissingPanelCanvasGroup)
            {
                _loggedMissingPanelCanvasGroup = true;
                Debug.LogWarning("[BetDis] Missing CanvasGroup on panel root. Fade animation disabled for this panel.");
            }
            return;
        }
        _loggedMissingPanelCanvasGroup = false;
        _panelCanvasGroup.interactable = false;
        _panelCanvasGroup.blocksRaycasts = false;
    }

    private void StopPanelVisibilityTweens()
    {
        if (_panelAlphaTween != null)
        {
            _panelAlphaTween.Kill();
            _panelAlphaTween = null;
        }

        if (_panelMoveTween != null)
        {
            _panelMoveTween.Kill();
            _panelMoveTween = null;
        }

        if (_panelScaleTween != null)
        {
            _panelScaleTween.Kill();
            _panelScaleTween = null;
        }
    }
}
