using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ContinuePanel : BaseUI
{
    public TitleBtn continueButton;
    public TitleBtn exitButton;

    [Header("Round Result")]
    [SerializeField] private TMP_Text roundResultTitle;
    [SerializeField] private TMP_Text roundResultBody;
    [SerializeField] private TMP_Text roundResultMeta;
    [SerializeField] private TMP_Text roundResultSummary;

    private Coroutine _autoContinueFailSafeCoroutine;
    private bool _roundEndListenerBound;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        EnsureRuntimeLayout();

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

    private void OnEnable()
    {
        if (!Application.isPlaying) return;
        EnsureRuntimeLayout();
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        CleanupRuntimeBindings();
    }

    private void OnDestroy()
    {
        CleanupRuntimeBindings();
    }

    private void CleanupRuntimeBindings()
    {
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
        EnsureRuntimeLayout();
        StopAutoContinueFailSafe();
        RefreshRoundResult();

        if (DataStream.I != null && DataStream.I.CanContinueThisGame == false)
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

    private void EnsureRuntimeLayout()
    {
        var root = transform as RectTransform;
        if (root == null) return;

        // Continue panel should behave as a full-screen overlay host.
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = Vector2.zero;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.SetAsLastSibling();

        var rootImage = GetComponent<Image>();
        if (rootImage != null)
        {
            rootImage.color = Color.clear;
            rootImage.raycastTarget = false;
        }

        var resultPanel = ResolveResultPanelRect();
        if (resultPanel != null)
        {
            resultPanel.anchorMin = new Vector2(0.5f, 0f);
            resultPanel.anchorMax = new Vector2(0.5f, 0f);
            resultPanel.pivot = new Vector2(0.5f, 0f);
            resultPanel.anchoredPosition = new Vector2(0f, 108f);
            resultPanel.sizeDelta = new Vector2(900f, 132f);
            resultPanel.SetAsLastSibling();
        }

        LayoutActionButton(continueButton, new Vector2(-112f, 32f));
        LayoutActionButton(exitButton, new Vector2(112f, 32f));

        if (roundResultSummary != null && (roundResultTitle != null || roundResultBody != null || roundResultMeta != null))
            roundResultSummary.gameObject.SetActive(false);
    }

    private RectTransform ResolveResultPanelRect()
    {
        if (roundResultTitle != null && roundResultTitle.transform.parent is RectTransform fromTitle)
            return fromTitle;
        if (roundResultBody != null && roundResultBody.transform.parent is RectTransform fromBody)
            return fromBody;
        if (roundResultMeta != null && roundResultMeta.transform.parent is RectTransform fromMeta)
            return fromMeta;
        return transform.Find("RoundResultPanel") as RectTransform;
    }

    private static void LayoutActionButton(TitleBtn button, Vector2 anchoredPos)
    {
        if (button == null) return;
        if (button.transform is not RectTransform rect) return;

        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(206f, 52f);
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

        if (this == null) yield break;
        if (DataStream.I == null) yield break;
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

        var title = wp.LastBattleDraw ? "Draw" : wp.LastBattlePlayerWin ? "Victory" : "Defeat";
        var pointDelta = wp.LastBossPointDelta >= 0 ? $"+{wp.LastBossPointDelta}" : wp.LastBossPointDelta.ToString();
        var playerDelta = FormatSigned(wp.LastRoundPlayerChipDelta);
        var npcDelta = FormatSigned(wp.LastRoundNpcChipDelta);
        var roundIndex = Mathf.Max(1, wp.LastRoundIndex);
        var playerChips = ds?.PlayerAtt?.Chips ?? ds?.PlayerSaveData?.Chips ?? 0;
        var npcChips = ds?.NpcAtt?.Chips ?? ds?.NpcSaveData?.Chips ?? 0;
        var body =
            $"Round {roundIndex}  Chips Δ P/N: {playerDelta}/{npcDelta}  Total {playerChips}/{npcChips}";
        var meta =
            $"{(wp.LastBattleWasBoss ? "Boss" : "Normal")}  Stake {wp.LastBattleStake}  Power {wp.LastBattlePower}  BossPoint {pointDelta}";
        SetRoundResultTexts(title, body, meta);
    }

    private void SetRoundResultTexts(string title, string body, string meta)
    {
        if (!this) return;
        if (roundResultTitle != null) roundResultTitle.text = title;
        if (roundResultBody != null) roundResultBody.text = body;
        if (roundResultMeta != null) roundResultMeta.text = meta;
        if (roundResultTitle != null) roundResultTitle.raycastTarget = false;
        if (roundResultBody != null) roundResultBody.raycastTarget = false;
        if (roundResultMeta != null) roundResultMeta.raycastTarget = false;

        EnsureSummaryTextIfNeeded();
        if (roundResultSummary != null)
            roundResultSummary.text = $"{title}\n{body}\n{meta}";
    }

    private void EnsureSummaryTextIfNeeded()
    {
        if (!this) return;
        if (transform == null) return;
        if (roundResultSummary != null) return;
        if (roundResultTitle != null || roundResultBody != null || roundResultMeta != null) return;

        var textGo = new GameObject("RoundResultSummary_Auto", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(transform, false);
        var rect = (RectTransform)textGo.transform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -24f);
        rect.sizeDelta = new Vector2(700f, 88f);

        roundResultSummary = textGo.GetComponent<TextMeshProUGUI>();
        roundResultSummary.alignment = TextAlignmentOptions.Midline;
        roundResultSummary.fontSize = 22f;
        roundResultSummary.enableWordWrapping = true;
        roundResultSummary.raycastTarget = false;
    }

    private static string FormatSigned(int value)
    {
        return value >= 0 ? $"+{value}" : value.ToString();
    }
}
