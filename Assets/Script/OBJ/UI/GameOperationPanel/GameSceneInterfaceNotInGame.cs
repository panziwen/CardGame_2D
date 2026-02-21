using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameSceneInterfaceNotInGame : BaseUI
{
    private CharacterAttribute _self;
    public  CharacterIcon      PlayerIcon;
    public  Image              ProgressBar;

    [Header("World HUD")]
    [SerializeField] private TMP_Text chapterText;
    [SerializeField] private TMP_Text chipsText;
    [SerializeField] private TMP_Text bossPointText;
    [SerializeField] private TMP_Text bossStateText;
    [SerializeField] private TMP_Text lowSecurityText;
    [SerializeField] private TMP_Text worldSummaryText;

    [Header("Bankruptcy Popup")]
    [SerializeField] private GameObject bankruptPopupRoot;
    [SerializeField] private TMP_Text   bankruptPopupText;
    [SerializeField] private float      bankruptPopupDuration = 2.8f;

    [Header("Chapter Reward Popup")]
    [SerializeField] private GameObject chapterRewardPopupRoot;
    [SerializeField] private TMP_Text   chapterRewardPopupText;
    [SerializeField] private float      chapterRewardPopupDuration = 3.2f;

    [Header("Meta Progress / Unlock")]
    [SerializeField] private RectTransform metaUnlockPanelRoot;
    [SerializeField] private TMP_Text      metaCurrencyText;
    [SerializeField] private TMP_Text      metaUnlockStatsText;
    [SerializeField] private TMP_Text      nextUnlockHintText;
    [SerializeField] private TMP_Text      metaRewardText;
    [SerializeField] private TMP_Text      metaSummaryText;
    [SerializeField] private TitleBtn      unlockPlayerBtn;
    [SerializeField] private TitleBtn      unlockNpcBtn;
    [SerializeField] private TitleBtn      unlockMagicBtn;
    [SerializeField] private TitleBtn      unlockDiceBtn;
    [SerializeField] private TitleBtn      autoUnlockBtn;
    [SerializeField] private TitleBtn      refreshMetaBtn;
    [SerializeField] private TitleBtn      backFromMetaBtn;

    [Header("PreBattle Loadout")]
    [SerializeField] private RectTransform preBattleLoadoutPanelRoot;
    [SerializeField] private TMP_Text      loadoutTitleText;
    [SerializeField] private TMP_Text      loadoutCharacterText;
    [SerializeField] private TMP_Text      loadoutDiceText;
    [SerializeField] private TMP_Text      loadoutMagicText;
    [SerializeField] private TMP_Text      loadoutHintText;
    [SerializeField] private TitleBtn      loadoutPrevDiceBtn;
    [SerializeField] private TitleBtn      loadoutNextDiceBtn;
    [SerializeField] private TitleBtn      loadoutPrevMagicBtn;
    [SerializeField] private TitleBtn      loadoutNextMagicBtn;
    [SerializeField] private TitleBtn      loadoutStartWorldBtn;

    private Coroutine _bankruptPopupRoutine;
    private Coroutine _chapterRewardPopupRoutine;
    private bool _metaButtonsBound;
    private string _lastMetaActionMessage = string.Empty;
    private CharacterData _nextPlayerUnlock;
    private CharacterData _nextNpcUnlock;
    private SkillData _nextMagicUnlock;
    private DiceType _nextDiceUnlock;
    private bool _hasNextDiceUnlock;
    private bool _loadoutButtonsBound;
    private readonly List<DiceType> _loadoutDiceOptions = new();
    private readonly List<SkillData> _loadoutMagicOptions = new();
    private const int MetaPreviewMaxNames = 3;
    private static readonly DiceType[] DiceUnlockOrder = { DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };
    private static readonly DiceType[] DiceAllOrder = { DiceType.D4, DiceType.D6, DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        Show();
        _lastMetaActionMessage = string.Empty;

        var isMetaUnlockScene = IsMetaUnlockScene();
        var isCharacterSelectScene = IsCharacterSelectScene();
        var isWorldScene = !isMetaUnlockScene && !isCharacterSelectScene;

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

        UIRuntimeTheme.ApplyPanelTheme(transform);
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        ApplyWorldContentVisibility(true);
        StopBankruptcyPopupRoutine();
        if (bankruptPopupRoot != null)
            bankruptPopupRoot.SetActive(false);
        StopChapterRewardPopupRoutine();
        if (chapterRewardPopupRoot != null)
            chapterRewardPopupRoot.SetActive(false);
        UnbindMetaButtons();
        UnbindLoadoutButtons();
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

        SetTextObjectActive(chapterText, visible);
        SetTextObjectActive(chipsText, visible);
        SetTextObjectActive(bossPointText, visible);
        SetTextObjectActive(bossStateText, visible);
        SetTextObjectActive(lowSecurityText, visible);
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
            if (ShouldShowMetaUnlockPanel())
                RefreshMetaUnlockUi();
            return;
        }

        if (IsCharacterSelectScene())
        {
            ApplyWorldContentVisibility(false);
            if (ShouldShowPreBattleLoadoutPanel())
                RefreshPreBattleLoadoutUi();
            return;
        }

        ApplyWorldLayout();
        var ds = DataStream.I;
        var wp = ds?.WorldProgress;
        if (wp == null)
        {
            ApplyHudTexts("Chapter -", "Chips -", "Boss -/-", "Boss: -", "Penalty: -");
            return;
        }

        var playerChips = ds?.PlayerAtt?.Chips ?? ds?.PlayerSaveData?.Chips ?? 0;
        var chapter = Mathf.Max(1, wp.Chapter);
        var threshold = Mathf.Max(1, wp.BossPointThreshold);
        var bossState = wp.IsBossUnlocked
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
        if (ShouldShowMetaUnlockPanel())
            RefreshMetaUnlockUi();
        else
            HideMetaUnlockPanel();
        if (!ShouldShowPreBattleLoadoutPanel())
            HidePreBattleLoadoutPanel();
    }

    private void ApplyHudTexts(string chapter, string chips, string bossPoint, string bossState, string lowSecurity)
    {
        if (chapterText != null) chapterText.text = chapter;
        if (chipsText != null) chipsText.text = chips;
        if (bossPointText != null) bossPointText.text = bossPoint;
        if (bossStateText != null) bossStateText.text = bossState;
        if (lowSecurityText != null) lowSecurityText.text = lowSecurity;
        if (chapterText != null) chapterText.raycastTarget = false;
        if (chipsText != null) chipsText.raycastTarget = false;
        if (bossPointText != null) bossPointText.raycastTarget = false;
        if (bossStateText != null) bossStateText.raycastTarget = false;
        if (lowSecurityText != null) lowSecurityText.raycastTarget = false;

        var hasSplitHud = chapterText != null && chipsText != null && bossPointText != null && bossStateText != null && lowSecurityText != null;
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
                worldSummaryText.text = $"{chapter} | {chips} | {bossPoint} | {bossState} | {lowSecurity}";
                worldSummaryText.raycastTarget = false;
            }
        }
    }

    private void ApplyWorldLayout()
    {
        if (!IsMetaUnlockScene() && !IsCharacterSelectScene())
            ApplyTopHudLayout();
        ApplyMetaPanelLayout();
        ApplyPreBattleLoadoutPanelLayout();
    }

    private void ApplyTopHudLayout()
    {
        var hudRoot = ResolveHudRoot();
        if (hudRoot == null) return;

        hudRoot.anchorMin = new Vector2(0.5f, 1f);
        hudRoot.anchorMax = new Vector2(0.5f, 1f);
        hudRoot.pivot = new Vector2(0.5f, 1f);
        hudRoot.anchoredPosition = new Vector2(0f, -4f);
        hudRoot.sizeDelta = new Vector2(1500f, 84f);

        ConfigureHudText(chapterText, new Vector2(0f, 0f), new Vector2(0.2f, 1f), 20f, TextAlignmentOptions.MidlineLeft);
        ConfigureHudText(chipsText, new Vector2(0.2f, 0f), new Vector2(0.4f, 1f), 20f, TextAlignmentOptions.Center);
        ConfigureHudText(bossPointText, new Vector2(0.4f, 0f), new Vector2(0.6f, 1f), 20f, TextAlignmentOptions.Center);
        ConfigureHudText(bossStateText, new Vector2(0.6f, 0f), new Vector2(0.8f, 1f), 20f, TextAlignmentOptions.Center);
        ConfigureHudText(lowSecurityText, new Vector2(0.8f, 0f), new Vector2(1f, 1f), 20f, TextAlignmentOptions.MidlineRight);
        ConfigureHudText(worldSummaryText, new Vector2(0f, 0f), new Vector2(1f, 1f), 18f, TextAlignmentOptions.MidlineLeft);
    }

    private void ApplyMetaPanelLayout()
    {
        if (metaUnlockPanelRoot == null) return;
        if (IsMetaUnlockScene())
        {
            metaUnlockPanelRoot.anchorMin = new Vector2(0.5f, 0.5f);
            metaUnlockPanelRoot.anchorMax = new Vector2(0.5f, 0.5f);
            metaUnlockPanelRoot.pivot = new Vector2(0.5f, 0.5f);
            metaUnlockPanelRoot.anchoredPosition = Vector2.zero;
            metaUnlockPanelRoot.sizeDelta = new Vector2(980f, 520f);
        }
        else
        {
            metaUnlockPanelRoot.anchorMin = new Vector2(0f, 0f);
            metaUnlockPanelRoot.anchorMax = new Vector2(0f, 0f);
            metaUnlockPanelRoot.pivot = new Vector2(0f, 0f);
            metaUnlockPanelRoot.anchoredPosition = new Vector2(12f, 10f);
            metaUnlockPanelRoot.sizeDelta = new Vector2(620f, 204f);
        }
    }

    private void ApplyPreBattleLoadoutPanelLayout()
    {
        if (preBattleLoadoutPanelRoot == null) return;
        if (!IsCharacterSelectScene()) return;

        preBattleLoadoutPanelRoot.anchorMin = new Vector2(1f, 0.5f);
        preBattleLoadoutPanelRoot.anchorMax = new Vector2(1f, 0.5f);
        preBattleLoadoutPanelRoot.pivot = new Vector2(1f, 0.5f);
        preBattleLoadoutPanelRoot.anchoredPosition = new Vector2(-24f, 0f);
        preBattleLoadoutPanelRoot.sizeDelta = new Vector2(560f, 500f);
    }

    private RectTransform ResolveHudRoot()
    {
        if (chapterText != null && chapterText.rectTransform.parent is RectTransform c) return c;
        if (chipsText != null && chipsText.rectTransform.parent is RectTransform c2) return c2;
        if (bossPointText != null && bossPointText.rectTransform.parent is RectTransform c3) return c3;
        if (bossStateText != null && bossStateText.rectTransform.parent is RectTransform c4) return c4;
        if (lowSecurityText != null && lowSecurityText.rectTransform.parent is RectTransform c5) return c5;
        if (worldSummaryText != null && worldSummaryText.rectTransform.parent is RectTransform c6) return c6;
        return null;
    }

    private static void ConfigureHudText(TMP_Text text, Vector2 anchorMin, Vector2 anchorMax, float fontSize, TextAlignmentOptions alignment)
    {
        if (text == null) return;

        var rect = text.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = new Vector2(8f, 2f);
        rect.offsetMax = new Vector2(-8f, -2f);

        text.alignment = alignment;
        text.fontSize = fontSize;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
    }

    private void TryShowBankruptcyPopup()
    {
        var wp = DataStream.I?.WorldProgress;
        if (wp == null || string.IsNullOrWhiteSpace(wp.LastBankruptResolution))
        {
            if (bankruptPopupRoot != null) bankruptPopupRoot.SetActive(false);
            return;
        }

        EnsureBankruptcyPopup();
        if (bankruptPopupRoot == null || bankruptPopupText == null) return;

        bankruptPopupText.text = BuildBankruptcyMessage(wp.LastBankruptResolution, wp);
        bankruptPopupRoot.SetActive(true);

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
        var wp = DataStream.I?.WorldProgress;
        if (wp == null)
        {
            if (chapterRewardPopupRoot != null) chapterRewardPopupRoot.SetActive(false);
            return;
        }

        var hasBossReward = wp.LastBossUnlockRewardRp > 0 || wp.LastBossUnlockRewardBossToken > 0;
        var hasChapterReward = wp.LastChapterRewardRp > 0 || wp.LastChapterRewardBossToken > 0;
        if (!hasBossReward && !hasChapterReward)
        {
            if (chapterRewardPopupRoot != null) chapterRewardPopupRoot.SetActive(false);
            return;
        }

        EnsureChapterRewardPopup();
        if (chapterRewardPopupRoot == null || chapterRewardPopupText == null) return;

        chapterRewardPopupText.text = BuildChapterRewardMessage(wp, hasBossReward, hasChapterReward);
        chapterRewardPopupRoot.SetActive(true);

        StopChapterRewardPopupRoutine();
        _chapterRewardPopupRoutine = StartCoroutine(HideChapterRewardPopupLater());

        wp.LastBossUnlockRewardRp = 0;
        wp.LastBossUnlockRewardBossToken = 0;
        wp.LastChapterRewardRp = 0;
        wp.LastChapterRewardBossToken = 0;
        SaveSystemSever.I?.MarkDirty();
    }

    private static string BuildChapterRewardMessage(SaveSystemClass.WorldProgressSaveData wp, bool hasBossReward, bool hasChapterReward)
    {
        var lines = new List<string>(3);
        lines.Add("Meta Rewards");
        if (hasBossReward)
            lines.Add($"Boss Unlock Reward  +RP {Mathf.Max(0, wp.LastBossUnlockRewardRp)}  +Token {Mathf.Max(0, wp.LastBossUnlockRewardBossToken)}");
        if (hasChapterReward)
            lines.Add(
                $"Chapter {Mathf.Max(1, wp.LastChapterFrom)} -> {Mathf.Max(1, wp.LastChapterTo)}  +RP {Mathf.Max(0, wp.LastChapterRewardRp)}  +Token {Mathf.Max(0, wp.LastChapterRewardBossToken)}");
        return string.Join("\n", lines);
    }

    private IEnumerator HideBankruptcyPopupLater()
    {
        yield return new WaitForSeconds(Mathf.Max(0.8f, bankruptPopupDuration));
        _bankruptPopupRoutine = null;
        if (bankruptPopupRoot != null)
            bankruptPopupRoot.SetActive(false);
    }

    private void StopBankruptcyPopupRoutine()
    {
        if (_bankruptPopupRoutine == null) return;
        StopCoroutine(_bankruptPopupRoutine);
        _bankruptPopupRoutine = null;
    }

    private IEnumerator HideChapterRewardPopupLater()
    {
        yield return new WaitForSeconds(Mathf.Max(1f, chapterRewardPopupDuration));
        _chapterRewardPopupRoutine = null;
        if (chapterRewardPopupRoot != null)
            chapterRewardPopupRoot.SetActive(false);
    }

    private void StopChapterRewardPopupRoutine()
    {
        if (_chapterRewardPopupRoutine == null) return;
        StopCoroutine(_chapterRewardPopupRoutine);
        _chapterRewardPopupRoutine = null;
    }

    private void EnsureSummaryTextIfNeeded()
    {
        if (worldSummaryText != null) return;
        if (chapterText != null || chipsText != null || bossPointText != null || bossStateText != null || lowSecurityText != null)
            return;

        var summaryGo = new GameObject("WorldTopProgressHUD_Auto", typeof(RectTransform), typeof(TextMeshProUGUI));
        summaryGo.transform.SetParent(transform, false);
        var rect = (RectTransform)summaryGo.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -12f);
        rect.sizeDelta = new Vector2(0f, 36f);

        worldSummaryText = summaryGo.GetComponent<TextMeshProUGUI>();
        worldSummaryText.alignment = TextAlignmentOptions.MidlineLeft;
        worldSummaryText.fontSize = 24f;
        worldSummaryText.enableWordWrapping = false;
        worldSummaryText.raycastTarget = false;
        worldSummaryText.text = string.Empty;
    }

    private void EnsureBankruptcyPopup()
    {
        if (bankruptPopupRoot != null && bankruptPopupText != null) return;

        if (bankruptPopupRoot == null)
        {
            var rootGo = new GameObject("BankruptcyResultPopup_Auto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootGo.transform.SetParent(transform, false);
            var rect = (RectTransform)rootGo.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(760f, 180f);
            rect.anchoredPosition = new Vector2(0f, 180f);

            var bg = rootGo.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.72f);
            bg.raycastTarget = false;
            bankruptPopupRoot = rootGo;
        }

        if (bankruptPopupText == null)
        {
            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(bankruptPopupRoot.transform, false);
            var rect = (RectTransform)textGo.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(20f, 20f);
            rect.offsetMax = new Vector2(-20f, -20f);

            bankruptPopupText = textGo.GetComponent<TextMeshProUGUI>();
            bankruptPopupText.alignment = TextAlignmentOptions.Midline;
            bankruptPopupText.fontSize = 28f;
            bankruptPopupText.enableWordWrapping = true;
            bankruptPopupText.raycastTarget = false;
            bankruptPopupText.text = string.Empty;
        }
    }

    private void EnsureChapterRewardPopup()
    {
        if (chapterRewardPopupRoot != null && chapterRewardPopupText != null) return;

        if (chapterRewardPopupRoot == null)
        {
            var rootGo = new GameObject("ChapterRewardPopup_Auto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootGo.transform.SetParent(transform, false);
            var rect = (RectTransform)rootGo.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(820f, 180f);
            rect.anchoredPosition = new Vector2(0f, 36f);

            var bg = rootGo.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.72f);
            bg.raycastTarget = false;
            chapterRewardPopupRoot = rootGo;
        }

        if (chapterRewardPopupText == null)
        {
            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(chapterRewardPopupRoot.transform, false);
            var rect = (RectTransform)textGo.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(20f, 20f);
            rect.offsetMax = new Vector2(-20f, -20f);

            chapterRewardPopupText = textGo.GetComponent<TextMeshProUGUI>();
            chapterRewardPopupText.alignment = TextAlignmentOptions.MidlineLeft;
            chapterRewardPopupText.fontSize = 26f;
            chapterRewardPopupText.enableWordWrapping = true;
            chapterRewardPopupText.raycastTarget = false;
            chapterRewardPopupText.text = string.Empty;
        }
    }

    private void RefreshMetaUnlockUi()
    {
        if (!ShouldShowMetaUnlockPanel())
        {
            HideMetaUnlockPanel();
            return;
        }

        EnsureMetaUnlockPanel();
        var ds = DataStream.I;
        var meta = ds?.MetaProgress;
        var op = ResolveGameOperation();
        if (ds == null || meta == null || op == null)
        {
            ApplyMetaTexts("RP - | BossToken -", "Unlock -", "No unlock data.", "Recent reward: -");
            SetTitleButtonState(unlockPlayerBtn, false, "Unlock Player");
            SetTitleButtonState(unlockNpcBtn, false, "Unlock NPC");
            SetTitleButtonState(unlockMagicBtn, false, "Unlock Magic");
            SetTitleButtonState(unlockDiceBtn, false, "Unlock Dice");
            SetTitleButtonState(autoUnlockBtn, false, "Auto Unlock");
            SetTitleButtonState(refreshMetaBtn, true, "Refresh");
            SetTitleButtonState(backFromMetaBtn, true, "Back");
            return;
        }

        ResolveNextUnlockTargets(meta);
        var rp = Mathf.Max(0, meta.RP);
        var token = Mathf.Max(0, meta.BossToken);

        var currency = $"RP {rp} | BossToken {token}";
        var stats =
            $"Unlock {Mathf.Max(0, meta.TotalUnlockCount)} (Auto {Mathf.Max(0, meta.AutoUnlockCount)}) | W/L/D {Mathf.Max(0, meta.TotalTableWin)}/{Mathf.Max(0, meta.TotalTableLose)}/{Mathf.Max(0, meta.TotalTableDraw)}";
        var next = BuildNextUnlockHint(meta, op, rp, token);
        var reward = BuildRewardSummary(ds.WorldProgress);
        if (string.IsNullOrWhiteSpace(_lastMetaActionMessage) == false)
            reward = $"{_lastMetaActionMessage}\n{reward}";
        ApplyMetaTexts(currency, stats, next, reward);

        var playerCost = Mathf.Max(0, op.PlayerCharacterUnlockCostRp);
        var npcCost = Mathf.Max(0, op.NpcCharacterUnlockCostRp);
        var magicCost = Mathf.Max(0, op.MagicUnlockCostRp);
        var diceCostRp = Mathf.Max(0, op.DiceUnlockCostRp);
        var diceCostToken = Mathf.Max(0, op.DiceUnlockCostBossToken);

        var canUnlockPlayer = _nextPlayerUnlock != null && rp >= playerCost;
        var canUnlockNpc = _nextNpcUnlock != null && rp >= npcCost;
        var canUnlockMagic = _nextMagicUnlock != null && rp >= magicCost;
        var canUnlockDice = _hasNextDiceUnlock && rp >= diceCostRp && token >= diceCostToken;

        SetTitleButtonState(unlockPlayerBtn, canUnlockPlayer, _nextPlayerUnlock != null ? "Unlock Player" : "Player Done");
        SetTitleButtonState(unlockNpcBtn, canUnlockNpc, _nextNpcUnlock != null ? "Unlock NPC" : "NPC Done");
        SetTitleButtonState(unlockMagicBtn, canUnlockMagic, _nextMagicUnlock != null ? "Unlock Magic" : "Magic Done");
        SetTitleButtonState(unlockDiceBtn, canUnlockDice, _hasNextDiceUnlock ? "Unlock Dice" : "Dice Done");
        SetTitleButtonState(autoUnlockBtn, op.EnableAutoUnlockByCurrency, "Auto Unlock");
        SetTitleButtonState(refreshMetaBtn, true, "Refresh");
        SetTitleButtonState(backFromMetaBtn, true, "Back");
    }

    private void ResolveNextUnlockTargets(SaveSystemClass.MetaProgressSaveData meta)
    {
        _nextPlayerUnlock = FindNextLockedCharacter(DBTool.AllPlayerData, meta);
        _nextNpcUnlock = FindNextLockedCharacter(DBTool.AllNpcData, meta);
        _nextMagicUnlock = FindNextLockedMagic(meta);
        _hasNextDiceUnlock = TryFindNextLockedDice(meta, out _nextDiceUnlock);
    }

    private static CharacterData FindNextLockedCharacter(List<CharacterData> source, SaveSystemClass.MetaProgressSaveData meta)
    {
        if (source == null || source.Count == 0 || meta == null) return null;
        var unlocked = new HashSet<string>(meta.UnlockedCharacterCids ?? new List<string>());
        CharacterData best = null;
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

        var unlocked = new HashSet<string>(meta.UnlockedMagicSkillIds ?? new List<string>());
        SkillData best = null;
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

    private string BuildNextUnlockHint(SaveSystemClass.MetaProgressSaveData meta, GameOperation op, int rp, int token)
    {
        if (meta == null || op == null) return "No unlock config.";

        var playerCost = Mathf.Max(0, op.PlayerCharacterUnlockCostRp);
        var npcCost = Mathf.Max(0, op.NpcCharacterUnlockCostRp);
        var magicCost = Mathf.Max(0, op.MagicUnlockCostRp);
        var diceCostRp = Mathf.Max(0, op.DiceUnlockCostRp);
        var diceCostToken = Mathf.Max(0, op.DiceUnlockCostBossToken);

        var playerNeed = Mathf.Max(0, playerCost - rp);
        var npcNeed = Mathf.Max(0, npcCost - rp);
        var magicNeed = Mathf.Max(0, magicCost - rp);
        var diceNeedRp = Mathf.Max(0, diceCostRp - rp);
        var diceNeedToken = Mathf.Max(0, diceCostToken - token);
        var modeLine = BuildUnlockModeLine(op);

        var playerLine = _nextPlayerUnlock == null
                             ? "Player: all unlocked"
                             : $"Player: {_nextPlayerUnlock.f_CharacterName} ({playerCost} RP) {(playerNeed == 0 ? "[OK]" : $"[Need {playerNeed}]")}";
        var npcLine = _nextNpcUnlock == null
                          ? "NPC: all unlocked"
                          : $"NPC: {_nextNpcUnlock.f_CharacterName} ({npcCost} RP) {(npcNeed == 0 ? "[OK]" : $"[Need {npcNeed}]")}";
        var magicName = _nextMagicUnlock == null
                            ? "all unlocked"
                            : string.IsNullOrWhiteSpace(_nextMagicUnlock.f_SkillName)
                                ? _nextMagicUnlock.f_ID
                                : _nextMagicUnlock.f_SkillName;
        var magicLine = _nextMagicUnlock == null
                            ? "Magic: all unlocked"
                            : $"Magic: {magicName} ({magicCost} RP) {(magicNeed == 0 ? "[OK]" : $"[Need {magicNeed}]")}";
        var diceLine = !_hasNextDiceUnlock
                           ? "Dice: all unlocked"
                           : $"Dice: {_nextDiceUnlock} ({diceCostRp} RP / {diceCostToken} T) {(diceNeedRp == 0 && diceNeedToken == 0 ? "[OK]" : $"[Need RP {diceNeedRp}, T {diceNeedToken}]")}";
        var ownedLine = BuildOwnedStatusLine(meta);
        var previewCharacters = BuildCharacterPreviewLine(meta);
        var previewResources = BuildResourcePreviewLine(meta);
        var orderLine = "Unlock order: Player/NPC by CID, Magic by ID, Dice D8>D10>D12>D20";

        return $"{modeLine}\n{ownedLine}\n{playerLine}\n{npcLine}\n{magicLine}\n{diceLine}\n{previewCharacters}\n{previewResources}\n{orderLine}";
    }

    private static string BuildUnlockModeLine(GameOperation op)
    {
        if (op == null) return "Mode: -";
        return $"Mode: MagicLock {(op.RestrictMagicByUnlock ? "ON" : "OFF")} | DiceLock {(op.RestrictDiceByUnlock ? "ON" : "OFF")} | AutoUnlock {(op.EnableAutoUnlockByCurrency ? "ON" : "OFF")}";
    }

    private static string BuildCharacterPreviewLine(SaveSystemClass.MetaProgressSaveData meta)
    {
        if (meta == null) return "Owned Preview P[-] N[-]";
        var unlockedCharacters = new HashSet<string>(meta.UnlockedCharacterCids ?? new List<string>());
        var playerOwned = BuildCharacterOwnedPreview(DBTool.AllPlayerData, unlockedCharacters);
        var npcOwned = BuildCharacterOwnedPreview(DBTool.AllNpcData, unlockedCharacters);
        return $"Owned Preview P[{playerOwned}] | N[{npcOwned}]";
    }

    private static string BuildResourcePreviewLine(SaveSystemClass.MetaProgressSaveData meta)
    {
        if (meta == null) return "Owned Preview M[-] D[-]";
        var unlockedMagic = new HashSet<string>(meta.UnlockedMagicSkillIds ?? new List<string>());
        var magicOwned = BuildMagicOwnedPreview(DBTool.AllMagicSkillSkillData, unlockedMagic);

        var unlockedDice = new HashSet<string>(meta.UnlockedDiceTypes ?? new List<string>());
        var diceOwned = BuildDiceOwnedPreview(unlockedDice);
        return $"Owned Preview M[{magicOwned}] | D[{diceOwned}]";
    }

    private static string BuildCharacterOwnedPreview(List<CharacterData> source, HashSet<string> unlocked)
    {
        if (source == null || source.Count == 0 || unlocked == null || unlocked.Count == 0) return "none";
        var seen = new HashSet<string>();
        var names = new List<string>(MetaPreviewMaxNames);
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
        var seen = new HashSet<string>();
        var names = new List<string>(MetaPreviewMaxNames);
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
        var names = new List<string>(MetaPreviewMaxNames);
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
        var playerTotal = CountUnlockableCharacters(DBTool.AllPlayerData);
        var npcTotal = CountUnlockableCharacters(DBTool.AllNpcData);
        var playerOwned = CountOwnedCharacters(DBTool.AllPlayerData, unlockedCharacters);
        var npcOwned = CountOwnedCharacters(DBTool.AllNpcData, unlockedCharacters);

        var unlockedMagic = new HashSet<string>(meta.UnlockedMagicSkillIds ?? new List<string>());
        var magicTotal = CountUnlockableMagic(DBTool.AllMagicSkillSkillData);
        var magicOwned = CountOwnedMagic(DBTool.AllMagicSkillSkillData, unlockedMagic);

        var unlockedDice = new HashSet<string>(meta.UnlockedDiceTypes ?? new List<string>());
        var diceOwned = CountOwnedDice(DiceAllOrder, unlockedDice);

        return $"Owned P {playerOwned}/{playerTotal} | N {npcOwned}/{npcTotal} | M {magicOwned}/{magicTotal} | D {diceOwned}/{DiceAllOrder.Length}";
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

    private static string BuildRewardSummary(SaveSystemClass.WorldProgressSaveData wp)
    {
        if (wp == null) return "Recent reward: -";
        var lines = new List<string>(2);
        if (wp.LastBossUnlockRewardRp > 0 || wp.LastBossUnlockRewardBossToken > 0)
            lines.Add($"Boss Unlock Reward +RP {wp.LastBossUnlockRewardRp}, +Token {wp.LastBossUnlockRewardBossToken}");
        if (wp.LastChapterRewardRp > 0 || wp.LastChapterRewardBossToken > 0)
            lines.Add(
                $"Chapter Reward {Mathf.Max(1, wp.LastChapterFrom)}->{Mathf.Max(1, wp.LastChapterTo)} +RP {wp.LastChapterRewardRp}, +Token {wp.LastChapterRewardBossToken}");

        if (lines.Count == 0) return "Recent reward: -";
        return string.Join("\n", lines);
    }

    private void ApplyMetaTexts(string currency, string stats, string next, string reward)
    {
        if (metaCurrencyText != null) metaCurrencyText.text = currency;
        if (metaUnlockStatsText != null) metaUnlockStatsText.text = stats;
        if (nextUnlockHintText != null) nextUnlockHintText.text = next;
        if (metaRewardText != null) metaRewardText.text = reward;

        EnsureMetaSummaryTextIfNeeded();
        if (metaSummaryText != null)
            metaSummaryText.text = $"{currency}\n{stats}\n{next}\n{reward}";
    }

    private static void SetTitleButtonState(TitleBtn btn, bool interactable, string label)
    {
        if (btn == null) return;
        if (btn.Text != null) btn.Text.text = label;
        if (btn.self == null) return;
        btn.self.enabled = true;
        btn.self.interactable = interactable;
    }

    private GameOperation ResolveGameOperation()
    {
        var op = GlobalUIManager?.gameOperation;
        return op != null ? op : GameOperation.I;
    }

    private void BindMetaButtons()
    {
        if (_metaButtonsBound) return;
        _metaButtonsBound = true;
        BindButton(unlockPlayerBtn, OnUnlockPlayerClicked);
        BindButton(unlockNpcBtn, OnUnlockNpcClicked);
        BindButton(unlockMagicBtn, OnUnlockMagicClicked);
        BindButton(unlockDiceBtn, OnUnlockDiceClicked);
        BindButton(autoUnlockBtn, OnAutoUnlockClicked);
        BindButton(refreshMetaBtn, OnRefreshMetaClicked);
        BindButton(backFromMetaBtn, OnBackFromMetaClicked);
    }

    private void UnbindMetaButtons()
    {
        if (!_metaButtonsBound) return;
        _metaButtonsBound = false;
        UnbindButton(unlockPlayerBtn, OnUnlockPlayerClicked);
        UnbindButton(unlockNpcBtn, OnUnlockNpcClicked);
        UnbindButton(unlockMagicBtn, OnUnlockMagicClicked);
        UnbindButton(unlockDiceBtn, OnUnlockDiceClicked);
        UnbindButton(autoUnlockBtn, OnAutoUnlockClicked);
        UnbindButton(refreshMetaBtn, OnRefreshMetaClicked);
        UnbindButton(backFromMetaBtn, OnBackFromMetaClicked);
    }

    private static void BindButton(TitleBtn btn, UnityEngine.Events.UnityAction action)
    {
        if (btn?.self == null) return;
        btn.self.onClick.RemoveListener(action);
        btn.self.onClick.AddListener(action);
    }

    private static void UnbindButton(TitleBtn btn, UnityEngine.Events.UnityAction action)
    {
        if (btn?.self == null) return;
        btn.self.onClick.RemoveListener(action);
    }

    private void OnUnlockPlayerClicked()
    {
        var ds = DataStream.I;
        var meta = ds?.MetaProgress;
        var op = ResolveGameOperation();
        if (ds == null || meta == null || op == null) return;

        ResolveNextUnlockTargets(meta);
        if (_nextPlayerUnlock == null)
        {
            _lastMetaActionMessage = "Player unlock: all unlocked.";
            RefreshMetaUnlockUi();
            return;
        }

        var cost = Mathf.Max(0, op.PlayerCharacterUnlockCostRp);
        if (!ds.TryUnlockCharacter(_nextPlayerUnlock.f_CID, cost, autoUnlock: false))
            _lastMetaActionMessage = $"Player unlock failed: need {cost} RP.";
        else
            _lastMetaActionMessage = $"Unlocked Player: {_nextPlayerUnlock.f_CharacterName} (-{cost} RP)";

        SaveSystemSever.I?.Save(force: true);
        RefreshMetaUnlockUi();
    }

    private void OnUnlockNpcClicked()
    {
        var ds = DataStream.I;
        var meta = ds?.MetaProgress;
        var op = ResolveGameOperation();
        if (ds == null || meta == null || op == null) return;

        ResolveNextUnlockTargets(meta);
        if (_nextNpcUnlock == null)
        {
            _lastMetaActionMessage = "NPC unlock: all unlocked.";
            RefreshMetaUnlockUi();
            return;
        }

        var cost = Mathf.Max(0, op.NpcCharacterUnlockCostRp);
        if (!ds.TryUnlockCharacter(_nextNpcUnlock.f_CID, cost, autoUnlock: false))
            _lastMetaActionMessage = $"NPC unlock failed: need {cost} RP.";
        else
            _lastMetaActionMessage = $"Unlocked NPC: {_nextNpcUnlock.f_CharacterName} (-{cost} RP)";

        SaveSystemSever.I?.Save(force: true);
        RefreshMetaUnlockUi();
    }

    private void OnUnlockMagicClicked()
    {
        var ds = DataStream.I;
        var meta = ds?.MetaProgress;
        var op = ResolveGameOperation();
        if (ds == null || meta == null || op == null) return;

        ResolveNextUnlockTargets(meta);
        if (_nextMagicUnlock == null)
        {
            _lastMetaActionMessage = "Magic unlock: all unlocked.";
            RefreshMetaUnlockUi();
            return;
        }

        var cost = Mathf.Max(0, op.MagicUnlockCostRp);
        if (!ds.TryUnlockMagicSkill(_nextMagicUnlock.f_ID, cost, autoUnlock: false))
            _lastMetaActionMessage = $"Magic unlock failed: need {cost} RP.";
        else
            _lastMetaActionMessage =
                $"Unlocked Magic: {(_nextMagicUnlock.f_SkillName ?? _nextMagicUnlock.f_ID)} (-{cost} RP)";

        SaveSystemSever.I?.Save(force: true);
        RefreshMetaUnlockUi();
    }

    private void OnUnlockDiceClicked()
    {
        var ds = DataStream.I;
        var meta = ds?.MetaProgress;
        var op = ResolveGameOperation();
        if (ds == null || meta == null || op == null) return;

        ResolveNextUnlockTargets(meta);
        if (!_hasNextDiceUnlock)
        {
            _lastMetaActionMessage = "Dice unlock: all unlocked.";
            RefreshMetaUnlockUi();
            return;
        }

        var costRp = Mathf.Max(0, op.DiceUnlockCostRp);
        var costToken = Mathf.Max(0, op.DiceUnlockCostBossToken);
        if (!ds.TryUnlockDiceType(_nextDiceUnlock, costRp, costToken, autoUnlock: false))
            _lastMetaActionMessage = $"Dice unlock failed: need {costRp} RP / {costToken} Token.";
        else
            _lastMetaActionMessage = $"Unlocked Dice: {_nextDiceUnlock} (-{costRp} RP, -{costToken} Token)";

        SaveSystemSever.I?.Save(force: true);
        RefreshMetaUnlockUi();
    }

    private void OnAutoUnlockClicked()
    {
        var ds = DataStream.I;
        var meta = ds?.MetaProgress;
        var op = ResolveGameOperation();
        if (ds == null || meta == null || op == null) return;

        if (!op.EnableAutoUnlockByCurrency)
        {
            _lastMetaActionMessage = "Auto unlock disabled in GameOperation.";
            RefreshMetaUnlockUi();
            return;
        }

        var beforeCount = meta.TotalUnlockCount;
        var beforeRp = meta.RP;
        var beforeToken = meta.BossToken;
        ds.TryAutoUnlockByCurrency();
        var afterCount = ds.MetaProgress?.TotalUnlockCount ?? beforeCount;
        var afterRp = ds.MetaProgress?.RP ?? beforeRp;
        var afterToken = ds.MetaProgress?.BossToken ?? beforeToken;

        if (afterCount > beforeCount)
            _lastMetaActionMessage =
                $"Auto unlock +{afterCount - beforeCount} (RP {beforeRp}->{afterRp}, Token {beforeToken}->{afterToken})";
        else
            _lastMetaActionMessage = "Auto unlock: no eligible unlock with current resources.";

        SaveSystemSever.I?.Save(force: true);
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
            AppScene.World => AppScene.World,
            AppScene.Start => AppScene.Start,
            AppScene.CharacterSelect => AppScene.CharacterSelect,
            AppScene.Title => AppScene.Title,
            _ => AppScene.Start
        };
    }

    private void EnsureMetaSummaryTextIfNeeded()
    {
        if (metaSummaryText != null) return;
        if (metaCurrencyText != null || metaUnlockStatsText != null || nextUnlockHintText != null || metaRewardText != null)
            return;

        metaSummaryText = EnsureMetaText(metaUnlockPanelRoot, "MetaSummary_Auto", 20f, TextAlignmentOptions.TopLeft,
                                         new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                                         new Vector2(12f, 12f), new Vector2(-12f, -12f), string.Empty);
    }

    private void EnsureMetaUnlockPanel()
    {
        if (!ShouldShowMetaUnlockPanel()) return;

        if (metaUnlockPanelRoot == null)
        {
            var panelGo = new GameObject("MetaUnlockPanel_Auto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelGo.transform.SetParent(transform, false);
            metaUnlockPanelRoot = (RectTransform)panelGo.transform;
            metaUnlockPanelRoot.anchorMin = new Vector2(0f, 0f);
            metaUnlockPanelRoot.anchorMax = new Vector2(0f, 0f);
            metaUnlockPanelRoot.pivot = new Vector2(0f, 0f);
            metaUnlockPanelRoot.anchoredPosition = new Vector2(14f, 14f);
            metaUnlockPanelRoot.sizeDelta = new Vector2(640f, 208f);
            var bg = panelGo.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.62f);
            bg.raycastTarget = false;
        }

        if (!metaUnlockPanelRoot.gameObject.activeSelf)
            metaUnlockPanelRoot.gameObject.SetActive(true);

        var template = GetComponentInChildren<TextMeshProUGUI>(true);
        metaCurrencyText ??= EnsureMetaText(metaUnlockPanelRoot, "MetaCurrencyText", 22f, TextAlignmentOptions.TopLeft,
                                            new Vector2(0f, 0.78f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                                            new Vector2(12f, -8f), new Vector2(-12f, 0f), "RP - | BossToken -");
        metaUnlockStatsText ??= EnsureMetaText(metaUnlockPanelRoot, "MetaUnlockStatsText", 20f, TextAlignmentOptions.TopLeft,
                                               new Vector2(0f, 0.60f), new Vector2(1f, 0.78f), new Vector2(0f, 1f),
                                               new Vector2(12f, -6f), new Vector2(-12f, 0f), "Unlock -");
        nextUnlockHintText ??= EnsureMetaText(metaUnlockPanelRoot, "NextUnlockHintText", 18f, TextAlignmentOptions.TopLeft,
                                              new Vector2(0f, 0.20f), new Vector2(0.68f, 0.60f), new Vector2(0f, 1f),
                                              new Vector2(12f, -4f), new Vector2(-8f, 0f), "No unlock data.");
        metaRewardText ??= EnsureMetaText(metaUnlockPanelRoot, "MetaRewardText", 18f, TextAlignmentOptions.TopLeft,
                                          new Vector2(0.68f, 0.20f), new Vector2(1f, 0.60f), new Vector2(0f, 1f),
                                          new Vector2(10f, -4f), new Vector2(-10f, 0f), "Recent reward: -");

        unlockPlayerBtn ??= EnsureMetaButton(metaUnlockPanelRoot, "UnlockPlayerBtn", template, "Unlock Player",
                                             new Vector2(0f, 0f), new Vector2(0.18f, 0.18f), new Color(0.24f, 0.36f, 0.50f, 0.92f));
        unlockNpcBtn ??= EnsureMetaButton(metaUnlockPanelRoot, "UnlockNpcBtn", template, "Unlock NPC",
                                          new Vector2(0.19f, 0f), new Vector2(0.37f, 0.18f), new Color(0.24f, 0.40f, 0.34f, 0.92f));
        unlockMagicBtn ??= EnsureMetaButton(metaUnlockPanelRoot, "UnlockMagicBtn", template, "Unlock Magic",
                                            new Vector2(0.38f, 0f), new Vector2(0.56f, 0.18f), new Color(0.34f, 0.28f, 0.52f, 0.92f));
        unlockDiceBtn ??= EnsureMetaButton(metaUnlockPanelRoot, "UnlockDiceBtn", template, "Unlock Dice",
                                           new Vector2(0.57f, 0f), new Vector2(0.75f, 0.18f), new Color(0.52f, 0.34f, 0.22f, 0.92f));
        autoUnlockBtn ??= EnsureMetaButton(metaUnlockPanelRoot, "AutoUnlockBtn", template, "Auto Unlock",
                                           new Vector2(0.76f, 0f), new Vector2(0.88f, 0.18f), new Color(0.40f, 0.40f, 0.22f, 0.92f));
        refreshMetaBtn ??= EnsureMetaButton(metaUnlockPanelRoot, "RefreshMetaBtn", template, "Refresh",
                                            new Vector2(0.89f, 0f), new Vector2(1f, 0.18f), new Color(0.24f, 0.24f, 0.24f, 0.92f));
        backFromMetaBtn ??= EnsureMetaButton(metaUnlockPanelRoot, "BackFromMetaBtn", template, "Back",
                                             new Vector2(0.84f, 0.80f), new Vector2(0.98f, 0.96f), new Color(0.44f, 0.24f, 0.24f, 0.92f));
    }

    private bool ShouldShowPreBattleLoadoutPanel()
    {
        return IsCharacterSelectScene();
    }

    private void EnsurePreBattleLoadoutPanel()
    {
        if (!ShouldShowPreBattleLoadoutPanel()) return;

        if (preBattleLoadoutPanelRoot == null)
        {
            var panelGo = new GameObject("PreBattleLoadoutPanel_Auto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelGo.transform.SetParent(transform, false);
            preBattleLoadoutPanelRoot = (RectTransform)panelGo.transform;
            preBattleLoadoutPanelRoot.anchorMin = new Vector2(1f, 0.5f);
            preBattleLoadoutPanelRoot.anchorMax = new Vector2(1f, 0.5f);
            preBattleLoadoutPanelRoot.pivot = new Vector2(1f, 0.5f);
            preBattleLoadoutPanelRoot.anchoredPosition = new Vector2(-24f, 0f);
            preBattleLoadoutPanelRoot.sizeDelta = new Vector2(560f, 500f);
            var bg = panelGo.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.10f, 0.18f, 0.94f);
            bg.raycastTarget = true;
        }

        if (!preBattleLoadoutPanelRoot.gameObject.activeSelf)
            preBattleLoadoutPanelRoot.gameObject.SetActive(true);

        var template = GetComponentInChildren<TextMeshProUGUI>(true);
        loadoutTitleText ??= EnsureMetaText(preBattleLoadoutPanelRoot, "LoadoutTitleText", 28f, TextAlignmentOptions.Midline,
                                            new Vector2(0f, 0.86f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                                            new Vector2(12f, 0f), new Vector2(-12f, -4f), "Pre-Battle Loadout");
        loadoutCharacterText ??= EnsureMetaText(preBattleLoadoutPanelRoot, "LoadoutCharacterText", 22f, TextAlignmentOptions.TopLeft,
                                                new Vector2(0f, 0.66f), new Vector2(1f, 0.86f), new Vector2(0f, 1f),
                                                new Vector2(16f, -4f), new Vector2(-16f, 0f), "Character: not selected");
        loadoutDiceText ??= EnsureMetaText(preBattleLoadoutPanelRoot, "LoadoutDiceText", 20f, TextAlignmentOptions.TopLeft,
                                           new Vector2(0f, 0.46f), new Vector2(1f, 0.66f), new Vector2(0f, 1f),
                                           new Vector2(16f, -4f), new Vector2(-16f, 0f), "Dice Focus: -");
        loadoutMagicText ??= EnsureMetaText(preBattleLoadoutPanelRoot, "LoadoutMagicText", 20f, TextAlignmentOptions.TopLeft,
                                            new Vector2(0f, 0.26f), new Vector2(1f, 0.46f), new Vector2(0f, 1f),
                                            new Vector2(16f, -4f), new Vector2(-16f, 0f), "Magic Focus: -");
        loadoutHintText ??= EnsureMetaText(preBattleLoadoutPanelRoot, "LoadoutHintText", 18f, TextAlignmentOptions.TopLeft,
                                           new Vector2(0f, 0.13f), new Vector2(1f, 0.26f), new Vector2(0f, 1f),
                                           new Vector2(16f, -2f), new Vector2(-16f, 0f), "Select character then start.");

        loadoutPrevDiceBtn ??= EnsureMetaButton(preBattleLoadoutPanelRoot, "LoadoutPrevDiceBtn", template, "< Dice",
                                                new Vector2(0.03f, 0.04f), new Vector2(0.17f, 0.12f), new Color(0.24f, 0.24f, 0.24f, 0.95f));
        loadoutNextDiceBtn ??= EnsureMetaButton(preBattleLoadoutPanelRoot, "LoadoutNextDiceBtn", template, "Dice >",
                                                new Vector2(0.18f, 0.04f), new Vector2(0.32f, 0.12f), new Color(0.24f, 0.40f, 0.34f, 0.95f));
        loadoutPrevMagicBtn ??= EnsureMetaButton(preBattleLoadoutPanelRoot, "LoadoutPrevMagicBtn", template, "< Magic",
                                                 new Vector2(0.34f, 0.04f), new Vector2(0.50f, 0.12f), new Color(0.24f, 0.24f, 0.24f, 0.95f));
        loadoutNextMagicBtn ??= EnsureMetaButton(preBattleLoadoutPanelRoot, "LoadoutNextMagicBtn", template, "Magic >",
                                                 new Vector2(0.51f, 0.04f), new Vector2(0.67f, 0.12f), new Color(0.28f, 0.32f, 0.50f, 0.95f));
        loadoutStartWorldBtn ??= EnsureMetaButton(preBattleLoadoutPanelRoot, "LoadoutStartWorldBtn", template, "Enter World",
                                                  new Vector2(0.69f, 0.04f), new Vector2(0.97f, 0.12f), new Color(0.32f, 0.48f, 0.34f, 0.95f));
    }

    private void RefreshPreBattleLoadoutUi()
    {
        if (!ShouldShowPreBattleLoadoutPanel())
        {
            HidePreBattleLoadoutPanel();
            return;
        }

        EnsurePreBattleLoadoutPanel();

        var ds = DataStream.I;
        var setting = ds?.GameSetting;
        if (ds == null || setting == null)
        {
            if (loadoutCharacterText != null) loadoutCharacterText.text = "Character: -";
            if (loadoutDiceText != null) loadoutDiceText.text = "Dice Focus: -";
            if (loadoutMagicText != null) loadoutMagicText.text = "Magic Focus: -";
            if (loadoutHintText != null) loadoutHintText.text = "Data stream missing.";
            SetTitleButtonState(loadoutPrevDiceBtn, false, "< Dice");
            SetTitleButtonState(loadoutNextDiceBtn, false, "Dice >");
            SetTitleButtonState(loadoutPrevMagicBtn, false, "< Magic");
            SetTitleButtonState(loadoutNextMagicBtn, false, "Magic >");
            SetTitleButtonState(loadoutStartWorldBtn, false, "Enter World");
            return;
        }

        BuildLoadoutOptions(ds);
        var changed = EnsureLoadoutPreferenceValid(setting);

        var selectedCharacterName = ds.PlayerAtt?.CharacterName;
        var selectedCharacterCid = ds.PlayerSaveData?.CID;
        var hasCharacter = string.IsNullOrWhiteSpace(selectedCharacterCid) == false && string.IsNullOrWhiteSpace(selectedCharacterName) == false;
        if (loadoutCharacterText != null)
        {
            loadoutCharacterText.text = hasCharacter
                                            ? $"Character: {selectedCharacterName} ({selectedCharacterCid})"
                                            : "Character: not selected";
        }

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
        {
            loadoutHintText.text = hasCharacter
                                       ? "Character selected. Adjust loadout and click Enter World."
                                       : "Click a character on the left first, then Enter World.";
        }

        SetTitleButtonState(loadoutPrevDiceBtn, _loadoutDiceOptions.Count > 1, "< Dice");
        SetTitleButtonState(loadoutNextDiceBtn, _loadoutDiceOptions.Count > 1, "Dice >");
        SetTitleButtonState(loadoutPrevMagicBtn, _loadoutMagicOptions.Count > 1, "< Magic");
        SetTitleButtonState(loadoutNextMagicBtn, _loadoutMagicOptions.Count > 1, "Magic >");
        SetTitleButtonState(loadoutStartWorldBtn, hasCharacter, "Enter World");

        if (changed)
            SaveSystemSever.I?.MarkDirty();
    }

    private static string BuildDicePreview(List<DiceType> diceOptions, int maxCount)
    {
        if (diceOptions == null || diceOptions.Count == 0) return "none";
        var count = Mathf.Clamp(maxCount, 1, 12);
        var sb = new StringBuilder();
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
            if (!string.Equals(data.f_ID, skillId, System.StringComparison.Ordinal)) continue;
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
                if (!string.Equals(_loadoutDiceOptions[i].ToString(), setting.LoadoutPreferredDiceType, System.StringComparison.Ordinal))
                    continue;
                hasDice = true;
                break;
            }

            if (!hasDice)
            {
                setting.LoadoutPreferredDiceType = _loadoutDiceOptions[0].ToString();
                changed = true;
            }
        }
        else if (!string.IsNullOrWhiteSpace(setting.LoadoutPreferredDiceType))
        {
            setting.LoadoutPreferredDiceType = string.Empty;
            changed = true;
        }

        if (_loadoutMagicOptions.Count > 0)
        {
            var hasMagic = false;
            for (var i = 0; i < _loadoutMagicOptions.Count; i++)
            {
                var data = _loadoutMagicOptions[i];
                if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
                if (!string.Equals(data.f_ID, setting.LoadoutPreferredMagicSkillId, System.StringComparison.Ordinal))
                    continue;
                hasMagic = true;
                break;
            }

            if (!hasMagic)
            {
                setting.LoadoutPreferredMagicSkillId = _loadoutMagicOptions[0].f_ID;
                changed = true;
            }
        }
        else if (!string.IsNullOrWhiteSpace(setting.LoadoutPreferredMagicSkillId))
        {
            setting.LoadoutPreferredMagicSkillId = string.Empty;
            changed = true;
        }

        return changed;
    }

    private void BindLoadoutButtons()
    {
        if (_loadoutButtonsBound) return;
        _loadoutButtonsBound = true;
        BindButton(loadoutPrevDiceBtn, OnLoadoutPrevDiceClicked);
        BindButton(loadoutNextDiceBtn, OnLoadoutNextDiceClicked);
        BindButton(loadoutPrevMagicBtn, OnLoadoutPrevMagicClicked);
        BindButton(loadoutNextMagicBtn, OnLoadoutNextMagicClicked);
        BindButton(loadoutStartWorldBtn, OnLoadoutStartWorldClicked);
    }

    private void UnbindLoadoutButtons()
    {
        if (!_loadoutButtonsBound) return;
        _loadoutButtonsBound = false;
        UnbindButton(loadoutPrevDiceBtn, OnLoadoutPrevDiceClicked);
        UnbindButton(loadoutNextDiceBtn, OnLoadoutNextDiceClicked);
        UnbindButton(loadoutPrevMagicBtn, OnLoadoutPrevMagicClicked);
        UnbindButton(loadoutNextMagicBtn, OnLoadoutNextMagicClicked);
        UnbindButton(loadoutStartWorldBtn, OnLoadoutStartWorldClicked);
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
        var ds = DataStream.I;
        var setting = ds?.GameSetting;
        if (setting == null) return;
        if (_loadoutDiceOptions.Count <= 1) return;

        var index = 0;
        for (var i = 0; i < _loadoutDiceOptions.Count; i++)
        {
            if (!string.Equals(_loadoutDiceOptions[i].ToString(), setting.LoadoutPreferredDiceType, System.StringComparison.Ordinal))
                continue;
            index = i;
            break;
        }

        index = (index + delta + _loadoutDiceOptions.Count) % _loadoutDiceOptions.Count;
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
        var ds = DataStream.I;
        var setting = ds?.GameSetting;
        if (setting == null) return;
        if (_loadoutMagicOptions.Count <= 1) return;

        var index = 0;
        for (var i = 0; i < _loadoutMagicOptions.Count; i++)
        {
            var data = _loadoutMagicOptions[i];
            if (data == null || string.IsNullOrWhiteSpace(data.f_ID)) continue;
            if (!string.Equals(data.f_ID, setting.LoadoutPreferredMagicSkillId, System.StringComparison.Ordinal))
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
        var ds = DataStream.I;
        var player = ds?.PlayerAtt;
        if (player == null)
        {
            if (loadoutHintText != null)
                loadoutHintText.text = "Please select a character before entering world.";
            return;
        }

        Init(player);
        SaveSystemSever.I?.Save(force: true);

        var flow = _flow ?? GlobalUIManager?.SceneFlow;
        if (flow == null)
        {
            Debug.LogError("[Loadout] SceneFlow is null, cannot enter world.");
            return;
        }

        flow.LoadScene(AppScene.World);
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

    private static TMP_Text EnsureMetaText(Transform parent, string name, float fontSize, TextAlignmentOptions alignment,
                                           Vector2         anchorMin, Vector2 anchorMax, Vector2 pivot,
                                           Vector2         offsetMin, Vector2 offsetMax, string defaultText)
    {
        var rect = EnsureMetaRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var text = rect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        if (text.color.a <= 0.001f)
            text.color = Color.white;
        if (string.IsNullOrWhiteSpace(text.text))
            text.text = defaultText;
        return text;
    }

    private static TitleBtn EnsureMetaButton(Transform parent, string name, TMP_Text template, string label, Vector2 anchorMin,
                                             Vector2         anchorMax,
                                             Color           color)
    {
        var rect = EnsureMetaRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var image = rect.GetComponent<Image>();
        if (image == null) image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        var button = rect.GetComponent<Button>();
        if (button == null) button = rect.gameObject.AddComponent<Button>();

        var titleBtn = rect.GetComponent<TitleBtn>();
        if (titleBtn == null) titleBtn = rect.gameObject.AddComponent<TitleBtn>();
        titleBtn.self = button;
        titleBtn.Text = EnsureMetaButtonText(rect, template, label);
        return titleBtn;
    }

    private static TMP_Text EnsureMetaButtonText(RectTransform buttonRect, TMP_Text template, string label)
    {
        var textRect = buttonRect.Find("Text") as RectTransform;
        if (textRect == null)
        {
            var textGo = new GameObject("Text", typeof(RectTransform));
            textRect = textGo.GetComponent<RectTransform>();
            textRect.SetParent(buttonRect, false);
        }

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(4f, 2f);
        textRect.offsetMax = new Vector2(-4f, -2f);

        if (textRect.GetComponent<CanvasRenderer>() == null)
            textRect.gameObject.AddComponent<CanvasRenderer>();
        var text = textRect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.alignment = TextAlignmentOptions.Midline;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        text.fontSize = 16f;
        if (template != null)
        {
            text.font = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
            text.color = template.color;
        }
        else
        {
            text.color = Color.white;
        }

        return text;
    }

    private static RectTransform EnsureMetaRect(Transform parent, string name)
    {
        var existing = parent.Find(name) as RectTransform;
        if (existing != null) return existing;
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }
}
