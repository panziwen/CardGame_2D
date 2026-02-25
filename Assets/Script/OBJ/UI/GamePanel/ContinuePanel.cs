using System.Collections;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class ContinuePanel : BaseUI
{
    public TitleBtn continueButton;
    public TitleBtn exitButton;

    [Header("Round Result")] [SerializeField]
    private TMP_Text roundResultTitle;

    [SerializeField] private TMP_Text roundResultBody;
    [SerializeField] private TMP_Text roundResultMeta;
    [SerializeField] private TMP_Text roundResultSummary;

    private Coroutine _autoContinueFailSafeCoroutine;
    private bool      _loggedMissingRoundResultSummaryBinding;
    private Tween     _panelPunchTween;
    private Tween     _resultBodyTween;
    private Tween     _resultMetaTween;
    private bool      _roundEndListenerBound;

    private void OnDestroy()
    {
        CleanupRuntimeBindings();
    }

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);

        if (continueButton != null)
        {
            continueButton.self.onClick.RemoveListener(OnContinueClicked);
            continueButton.self.onClick.AddListener(OnContinueClicked);
        }

        if (exitButton != null)
        {
            exitButton.self.onClick.RemoveListener(OnExitClicked);
            exitButton.self.onClick.AddListener(OnExitClicked);
        }

        BindRoundEndListener();
        Hide();
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        CleanupRuntimeBindings();
    }

    private void CleanupRuntimeBindings()
    {
        StopResultTweens();
        StopAutoContinueFailSafe();
        UnbindRoundEndListener();

        if (continueButton?.self != null)
            continueButton.self.onClick.RemoveListener(OnContinueClicked);
        if (exitButton?.self != null)
            exitButton.self.onClick.RemoveListener(OnExitClicked);
    }

    private void BindRoundEndListener()
    {
        if (_roundEndListenerBound) return;
        if (!DataStream.TryGetExisting(out var ds) || ds?.EventCenter == null) return;
        ds.EventCenter.GameFlowEndRound.RemoveListener(OnGameFlowEndRound);
        ds.EventCenter.GameFlowEndRound.AddListener(OnGameFlowEndRound);
        _roundEndListenerBound = true;
    }

    private void UnbindRoundEndListener()
    {
        if (!_roundEndListenerBound) return;
        _roundEndListenerBound = false;
        if (DataStream.TryGetExisting(out var ds) && ds?.EventCenter != null)
            ds.EventCenter.GameFlowEndRound.RemoveListener(OnGameFlowEndRound);
    }

    private void OnGameFlowEndRound()
    {
        if (!this) return;
        StopAutoContinueFailSafe();
        RefreshRoundResult();
        PlayRoundResultFeedback();

        if (DataStream.I != null && !DataStream.I.CanContinueThisGame)
        {
            Hide();
            return;
        }

        var op = GlobalUIManager?.gameOperation;
        if (op != null && op.AutoContinueNextRound)
        {
            StartAutoContinueFailSafe();
            return;
        }

        Show();
    }

    private void OnContinueClicked()
    {
        StopAutoContinueFailSafe();
        Hide();
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke();
        GlobalEventCenter.TableReTurn.Invoke();
        GlobalEventCenter.StartGameCardSystemInit.Invoke();
        GlobalEventCenter.BettingSystemNewGameInit.Invoke();
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void OnExitClicked()
    {
        StopAutoContinueFailSafe();
        Hide();
        SaveSystemSever.I?.AbandonActiveChallenge("continue_panel_exit_to_world");
        GlobalEventCenter.DS_BackToWorld.Invoke();
        GlobalUIManager.SceneFlow.LoadScene(AppScene.World);
    }

    private void StartAutoContinueFailSafe()
    {
        StopAutoContinueFailSafe();
        if (CoroutineHost.I == null)
        {
            Show();
            return;
        }

        _autoContinueFailSafeCoroutine = CoroutineHost.I.Run(AutoContinueFailSafeRoutine());
    }

    private void StopAutoContinueFailSafe()
    {
        if (_autoContinueFailSafeCoroutine == null) return;
        if (CoroutineHost.I != null)
            CoroutineHost.I.StopRunning(_autoContinueFailSafeCoroutine);
        _autoContinueFailSafeCoroutine = null;
    }

    private IEnumerator AutoContinueFailSafeRoutine()
    {
        var delay = Mathf.Max(0.8f, (GlobalUIManager?.gameOperation?.AutoContinueDelay ?? 0f) + 0.8f);
        yield return new WaitForSeconds(delay);
        _autoContinueFailSafeCoroutine = null;

        if (this                      == null) yield break;
        if (DataStream.I              == null) yield break;
        if (DataStream.I.CurrentState != GameState.EndRound) yield break;
        if (!DataStream.I.CanContinueThisGame) yield break;

        Debug.LogWarning("[ContinuePanel] Auto-continue timeout fallback, showing continue buttons.");
        Show();
    }

    private void RefreshRoundResult()
    {
        if (!this) return;
        var ds = DataStream.I;
        var wp = ds?.WorldProgress;
        if (wp == null)
        {
            SetRoundResultTexts("Round Result", "-", "-");
            return;
        }

        var title       = wp.LastBattleDraw ? "Draw" : wp.LastBattlePlayerWin ? "Victory" : "Defeat";
        var pointDelta  = wp.LastBossPointDelta >= 0 ? $"+{wp.LastBossPointDelta}" : wp.LastBossPointDelta.ToString();
        var playerDelta = FormatSigned(wp.LastRoundPlayerChipDelta);
        var npcDelta    = FormatSigned(wp.LastRoundNpcChipDelta);
        var roundIndex  = Mathf.Max(1, wp.LastRoundIndex);
        var playerChips = ds?.PlayerAtt?.Chips ?? ds?.PlayerSaveData?.Chips ?? 0;
        var npcChips    = ds?.NpcAtt?.Chips    ?? ds?.NpcSaveData?.Chips    ?? 0;
        var body =
            $"Round {roundIndex}  Chips Delta P/N: {playerDelta}/{npcDelta}\nTotal Chips P/N: {playerChips}/{npcChips}";
        var meta =
            $"{(wp.LastBattleWasBoss ? "Boss" : "Normal")}  Stake {wp.LastBattleStake}  Power {wp.LastBattlePower}  BossPoint {pointDelta}";
        SetRoundResultTexts(title, body, meta);
        RefreshLinkageRecap();
    }

    private void SetRoundResultTexts(string title, string body, string meta)
    {
        if (!this) return;
        if (roundResultTitle != null) roundResultTitle.text          = title;
        if (roundResultBody  != null) roundResultBody.text           = body;
        if (roundResultMeta  != null) roundResultMeta.text           = meta;
        if (roundResultTitle != null) roundResultTitle.raycastTarget = false;
        if (roundResultBody  != null) roundResultBody.raycastTarget  = false;
        if (roundResultMeta  != null) roundResultMeta.raycastTarget  = false;

        EnsureSummaryTextIfNeeded();
    }

    private void RefreshLinkageRecap()
    {
        if (roundResultSummary == null) return;

        var top    = BattleAnalyticsSystem.I?.GetLastRoundKeyLinkages();
        var hasAny = false;
        if (top != null)
            for (var i = 0; i < top.Count; i++)
                if (!string.IsNullOrWhiteSpace(top[i]))
                {
                    hasAny = true;
                    break;
                }

        if (!hasAny)
        {
            roundResultSummary.text = string.Empty;
            roundResultSummary.gameObject.SetActive(false);
            return;
        }

        var sb = new StringBuilder();
        sb.Append("Key Linkages (Top 3)");
        var lineNo = 1;
        for (var i = 0; i < 3; i++)
        {
            if (top == null || i >= top.Count || string.IsNullOrWhiteSpace(top[i]))
                continue;
            sb.Append('\n').Append(lineNo).Append(". ").Append(top[i]);
            lineNo++;
        }

        roundResultSummary.gameObject.SetActive(true);
        roundResultSummary.text          = sb.ToString();
        roundResultSummary.raycastTarget = false;
    }

    private void EnsureSummaryTextIfNeeded()
    {
        if (!this) return;
        if (transform == null) return;
        if (roundResultSummary != null || roundResultTitle != null || roundResultBody != null ||
            roundResultMeta    != null)
            return;

        if (_loggedMissingRoundResultSummaryBinding) return;
        _loggedMissingRoundResultSummaryBinding = true;
        Debug.LogError("[ContinuePanel] Missing round result text bindings. Runtime UI creation/layout is disabled.");
    }

    private static string FormatSigned(int value)
    {
        return value >= 0 ? $"+{value}" : value.ToString();
    }

    private void PlayRoundResultFeedback()
    {
        if (!FxSwitch.AllowTextFx()) return;
        StopResultTweens();
        if (roundResultTitle != null)
        {
            PulseText(roundResultTitle, 0.24f, 0.28f);
            FlashText(roundResultTitle, new Color(1f, 0.96f, 0.72f, 1f), 0.2f);
        }

        if (roundResultBody != null)
            _resultBodyTween = roundResultBody.rectTransform
                                              .DOPunchScale(new Vector3(0.09f, 0.09f, 0f), 0.2f, 1, 0.2f);

        if (roundResultMeta != null)
            _resultMetaTween = roundResultMeta.rectTransform
                                              .DOPunchScale(new Vector3(0.06f, 0.06f, 0f), 0.16f, 1, 0.18f);

        if (transform is RectTransform panelRect)
            _panelPunchTween = panelRect.DOPunchScale(new Vector3(0.04f, 0.04f, 0f), 0.24f, 1, 0.14f);
    }

    private void StopResultTweens()
    {
        if (_resultBodyTween != null)
        {
            _resultBodyTween.Kill();
            _resultBodyTween = null;
        }

        if (_resultMetaTween != null)
        {
            _resultMetaTween.Kill();
            _resultMetaTween = null;
        }

        if (_panelPunchTween != null)
        {
            _panelPunchTween.Kill();
            _panelPunchTween = null;
        }
    }

    private static void PulseText(TMP_Text text, float punch, float duration)
    {
        if (text == null) return;
        var rect = text.rectTransform;
        rect.DOKill();
        rect.localScale = Vector3.one;
        rect.DOPunchScale(new Vector3(punch, punch, 0f), duration, 1, 0.22f);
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
}
