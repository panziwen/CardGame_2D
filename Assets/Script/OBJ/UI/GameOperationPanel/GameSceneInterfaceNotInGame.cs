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
    private enum MetaUnlockCategory
    {
        Characters,
        Dice,
        Magic
    }

    private const           int        MetaPreviewMaxNames = 3;
    private static readonly DiceType[] DiceUnlockOrder     = { DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };

    private static readonly DiceType[] DiceAllOrder =
        { DiceType.D4, DiceType.D6, DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };

    public CharacterIcon PlayerIcon;
    public Image         ProgressBar;

    [Header("World HUD")] [SerializeField] private TMP_Text chapterText;

    [SerializeField] private TMP_Text chipsText;
    [SerializeField] private TMP_Text bossPointText;
    [SerializeField] private TMP_Text bossStateText;
    [SerializeField] private TMP_Text lowSecurityText;
    [SerializeField] private TMP_Text worldSummaryText;
    [SerializeField] private TitleBtn worldBackStartBtn;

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

    [Header("Meta Progress / Unlock")] [SerializeField]
    private RectTransform metaUnlockPanelRoot;

    [SerializeField] private TMP_Text metaCurrencyText;
    [SerializeField] private TMP_Text metaUnlockStatsText;
    [SerializeField] private TMP_Text nextUnlockHintText;
    [SerializeField] private TMP_Text metaRewardText;
    [SerializeField] private TMP_Text metaSummaryText;
    [SerializeField] private TitleBtn unlockPlayerBtn;
    [SerializeField] private TitleBtn unlockMagicBtn;
    [SerializeField] private TitleBtn unlockDiceBtn;
    [SerializeField] private TitleBtn backFromMetaBtn;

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
    private bool               _hasNextDiceUnlock;
    private Tween              _hudBossPointTween;
    private Tween              _hudChipsTween;
    private bool               _hudValueInitialized;
    private int                _lastHudBossPoint      = int.MinValue;
    private int                _lastHudChips          = int.MinValue;
    private string             _lastMetaActionMessage = string.Empty;
    private bool               _loadoutButtonsBound;
    private bool               _loggedMissingBankruptPopupBindings;
    private bool               _loggedMissingChapterRewardPopupBindings;
    private bool               _loggedMissingLoadoutBindings;
    private bool               _loggedMissingMetaUnlockBindings;
    private bool               _loggedMissingWorldSummaryText;
    private bool               _metaButtonsBound;
    private MetaUnlockCategory _metaUnlockCategory = MetaUnlockCategory.Characters;
    private DiceType           _nextDiceUnlock;
    private SkillData          _nextMagicUnlock;
    private CharacterData      _nextNpcUnlock;
    private CharacterData      _nextPlayerUnlock;
    private CharacterAttribute _self;
    private bool               _worldBackButtonBound;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        Show();
        _lastMetaActionMessage = string.Empty;
        StopHudTweens();
        StopPopupRevealTweens();
        ResetHudValueCache();

        var isMetaUnlockScene      = IsMetaUnlockScene();
        var isCharacterSelectScene = IsCharacterSelectScene();
        var isWorldScene           = !isMetaUnlockScene && !isCharacterSelectScene;
        if (isMetaUnlockScene)
            _metaUnlockCategory = MetaUnlockCategory.Characters;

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
        if (!hasObsessionGain && !hasTrophyGain && !hasChapterReward)
        {
            StopPopupRevealTween(ref _chapterRewardPopupRevealTween);
            if (chapterRewardPopupRoot != null) chapterRewardPopupRoot.SetActive(false);
            return;
        }

        EnsureChapterRewardPopup();
        if (chapterRewardPopupRoot == null || chapterRewardPopupText == null) return;

        chapterRewardPopupText.text =
            BuildChapterRewardMessage(wp, meta, hasObsessionGain, hasTrophyGain, hasChapterReward);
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

        SaveSystemSever.I?.MarkDirty();
    }

    private static string BuildChapterRewardMessage(SaveSystemClass.WorldProgressSaveData wp,
                                                    SaveSystemClass.MetaProgressSaveData meta, bool hasObsessionGain,
                                                    bool hasTrophyGain, bool hasChapterReward)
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

    private void RefreshMetaUnlockUi()
    {
        if (!ShouldShowMetaUnlockPanel())
        {
            HideMetaUnlockPanel();
            return;
        }

        EnsureMetaUnlockPanel();
        var ds   = DataStream.I;
        var meta = ds?.MetaProgress;
        var op   = ResolveGameOperation();
        if (ds == null || meta == null)
        {
            ApplyMetaTexts("Fate - | Trophy -", "Unlock -", "No unlock data.", "No unlock data.");
            SetTitleButtonState(unlockPlayerBtn, false, "Characters");
            SetTitleButtonState(unlockDiceBtn,   false, "Dice");
            SetTitleButtonState(unlockMagicBtn,  false, "Magic");
            SetTitleButtonState(backFromMetaBtn, true,  "Back");
            return;
        }

        ResolveNextUnlockTargets(meta);
        var trophyCount = Mathf.Max(0, meta.Trophies?.Count ?? 0);
        var fate        = Mathf.Max(0, meta.FatePointBalance);
        var currency    = $"Fate {fate} | Trophy {trophyCount}";
        var ownedLine = BuildOwnedStatusLine(meta);
        var stats =
            $"Unlock {Mathf.Max(0, meta.TotalUnlockCount)} (Auto {Mathf.Max(0, meta.AutoUnlockCount)}) | W/L/D {Mathf.Max(0, meta.TotalTableWin)}/{Mathf.Max(0, meta.TotalTableLose)}/{Mathf.Max(0, meta.TotalTableDraw)}\n" +
            $"Fate Earn/Spend {Mathf.Max(0, meta.FatePointLifetimeEarned)}/{Mathf.Max(0, meta.FatePointLifetimeSpent)}\n{BuildUnlockModeLine(op)}";
        var next   = BuildMetaUnlockListText(ds, meta, _metaUnlockCategory);
        var detail = BuildMetaCategoryDetailText(ds, meta, _metaUnlockCategory);
        var reward = BuildRewardSummary(ds.WorldProgress, meta);
        if (!string.IsNullOrWhiteSpace(ownedLine))
            detail = $"{ownedLine}\n{detail}";
        if (!string.IsNullOrWhiteSpace(_lastMetaActionMessage))
            detail = $"{_lastMetaActionMessage}\n{detail}";
        var rewardAndDetail = string.IsNullOrWhiteSpace(reward) ? detail : $"{detail}\n\n{reward}";
        ApplyMetaTexts(currency, stats, next, rewardAndDetail);

        var unlockedCharacters = new HashSet<string>(meta.UnlockedCharacterCids ?? new List<string>());
        var unlockedMagic      = new HashSet<string>(meta.UnlockedMagicSkillIds ?? new List<string>());
        var unlockedDice       = new HashSet<string>(meta.UnlockedDiceTypes ?? new List<string>());

        var charTotal = CountUnlockableCharacters(DBTool.AllPlayerData) + CountUnlockableCharacters(DBTool.AllNpcData);
        var charOwned = CountOwnedCharacters(DBTool.AllPlayerData, unlockedCharacters) +
                        CountOwnedCharacters(DBTool.AllNpcData,    unlockedCharacters);
        var diceTotal = DiceAllOrder.Length;
        var diceOwned = CountOwnedDice(DiceAllOrder, unlockedDice);
        var magicTotal = CountUnlockableMagic(DBTool.AllMagicSkillSkillData);
        var magicOwned = CountOwnedMagic(DBTool.AllMagicSkillSkillData, unlockedMagic);

        SetTitleButtonState(unlockPlayerBtn, true,
                            BuildMetaTabLabel("Characters", _metaUnlockCategory == MetaUnlockCategory.Characters,
                                              charOwned, charTotal));
        SetTitleButtonState(unlockDiceBtn, true,
                            BuildMetaTabLabel("Dice", _metaUnlockCategory == MetaUnlockCategory.Dice, diceOwned,
                                              diceTotal));
        SetTitleButtonState(unlockMagicBtn, true,
                            BuildMetaTabLabel("Magic", _metaUnlockCategory == MetaUnlockCategory.Magic, magicOwned,
                                              magicTotal));
        SetTitleButtonState(backFromMetaBtn, true, "Back");
    }

    private static string BuildMetaTabLabel(string label, bool selected, int owned, int total)
    {
        var prefix = selected ? "[*] " : "[ ] ";
        return $"{prefix}{label} {Mathf.Max(0, owned)}/{Mathf.Max(0, total)}";
    }

    private string BuildMetaUnlockListText(DataStream ds, SaveSystemClass.MetaProgressSaveData meta, MetaUnlockCategory category)
    {
        if (ds == null || meta == null) return "No unlock data.";

        return category switch
        {
            MetaUnlockCategory.Dice       => BuildDiceUnlockListText(ds, meta),
            MetaUnlockCategory.Magic      => BuildMagicUnlockListText(ds, meta),
            MetaUnlockCategory.Characters => BuildCharacterUnlockListText(ds, meta),
            _                             => "No unlock data."
        };
    }

    private static string BuildCharacterUnlockListText(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        var unlocked = new HashSet<string>(meta.UnlockedCharacterCids ?? new List<string>());
        var entries  = new List<(string cid, string name, string tag, bool unlocked, bool can, string need)>();

        void Append(List<CharacterData> source, string tag)
        {
            if (source == null) return;
            for (var i = 0; i < source.Count; i++)
            {
                var data = source[i];
                if (data == null || string.IsNullOrWhiteSpace(data.f_CID) || data.IsBoss()) continue;
                var isUnlocked = unlocked.Contains(data.f_CID);
                var canUnlock  = false;
                var needText   = string.Empty;
                if (!isUnlocked)
                    canUnlock = ds.CanUnlockCharacter(data.f_CID, out needText);
                entries.Add((data.f_CID,
                             string.IsNullOrWhiteSpace(data.f_CharacterName) ? data.f_CID : data.f_CharacterName, tag,
                             isUnlocked, canUnlock, needText));
            }
        }

        Append(DBTool.AllPlayerData, "P");
        Append(DBTool.AllNpcData,    "N");
        entries.Sort((a, b) => string.CompareOrdinal(a.cid, b.cid));

        var sb = new StringBuilder();
        sb.AppendLine("Category: CHARACTERS");
        for (var i = 0; i < entries.Count; i++)
        {
            var e      = entries[i];
            var status = e.unlocked ? "UNLOCKED" : e.can ? "READY" : "LOCKED";
            sb.Append($"{i + 1}. [{status}] {e.name} ({e.tag})");
            if (!e.unlocked && !e.can && !string.IsNullOrWhiteSpace(e.need))
                sb.Append($" - {e.need}");
            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    private static string BuildDiceUnlockListText(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        var unlocked = new HashSet<string>(meta.UnlockedDiceTypes ?? new List<string>());
        var sb       = new StringBuilder();
        sb.AppendLine("Category: DICE");
        for (var i = 0; i < DiceAllOrder.Length; i++)
        {
            var dice       = DiceAllOrder[i];
            var key        = dice.ToString();
            var isStarter  = dice == DiceType.D4 || dice == DiceType.D6;
            var isUnlocked = isStarter || unlocked.Contains(key);
            var canUnlock  = false;
            var needText   = string.Empty;
            if (!isUnlocked)
                canUnlock = ds.CanUnlockDiceType(dice, out needText);

            var status = isUnlocked ? "UNLOCKED" : canUnlock ? "READY" : "LOCKED";
            sb.Append($"{i + 1}. [{status}] {key}");
            if (isStarter) sb.Append(" (BASE)");
            if (!isUnlocked && !canUnlock && !string.IsNullOrWhiteSpace(needText))
                sb.Append($" - {needText}");
            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    private static string BuildMagicUnlockListText(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        var all = DBTool.AllMagicSkillSkillData;
        if (all == null || all.Count == 0) return "Category: MAGIC CARDS\nNo magic data.";

        var unlocked = new HashSet<string>(meta.UnlockedMagicSkillIds ?? new List<string>());
        var entries  = new List<SkillData>();
        var seen     = new HashSet<string>();
        for (var i = 0; i < all.Count; i++)
        {
            var data = all[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
            if (!seen.Add(data.f_ID)) continue;
            entries.Add(data);
        }

        entries.Sort((a, b) => string.CompareOrdinal(a.f_ID, b.f_ID));
        var sb = new StringBuilder();
        sb.AppendLine("Category: MAGIC CARDS");
        for (var i = 0; i < entries.Count; i++)
        {
            var data       = entries[i];
            var isUnlocked = unlocked.Contains(data.f_ID);
            var canUnlock  = false;
            var needText   = string.Empty;
            if (!isUnlocked)
                canUnlock = ds.CanUnlockMagicSkill(data.f_ID, out needText);

            var status = isUnlocked ? "UNLOCKED" : canUnlock ? "READY" : "LOCKED";
            var name   = string.IsNullOrWhiteSpace(data.f_SkillName) ? data.f_ID : data.f_SkillName;
            sb.Append($"{i + 1}. [{status}] {name}");
            if (!isUnlocked && !canUnlock && !string.IsNullOrWhiteSpace(needText))
                sb.Append($" - {needText}");
            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    private string BuildMetaCategoryDetailText(DataStream ds, SaveSystemClass.MetaProgressSaveData meta,
                                               MetaUnlockCategory category)
    {
        if (ds == null || meta == null) return "No unlock data.";

        return category switch
        {
            MetaUnlockCategory.Characters => BuildCharacterDetailText(ds, meta),
            MetaUnlockCategory.Dice       => BuildDiceDetailText(ds, meta),
            MetaUnlockCategory.Magic      => BuildMagicDetailText(ds, meta),
            _                             => "No unlock data."
        };
    }

    private string BuildCharacterDetailText(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        var next = ResolveNextCharacterCandidate(meta, out var sourceTag);
        if (next == null)
            return "Selected: CHARACTERS\nComplete.\nAction: click [Characters] to stay in this category.";

        var canUnlock = ds.CanUnlockCharacter(next.f_CID, out var needText);
        var name      = string.IsNullOrWhiteSpace(next.f_CharacterName) ? next.f_CID : next.f_CharacterName;
        return
            $"Selected: CHARACTERS\nNext: {name} ({sourceTag})\nState: {(canUnlock ? "READY" : needText)}\nAction: click [Characters] again to unlock next.";
    }

    private string BuildDiceDetailText(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        if (!_hasNextDiceUnlock)
            return "Selected: DICE\nComplete.\nAction: click [Dice] to stay in this category.";

        var canUnlock = ds.CanUnlockDiceType(_nextDiceUnlock, out var needText);
        return
            $"Selected: DICE\nNext: {_nextDiceUnlock}\nState: {(canUnlock ? "READY" : needText)}\nAction: click [Dice] again to unlock next.";
    }

    private string BuildMagicDetailText(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        if (_nextMagicUnlock == null)
            return "Selected: MAGIC CARDS\nComplete.\nAction: click [Magic] to stay in this category.";

        var canUnlock = ds.CanUnlockMagicSkill(_nextMagicUnlock.f_ID, out var needText);
        var name      = string.IsNullOrWhiteSpace(_nextMagicUnlock.f_SkillName) ? _nextMagicUnlock.f_ID : _nextMagicUnlock.f_SkillName;
        return
            $"Selected: MAGIC CARDS\nNext: {name}\nState: {(canUnlock ? "READY" : needText)}\nAction: click [Magic] again to unlock next.";
    }

    private CharacterData ResolveNextCharacterCandidate(SaveSystemClass.MetaProgressSaveData meta, out string sourceTag)
    {
        sourceTag = "P";
        var nextPlayer = FindNextLockedCharacter(DBTool.AllPlayerData, meta);
        var nextNpc    = FindNextLockedCharacter(DBTool.AllNpcData,    meta);
        if (nextPlayer == null && nextNpc == null) return null;
        if (nextPlayer == null)
        {
            sourceTag = "N";
            return nextNpc;
        }

        if (nextNpc == null)
            return nextPlayer;

        if (string.CompareOrdinal(nextPlayer.f_CID, nextNpc.f_CID) <= 0)
            return nextPlayer;

        sourceTag = "N";
        return nextNpc;
    }

    private void ResolveNextUnlockTargets(SaveSystemClass.MetaProgressSaveData meta)
    {
        _nextPlayerUnlock  = FindNextLockedCharacter(DBTool.AllPlayerData, meta);
        _nextNpcUnlock     = FindNextLockedCharacter(DBTool.AllNpcData,    meta);
        _nextMagicUnlock   = FindNextLockedMagic(meta);
        _hasNextDiceUnlock = TryFindNextLockedDice(meta, out _nextDiceUnlock);
    }

    private static CharacterData FindNextLockedCharacter(List<CharacterData>                  source,
                                                         SaveSystemClass.MetaProgressSaveData meta)
    {
        if (source == null || source.Count == 0 || meta == null) return null;
        var           unlocked = new HashSet<string>(meta.UnlockedCharacterCids ?? new List<string>());
        CharacterData best     = null;
        for (var i = 0; i < source.Count; i++)
        {
            var data = source[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_CID)) continue;
            if (data.IsBoss()) continue;
            if (unlocked.Contains(data.f_CID)) continue;
            if (best == null || string.CompareOrdinal(data.f_CID, best.f_CID) < 0)
                best = data;
        }

        return best;
    }

    private static SkillData FindNextLockedMagic(SaveSystemClass.MetaProgressSaveData meta)
    {
        var allMagic = DBTool.AllMagicSkillSkillData;
        if (allMagic == null || allMagic.Count == 0 || meta == null) return null;

        var       unlocked = new HashSet<string>(meta.UnlockedMagicSkillIds ?? new List<string>());
        SkillData best     = null;
        for (var i = 0; i < allMagic.Count; i++)
        {
            var skill = allMagic[i];
            if (skill == null || string.IsNullOrWhiteSpace(skill.f_ID)) continue;
            if (unlocked.Contains(skill.f_ID)) continue;
            if (best == null || string.CompareOrdinal(skill.f_ID, best.f_ID) < 0)
                best = skill;
        }

        return best;
    }

    private static bool TryFindNextLockedDice(SaveSystemClass.MetaProgressSaveData meta, out DiceType diceType)
    {
        diceType = DiceType.D4;
        if (meta == null) return false;
        var unlocked = new HashSet<string>(meta.UnlockedDiceTypes ?? new List<string>());
        for (var i = 0; i < DiceUnlockOrder.Length; i++)
        {
            if (unlocked.Contains(DiceUnlockOrder[i].ToString())) continue;
            diceType = DiceUnlockOrder[i];
            return true;
        }

        return false;
    }

    private string BuildNextUnlockHint(SaveSystemClass.MetaProgressSaveData meta, DataStream ds, GameOperation op)
    {
        if (meta == null || ds == null) return "No unlock config.";

        var modeLine = BuildUnlockModeLine(op);
        var playerNeedText = string.Empty;
        var npcNeedText = string.Empty;
        var magicNeedText = string.Empty;
        var diceNeedText = string.Empty;
        var playerOk = _nextPlayerUnlock != null && ds.CanUnlockCharacter(_nextPlayerUnlock.f_CID, out playerNeedText);
        var npcOk = _nextNpcUnlock != null && ds.CanUnlockCharacter(_nextNpcUnlock.f_CID, out npcNeedText);
        var magicOk = _nextMagicUnlock != null && ds.CanUnlockMagicSkill(_nextMagicUnlock.f_ID, out magicNeedText);
        var diceOk = _hasNextDiceUnlock && ds.CanUnlockDiceType(_nextDiceUnlock, out diceNeedText);

        var playerLine = _nextPlayerUnlock == null
                             ? "Player: all unlocked"
                             : $"Player: {_nextPlayerUnlock.f_CharacterName} {(playerOk ? "[OK]" : $"[{playerNeedText}]")}";
        var npcLine = _nextNpcUnlock == null
                          ? "NPC: all unlocked"
                          : $"NPC: {_nextNpcUnlock.f_CharacterName} {(npcOk ? "[OK]" : $"[{npcNeedText}]")}";
        var magicName = _nextMagicUnlock == null
                            ? "all unlocked"
                            : string.IsNullOrWhiteSpace(_nextMagicUnlock.f_SkillName)
                                ? _nextMagicUnlock.f_ID
                                : _nextMagicUnlock.f_SkillName;
        var magicLine = _nextMagicUnlock == null
                            ? "Magic: all unlocked"
                            : $"Magic: {magicName} {(magicOk ? "[OK]" : $"[{magicNeedText}]")}";
        var diceLine = !_hasNextDiceUnlock
                           ? "Dice: all unlocked"
                           : $"Dice: {_nextDiceUnlock} {(diceOk ? "[OK]" : $"[{diceNeedText}]")}";
        var ownedLine         = BuildOwnedStatusLine(meta);
        var previewCharacters = BuildCharacterPreviewLine(meta);
        var previewResources  = BuildResourcePreviewLine(meta);
        var orderLine         = "Unlock order: action trigger -> condition met -> unlock";

        return
            $"{modeLine}\n{ownedLine}\n{playerLine}\n{npcLine}\n{magicLine}\n{diceLine}\n{previewCharacters}\n{previewResources}\n{orderLine}";
    }

    private static string BuildUnlockModeLine(GameOperation op)
    {
        if (op == null) return "Mode: Persona Unlock";
        return
            $"Mode: Persona Unlock | Fate {(op.EnableFatePointSystem ? "ON" : "OFF")} | MagicLock {(op.RestrictMagicByUnlock ? "ON" : "OFF")} | DiceLock {(op.RestrictDiceByUnlock ? "ON" : "OFF")} | AutoUnlock {(op.EnableAutoUnlockByCurrency ? "ON" : "OFF")}";
    }

    private static string BuildCharacterPreviewLine(SaveSystemClass.MetaProgressSaveData meta)
    {
        if (meta == null) return "Owned Preview P[-] N[-]";
        var unlockedCharacters = new HashSet<string>(meta.UnlockedCharacterCids ?? new List<string>());
        var playerOwned        = BuildCharacterOwnedPreview(DBTool.AllPlayerData, unlockedCharacters);
        var npcOwned           = BuildCharacterOwnedPreview(DBTool.AllNpcData,    unlockedCharacters);
        return $"Owned Preview P[{playerOwned}] | N[{npcOwned}]";
    }

    private static string BuildResourcePreviewLine(SaveSystemClass.MetaProgressSaveData meta)
    {
        if (meta == null) return "Owned Preview M[-] D[-]";
        var unlockedMagic = new HashSet<string>(meta.UnlockedMagicSkillIds ?? new List<string>());
        var magicOwned    = BuildMagicOwnedPreview(DBTool.AllMagicSkillSkillData, unlockedMagic);

        var unlockedDice = new HashSet<string>(meta.UnlockedDiceTypes ?? new List<string>());
        var diceOwned    = BuildDiceOwnedPreview(unlockedDice);
        return $"Owned Preview M[{magicOwned}] | D[{diceOwned}]";
    }

    private static string BuildCharacterOwnedPreview(List<CharacterData> source, HashSet<string> unlocked)
    {
        if (source == null || source.Count == 0 || unlocked == null || unlocked.Count == 0) return "none";
        var seen       = new HashSet<string>();
        var names      = new List<string>(MetaPreviewMaxNames);
        var extraCount = 0;
        for (var i = 0; i < source.Count; i++)
        {
            var data = source[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_CID)) continue;
            if (data.IsBoss()) continue;
            if (!unlocked.Contains(data.f_CID)) continue;
            if (!seen.Add(data.f_CID)) continue;

            var displayName = string.IsNullOrWhiteSpace(data.f_CharacterName) ? data.f_CID : data.f_CharacterName;
            if (names.Count < MetaPreviewMaxNames)
                names.Add(displayName);
            else
                extraCount++;
        }

        return BuildOwnedPreviewText(names, extraCount);
    }

    private static string BuildMagicOwnedPreview(List<SkillData> source, HashSet<string> unlocked)
    {
        if (source == null || source.Count == 0 || unlocked == null || unlocked.Count == 0) return "none";
        var seen       = new HashSet<string>();
        var names      = new List<string>(MetaPreviewMaxNames);
        var extraCount = 0;
        for (var i = 0; i < source.Count; i++)
        {
            var data = source[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
            if (!unlocked.Contains(data.f_ID)) continue;
            if (!seen.Add(data.f_ID)) continue;

            var displayName = string.IsNullOrWhiteSpace(data.f_SkillName) ? data.f_ID : data.f_SkillName;
            if (names.Count < MetaPreviewMaxNames)
                names.Add(displayName);
            else
                extraCount++;
        }

        return BuildOwnedPreviewText(names, extraCount);
    }

    private static string BuildDiceOwnedPreview(HashSet<string> unlocked)
    {
        if (unlocked == null || unlocked.Count == 0) return "none";
        var names      = new List<string>(MetaPreviewMaxNames);
        var extraCount = 0;
        for (var i = 0; i < DiceAllOrder.Length; i++)
        {
            var key = DiceAllOrder[i].ToString();
            if (!unlocked.Contains(key)) continue;
            if (names.Count < MetaPreviewMaxNames)
                names.Add(key);
            else
                extraCount++;
        }

        return BuildOwnedPreviewText(names, extraCount);
    }

    private static string BuildOwnedPreviewText(List<string> names, int extraCount)
    {
        if (names == null || names.Count == 0) return "none";
        var sb = new StringBuilder();
        for (var i = 0; i < names.Count; i++)
        {
            if (i > 0)
                sb.Append(", ");
            sb.Append(names[i]);
        }

        if (extraCount > 0)
            sb.Append($" +{extraCount}");
        return sb.ToString();
    }

    private static string BuildOwnedStatusLine(SaveSystemClass.MetaProgressSaveData meta)
    {
        if (meta == null) return "Owned: -";

        var unlockedCharacters = new HashSet<string>(meta.UnlockedCharacterCids ?? new List<string>());
        var playerTotal        = CountUnlockableCharacters(DBTool.AllPlayerData);
        var npcTotal           = CountUnlockableCharacters(DBTool.AllNpcData);
        var playerOwned        = CountOwnedCharacters(DBTool.AllPlayerData, unlockedCharacters);
        var npcOwned           = CountOwnedCharacters(DBTool.AllNpcData,    unlockedCharacters);

        var unlockedMagic = new HashSet<string>(meta.UnlockedMagicSkillIds ?? new List<string>());
        var magicTotal    = CountUnlockableMagic(DBTool.AllMagicSkillSkillData);
        var magicOwned    = CountOwnedMagic(DBTool.AllMagicSkillSkillData, unlockedMagic);

        var unlockedDice = new HashSet<string>(meta.UnlockedDiceTypes ?? new List<string>());
        var diceOwned    = CountOwnedDice(DiceAllOrder, unlockedDice);

        return
            $"Owned P {playerOwned}/{playerTotal} | N {npcOwned}/{npcTotal} | M {magicOwned}/{magicTotal} | D {diceOwned}/{DiceAllOrder.Length}";
    }

    private static int CountUnlockableCharacters(List<CharacterData> source)
    {
        if (source == null || source.Count == 0) return 0;
        var count = 0;
        for (var i = 0; i < source.Count; i++)
        {
            var data = source[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_CID)) continue;
            if (data.IsBoss()) continue;
            count++;
        }

        return count;
    }

    private static int CountOwnedCharacters(List<CharacterData> source, HashSet<string> unlocked)
    {
        if (source == null || source.Count == 0 || unlocked == null || unlocked.Count == 0) return 0;
        var count = 0;
        for (var i = 0; i < source.Count; i++)
        {
            var data = source[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_CID)) continue;
            if (data.IsBoss()) continue;
            if (!unlocked.Contains(data.f_CID)) continue;
            count++;
        }

        return count;
    }

    private static int CountUnlockableMagic(List<SkillData> source)
    {
        if (source == null || source.Count == 0) return 0;
        var ids = new HashSet<string>();
        for (var i = 0; i < source.Count; i++)
        {
            var data = source[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
            ids.Add(data.f_ID);
        }

        return ids.Count;
    }

    private static int CountOwnedMagic(List<SkillData> source, HashSet<string> unlocked)
    {
        if (source == null || source.Count == 0 || unlocked == null || unlocked.Count == 0) return 0;
        var owned = new HashSet<string>();
        for (var i = 0; i < source.Count; i++)
        {
            var data = source[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
            if (!unlocked.Contains(data.f_ID)) continue;
            owned.Add(data.f_ID);
        }

        return owned.Count;
    }

    private static int CountOwnedDice(DiceType[] order, HashSet<string> unlocked)
    {
        if (order == null || order.Length == 0 || unlocked == null || unlocked.Count == 0) return 0;
        var count = 0;
        for (var i = 0; i < order.Length; i++)
        {
            if (!unlocked.Contains(order[i].ToString())) continue;
            count++;
        }

        return count;
    }

    private static string BuildRewardSummary(SaveSystemClass.WorldProgressSaveData wp,
                                             SaveSystemClass.MetaProgressSaveData  meta)
    {
        var lines = new List<string>(4);
        if (meta != null)
        {
            if (meta.LastBattleObsessionGain > 0)
                lines.Add("Persona resonance increased.");
            if (!string.IsNullOrWhiteSpace(meta.LastBattleTrophySummary))
                lines.Add(meta.LastBattleTrophySummary);
            if (meta.LastBattleFatePointGain > 0 || !string.IsNullOrWhiteSpace(meta.LastBattleFateSummary))
                lines.Add(meta.LastBattleFateSummary);
        }

        if (wp != null && wp.LastChapterTo > wp.LastChapterFrom)
            lines.Add($"Chapter progress {Mathf.Max(1, wp.LastChapterFrom)} -> {Mathf.Max(1, wp.LastChapterTo)}");

        if (lines.Count == 0) return "Recent reward: -";
        return string.Join("\n", lines);
    }

    private void ApplyMetaTexts(string currency, string stats, string next, string reward)
    {
        if (metaCurrencyText    != null) metaCurrencyText.text    = currency;
        if (metaUnlockStatsText != null) metaUnlockStatsText.text = stats;
        if (nextUnlockHintText  != null) nextUnlockHintText.text  = next;
        if (metaRewardText      != null) metaRewardText.text      = reward;

        EnsureMetaSummaryTextIfNeeded();
        if (metaSummaryText != null)
            metaSummaryText.text = $"{currency}\n{stats}\n{next}\n{reward}";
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
        var op = GlobalUIManager?.gameOperation;
        return op != null ? op : GameOperation.I;
    }

    private AllGameUseDataSet ResolveFxDataSet()
    {
        if (GlobalUIManager != null && GlobalUIManager.allGameUseDataSet != null)
            return GlobalUIManager.allGameUseDataSet;
        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.allGameUseDataSet != null)
            return manager.allGameUseDataSet;
        return AllGameUseDataSet.I;
    }

    private void BindMetaButtons()
    {
        if (_metaButtonsBound) return;
        _metaButtonsBound = true;
        BindButton(unlockPlayerBtn, OnUnlockPlayerClicked);
        BindButton(unlockMagicBtn,  OnUnlockMagicClicked);
        BindButton(unlockDiceBtn,   OnUnlockDiceClicked);
        BindButton(backFromMetaBtn, OnBackFromMetaClicked);
    }

    private void UnbindMetaButtons()
    {
        if (!_metaButtonsBound) return;
        _metaButtonsBound = false;
        UnbindButton(unlockPlayerBtn, OnUnlockPlayerClicked);
        UnbindButton(unlockMagicBtn,  OnUnlockMagicClicked);
        UnbindButton(unlockDiceBtn,   OnUnlockDiceClicked);
        UnbindButton(backFromMetaBtn, OnBackFromMetaClicked);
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

    private void OnUnlockPlayerClicked()
    {
        if (_metaUnlockCategory != MetaUnlockCategory.Characters)
        {
            _metaUnlockCategory = MetaUnlockCategory.Characters;
            RefreshMetaUnlockUi();
            return;
        }

        TryUnlockNextCharacter();
    }

    private void OnUnlockNpcClicked()
    {
        OnUnlockPlayerClicked();
    }

    private void OnUnlockMagicClicked()
    {
        if (_metaUnlockCategory != MetaUnlockCategory.Magic)
        {
            _metaUnlockCategory = MetaUnlockCategory.Magic;
            RefreshMetaUnlockUi();
            return;
        }

        TryUnlockNextMagic();
    }

    private void OnUnlockDiceClicked()
    {
        if (_metaUnlockCategory != MetaUnlockCategory.Dice)
        {
            _metaUnlockCategory = MetaUnlockCategory.Dice;
            RefreshMetaUnlockUi();
            return;
        }

        TryUnlockNextDice();
    }

    private void TryUnlockNextCharacter()
    {
        var ds   = DataStream.I;
        var meta = ds?.MetaProgress;
        if (ds == null || meta == null) return;

        var next = ResolveNextCharacterCandidate(meta, out var sourceTag);
        if (next == null)
        {
            _lastMetaActionMessage = "Characters unlock: all unlocked.";
            RefreshMetaUnlockUi();
            return;
        }

        if (!ds.TryUnlockCharacter(next.f_CID))
        {
            ds.CanUnlockCharacter(next.f_CID, out var needText);
            _lastMetaActionMessage = $"Characters unlock failed: {needText}";
        }
        else
        {
            var name = string.IsNullOrWhiteSpace(next.f_CharacterName) ? next.f_CID : next.f_CharacterName;
            _lastMetaActionMessage = $"Unlocked Character ({sourceTag}): {name}";
        }

        SaveSystemSever.I?.Save(true);
        RefreshMetaUnlockUi();
    }

    private void TryUnlockNextMagic()
    {
        var ds   = DataStream.I;
        var meta = ds?.MetaProgress;
        if (ds == null || meta == null) return;

        ResolveNextUnlockTargets(meta);
        if (_nextMagicUnlock == null)
        {
            _lastMetaActionMessage = "Magic unlock: all unlocked.";
            RefreshMetaUnlockUi();
            return;
        }

        if (!ds.TryUnlockMagicSkill(_nextMagicUnlock.f_ID))
        {
            ds.CanUnlockMagicSkill(_nextMagicUnlock.f_ID, out var needText);
            _lastMetaActionMessage = $"Magic unlock failed: {needText}";
        }
        else
        {
            _lastMetaActionMessage =
                $"Unlocked Magic: {_nextMagicUnlock.f_SkillName ?? _nextMagicUnlock.f_ID}";
        }

        SaveSystemSever.I?.Save(true);
        RefreshMetaUnlockUi();
    }

    private void TryUnlockNextDice()
    {
        var ds   = DataStream.I;
        var meta = ds?.MetaProgress;
        if (ds == null || meta == null) return;

        ResolveNextUnlockTargets(meta);
        if (!_hasNextDiceUnlock)
        {
            _lastMetaActionMessage = "Dice unlock: all unlocked.";
            RefreshMetaUnlockUi();
            return;
        }

        if (!ds.TryUnlockDiceType(_nextDiceUnlock))
        {
            ds.CanUnlockDiceType(_nextDiceUnlock, out var needText);
            _lastMetaActionMessage = $"Dice unlock failed: {needText}";
        }
        else
        {
            _lastMetaActionMessage = $"Unlocked Dice: {_nextDiceUnlock}";
        }

        SaveSystemSever.I?.Save(true);
        RefreshMetaUnlockUi();
    }

    private void OnAutoUnlockClicked()
    {
        var ds   = DataStream.I;
        var meta = ds?.MetaProgress;
        var op   = ResolveGameOperation();
        if (ds == null || meta == null || op == null) return;

        if (!op.EnableAutoUnlockByCurrency)
        {
            _lastMetaActionMessage = "Auto unlock disabled in GameOperation.";
            RefreshMetaUnlockUi();
            return;
        }

        var beforeCount = meta.TotalUnlockCount;
        ds.TryAutoUnlockByCurrency();
        var afterCount = ds.MetaProgress?.TotalUnlockCount ?? beforeCount;

        if (afterCount > beforeCount)
            _lastMetaActionMessage =
                $"Auto unlock +{afterCount - beforeCount}";
        else
            _lastMetaActionMessage = "Auto unlock: no eligible unlock with current persona progress.";

        SaveSystemSever.I?.Save(true);
        RefreshMetaUnlockUi();
    }

    private void OnRefreshMetaClicked()
    {
        _lastMetaActionMessage = string.Empty;
        RefreshMetaUnlockUi();
    }

    private void OnBackFromMetaClicked()
    {
        var sceneFlow = _flow ?? GlobalUIManager?.SceneFlow;
        if (sceneFlow == null)
        {
            Debug.LogError("[MetaUnlock] SceneFlow is null, cannot return.");
            return;
        }

        sceneFlow.LoadScene(ResolveMetaBackScene(sceneFlow));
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

    private void EnsureMetaSummaryTextIfNeeded()
    {
        if (metaSummaryText     != null ||
            metaCurrencyText    != null ||
            metaUnlockStatsText != null ||
            nextUnlockHintText  != null ||
            metaRewardText      != null)
            return;

        if (_loggedMissingMetaUnlockBindings) return;
        _loggedMissingMetaUnlockBindings = true;
        Debug.LogError("[MetaUnlock] Missing summary text bindings. Runtime UI creation is disabled.");
    }

    private void EnsureMetaUnlockPanel()
    {
        if (!ShouldShowMetaUnlockPanel()) return;
        AutoResolveMetaUnlockBindings();
        if (metaUnlockPanelRoot != null)
            metaUnlockPanelRoot.gameObject.SetActive(true);

        var hasBindings = metaUnlockPanelRoot != null &&
                          metaCurrencyText    != null &&
                          metaUnlockStatsText != null &&
                          nextUnlockHintText  != null &&
                          metaRewardText      != null &&
                          unlockPlayerBtn     != null &&
                          unlockMagicBtn      != null &&
                          unlockDiceBtn       != null &&
                          backFromMetaBtn     != null;
        if (hasBindings)
        {
            _loggedMissingMetaUnlockBindings = false;
            return;
        }

        if (_loggedMissingMetaUnlockBindings) return;
        _loggedMissingMetaUnlockBindings = true;
        Debug.LogError("[MetaUnlock] Missing panel bindings. Runtime UI creation/layout is disabled.");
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

    private void AutoResolveMetaUnlockBindings()
    {
        if (metaUnlockPanelRoot == null)
        {
            metaUnlockPanelRoot =   FindByName<RectTransform>(transform, "MetaUnlockPanel");
            metaUnlockPanelRoot ??= FindByName<RectTransform>(transform, "MetaUnlockPanel_Auto");
        }

        if (metaUnlockPanelRoot == null) return;

        metaCurrencyText    ??= FindByName<TMP_Text>(metaUnlockPanelRoot, "MetaCurrencyText");
        metaUnlockStatsText ??= FindByName<TMP_Text>(metaUnlockPanelRoot, "MetaUnlockStatsText");
        nextUnlockHintText  ??= FindByName<TMP_Text>(metaUnlockPanelRoot, "NextUnlockHintText");
        metaRewardText      ??= FindByName<TMP_Text>(metaUnlockPanelRoot, "MetaRewardText");
        metaSummaryText     ??= FindByName<TMP_Text>(metaUnlockPanelRoot, "MetaSummaryText");

        unlockPlayerBtn ??= FindByName<TitleBtn>(metaUnlockPanelRoot, "UnlockPlayerBtn");
        unlockMagicBtn  ??= FindByName<TitleBtn>(metaUnlockPanelRoot, "UnlockMagicBtn");
        unlockDiceBtn   ??= FindByName<TitleBtn>(metaUnlockPanelRoot, "UnlockDiceBtn");
        unlockDiceBtn   ??= FindByName<TitleBtn>(metaUnlockPanelRoot, "UnlockNpcBtn");
        backFromMetaBtn ??= FindByName<TitleBtn>(metaUnlockPanelRoot, "BackFromMetaBtn");

        NormalizeTitleBtn(unlockPlayerBtn);
        NormalizeTitleBtn(unlockMagicBtn);
        NormalizeTitleBtn(unlockDiceBtn);
        NormalizeTitleBtn(backFromMetaBtn);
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

    private bool ShouldShowMetaUnlockPanel()
    {
        return IsMetaUnlockScene();
    }

    private void HidePreBattleLoadoutPanel()
    {
        if (preBattleLoadoutPanelRoot != null)
            preBattleLoadoutPanelRoot.gameObject.SetActive(false);
    }

    private void HideMetaUnlockPanel()
    {
        if (metaUnlockPanelRoot != null)
            metaUnlockPanelRoot.gameObject.SetActive(false);
    }
}

