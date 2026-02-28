using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class GameSceneInterfaceInGame : BaseUI
{
    public CharacterIcon PlayerIcon;
    public CharacterIcon NpcIcon;
    public TitleBtn      dice;
    public TitleBtn      magicCard;
    public TitleBtn      betting;
    public BetDis        BetDis;

    [Header("Turn Indicator")] [SerializeField]
    private TMP_Text turnPhaseText;

    [SerializeField] private TMP_Text turnActorText;
    [SerializeField] private TMP_Text turnHintSummaryText;
    [SerializeField] private TMP_Text tutorialHintText;
    [SerializeField] private TMP_Text turnTimeoutText;
    [SerializeField] private bool     compactTurnIndicator                = true;
    [SerializeField] private bool     hideTurnIndicatorDuringResultPhases = true;
    [SerializeField] private Color    turnTimeoutNormalColor              = new(0.86f, 0.9f, 0.95f, 1f);
    [SerializeField] private Color    turnTimeoutWarningColor             = new(1f, 0.78f, 0.38f, 1f);
    [SerializeField] private Color    turnTimeoutDangerColor              = new(1f, 0.42f, 0.42f, 1f);
    [SerializeField] private Vector3  turnPhaseVfxLocalOffset             = new(0f, -6f, 0f);
    [SerializeField] private Vector3  streetStampVfxLocalOffset           = new(0f, 8f, 0f);

    [Header("Magic/Joker Detail")] [SerializeField]
    private TMP_Text magicRuleText;

    [SerializeField] private TMP_Text  magicReasonText;
    [SerializeField] private TMP_Text  magicSummaryText;
    private                  string    _externalTurnHint         = string.Empty;
    private                  GameState _lastStreetStampState     = GameState.NotStarted;
    private                  string    _lastTurnIndicatorPayload = string.Empty;
    private                  int       _lastTurnTimeoutSecond    = -1;
    private                  bool      _loggedMissingMagicDetailBindings;
    private                  bool      _loggedMissingTurnIndicatorBindings;
    private                  bool      _loggedMissingTurnTimeoutBinding;
    private                  bool      _refreshQueued;
    private                  int       _totalOperation;

    private CanvasGroup _turnIndicatorCanvasGroup;
    private Tween       _turnPhasePulseTween;
    private Tween       _turnTimeoutPulseTween;

    private void Update()
    {
        RefreshTurnTimeoutIndicator();
    }

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        if (!EnsureBattleParticipantsReady())
            return;

        SaveSystemSever.I?.SetContinueEntryFlag(true, true);

        InitBtn();
        CharacterIconInit();
        var isResuming = DataStream.I != null && DataStream.I.IsResumingGame;
        if (isResuming)
        {
            GlobalEventCenter.GameResume.Invoke();
        }
        else
        {
            DataStream.I?.EndResumeFromSave();
            GlobalEventCenter.GameStart.Invoke();
        }

        BetDis.InitTxt();
        var state = DataStream.I?.CurrentState     ?? GameState.NotStarted;
        var phase = DataStream.I?.CurrentTurnPhase ?? TurnPhaseExternal.None;
        BetDis?.ApplyPhaseVisibility(state, phase, true);
        EnsureUiBindings();
        _lastTurnIndicatorPayload = string.Empty;
        _lastTurnTimeoutSecond    = -1;
        _lastStreetStampState     = GameState.NotStarted;
        RefreshData();
    }

    private bool EnsureBattleParticipantsReady()
    {
        var ds = DataStream.I;
        if (ds == null)
        {
            Debug.LogWarning("[GameUI] Enter game scene failed: DataStream is null.");
            return false;
        }

        var hasPlayer = ds.PlayerAtt != null;
        var hasNpc    = ds.NpcAtt    != null;
        if (hasPlayer && hasNpc)
            return true;

        Debug.LogWarning($"[GameUI] Enter game scene aborted: playerReady={hasPlayer}, npcReady={hasNpc}");
        if (!hasPlayer)
            GlobalUIManager.SceneFlow?.LoadScene(AppScene.CharacterSelect);
        else
            GlobalUIManager.SceneFlow?.LoadScene(AppScene.World);
        return false;
    }

    public override void OnSceneExit()
    {
        StopTextFeedbackTweens();
        StopTurnIndicatorTweens();
        _externalTurnHint = string.Empty;
        base.OnSceneExit();
        if (GlobalUIManager?.magicJokerPanel != null && GlobalUIManager.magicJokerPanel.IsOpen)
            GlobalUIManager.Close(SceneInterfacePanel.MagicJokerPanel);

        if (dice?.self != null)
            dice.self.onClick.RemoveListener(DiceEvent);
        if (magicCard?.self != null)
            magicCard.self.onClick.RemoveListener(MagicCardEvent);
        if (betting?.self != null)
            betting.self.onClick.RemoveListener(BettingEvent);

        GlobalEventCenter.OnPhaseCompleted.RemoveListener(DisableDiceBtn);
    }

    private void InitBtn()
    {
        dice.self.onClick.RemoveListener(DiceEvent);
        magicCard.self.onClick.RemoveListener(MagicCardEvent);
        betting.self.onClick.RemoveListener(BettingEvent);
        dice.self.onClick.AddListener(DiceEvent);
        magicCard.self.onClick.AddListener(MagicCardEvent);
        betting.self.onClick.AddListener(BettingEvent);
        GlobalEventCenter.OnPhaseCompleted.RemoveListener(DisableDiceBtn);
        GlobalEventCenter.OnPhaseCompleted.AddListener(DisableDiceBtn);
        RefreshDiceBtn();
        RefreshMagicBtn();
        RefreshBettingBtn();
    }

    public void RefreshData()
    {
        _refreshQueued = false;
        EnsureUiBindings();
        BetDis.Refresh();
        PlayerIcon.RefreshData();
        NpcIcon.RefreshData();
        RefreshDiceBtn();
        RefreshMagicBtn();
        RefreshBettingBtn();
        RefreshTurnIndicator();
        RefreshTurnTimeoutIndicator();
        if (GlobalUIManager?.magicJokerPanel != null && GlobalUIManager.magicJokerPanel.IsOpen)
            GlobalUIManager.magicJokerPanel.RefreshView();
    }

    public void RequestRefresh()
    {
        if (_refreshQueued) return;

        if (!isActiveAndEnabled)
        {
            RefreshData();
            return;
        }

        _refreshQueued = true;
        StartCoroutine(RefreshNextFrame());
    }

    public void SetExternalTurnHint(string hint)
    {
        _externalTurnHint = hint ?? string.Empty;
        RefreshTurnIndicator();
    }

    public void ClearExternalTurnHint()
    {
        if (string.IsNullOrEmpty(_externalTurnHint)) return;
        _externalTurnHint = string.Empty;
        RefreshTurnIndicator();
    }

    private IEnumerator RefreshNextFrame()
    {
        yield return null;
        if (this == null) yield break;
        if (!isActiveAndEnabled)
        {
            _refreshQueued = false;
            yield break;
        }

        RefreshData();
    }

    private void CharacterIconInit()
    {
        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        if (player == null || npc == null)
            return;

        PlayerIcon.Init(player.CharacterName, player.Data.f_CID, true);
        NpcIcon.Init(npc.CharacterName, npc.Data.f_CID, false);
        PlayerIcon.Show();
        NpcIcon.Show();
    }

    private void DiceEvent()
    {
        if (!CanOpenDicePanel())
        {
            RefreshDiceBtn();
            return;
        }

        if (GlobalUIManager.dicePanel.IsOpen)
            GlobalUIManager.Close(SceneInterfacePanel.DicePanel);
        else
            GlobalUIManager.ShowPanel(SceneInterfacePanel.DicePanel);
    }

    private void MagicCardEvent()
    {
        var player = DataStream.I?.PlayerAtt;
        if (player == null) return;

        if (!player.CanUseAnyJoker() && !player.CanUseMagicCardNow())
        {
            Debug.Log("No usable joker or magic card right now.");
            RefreshMagicBtn();
            return;
        }

        if (GlobalUIManager == null)
        {
            QuickUseMagicOrJoker(player);
            RefreshMagicBtn();
            return;
        }

        var panel = GlobalUIManager.EnsureMagicJokerPanelRuntime();
        if (panel == null)
        {
            QuickUseMagicOrJoker(player);
            RefreshMagicBtn();
            return;
        }

        if (panel.IsOpen)
            GlobalUIManager.Close(SceneInterfacePanel.MagicJokerPanel);
        else
            GlobalUIManager.ShowPanel(SceneInterfacePanel.MagicJokerPanel);

        RefreshMagicBtn();
    }

    private void RefreshMagicBtn()
    {
        if (magicCard == null || magicCard.self == null) return;
        var player = DataStream.I?.PlayerAtt;
        var canUse = player != null && (player.CanUseAnyJoker() || player.CanUseMagicCardNow());
        magicCard.self.interactable = canUse;
        magicCard.self.enabled      = canUse;
        if (!canUse && GlobalUIManager?.magicJokerPanel != null && GlobalUIManager.magicJokerPanel.IsOpen)
            GlobalUIManager.Close(SceneInterfacePanel.MagicJokerPanel);
        RefreshMagicDetail();
    }

    private void BettingEvent()
    {
        var canUse = CanOpenBettingPanel();
        if (!canUse)
        {
            if (GlobalUIManager.bettingPanel.IsOpen)
                GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
            RefreshBettingBtn();
            return;
        }

        if (GlobalUIManager.bettingPanel.IsOpen)
            GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
        else
            GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingPanel);
    }

    public void EnableDiceBtn()
    {
        if (dice == null || dice.self == null) return;
        dice.self.enabled      = true;
        dice.self.interactable = true;
    }

    public void DisableDiceBtn()
    {
        if (dice == null || dice.self == null) return;
        dice.self.interactable = false;
        dice.self.enabled      = false;
    }

    private bool CanOpenDicePanel()
    {
        var ds     = DataStream.I;
        var player = ds?.PlayerAtt;
        if (player == null || dice == null || dice.self == null) return false;
        if (ds.CurrentTurnPhase != TurnPhaseExternal.Dice) return false;
        if (!ds.IsCurrentTurnActor(player)) return false;
        if (player.HasUsedDice) return false;
        if (player.ActionType is ActionType.Fold or ActionType.AllIn) return false;
        if (player.dicePackger == null || player.dicePackger.Count == 0) return false;
        return true;
    }

    private bool CanOpenBettingPanel()
    {
        var player = DataStream.I?.PlayerAtt;
        if (player == null || betting == null || betting.self == null) return false;
        if (DataStream.I.CurrentTurnPhase != TurnPhaseExternal.Betting) return false;
        if (!DataStream.I.IsCurrentTurnActor(player)) return false;
        if (player.HasActed) return false;
        if (player.ActionType is ActionType.Fold or ActionType.AllIn) return false;
        return true;
    }

    private void RefreshBettingBtn()
    {
        if (betting == null || betting.self == null) return;
        var canUse = CanOpenBettingPanel();
        betting.self.interactable = canUse;
        betting.self.enabled      = canUse;
        if (!canUse && GlobalUIManager.bettingPanel.IsOpen)
            GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
    }

    private void RefreshDiceBtn()
    {
        if (dice == null || dice.self == null) return;
        var canUse = CanOpenDicePanel();
        dice.self.interactable = canUse;
        dice.self.enabled      = canUse;
        if (!canUse && GlobalUIManager.dicePanel.IsOpen)
            GlobalUIManager.Close(SceneInterfacePanel.DicePanel);
    }

    private void RefreshTurnIndicator()
    {
        var ds       = DataStream.I;
        var state    = ds?.CurrentState     ?? GameState.NotStarted;
        var phase    = ds?.CurrentTurnPhase ?? TurnPhaseExternal.None;
        var actor    = ds?.CurrentTurnActor?.CharacterName;
        var actorAtt = ds?.CurrentTurnActor;
        if (string.IsNullOrWhiteSpace(actor))
            actor = "None";

        var street          = BuildStreetLabel(state);
        var phaseLabel      = BuildPhaseLabel(phase);
        var stateLabel      = BuildStateLabel(state);
        var hasExternalHint = !string.IsNullOrWhiteSpace(_externalTurnHint);
        var changed         = false;

        if (compactTurnIndicator)
        {
            var timeoutSuffix = string.Empty;
            if (turnTimeoutText == null &&
                TurnFlow.TryGetTurnTimeoutUiState(out var remain, out _, out var paused))
                timeoutSuffix = BuildInlineTimeoutSuffix(remain, paused);

            var payload            = BuildCompactPhasePayload(street, phaseLabel, actor, actorAtt, timeoutSuffix);
            var compactHint        = BuildCompactActionHint(ds, phase, actorAtt);
            var inlineTutorialHint = hasExternalHint && tutorialHintText == null;
            if (inlineTutorialHint)
                compactHint = _externalTurnHint;
            changed                   = !string.Equals(_lastTurnIndicatorPayload, payload, StringComparison.Ordinal);
            _lastTurnIndicatorPayload = payload;
            if (turnPhaseText != null)
            {
                turnPhaseText.text          = payload;
                turnPhaseText.raycastTarget = false;
            }

            if (turnActorText != null) turnActorText.gameObject.SetActive(false);
            if (turnHintSummaryText != null)
            {
                var showCompactHint =
                    !string.IsNullOrWhiteSpace(compactHint) && (!hasExternalHint || inlineTutorialHint);
                if (showCompactHint)
                {
                    turnHintSummaryText.gameObject.SetActive(true);
                    turnHintSummaryText.text          = compactHint;
                    turnHintSummaryText.raycastTarget = false;
                }
                else
                {
                    turnHintSummaryText.gameObject.SetActive(false);
                }
            }
            else if (turnActorText != null)
            {
                if (!string.IsNullOrWhiteSpace(compactHint))
                {
                    turnActorText.gameObject.SetActive(true);
                    turnActorText.text          = compactHint;
                    turnActorText.raycastTarget = false;
                }
                else
                {
                    turnActorText.gameObject.SetActive(false);
                }
            }
        }
        else
        {
            var payload =
                ClampSingleLine(
                    $"{ "Street".Trans()}: {street.Trans()} | " +
                    $"{ "Phase".Trans()}: {phaseLabel.Trans()} | " +
                    $"{ "Actor".Trans()}: {actor.Trans()} | " +
                    $"{ "State".Trans()}: {stateLabel.Trans()}",
                    80);
            changed                   = !string.Equals(_lastTurnIndicatorPayload, payload, StringComparison.Ordinal);
            _lastTurnIndicatorPayload = payload;
            if (turnPhaseText != null)
            {
                turnPhaseText.text          = $"{ "Street".Trans()}: {street.Trans()} | { "Phase".Trans()}: {phaseLabel.Trans()}";
                turnPhaseText.raycastTarget = false;
            }

            if (turnActorText != null)
            {
                var detailLinkage = BuildDetailLinkageSummary(actorAtt);
                turnActorText.text          = $"{ "Actor".Trans()}: {actor.Trans()} | { "State".Trans()}: {stateLabel.Trans()}{detailLinkage}";
                turnActorText.raycastTarget = false;
                turnActorText.gameObject.SetActive(true);
            }

            var hasSplitHints = turnPhaseText != null && turnActorText != null;
            if (hasExternalHint && tutorialHintText == null && turnHintSummaryText != null)
            {
                turnHintSummaryText.gameObject.SetActive(true);
                turnHintSummaryText.text          = _externalTurnHint.Trans();
                turnHintSummaryText.raycastTarget = false;
            }
            else if (hasSplitHints)
            {
                if (turnHintSummaryText != null)
                    turnHintSummaryText.gameObject.SetActive(false);
            }
            else
            {
                if (turnHintSummaryText != null)
                {
                    turnHintSummaryText.gameObject.SetActive(true);
                    turnHintSummaryText.text = "Street".Trans()        + " " +
                                               $"{street}".Trans()     +
                                               " | "                   +
                                               $"{phaseLabel}".Trans() +
                                               " | "                   +
                                               "Actor".Trans()         + " " +
                                               $"{actor}".Trans()      +
                                               " | "                   +
                                               $"{stateLabel}".Trans();
                    turnHintSummaryText.raycastTarget = false;
                }
            }
        }

        RefreshTutorialHint(hasExternalHint);

        if (changed)
        {
            PlayTurnPhaseTextFeedback();
            TryPlayTurnPhaseVfx();
        }

        TryPlayStreetStamp(state);

        UpdateTurnIndicatorVisibility(state, phase);
        BetDis?.ApplyPhaseVisibility(state, phase);
    }

    private void RefreshTutorialHint(bool hasExternalHint)
    {
        if (tutorialHintText == null)
            return;

        if (hasExternalHint)
        {
            tutorialHintText.gameObject.SetActive(true);
            tutorialHintText.text          = _externalTurnHint.Trans();
            tutorialHintText.raycastTarget = false;
        }
        else if (tutorialHintText.gameObject.activeSelf)
        {
            tutorialHintText.gameObject.SetActive(false);
        }
    }

    private void RefreshTurnTimeoutIndicator()
    {
        if (turnTimeoutText == null)
        {
            if (!compactTurnIndicator) return;
            if (!TurnFlow.TryGetTurnTimeoutUiState(out var inlineRemain, out _, out _))
            {
                if (_lastTurnTimeoutSecond != -1)
                {
                    _lastTurnTimeoutSecond = -1;
                    RefreshTurnIndicator();
                }

                return;
            }

            var inlineSeconds = Mathf.CeilToInt(Mathf.Max(0f, inlineRemain));
            if (inlineSeconds != _lastTurnTimeoutSecond)
            {
                _lastTurnTimeoutSecond = inlineSeconds;
                RefreshTurnIndicator();
            }

            return;
        }

        if (!TurnFlow.TryGetTurnTimeoutUiState(out var remain, out var total, out var paused))
        {
            if (turnTimeoutText.gameObject.activeSelf)
                turnTimeoutText.gameObject.SetActive(false);
            _lastTurnTimeoutSecond = -1;
            return;
        }

        if (!turnTimeoutText.gameObject.activeSelf)
            turnTimeoutText.gameObject.SetActive(true);

        var seconds = Mathf.CeilToInt(Mathf.Max(0f, remain));
        var text    = paused ? $"Pause".Trans() + " " + $"{seconds}s" : $"{seconds}s";
        if (!string.Equals(turnTimeoutText.text, text, StringComparison.Ordinal))
            turnTimeoutText.text = text;

        var ratio = total > 0f ? Mathf.Clamp01(remain / total) : 1f;
        turnTimeoutText.color = ratio <= 0.25f ? turnTimeoutDangerColor :
                                ratio <= 0.5f  ? turnTimeoutWarningColor :
                                                 turnTimeoutNormalColor;
        turnTimeoutText.raycastTarget = false;

        if (seconds != _lastTurnTimeoutSecond)
        {
            _lastTurnTimeoutSecond = seconds;
            if (ratio <= 0.5f)
                PlayTurnTimeoutTextFeedback(ratio);
            if (ratio <= 0.25f)
                TryPlayTurnTimeoutWarningVfx();
        }
    }

    private void RefreshMagicDetail()
    {
        var ds     = DataStream.I;
        var player = ds?.PlayerAtt;
        if (player == null)
        {
            SetMagicTexts($"{ "Magic".Trans()}/{ "Joker".Trans()}: -",
                          $"{ "Unavailable".Trans()}: { "player runtime missing".Trans()}.");
            return;
        }

        var magicRemain = Mathf.Max(0, player.MagicCardUsePerBettingTurn - player.MagicUsedThisBettingTurn);
        var smallRemain = Mathf.Max(0, player.SmallJokerUsePerRoundLimit - player.SmallJokerUsedThisRoundCount);
        var bigRemain   = Mathf.Max(0, player.BigJokerUsePerRoundLimit   - player.BigJokerUsedThisRoundCount);
        var rule =
            $"{ "Magic".Trans()} {player.MagicCardCount} ({magicRemain}/{player.MagicCardUsePerBettingTurn}) | "      +
            $"{ "Joker S".Trans()} {player.SmallJokerCharges} ({smallRemain}/{player.SmallJokerUsePerRoundLimit}) | " +
            $"{ "Joker B".Trans()} {player.BigJokerCharges} ({bigRemain}/{player.BigJokerUsePerRoundLimit}) | "       +
            $"+{player.ExtraJokerCount}";
        var reason = BuildMagicUnavailableReason(player);
        SetMagicTexts(rule, reason);
    }

    private string BuildMagicUnavailableReason(CharacterAttribute player)
    {
        var ds = DataStream.I;
        if (player == null || ds == null) return "Unavailable.".Trans();
        if (ds.CurrentTurnPhase != TurnPhaseExternal.Betting)
            return $"{ "Unavailable".Trans()}: { "not in betting phase".Trans()}.";
        if (!ds.IsCurrentTurnActor(player))
            return $"{ "Unavailable".Trans()}: { "not your turn".Trans()}.";
        if (player.ActionType is ActionType.Fold or ActionType.AllIn)
            return $"{ "Unavailable".Trans()}: { "already fold/all-in".Trans()}.";

        if (player.CanUseAnyJoker())
            return $"{ "Action".Trans()}: { "open Magic panel and use Small/Big Joker".Trans()}.";

        if (player.CanUseMagicCardNow())
            return $"{ "Action".Trans()}: { "open Magic panel and choose one card to use".Trans()}.";

        if (player.IsSilenced)
            return $"{ "Unavailable".Trans()}: { "silenced (magic blocked)".Trans()}.";

        if (player.MagicCardCount    <= 0 && player.ExtraJokerCount <= 0 &&
            player.SmallJokerCharges <= 0 && player.BigJokerCharges <= 0)
            return $"{ "Unavailable".Trans()}: { "no magic card or joker charge".Trans()}.";

        var smallNeedMomentum = player.HasJokerResourceReady(JokerKind.Small) &&
                                !player.HasEnoughMomentumForJoker(JokerKind.Small);
        var bigNeedMomentum = player.HasJokerResourceReady(JokerKind.Big) &&
                              !player.HasEnoughMomentumForJoker(JokerKind.Big);
        if (smallNeedMomentum || bigNeedMomentum)
        {
            var reasons = new List<string>(2);
            if (smallNeedMomentum)
                reasons.Add($"{ "Small Joker need".Trans()} {player.GetJokerMomentumCost(JokerKind.Small)} { "Momentum".Trans()}");
            if (bigNeedMomentum)
                reasons.Add($"{ "Big Joker need".Trans()} {player.GetJokerMomentumCost(JokerKind.Big)} { "Momentum".Trans()}");
            return $"{ "Unavailable".Trans()}: " + string.Join(", ", reasons) + ".";
        }

        if (player.MagicUsedThisBettingTurn >= player.MagicCardUsePerBettingTurn)
            return $"{ "Unavailable".Trans()}: { "magic use cap reached this betting turn".Trans()}.";

        if (player.MagicCardCount > 0 && !player.CanUseMagicCardNow())
        {
            var minNeed = player.GetCheapestMagicMomentumCost();
            if (minNeed > player.Momentum)
                return $"{ "Unavailable".Trans()}: { "magic needs at least".Trans()} {minNeed} { "Momentum".Trans()} ({ "now".Trans()} {player.Momentum}).";
        }

        return "Unavailable.".Trans();
    }

    private static void QuickUseMagicOrJoker(CharacterAttribute player)
    {
        if (player == null) return;
        if (player.TryUseJokerCard()) return;
        if (player.CanUseMagicCardNow())
            player.TryUseMagicCard();
    }

    private void SetMagicTexts(string rule, string reason)
    {
        if (magicRuleText   != null) magicRuleText.text            = rule;
        if (magicReasonText != null) magicReasonText.text          = reason;
        if (magicRuleText   != null) magicRuleText.raycastTarget   = false;
        if (magicReasonText != null) magicReasonText.raycastTarget = false;

        var hasSplitHints = magicRuleText != null && magicReasonText != null;
        if (hasSplitHints)
        {
            if (magicSummaryText != null)
                magicSummaryText.gameObject.SetActive(false);
        }
        else
        {
            if (magicSummaryText != null)
            {
                magicSummaryText.gameObject.SetActive(true);
                magicSummaryText.text          = $"{rule}\n{reason}";
                magicSummaryText.raycastTarget = false;
            }
        }
    }

    private static RectTransform ResolvePanelRoot(params TMP_Text[] texts)
    {
        for (var i = 0; i < texts.Length; i++)
        {
            var text = texts[i];
            if (text != null && text.rectTransform.parent is RectTransform rect)
                return rect;
        }

        return null;
    }

    private void EnsureUiBindings()
    {
        if (turnPhaseText == null && turnActorText == null && turnHintSummaryText == null)
        {
            if (!_loggedMissingTurnIndicatorBindings)
            {
                _loggedMissingTurnIndicatorBindings = true;
                Debug.LogError("[GameUI] Turn indicator texts are not bound in prefab.");
            }
        }
        else
        {
            _loggedMissingTurnIndicatorBindings = false;
        }

        if (turnTimeoutText == null)
            turnTimeoutText = ResolveTextByName("TurnTimeoutText");

        if (turnTimeoutText != null)
        {
            _loggedMissingTurnTimeoutBinding = false;
            turnTimeoutText.raycastTarget    = false;
        }
        else if (!_loggedMissingTurnTimeoutBinding)
        {
            _loggedMissingTurnTimeoutBinding = true;
            Debug.LogWarning("[GameUI] TurnTimeoutText binding missing. Fallback to inline timeout in header.");
        }

        if (tutorialHintText != null)
            tutorialHintText.raycastTarget = false;

        if (magicRuleText == null && magicReasonText == null && magicSummaryText == null)
        {
            if (!_loggedMissingMagicDetailBindings)
            {
                _loggedMissingMagicDetailBindings = true;
                Debug.LogError("[GameUI] Magic detail texts are not bound in prefab.");
            }
        }
        else
        {
            _loggedMissingMagicDetailBindings = false;
        }
    }

    private void UpdateTurnIndicatorVisibility(GameState state, TurnPhaseExternal phase)
    {
        var panelRoot = ResolvePanelRoot(turnPhaseText, turnActorText, turnHintSummaryText);
        if (panelRoot == null) return;
        EnsureTurnIndicatorCanvasGroup(panelRoot);
        var show = ShouldShowTurnIndicator(state, phase);

        StopTurnIndicatorTweens();
        if (_turnIndicatorCanvasGroup != null)
            _turnIndicatorCanvasGroup.alpha = 1f;

        if (panelRoot.gameObject.activeSelf != show)
            panelRoot.gameObject.SetActive(show);
    }

    private bool ShouldShowTurnIndicator(GameState state, TurnPhaseExternal _)
    {
        if (!hideTurnIndicatorDuringResultPhases)
            return true;

        return state switch
        {
            GameState.Showdown => false,
            GameState.EndRound => false,
            _                  => true
        };
    }

    private string BuildCompactActionHint(DataStream ds, TurnPhaseExternal phase, CharacterAttribute actorAtt)
    {
        if (ds == null)
            return string.Empty;
        if (ds.CurrentState is GameState.Showdown or GameState.EndRound)
            return $"{ "Waiting".Trans()}: { "settlement in progress".Trans()}.";

        var player = ds.PlayerAtt;
        if (player == null)
            return string.Empty;

        if (!ds.IsCurrentTurnActor(player))
        {
            if (actorAtt != null && actorAtt != player && !string.IsNullOrWhiteSpace(actorAtt.CharacterName))
                return $"{ "Waiting".Trans()}: {actorAtt.CharacterName.Trans()} { "action".Trans()}.";
            return $"{ "Waiting".Trans()}: { "opponent action".Trans()}.";
        }

        if (phase == TurnPhaseExternal.Betting)
        {
            if (player.ActionType is ActionType.Fold or ActionType.AllIn)
                return $"{ "Action locked".Trans()}: { "fold/all-in".Trans()}.";
            if (player.HasActed)
                return $"{ "Action done".Trans()}. { "Waiting phase end".Trans()}.";

            var npc      = ds.NpcAtt;
            var toCall   = Mathf.Max(0, (npc?.CurrentBet ?? 0) - player.CurrentBet);
            var canRaise = !player.OnlyCall && player.Chips > toCall;
            if (toCall > 0)
                return canRaise
                           ? $"{ "Allowed".Trans()}: { "Call".Trans()} / { "Raise".Trans()} / { "Fold".Trans()} ({ "to call".Trans()} {toCall})"
                           : $"{ "Allowed".Trans()}: { "Call".Trans()} / { "Fold".Trans()} ({ "to call".Trans()} {toCall})";
            return canRaise
                       ? $"{ "Allowed".Trans()}: { "Check".Trans()} / { "Raise".Trans()} / { "Fold".Trans()}"
                       : $"{ "Allowed".Trans()}: { "Check".Trans()} / { "Fold".Trans()}";
        }

        if (phase == TurnPhaseExternal.Dice)
        {
            if (player.HasUsedDice)
                return $"{ "Action done".Trans()}: { "dice already used".Trans()}.";
            if (player.dicePackger == null || player.dicePackger.Count == 0)
                return $"{ "No dice available".Trans()}.";
            return $"{ "Allowed".Trans()}: { "Use".Trans()} / { "Reroll".Trans()} / { "Cancel".Trans()}";
        }

        return $"{ "Waiting".Trans()}: { "next phase".Trans()}.";
    }

    private void EnsureTurnIndicatorCanvasGroup(RectTransform panelRoot)
    {
        if (panelRoot == null) return;
        _turnIndicatorCanvasGroup = panelRoot.GetComponent<CanvasGroup>();
        if (_turnIndicatorCanvasGroup == null) return;

        _turnIndicatorCanvasGroup.interactable   = false;
        _turnIndicatorCanvasGroup.blocksRaycasts = false;
    }

    private void StopTurnIndicatorTweens()
    {
        // Turn-indicator transitions are prefab-authored only.
    }

    private void StopTextFeedbackTweens()
    {
        if (_turnPhasePulseTween != null)
        {
            _turnPhasePulseTween.Kill();
            _turnPhasePulseTween = null;
        }

        if (_turnTimeoutPulseTween != null)
        {
            _turnTimeoutPulseTween.Kill();
            _turnTimeoutPulseTween = null;
        }
    }

    private void PlayTurnPhaseTextFeedback()
    {
        if (!FxSwitch.AllowTextFx()) return;
        if (turnPhaseText == null) return;
        _turnPhasePulseTween?.Kill();
        PulseText(turnPhaseText, 0.16f, 0.2f);
        FlashText(turnPhaseText, new Color(0.76f, 0.92f, 1f, 1f), 0.18f);
    }

    private void PlayTurnTimeoutTextFeedback(float ratio)
    {
        if (!FxSwitch.AllowTextFx()) return;
        if (turnTimeoutText == null) return;
        _turnTimeoutPulseTween?.Kill();
        var punch = ratio <= 0.25f ? 0.24f : 0.16f;
        var dur   = ratio <= 0.25f ? 0.24f : 0.16f;
        PulseText(turnTimeoutText, punch, dur);
    }

    private void TryPlayTurnPhaseVfx()
    {
        var dataSet = ResolveFxDataSet();
        if (dataSet == null || dataSet.FxTurnPhaseChange == null) return;
        if (turnPhaseText == null) return;
        EffectPool.PlayAttached(dataSet.FxTurnPhaseChange, turnPhaseText.transform, turnPhaseVfxLocalOffset,
                                Quaternion.identity);
    }

    private void TryPlayTurnTimeoutWarningVfx()
    {
        var dataSet = ResolveFxDataSet();
        if (dataSet == null || dataSet.FxTurnTimeoutWarning == null) return;
        if (turnTimeoutText == null) return;
        EffectPool.PlayAttached(dataSet.FxTurnTimeoutWarning, turnTimeoutText.transform, Vector3.zero,
                                Quaternion.identity);
    }

    private AllGameUseDataSet ResolveFxDataSet()
    {
        if (GlobalUIManager != null && GlobalUIManager.allGameUseDataSet != null)
            return GlobalUIManager.allGameUseDataSet;
        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.allGameUseDataSet != null)
            return manager.allGameUseDataSet;
        return AllGameUseDataSet.I;
    }

    private static void PulseText(TMP_Text text, float punch, float duration)
    {
        if (text == null) return;
        var rect = text.rectTransform;
        rect.DOKill();
        rect.localScale = Vector3.one;
        rect.DOPunchScale(new Vector3(punch, punch, 0f), duration, 1, 0.2f);
    }

    private static void FlashText(TMP_Text text, Color flashColor, float duration)
    {
        if (text == null) return;
        text.DOKill();
        var baseColor = text.color;
        var sequence  = DOTween.Sequence();
        sequence.Append(text.DOColor(flashColor, duration * 0.5f));
        sequence.Append(text.DOColor(baseColor,  duration * 0.5f));
    }

    private void TryPlayStreetStamp(GameState state)
    {
        if (state == _lastStreetStampState) return;
        _lastStreetStampState = state;

        if (!IsStreetStampState(state)) return;

        if (turnPhaseText != null && FxSwitch.AllowTextFx())
        {
            PulseText(turnPhaseText, 0.28f, 0.24f);
            FlashText(turnPhaseText, new Color(1f, 0.93f, 0.66f, 1f), 0.2f);
        }

        var dataSet = ResolveFxDataSet();
        if (dataSet == null || dataSet.FxStreetStamp == null) return;

        if (turnPhaseText != null)
            EffectPool.PlayAttached(dataSet.FxStreetStamp, turnPhaseText.transform, streetStampVfxLocalOffset,
                                    Quaternion.identity);
    }

    private static bool IsStreetStampState(GameState state)
    {
        return state is GameState.DealFlop
                        or GameState.DealTurn
                        or GameState.DealRiver
                        or GameState.Showdown;
    }

    private static string BuildStreetLabel(GameState state)
    {
        return state switch
        {
            GameState.StartRound or GameState.DealHoleCards or GameState.PreFlopBetting => "PreFlop",
            GameState.DealFlop or GameState.FlopBetting                                 => "Flop",
            GameState.DealTurn or GameState.TurnBetting                                 => "Turn",
            GameState.DealRiver or GameState.RiverBetting                               => "River",
            GameState.Showdown                                                          => "Showdown",
            GameState.EndRound                                                          => "EndRound",
            _                                                                           => "Setup"
        };
    }

    private static string BuildPhaseLabel(TurnPhaseExternal phase)
    {
        return phase switch
        {
            TurnPhaseExternal.Dice    => "Dice",
            TurnPhaseExternal.Betting => "Betting",
            _                         => "None"
        };
    }

    private static string BuildStateLabel(GameState state)
    {
        return state switch
        {
            GameState.NotStarted     => "NotStarted",
            GameState.StartRound     => "StartRound",
            GameState.DealHoleCards  => "DealHoleCards",
            GameState.PreFlopBetting => "PreFlopBetting",
            GameState.DealFlop       => "DealFlop",
            GameState.FlopBetting    => "FlopBetting",
            GameState.DealTurn       => "DealTurn",
            GameState.TurnBetting    => "TurnBetting",
            GameState.DealRiver      => "DealRiver",
            GameState.RiverBetting   => "RiverBetting",
            GameState.Showdown       => "Showdown",
            GameState.EndRound       => "EndRound",
            GameState.SomeOneAllIn   => "AllInFlow",
            _                        => state.ToString()
        };
    }

    private static string BuildCompactPhasePayload(string             street,   string phaseLabel, string actor,
                                                   CharacterAttribute actorAtt, string timeoutSuffix)
    {
        var safeActor      = ClampSingleLine(actor, 14);
        var payload        = $"{ "Street".Trans()} {street.Trans()} | { "Phase".Trans()} {phaseLabel.Trans()} | { "Actor".Trans()} {safeActor.Trans()}";
        var compactLinkage = BuildCompactLinkageSummary(actorAtt);
        if (!string.IsNullOrWhiteSpace(compactLinkage))
            payload += $" | {compactLinkage}";
        if (!string.IsNullOrWhiteSpace(timeoutSuffix))
            payload += $" {timeoutSuffix}";
        return ClampSingleLine(payload, 56);
    }

    private static string BuildInlineTimeoutSuffix(float remain, bool paused)
    {
        var seconds = Mathf.CeilToInt(Mathf.Max(0f, remain));
        return paused ? $"| { "Pause".Trans()} {seconds}s" : $"| {seconds}s";
    }

    private TMP_Text ResolveTextByName(string targetName)
    {
        if (string.IsNullOrWhiteSpace(targetName))
            return null;

        var texts = GetComponentsInChildren<TMP_Text>(true);
        for (var i = 0; i < texts.Length; i++)
        {
            var text = texts[i];
            if (text == null) continue;
            if (string.Equals(text.name, targetName, StringComparison.Ordinal))
                return text;
        }

        return null;
    }

    private static string BuildCompactLinkageSummary(CharacterAttribute actorAtt)
    {
        if (actorAtt == null) return string.Empty;
        var tags = BuildTagList(actorAtt, 2);
        return string.IsNullOrWhiteSpace(tags) ? $"M{actorAtt.Momentum}" : $"M{actorAtt.Momentum} {tags}";
    }

    private static string BuildDetailLinkageSummary(CharacterAttribute actorAtt)
    {
        if (actorAtt == null) return string.Empty;
        var tags = BuildTagList(actorAtt, 2);
        return string.IsNullOrWhiteSpace(tags)
                   ? $" | { "Momentum".Trans()}: {actorAtt.Momentum} | { "Tags".Trans()}: -"
                   : $" | { "Momentum".Trans()}: {actorAtt.Momentum} | { "Tags".Trans()}: {tags}";
    }

    private static string BuildTagList(CharacterAttribute actorAtt, int maxCount)
    {
        if (actorAtt == null || actorAtt.LinkageTags == null || actorAtt.LinkageTags.Count == 0 || maxCount <= 0)
            return string.Empty;

        var builder = new StringBuilder();
        var added   = 0;
        for (var i = 0; i < actorAtt.LinkageTags.Count && added < maxCount; i++)
        {
            var tag = actorAtt.LinkageTags[i];
            if (tag   == LinkageTagType.None) continue;
            if (added > 0) builder.Append("/");
            builder.Append(FormatLinkageTag(tag));
            added++;
        }

        return added > 0 ? builder.ToString() : string.Empty;
    }

    private static string FormatLinkageTag(LinkageTagType tag)
    {
        return tag switch
        {
            LinkageTagType.Insight  => "INS",
            LinkageTagType.Pressure => "PRS",
            LinkageTagType.Chaos    => "CHS",
            LinkageTagType.Guard    => "GRD",
            _                       => "-"
        };
    }

    private static string ClampSingleLine(string value, int maxChars)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var normalized = value.Replace('\n', ' ').Replace('\r', ' ').Trim();
        var safeMax    = Mathf.Max(8, maxChars);
        if (normalized.Length <= safeMax)
            return normalized;
        return normalized.Substring(0, safeMax - 3) + "...";
    }
}
