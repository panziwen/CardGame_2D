using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class GameSceneInterfaceNotInGame : BaseUI
{
    private static readonly DiceType[] DiceAllOrder =
        { DiceType.D4, DiceType.D6, DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };

    public CharacterIcon PlayerIcon;
    public Image         ProgressBar;

    [Header("World HUD")] [SerializeField] private TMP_Text chapterText;

    [SerializeField] private TMP_Text        chipsText;
    [SerializeField] private TMP_Text        bossPointText;
    [SerializeField] private TMP_Text        bossStateText;
    [SerializeField] private TMP_Text        lowSecurityText;
    [SerializeField] private TMP_Text        worldSummaryText;
    [SerializeField] private TitleBtn        worldBackStartBtn;
    [SerializeField] private MetaUnlockPanel metaUnlockPanelBindings;

    [Header("Bankruptcy Popup")] [SerializeField]
    private GameObject bankruptPopupRoot;

    [SerializeField] private TMP_Text bankruptPopupText;
    [SerializeField] private float    bankruptPopupDuration = 2.8f;

    [Header("Chapter Reward Popup")] [SerializeField]
    private GameObject chapterRewardPopupRoot;

    [SerializeField] private TMP_Text chapterRewardPopupText;
    [SerializeField] private float    chapterRewardPopupDuration = 3.2f;

    [Header("World HUD FX")] [SerializeField]
    private bool enableHudNumberTween = true;

    [SerializeField] private float hudNumberTweenDuration = 0.28f;
    [SerializeField] private int   hudGainFxMinDelta      = 1;
    [SerializeField] private Color hudGainFlashColor      = new(0.80f, 0.95f, 1f, 1f);

    [Header("Popup Text FX")] [SerializeField]
    private bool enablePopupRevealTween = true;

    [SerializeField] private float popupRevealDuration       = 0.28f;
    [SerializeField] private Color rewardPopupFlashColor     = new(1f, 0.95f, 0.70f, 1f);
    [SerializeField] private Color bankruptcyPopupFlashColor = new(1f, 0.74f, 0.62f, 1f);

    [Header("PreBattle Loadout")] [SerializeField]
    private RectTransform preBattleLoadoutPanelRoot;

    [SerializeField] private TMP_Text        loadoutTitleText;
    [SerializeField] private TMP_Text        loadoutCharacterText;
    [SerializeField] private TMP_Text        loadoutDiceText;
    [SerializeField] private TMP_Text        loadoutMagicText;
    [SerializeField] private TMP_Text        loadoutHintText;
    [SerializeField] private TitleBtn        loadoutPrevDiceBtn;
    [SerializeField] private TitleBtn        loadoutNextDiceBtn;
    [SerializeField] private TitleBtn        loadoutPrevMagicBtn;
    [SerializeField] private TitleBtn        loadoutNextMagicBtn;
    [SerializeField] private TitleBtn        loadoutStartWorldBtn;
    [SerializeField] private TitleBtn        loadoutBackStartBtn;
    private readonly         List<DiceType>  _loadoutDiceOptions  = new();
    private readonly         List<SkillData> _loadoutMagicOptions = new();
    private                  Tween           _bankruptPopupRevealTween;

    private Coroutine          _bankruptPopupRoutine;
    private Tween              _chapterRewardPopupRevealTween;
    private Coroutine          _chapterRewardPopupRoutine;
    private Tween              _hudBossPointTween;
    private Tween              _hudChipsTween;
    private bool               _hudValueInitialized;
    private int                _lastHudBossPoint = int.MinValue;
    private int                _lastHudChips     = int.MinValue;
    private bool               _loadoutButtonsBound;
    private bool               _loggedMissingBankruptPopupBindings;
    private bool               _loggedMissingChapterRewardPopupBindings;
    private bool               _loggedMissingLoadoutBindings;
    private bool               _loggedMissingWorldSummaryText;
    private CharacterAttribute _self;
    private bool               _worldBackButtonBound;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        Show();
        StopHudTweens();
        StopPopupRevealTweens();
        ResetHudValueCache();

        var isMetaUnlockScene      = IsMetaUnlockScene();
        var isCharacterSelectScene = IsCharacterSelectScene();
        var isWorldScene           = !isMetaUnlockScene && !isCharacterSelectScene;
        AutoResolveMetaUnlockPanelBindings();
        if (isMetaUnlockScene)
            metaUnlockPanelBindings?.ResetStateForEnter();

        AutoResolveWorldHudBindings();
        BindWorldBackButton();
        UpdateWorldBackButtonState(isWorldScene);

        if (isMetaUnlockScene || isCharacterSelectScene)
        {
            ApplyWorldContentVisibility(false);
            PlayerIcon?.Hide();
        }
        else
        {
            if (DataStream.I?.PlayerAtt != null)
                Init(DataStream.I.PlayerAtt);
            else
                Debug.LogWarning("[WorldUI] Player runtime missing when entering world scene.");

            ApplyWorldContentVisibility(true);
            PlayerIcon?.Show();
            PlayerIcon?.RefreshData();
        }

        if (ShouldShowMetaUnlockPanel())
        {
            EnsureMetaUnlockPanel();
            BindMetaButtons();
            RefreshMetaUnlockUi();
        }
        else
        {
            HideMetaUnlockPanel();
            UnbindMetaButtons();
        }

        if (ShouldShowPreBattleLoadoutPanel())
        {
            EnsurePreBattleLoadoutPanel();
            BindLoadoutButtons();
            RefreshPreBattleLoadoutUi();
        }
        else
        {
            HidePreBattleLoadoutPanel();
            UnbindLoadoutButtons();
        }

        ApplyWorldLayout();
        if (isMetaUnlockScene || isCharacterSelectScene)
        {
            StopBankruptcyPopupRoutine();
            if (bankruptPopupRoot != null)
                bankruptPopupRoot.SetActive(false);
            StopChapterRewardPopupRoutine();
            if (chapterRewardPopupRoot != null)
                chapterRewardPopupRoot.SetActive(false);
        }
        else if (isWorldScene)
        {
            RefreshProgress();
            RefreshWorldHud();
            TryShowBankruptcyPopup();
            TryShowChapterRewardPopup();
        }
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        ApplyWorldContentVisibility(true);
        StopHudTweens();
        StopPopupRevealTweens();
        ResetHudValueCache();
        StopBankruptcyPopupRoutine();
        if (bankruptPopupRoot != null)
            bankruptPopupRoot.SetActive(false);
        StopChapterRewardPopupRoutine();
        if (chapterRewardPopupRoot != null)
            chapterRewardPopupRoot.SetActive(false);
        UnbindMetaButtons();
        UnbindLoadoutButtons();
        UnbindWorldBackButton();
        UpdateWorldBackButtonState(false);
    }

    public void Init(CharacterAttribute self)
    {
        _self = self;
        PlayerIcon.Init(_self.CharacterName, self.Data.f_CID, self.IsPlayer);
        PlayerIcon.RefreshData();
        RefreshWorldHud();
    }

    public void RefreshProgress()
    {
        if (ProgressBar == null) return;
        if (DataStream.I?.WorldProgress == null)
        {
            ProgressBar.fillAmount = 0f;
            return;
        }

        var threshold = Mathf.Max(1, DataStream.I.WorldProgress.BossPointThreshold);
        ProgressBar.fillAmount = Mathf.Clamp01((float)DataStream.I.WorldProgress.BossPoint / threshold);
        RefreshWorldHud();
    }

    private bool IsMetaUnlockScene()
    {
        return _flow != null && _flow.CurrentScene == AppScene.MetaUnlock;
    }

    private bool IsCharacterSelectScene()
    {
        return _flow != null && _flow.CurrentScene == AppScene.CharacterSelect;
    }

    public void NotifyPreBattleCharacterSelected()
    {
        if (!ShouldShowPreBattleLoadoutPanel()) return;
        if (DataStream.I?.PlayerAtt != null)
            Init(DataStream.I.PlayerAtt);
        RefreshPreBattleLoadoutUi();
    }

    private void ApplyWorldContentVisibility(bool visible)
    {
        if (PlayerIcon != null)
        {
            if (visible) PlayerIcon.Show();
            else PlayerIcon.Hide();
        }

        if (ProgressBar != null)
            ProgressBar.gameObject.SetActive(visible);

        SetTextObjectActive(chapterText,      visible);
        SetTextObjectActive(chipsText,        visible);
        SetTextObjectActive(bossPointText,    visible);
        SetTextObjectActive(bossStateText,    visible);
        SetTextObjectActive(lowSecurityText,  visible);
        SetTextObjectActive(worldSummaryText, visible);
    }

    private static void SetTextObjectActive(TMP_Text text, bool visible)
    {
        if (text == null) return;
        text.gameObject.SetActive(visible);
    }

    public void RefreshWorldHud()
    {
        if (IsMetaUnlockScene())
        {
            ApplyWorldContentVisibility(false);
            StopHudTweens();
            ResetHudValueCache();
            UpdateWorldBackButtonState(false);
            if (ShouldShowMetaUnlockPanel())
                RefreshMetaUnlockUi();
            return;
        }

        if (IsCharacterSelectScene())
        {
            ApplyWorldContentVisibility(false);
            StopHudTweens();
            ResetHudValueCache();
            UpdateWorldBackButtonState(false);
            if (ShouldShowPreBattleLoadoutPanel())
                RefreshPreBattleLoadoutUi();
            return;
        }

        UpdateWorldBackButtonState(true);
        ApplyWorldLayout();
        var ds = DataStream.I;
        var wp = ds?.WorldProgress;
        if (wp == null)
        {
            StopHudTweens();
            ResetHudValueCache();
            ApplyHudTexts("Chapter -", "Chips -", "Boss -/-", "Boss: -", "Penalty: -");
            return;
        }

        var playerChips = ds?.PlayerAtt?.Chips ?? ds?.PlayerSaveData?.Chips ?? 0;
        var chapter     = Mathf.Max(1, wp.Chapter);
        var threshold   = Mathf.Max(1, wp.BossPointThreshold);
        var bossState = wp.ChapterTerminalReached
                            ? $"Campaign: Cleared (Ch {Mathf.Max(1, wp.ChapterTerminalAt)})"
                            : wp.IsBossUnlocked
                                ? "Boss: Unlocked"
                                : wp.BossUnlockPauseMatches > 0
                                    ? $"Boss: Paused ({wp.BossUnlockPauseMatches})"
                                    : "Boss: Locked";
        var lowSecurity = wp.LowSecurityPenaltyMatches > 0
                              ? $"Penalty: {wp.LowSecurityPenaltyMatches} match(es)"
                              : "Penalty: None";

        ApplyHudTexts(
                      $"Chapter {chapter}",
                      $"Chips {playerChips}",
                      $"Boss {wp.BossPoint}/{threshold}",
                      bossState,
                      lowSecurity
                     );
        ApplyHudNumberTransitions(playerChips, wp.BossPoint, threshold);
        if (ShouldShowMetaUnlockPanel())
            RefreshMetaUnlockUi();
        else
            HideMetaUnlockPanel();
        if (!ShouldShowPreBattleLoadoutPanel())
            HidePreBattleLoadoutPanel();
    }

    private void ApplyHudTexts(string chapter, string chips, string bossPoint, string bossState, string lowSecurity)
    {
        if (chapterText     != null) chapterText.text              = chapter;
        if (chipsText       != null) chipsText.text                = chips;
        if (bossPointText   != null) bossPointText.text            = bossPoint;
        if (bossStateText   != null) bossStateText.text            = bossState;
        if (lowSecurityText != null) lowSecurityText.text          = lowSecurity;
        if (chapterText     != null) chapterText.raycastTarget     = false;
        if (chipsText       != null) chipsText.raycastTarget       = false;
        if (bossPointText   != null) bossPointText.raycastTarget   = false;
        if (bossStateText   != null) bossStateText.raycastTarget   = false;
        if (lowSecurityText != null) lowSecurityText.raycastTarget = false;

        var hasSplitHud = chapterText != null && chipsText != null && bossPointText != null && bossStateText != null &&
                          lowSecurityText != null;
        if (hasSplitHud)
        {
            if (worldSummaryText != null)
                worldSummaryText.gameObject.SetActive(false);
        }
        else
        {
            EnsureSummaryTextIfNeeded();
            if (worldSummaryText != null)
            {
                worldSummaryText.gameObject.SetActive(true);
                worldSummaryText.text          = $"{chapter} | {chips} | {bossPoint} | {bossState} | {lowSecurity}";
                worldSummaryText.raycastTarget = false;
            }
        }
    }

    private void ApplyHudNumberTransitions(int chipsTarget, int bossPointTarget, int bossPointThreshold)
    {
        if (chipsText == null || bossPointText == null)
        {
            _lastHudChips        = chipsTarget;
            _lastHudBossPoint    = bossPointTarget;
            _hudValueInitialized = true;
            return;
        }

        if (!_hudValueInitialized || !enableHudNumberTween || !FxSwitch.AllowTextFx())
        {
            chipsText.text       = $"Chips {chipsTarget}";
            bossPointText.text   = $"Boss {bossPointTarget}/{bossPointThreshold}";
            _lastHudChips        = chipsTarget;
            _lastHudBossPoint    = bossPointTarget;
            _hudValueInitialized = true;
            return;
        }

        var duration = Mathf.Max(0.06f, hudNumberTweenDuration);

        if (_lastHudChips != chipsTarget)
        {
            var from = _lastHudChips;
            if (_hudChipsTween != null)
            {
                _hudChipsTween.Kill();
                _hudChipsTween = null;
            }

            _hudChipsTween = DOVirtual.Int(from, chipsTarget, duration, value =>
            {
                if (chipsText != null)
                    chipsText.text = "Chips".Trans() + " " + $"{value}";
            }).SetEase(Ease.OutQuad);

            if (chipsTarget > from)
                PlayHudGainFeedback(chipsText, chipsTarget - from);
        }
        else
        {
            chipsText.text = "Chips".Trans() + " " + $"{chipsTarget}";
        }

        if (_lastHudBossPoint != bossPointTarget)
        {
            var from = _lastHudBossPoint;
            if (_hudBossPointTween != null)
            {
                _hudBossPointTween.Kill();
                _hudBossPointTween = null;
            }

            _hudBossPointTween = DOVirtual.Int(from, bossPointTarget, duration, value =>
            {
                if (bossPointText != null)
                    bossPointText.text = "Boss".Trans() + " " + $"{value}/{bossPointThreshold}";
            }).SetEase(Ease.OutQuad);

            if (bossPointTarget > from)
                PlayHudGainFeedback(bossPointText, bossPointTarget - from);
        }
        else
        {
            bossPointText.text = "Boss".Trans() + " " + $"{bossPointTarget}/{bossPointThreshold}";
        }

        _lastHudChips        = chipsTarget;
        _lastHudBossPoint    = bossPointTarget;
        _hudValueInitialized = true;
    }

    private void PlayHudGainFeedback(TMP_Text text, int delta)
    {
        if (text == null || delta <= 0) return;
        if (FxSwitch.AllowTextFx())
        {
            var punch = delta >= 10 ? 0.2f : 0.14f;
            UITextTweenFx.Pulse(text, punch, 0.2f);
            UITextTweenFx.Flash(text, hudGainFlashColor);
        }

        if (delta < Mathf.Max(1, hudGainFxMinDelta)) return;
        TryPlayWorldHudGainVfx(text.transform);
    }

    private void TryPlayWorldHudGainVfx(Transform anchor)
    {
        if (anchor == null) return;
        var dataSet = ResolveFxDataSet();
        if (dataSet == null) return;
        var prefab = dataSet.FxWorldHudGain ?? dataSet.FxTurnPhaseChange ?? dataSet.FxCardFlipFlash;
        if (prefab == null) return;
        EffectPool.PlayAttached(prefab, anchor, Vector3.zero, Quaternion.identity);
    }

    private void StopHudTweens()
    {
        if (_hudChipsTween != null)
        {
            _hudChipsTween.Kill();
            _hudChipsTween = null;
        }

        if (_hudBossPointTween != null)
        {
            _hudBossPointTween.Kill();
            _hudBossPointTween = null;
        }
    }

    private void ResetHudValueCache()
    {
        _hudValueInitialized = false;
        _lastHudChips        = int.MinValue;
        _lastHudBossPoint    = int.MinValue;
    }

    private void ApplyWorldLayout()
    {
        // Layout is prefab-authored only. Runtime anchor/size manipulation is intentionally disabled.
    }

    private void TryShowBankruptcyPopup()
    {
        var wp = DataStream.I?.WorldProgress;
        if (wp == null || string.IsNullOrWhiteSpace(wp.LastBankruptResolution))
        {
            StopPopupRevealTween(ref _bankruptPopupRevealTween);
            if (bankruptPopupRoot != null) bankruptPopupRoot.SetActive(false);
            return;
        }

        EnsureBankruptcyPopup();
        if (bankruptPopupRoot == null || bankruptPopupText == null) return;

        bankruptPopupText.text = BuildBankruptcyMessage(wp.LastBankruptResolution, wp);
        bankruptPopupRoot.SetActive(true);
        PlayPopupReveal(bankruptPopupText, false);
        TryPlayPopupVfx(bankruptPopupText.transform, false);

        StopBankruptcyPopupRoutine();
        _bankruptPopupRoutine = StartCoroutine(HideBankruptcyPopupLater());

        wp.LastBankruptResolution = string.Empty;
        SaveSystemSever.I?.MarkDirty();
    }

    private static string BuildBankruptcyMessage(string resolution, SaveSystemClass.WorldProgressSaveData wp)
    {
        return resolution switch
        {
            "LowSecurity" =>
                $"LowSecurity activated.\nPenalty matches: {Mathf.Max(0, wp.LowSecurityPenaltyMatches)}\nBoss pause: {Mathf.Max(0, wp.BossUnlockPauseMatches)}",
            "RestartChapter" =>
                $"Chapter restarted.\nBoss progress reset.\nCurrent chapter: {Mathf.Max(1, wp.Chapter)}",
            _ => $"Bankruptcy handled: {resolution}"
        };
    }

    private void TryShowChapterRewardPopup()
    {
        var wp   = DataStream.I?.WorldProgress;
        var meta = DataStream.I?.MetaProgress;
        if (wp == null)
        {
            StopPopupRevealTween(ref _chapterRewardPopupRevealTween);
            if (chapterRewardPopupRoot != null) chapterRewardPopupRoot.SetActive(false);
            return;
        }

        var hasObsessionGain = meta != null && meta.LastBattleObsessionGain > 0;
        var hasTrophyGain    = meta != null && !string.IsNullOrWhiteSpace(meta.LastBattleTrophySummary);
        var hasChapterReward = wp.LastChapterTo > wp.LastChapterFrom;
        var hasTerminalClear = wp.ChapterTerminalPendingPopup;
        if (!hasObsessionGain && !hasTrophyGain && !hasChapterReward && !hasTerminalClear)
        {
            StopPopupRevealTween(ref _chapterRewardPopupRevealTween);
            if (chapterRewardPopupRoot != null) chapterRewardPopupRoot.SetActive(false);
            return;
        }

        EnsureChapterRewardPopup();
        if (chapterRewardPopupRoot == null || chapterRewardPopupText == null) return;

        chapterRewardPopupText.text =
            BuildChapterRewardMessage(wp, meta, hasObsessionGain, hasTrophyGain, hasChapterReward, hasTerminalClear);
        chapterRewardPopupRoot.SetActive(true);
        PlayPopupReveal(chapterRewardPopupText, true);
        TryPlayPopupVfx(chapterRewardPopupText.transform, true);

        StopChapterRewardPopupRoutine();
        _chapterRewardPopupRoutine = StartCoroutine(HideChapterRewardPopupLater());

        if (meta != null)
        {
            meta.LastBattleObsessionGain    = 0;
            meta.LastBattleObsessionSummary = string.Empty;
            meta.LastBattleTrophySummary    = string.Empty;
        }

        wp.ChapterTerminalPendingPopup = false;

        SaveSystemSever.I?.MarkDirty();
    }

    private static string BuildChapterRewardMessage(SaveSystemClass.WorldProgressSaveData wp,
                                                    SaveSystemClass.MetaProgressSaveData meta, bool hasObsessionGain,
                                                    bool hasTrophyGain, bool hasChapterReward, bool hasTerminalClear)
    {
        var lines = new List<string>(4);
        lines.Add("Meta Progress".Trans());
        if (hasObsessionGain)
            lines.Add("Persona resonance increased.".Trans());
        if (hasTrophyGain && meta != null)
            lines.Add(meta.LastBattleTrophySummary.Trans());
        if (hasChapterReward)
            lines.Add("Chapter".Trans() + " " +
                      $"{Mathf.Max(1, wp.LastChapterFrom)} -> {Mathf.Max(1, wp.LastChapterTo)}");
        if (hasTerminalClear)
            lines.Add($"Campaign cleared at Chapter {Mathf.Max(1, wp.ChapterTerminalAt)}");
        if (wp.LastBattleWasDestiny && !string.IsNullOrWhiteSpace(wp.LastBattleDestinyTag))
            lines.Add($"Destiny resolved: {wp.LastBattleDestinyTag}");
        return string.Join("\n", lines);
    }

    private IEnumerator HideBankruptcyPopupLater()
    {
        yield return new WaitForSeconds(Mathf.Max(0.8f, bankruptPopupDuration));
        _bankruptPopupRoutine = null;
        StopPopupRevealTween(ref _bankruptPopupRevealTween);
        if (bankruptPopupRoot != null)
            bankruptPopupRoot.SetActive(false);
    }

    private void StopBankruptcyPopupRoutine()
    {
        if (_bankruptPopupRoutine == null) return;
        StopCoroutine(_bankruptPopupRoutine);
        _bankruptPopupRoutine = null;
        StopPopupRevealTween(ref _bankruptPopupRevealTween);
    }

    private IEnumerator HideChapterRewardPopupLater()
    {
        yield return new WaitForSeconds(Mathf.Max(1f, chapterRewardPopupDuration));
        _chapterRewardPopupRoutine = null;
        StopPopupRevealTween(ref _chapterRewardPopupRevealTween);
        if (chapterRewardPopupRoot != null)
            chapterRewardPopupRoot.SetActive(false);
    }

    private void StopChapterRewardPopupRoutine()
    {
        if (_chapterRewardPopupRoutine == null) return;
        StopCoroutine(_chapterRewardPopupRoutine);
        _chapterRewardPopupRoutine = null;
        StopPopupRevealTween(ref _chapterRewardPopupRevealTween);
    }

    private void PlayPopupReveal(TMP_Text popupText, bool rewardStyle)
    {
        if (popupText == null) return;
        popupText.raycastTarget = false;
        var full = popupText.text.Trans() ?? string.Empty;
        if (string.IsNullOrEmpty(full)) return;

        if (rewardStyle)
            StopPopupRevealTween(ref _chapterRewardPopupRevealTween);
        else
            StopPopupRevealTween(ref _bankruptPopupRevealTween);

        if (!enablePopupRevealTween || !FxSwitch.AllowTextFx())
        {
            popupText.text = full;
            UITextTweenFx.Pulse(popupText, 0.18f, 0.2f);
            UITextTweenFx.Flash(popupText, rewardStyle ? rewardPopupFlashColor : bankruptcyPopupFlashColor, 0.2f);
            return;
        }

        popupText.text = string.Empty;
        var duration = Mathf.Max(0.08f, popupRevealDuration);
        var revealTween = DOVirtual.Int(0, full.Length, duration, value =>
        {
            if (popupText == null) return;
            var count = Mathf.Clamp(value, 0, full.Length);
            popupText.text = full.Substring(0, count);
        }).SetEase(Ease.Linear).OnComplete(() =>
        {
            if (popupText != null)
                popupText.text = full;
        });

        if (rewardStyle)
            _chapterRewardPopupRevealTween = revealTween;
        else
            _bankruptPopupRevealTween = revealTween;

        UITextTweenFx.Pulse(popupText, 0.2f, 0.2f);
        UITextTweenFx.Flash(popupText, rewardStyle ? rewardPopupFlashColor : bankruptcyPopupFlashColor, 0.2f);
    }

    private void StopPopupRevealTweens()
    {
        StopPopupRevealTween(ref _bankruptPopupRevealTween);
        StopPopupRevealTween(ref _chapterRewardPopupRevealTween);
    }

    private static void StopPopupRevealTween(ref Tween tween)
    {
        if (tween == null) return;
        tween.Kill();
        tween = null;
    }

    private void TryPlayPopupVfx(Transform anchor, bool rewardStyle)
    {
        if (anchor == null) return;
        var dataSet = ResolveFxDataSet();
        if (dataSet == null) return;

        var prefab = rewardStyle
                         ? dataSet.FxWorldRewardPopup     ?? dataSet.FxRoundVictory ?? dataSet.FxStreetStamp
                         : dataSet.FxWorldBankruptcyPopup ?? dataSet.FxRoundDefeat  ?? dataSet.FxTurnTimeoutWarning;
        if (prefab == null) return;
        EffectPool.PlayAttached(prefab, anchor, Vector3.zero, Quaternion.identity);
    }

    private void EnsureSummaryTextIfNeeded()
    {
        if (worldSummaryText != null || chapterText != null || chipsText != null || bossPointText != null ||
            bossStateText    != null ||
            lowSecurityText  != null)
            return;

        if (_loggedMissingWorldSummaryText) return;
        _loggedMissingWorldSummaryText = true;
        Debug.LogError("[WorldUI] Missing world HUD text bindings. Runtime UI creation is disabled.");
    }

    private void EnsureBankruptcyPopup()
    {
        if (bankruptPopupRoot == null)
            bankruptPopupRoot = FindGameObjectByName(transform, "BankruptcyResultPopup");
        if (bankruptPopupRoot == null)
            bankruptPopupRoot = FindGameObjectByName(transform, "BankruptcyResultPopup_Auto");
        if (bankruptPopupText == null && bankruptPopupRoot != null)
            bankruptPopupText = bankruptPopupRoot.GetComponentInChildren<TMP_Text>(true);

        if (bankruptPopupRoot != null && bankruptPopupText != null)
        {
            _loggedMissingBankruptPopupBindings = false;
            return;
        }

        if (_loggedMissingBankruptPopupBindings) return;
        _loggedMissingBankruptPopupBindings = true;
        Debug.LogError("[WorldUI] Missing Bankruptcy popup bindings. Runtime UI creation is disabled.");
    }

    private void EnsureChapterRewardPopup()
    {
        if (chapterRewardPopupRoot == null)
            chapterRewardPopupRoot = FindGameObjectByName(transform, "ChapterRewardPopup");
        if (chapterRewardPopupRoot == null)
            chapterRewardPopupRoot = FindGameObjectByName(transform, "ChapterRewardPopup_Auto");
        if (chapterRewardPopupText == null && chapterRewardPopupRoot != null)
            chapterRewardPopupText = chapterRewardPopupRoot.GetComponentInChildren<TMP_Text>(true);

        if (chapterRewardPopupRoot != null && chapterRewardPopupText != null)
        {
            _loggedMissingChapterRewardPopupBindings = false;
            return;
        }

        if (_loggedMissingChapterRewardPopupBindings) return;
        _loggedMissingChapterRewardPopupBindings = true;
        Debug.LogError("[WorldUI] Missing ChapterReward popup bindings. Runtime UI creation is disabled.");
    }

    private bool ShouldShowPreBattleLoadoutPanel()
    {
        return IsCharacterSelectScene();
    }

    private void EnsurePreBattleLoadoutPanel()
    {
        if (!ShouldShowPreBattleLoadoutPanel()) return;
        AutoResolveLoadoutBindings();
        if (preBattleLoadoutPanelRoot != null)
            preBattleLoadoutPanelRoot.gameObject.SetActive(true);

        var hasBindings = preBattleLoadoutPanelRoot != null &&
                          loadoutTitleText          != null &&
                          loadoutCharacterText      != null &&
                          loadoutDiceText           != null &&
                          loadoutMagicText          != null &&
                          loadoutHintText           != null &&
                          loadoutPrevDiceBtn        != null &&
                          loadoutNextDiceBtn        != null &&
                          loadoutPrevMagicBtn       != null &&
                          loadoutNextMagicBtn       != null &&
                          loadoutStartWorldBtn      != null &&
                          loadoutBackStartBtn       != null;
        if (hasBindings)
        {
            _loggedMissingLoadoutBindings = false;
            return;
        }

        if (_loggedMissingLoadoutBindings) return;
        _loggedMissingLoadoutBindings = true;
        Debug.LogError("[Loadout] Missing panel bindings. Runtime UI creation/layout is disabled.");
    }

    private void AutoResolveLoadoutBindings()
    {
        if (preBattleLoadoutPanelRoot == null)
        {
            preBattleLoadoutPanelRoot =   FindByName<RectTransform>(transform, "PreBattleLoadoutPanel");
            preBattleLoadoutPanelRoot ??= FindByName<RectTransform>(transform, "PreBattleLoadoutPanel_Auto");
        }

        if (preBattleLoadoutPanelRoot == null) return;

        loadoutTitleText     ??= FindByName<TMP_Text>(preBattleLoadoutPanelRoot, "LoadoutTitleText");
        loadoutCharacterText ??= FindByName<TMP_Text>(preBattleLoadoutPanelRoot, "LoadoutCharacterText");
        loadoutDiceText      ??= FindByName<TMP_Text>(preBattleLoadoutPanelRoot, "LoadoutDiceText");
        loadoutMagicText     ??= FindByName<TMP_Text>(preBattleLoadoutPanelRoot, "LoadoutMagicText");
        loadoutHintText      ??= FindByName<TMP_Text>(preBattleLoadoutPanelRoot, "LoadoutHintText");

        loadoutPrevDiceBtn   ??= FindByName<TitleBtn>(preBattleLoadoutPanelRoot, "LoadoutPrevDiceBtn");
        loadoutNextDiceBtn   ??= FindByName<TitleBtn>(preBattleLoadoutPanelRoot, "LoadoutNextDiceBtn");
        loadoutPrevMagicBtn  ??= FindByName<TitleBtn>(preBattleLoadoutPanelRoot, "LoadoutPrevMagicBtn");
        loadoutNextMagicBtn  ??= FindByName<TitleBtn>(preBattleLoadoutPanelRoot, "LoadoutNextMagicBtn");
        loadoutStartWorldBtn ??= FindByName<TitleBtn>(preBattleLoadoutPanelRoot, "LoadoutStartWorldBtn");
        loadoutBackStartBtn  ??= FindByName<TitleBtn>(preBattleLoadoutPanelRoot, "LoadoutBackStartBtn");

        NormalizeTitleBtn(loadoutPrevDiceBtn);
        NormalizeTitleBtn(loadoutNextDiceBtn);
        NormalizeTitleBtn(loadoutPrevMagicBtn);
        NormalizeTitleBtn(loadoutNextMagicBtn);
        NormalizeTitleBtn(loadoutStartWorldBtn);
        NormalizeTitleBtn(loadoutBackStartBtn);
    }

    private static T FindByName<T>(Transform root, string objectName) where T : Component
    {
        if (root == null || string.IsNullOrWhiteSpace(objectName)) return null;
        var all = root.GetComponentsInChildren<Transform>(true);
        for (var i = 0; i < all.Length; i++)
        {
            var tr = all[i];
            if (tr == null) continue;
            if (!string.Equals(tr.name, objectName, StringComparison.Ordinal)) continue;
            return tr.GetComponent<T>();
        }

        return null;
    }

    private static GameObject FindGameObjectByName(Transform root, string objectName)
    {
        if (root == null || string.IsNullOrWhiteSpace(objectName)) return null;
        var all = root.GetComponentsInChildren<Transform>(true);
        for (var i = 0; i < all.Length; i++)
        {
            var tr = all[i];
            if (tr == null) continue;
            if (!string.Equals(tr.name, objectName, StringComparison.Ordinal)) continue;
            return tr.gameObject;
        }

        return null;
    }

    private static void NormalizeTitleBtn(TitleBtn btn)
    {
        if (btn == null) return;
        btn.self ??= btn.GetComponent<Button>();
        btn.Text ??= btn.GetComponentInChildren<TMP_Text>(true);
    }

    private void RefreshPreBattleLoadoutUi()
    {
        if (!ShouldShowPreBattleLoadoutPanel())
        {
            HidePreBattleLoadoutPanel();
            return;
        }

        EnsurePreBattleLoadoutPanel();

        var ds      = DataStream.I;
        var setting = ds?.GameSetting;
        if (ds == null || setting == null)
        {
            if (loadoutCharacterText != null) loadoutCharacterText.text = "Character: -";
            if (loadoutDiceText      != null) loadoutDiceText.text      = "Dice Focus: -";
            if (loadoutMagicText     != null) loadoutMagicText.text     = "Magic Focus: -";
            if (loadoutHintText      != null) loadoutHintText.text      = "Data stream missing.";
            SetTitleButtonState(loadoutPrevDiceBtn,   false, "< Dice");
            SetTitleButtonState(loadoutNextDiceBtn,   false, "Dice >");
            SetTitleButtonState(loadoutPrevMagicBtn,  false, "< Magic");
            SetTitleButtonState(loadoutNextMagicBtn,  false, "Magic >");
            SetTitleButtonState(loadoutStartWorldBtn, false, "Enter World");
            SetTitleButtonState(loadoutBackStartBtn,  true,  "Back");
            return;
        }

        BuildLoadoutOptions(ds);
        var changed = EnsureLoadoutPreferenceValid(setting);

        var selectedCharacterName = ds.PlayerAtt?.CharacterName;
        var selectedCharacterCid  = ds.PlayerSaveData?.CID;
        var hasCharacter = !string.IsNullOrWhiteSpace(selectedCharacterCid) &&
                           !string.IsNullOrWhiteSpace(selectedCharacterName);
        if (loadoutCharacterText != null)
            loadoutCharacterText.text = hasCharacter
                                            ? $"Character: {selectedCharacterName} ({selectedCharacterCid})"
                                            : "Character: not selected";

        var diceLabel = "none";
        if (_loadoutDiceOptions.Count > 0)
            diceLabel = setting.LoadoutPreferredDiceType;
        var dicePreview = BuildDicePreview(_loadoutDiceOptions, 6);
        if (loadoutDiceText != null)
            loadoutDiceText.text = $"Dice Focus: {diceLabel} | Owned: {dicePreview}";

        var magicLabel = "none";
        if (_loadoutMagicOptions.Count > 0)
            magicLabel = ResolveMagicDisplayName(setting.LoadoutPreferredMagicSkillId);
        if (loadoutMagicText != null)
            loadoutMagicText.text = $"Magic Focus: {magicLabel} | Pool: {_loadoutMagicOptions.Count}";

        if (loadoutHintText != null)
            loadoutHintText.text = hasCharacter
                                       ? "Character selected. Adjust loadout and click Enter World."
                                       : "Click a character on the left first, then Enter World.";

        SetTitleButtonState(loadoutPrevDiceBtn,   _loadoutDiceOptions.Count  > 1, "< Dice");
        SetTitleButtonState(loadoutNextDiceBtn,   _loadoutDiceOptions.Count  > 1, "Dice >");
        SetTitleButtonState(loadoutPrevMagicBtn,  _loadoutMagicOptions.Count > 1, "< Magic");
        SetTitleButtonState(loadoutNextMagicBtn,  _loadoutMagicOptions.Count > 1, "Magic >");
        SetTitleButtonState(loadoutStartWorldBtn, hasCharacter,                   "Enter World");
        SetTitleButtonState(loadoutBackStartBtn,  true,                           "Back");

        if (changed)
            SaveSystemSever.I?.MarkDirty();
    }

    private static string BuildDicePreview(List<DiceType> diceOptions, int maxCount)
    {
        if (diceOptions == null || diceOptions.Count == 0) return "none";
        var count = Mathf.Clamp(maxCount, 1, 12);
        var sb    = new StringBuilder();
        for (var i = 0; i < diceOptions.Count && i < count; i++)
        {
            if (i > 0)
                sb.Append(", ");
            sb.Append(diceOptions[i]);
        }

        if (diceOptions.Count > count)
            sb.Append($" +{diceOptions.Count - count}");
        return sb.ToString();
    }

    private string ResolveMagicDisplayName(string skillId)
    {
        if (string.IsNullOrWhiteSpace(skillId)) return "none";

        for (var i = 0; i < _loadoutMagicOptions.Count; i++)
        {
            var data = _loadoutMagicOptions[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
            if (!string.Equals(data.f_ID, skillId, StringComparison.Ordinal)) continue;
            return string.IsNullOrWhiteSpace(data.f_SkillName) ? data.f_ID : data.f_SkillName;
        }

        return skillId;
    }

    private void BuildLoadoutOptions(DataStream ds)
    {
        _loadoutDiceOptions.Clear();
        _loadoutMagicOptions.Clear();
        if (ds == null) return;

        for (var i = 0; i < DiceAllOrder.Length; i++)
        {
            var dice = DiceAllOrder[i];
            if (ds.IsDiceUnlocked(dice))
                _loadoutDiceOptions.Add(dice);
        }

        if (_loadoutDiceOptions.Count == 0)
            _loadoutDiceOptions.Add(DiceType.D4);

        var pool = ds.GetUnlockedMagicSkillPool();
        if (pool == null || pool.Count == 0) return;

        var seen = new HashSet<string>();
        for (var i = 0; i < pool.Count; i++)
        {
            var data = pool[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
            if (!seen.Add(data.f_ID)) continue;
            _loadoutMagicOptions.Add(data);
        }
    }

    private bool EnsureLoadoutPreferenceValid(SaveSystemClass.GameSettingSaveData setting)
    {
        if (setting == null) return false;
        var changed = false;

        if (_loadoutDiceOptions.Count > 0)
        {
            var hasDice = false;
            for (var i = 0; i < _loadoutDiceOptions.Count; i++)
            {
                if (!string.Equals(_loadoutDiceOptions[i].ToString(), setting.LoadoutPreferredDiceType,
                                   StringComparison.Ordinal))
                    continue;
                hasDice = true;
                break;
            }

            if (!hasDice)
            {
                setting.LoadoutPreferredDiceType = _loadoutDiceOptions[0].ToString();
                changed                          = true;
            }
        }
        else if (!string.IsNullOrWhiteSpace(setting.LoadoutPreferredDiceType))
        {
            setting.LoadoutPreferredDiceType = string.Empty;
            changed                          = true;
        }

        if (_loadoutMagicOptions.Count > 0)
        {
            var hasMagic = false;
            for (var i = 0; i < _loadoutMagicOptions.Count; i++)
            {
                var data = _loadoutMagicOptions[i];
                if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
                if (!string.Equals(data.f_ID, setting.LoadoutPreferredMagicSkillId, StringComparison.Ordinal))
                    continue;
                hasMagic = true;
                break;
            }

            if (!hasMagic)
            {
                setting.LoadoutPreferredMagicSkillId = _loadoutMagicOptions[0].f_ID;
                changed                              = true;
            }
        }
        else if (!string.IsNullOrWhiteSpace(setting.LoadoutPreferredMagicSkillId))
        {
            setting.LoadoutPreferredMagicSkillId = string.Empty;
            changed                              = true;
        }

        return changed;
    }

    private void BindLoadoutButtons()
    {
        if (_loadoutButtonsBound) return;
        _loadoutButtonsBound = true;
        BindButton(loadoutPrevDiceBtn,   OnLoadoutPrevDiceClicked);
        BindButton(loadoutNextDiceBtn,   OnLoadoutNextDiceClicked);
        BindButton(loadoutPrevMagicBtn,  OnLoadoutPrevMagicClicked);
        BindButton(loadoutNextMagicBtn,  OnLoadoutNextMagicClicked);
        BindButton(loadoutStartWorldBtn, OnLoadoutStartWorldClicked);
        BindButton(loadoutBackStartBtn,  OnBackToStartClicked);
    }

    private void UnbindLoadoutButtons()
    {
        if (!_loadoutButtonsBound) return;
        _loadoutButtonsBound = false;
        UnbindButton(loadoutPrevDiceBtn,   OnLoadoutPrevDiceClicked);
        UnbindButton(loadoutNextDiceBtn,   OnLoadoutNextDiceClicked);
        UnbindButton(loadoutPrevMagicBtn,  OnLoadoutPrevMagicClicked);
        UnbindButton(loadoutNextMagicBtn,  OnLoadoutNextMagicClicked);
        UnbindButton(loadoutStartWorldBtn, OnLoadoutStartWorldClicked);
        UnbindButton(loadoutBackStartBtn,  OnBackToStartClicked);
    }

    private void OnLoadoutPrevDiceClicked()
    {
        ShiftLoadoutDice(-1);
    }

    private void OnLoadoutNextDiceClicked()
    {
        ShiftLoadoutDice(1);
    }

    private void ShiftLoadoutDice(int delta)
    {
        var ds      = DataStream.I;
        var setting = ds?.GameSetting;
        if (setting                   == null) return;
        if (_loadoutDiceOptions.Count <= 1) return;

        var index = 0;
        for (var i = 0; i < _loadoutDiceOptions.Count; i++)
        {
            if (!string.Equals(_loadoutDiceOptions[i].ToString(), setting.LoadoutPreferredDiceType,
                               StringComparison.Ordinal))
                continue;
            index = i;
            break;
        }

        index                            = (index + delta + _loadoutDiceOptions.Count) % _loadoutDiceOptions.Count;
        setting.LoadoutPreferredDiceType = _loadoutDiceOptions[index].ToString();
        SaveSystemSever.I?.MarkDirty();
        RefreshPreBattleLoadoutUi();
    }

    private void OnLoadoutPrevMagicClicked()
    {
        ShiftLoadoutMagic(-1);
    }

    private void OnLoadoutNextMagicClicked()
    {
        ShiftLoadoutMagic(1);
    }

    private void ShiftLoadoutMagic(int delta)
    {
        var ds      = DataStream.I;
        var setting = ds?.GameSetting;
        if (setting                    == null) return;
        if (_loadoutMagicOptions.Count <= 1) return;

        var index = 0;
        for (var i = 0; i < _loadoutMagicOptions.Count; i++)
        {
            var data = _loadoutMagicOptions[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
            if (!string.Equals(data.f_ID, setting.LoadoutPreferredMagicSkillId, StringComparison.Ordinal))
                continue;
            index = i;
            break;
        }

        index = (index + delta + _loadoutMagicOptions.Count) % _loadoutMagicOptions.Count;
        var selected = _loadoutMagicOptions[index];
        setting.LoadoutPreferredMagicSkillId = selected != null ? selected.f_ID : string.Empty;
        SaveSystemSever.I?.MarkDirty();
        RefreshPreBattleLoadoutUi();
    }

    private void OnLoadoutStartWorldClicked()
    {
        var ds     = DataStream.I;
        var player = ds?.PlayerAtt;
        if (player == null)
        {
            if (loadoutHintText != null)
                loadoutHintText.text = "Please select a character before entering world.";
            return;
        }

        Init(player);
        SaveSystemSever.I?.Save(true);

        var flow = _flow ?? GlobalUIManager?.SceneFlow;
        if (flow == null)
        {
            Debug.LogError("[Loadout] SceneFlow is null, cannot enter world.");
            return;
        }

        flow.LoadScene(AppScene.World);
    }

    private void OnBackToStartClicked()
    {
        var flow = _flow ?? GlobalUIManager?.SceneFlow;
        if (flow == null)
        {
            Debug.LogError("[WorldUI] SceneFlow is null, cannot return to start.");
            return;
        }

        flow.LoadScene(AppScene.Start);
    }

    internal bool IsMetaUnlockSceneForMetaPanel()
    {
        return IsMetaUnlockScene();
    }

    internal SceneFlowController ResolveSceneFlowForMetaPanel()
    {
        return _flow ?? GlobalUIManager?.SceneFlow;
    }

    internal GameOperation ResolveGameOperationForMetaPanel()
    {
        var op = GlobalUIManager?.gameOperation;
        if (op != null) return op;

        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.gameOperation != null)
            return manager.gameOperation;
        return null;
    }

    internal void HandleMetaBackFromPanel()
    {
        var flow = ResolveSceneFlowForMetaPanel();
        HideMetaUnlockPanel();
        UnbindMetaButtons();

        if (flow == null)
        {
            Debug.LogError("[MetaUnlock] SceneFlow is null, fallback to Start.");
            GlobalUIManager?.ShowOnly(AppScene.Start);
            return;
        }

        var target = ResolveMetaBackScene(flow);
        if (target == flow.CurrentScene)
            target = AppScene.Start;

        flow.LoadScene(target);
    }

    private static AppScene ResolveMetaBackScene(SceneFlowController sceneFlow)
    {
        if (sceneFlow == null) return AppScene.Start;

        var previous = sceneFlow.PreviousScene;
        return previous switch
        {
            AppScene.World           => AppScene.World,
            AppScene.Start           => AppScene.Start,
            AppScene.CharacterSelect => AppScene.CharacterSelect,
            AppScene.Title           => AppScene.Title,
            _                        => AppScene.Start
        };
    }

    private void AutoResolveMetaUnlockPanelBindings()
    {
        if (metaUnlockPanelBindings == null)
        {
            metaUnlockPanelBindings =   FindByName<MetaUnlockPanel>(transform, "MetaUnlockPanel");
            metaUnlockPanelBindings ??= FindByName<MetaUnlockPanel>(transform, "MetaUnlockPanel_Auto");
        }

        if (metaUnlockPanelBindings != null)
            metaUnlockPanelBindings.BindOwner(this);
    }

    private bool ShouldShowMetaUnlockPanel()
    {
        return IsMetaUnlockScene();
    }

    private void EnsureMetaUnlockPanel()
    {
        AutoResolveMetaUnlockPanelBindings();
        metaUnlockPanelBindings?.EnsureMetaUnlockPanel();
    }

    private void BindMetaButtons()
    {
        AutoResolveMetaUnlockPanelBindings();
        metaUnlockPanelBindings?.BindMetaButtons();
    }

    private void UnbindMetaButtons()
    {
        metaUnlockPanelBindings?.UnbindMetaButtons();
    }

    private void RefreshMetaUnlockUi()
    {
        AutoResolveMetaUnlockPanelBindings();
        metaUnlockPanelBindings?.RefreshMetaUnlockUi();
    }

    private void HideMetaUnlockPanel()
    {
        metaUnlockPanelBindings?.HideMetaUnlockPanel();
    }

    private void AutoResolveWorldHudBindings()
    {
        worldBackStartBtn ??= FindByName<TitleBtn>(transform, "WorldBackStartBtn");
        NormalizeTitleBtn(worldBackStartBtn);
    }

    private void BindWorldBackButton()
    {
        if (_worldBackButtonBound) return;
        _worldBackButtonBound = true;
        BindButton(worldBackStartBtn, OnBackToStartClicked);
    }

    private void UnbindWorldBackButton()
    {
        if (!_worldBackButtonBound) return;
        _worldBackButtonBound = false;
        UnbindButton(worldBackStartBtn, OnBackToStartClicked);
    }

    private void UpdateWorldBackButtonState(bool show)
    {
        if (worldBackStartBtn?.gameObject != null)
            worldBackStartBtn.gameObject.SetActive(show);
        if (show)
            SetTitleButtonState(worldBackStartBtn, true, "Back");
    }

    private GameOperation ResolveGameOperation()
    {
        return ResolveGameOperationForMetaPanel();
    }

    private AllGameUseDataSet ResolveFxDataSet()
    {
        if (GlobalUIManager != null && GlobalUIManager.allGameUseDataSet != null)
            return GlobalUIManager.allGameUseDataSet;
        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.allGameUseDataSet != null)
            return manager.allGameUseDataSet;
        return null;
    }

    private static void SetTitleButtonState(TitleBtn btn, bool interactable, string label)
    {
        if (btn      == null) return;
        if (btn.Text != null) btn.Text.text = label;
        if (btn.self == null) btn.self      = btn.GetComponent<Button>();
        if (btn.self == null) return;
        btn.self.enabled      = true;
        btn.self.interactable = interactable;
    }

    private static void BindButton(TitleBtn btn, UnityAction action)
    {
        if (btn?.self == null) return;
        btn.self.onClick.RemoveListener(action);
        btn.self.onClick.AddListener(action);
    }

    private static void UnbindButton(TitleBtn btn, UnityAction action)
    {
        if (btn?.self == null) return;
        btn.self.onClick.RemoveListener(action);
    }

    private void HidePreBattleLoadoutPanel()
    {
        if (preBattleLoadoutPanelRoot != null)
            preBattleLoadoutPanelRoot.gameObject.SetActive(false);
    }
}
