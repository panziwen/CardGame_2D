using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MetaUnlockPanel : BaseUI
{
    // ────────────────────────── 常量 ──────────────────────────
    private static readonly DiceType[] DiceUnlockOrder = { DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };

    private static readonly DiceType[] DiceAllOrder =
        { DiceType.D4, DiceType.D6, DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };

    // ────────────────────────── 序列化字段 ────────────────────
    [Header("Panel Root")] [SerializeField]
    private RectTransform panelRoot;

    [Header("Summary Texts")] [SerializeField]
    private TMP_Text metaCurrencyText;

    [SerializeField] private TMP_Text metaUnlockStatsText;

    [Header("Category Buttons")] [SerializeField]
    private TitleBtn unlockPlayerBtn;

    [SerializeField] private TitleBtn unlockMagicBtn;
    [SerializeField] private TitleBtn unlockDiceBtn;
    [SerializeField] private TitleBtn backFromMetaBtn;

    [Header("Sub-Panels")] [FoldoutGroup("Panel")]
    public CharacterUnlockPanel CharacterPanel;

    [FoldoutGroup("Panel")] public DiceUnlockPanel   DicePanel;
    [FoldoutGroup("Panel")] public MigicUnlockPanel  MigicPanel;
    [FoldoutGroup("Panel")] public TicketUnlockPanel ticketPanel;

    // ────────────────────────── 运行时状态 ────────────────────
    private GameSceneInterfaceNotInGame _owner;
    private MetaUnlockCategory          _category = MetaUnlockCategory.Characters;
    private bool                        _bound;

    // CharacterUnlockPanel 依赖此字段驱动分页
    public CusValue pageIndex = new();

    // ────────────────────────── 生命周期 ──────────────────────
    public void BindOwner(GameSceneInterfaceNotInGame owner)
    {
        _owner = owner;
    }

    public void ResetStateForEnter()
    {
        _category = MetaUnlockCategory.Characters;
    }

    public void FirstEnterMetaUnlockPanel()
    {
        unlockPlayerBtn?.self?.onClick.Invoke();
    }

    // ────────────────────────── 显示/隐藏 ─────────────────────
    public void EnsureMetaUnlockPanel()
    {
        if (!ShouldShow())
        {
            HideMetaUnlockPanel();
            return;
        }

        if (panelRoot != null)
            panelRoot.gameObject.SetActive(true);

        ValidateBindings();
    }

    public void HideMetaUnlockPanel()
    {
        if (panelRoot != null)
            panelRoot.gameObject.SetActive(false);
    }

    private void HideAllSubPanels()
    {
        CharacterPanel?.Hide();
        DicePanel?.Hide();
        MigicPanel?.Hide();
        ticketPanel?.Hide();
    }

    // ────────────────────────── UI 刷新 ──────────────────────
    public void RefreshMetaUnlockUi()
    {
        if (!ShouldShow())
        {
            HideMetaUnlockPanel();
            return;
        }

        EnsureMetaUnlockPanel();

        var ds   = DataStream.I;
        var meta = ds?.MetaProgress;
        var op   = ResolveOp();

        if (ds == null || meta == null)
        {
            ApplyFallbackState();
            return;
        }

        // 顶栏：货币 + 统计
        ApplySummaryTexts(BuildCurrencyLine(ds, meta), BuildStatsLine(meta, op));
        // 分类按钮标签
        ApplyTabButtons(meta);
        // 详情区
        ApplyDetailText(BuildDetailText(ds, meta, _category));
        // 奖励摘要
        var reward = BuildRewardSummary(ds.WorldProgress, meta);
        if (!string.IsNullOrEmpty(reward))
            AppendRewardSummary(reward);
    }

    private void ApplyFallbackState()
    {
        ApplySummaryTexts("Fate - | Trophy -", "Unlock -");
        SetBtnState(unlockPlayerBtn, false, "Characters");
        SetBtnState(unlockDiceBtn,   false, "Dice");
        SetBtnState(unlockMagicBtn,  false, "Magic");
        SetBtnState(backFromMetaBtn, true,  "Back");
    }

    private void ApplySummaryTexts(string currency, string stats)
    {
        if (metaCurrencyText    != null) metaCurrencyText.text    = currency;
        if (metaUnlockStatsText != null) metaUnlockStatsText.text = stats;
    }

    private void ApplyDetailText(string text)
    {
        // 直接拼到 stats text 尾部（保持原有行为）
        if (metaUnlockStatsText != null)
            metaUnlockStatsText.text = text;
    }

    private void AppendRewardSummary(string reward)
    {
        if (metaUnlockStatsText != null && !string.IsNullOrEmpty(reward))
            metaUnlockStatsText.text += $"\n\n{reward}";
    }

    // ────────────────────────── 分类标签 ──────────────────────
    private void ApplyTabButtons(SaveSystemClass.MetaProgressSaveData meta)
    {
        var unlockedChars = AsSet(meta.UnlockedCharacterCids);
        var unlockedMagic = AsSet(meta.UnlockedMagicSkillIds);
        var unlockedDice  = AsSet(meta.UnlockedDiceTypes);

        var (charOwned, charTotal) = CharacterOwnershipCounts(unlockedChars);
        var diceOwned = CountOwned(DiceAllOrder, unlockedDice);
        var (magicOwned, magicTotal) = MagicOwnershipCounts(unlockedMagic);

        SetBtnState(unlockPlayerBtn, true,
                    TabLabel("Characters", _category == MetaUnlockCategory.Characters, charOwned, charTotal));
        SetBtnState(unlockDiceBtn, true,
                    TabLabel("Dice", _category == MetaUnlockCategory.Dice, diceOwned, DiceAllOrder.Length));
        SetBtnState(unlockMagicBtn, true,
                    TabLabel("Magic", _category == MetaUnlockCategory.Magic, magicOwned, magicTotal));
        SetBtnState(backFromMetaBtn, true, "Back");
    }

    // ────────────────────────── 详情文本 ──────────────────────
    private string BuildDetailText(DataStream ds, SaveSystemClass.MetaProgressSaveData meta, MetaUnlockCategory cat)
    {
        return cat switch
        {
            MetaUnlockCategory.Characters => CharacterDetail(ds, meta),
            MetaUnlockCategory.Dice       => DiceDetail(ds, meta),
            MetaUnlockCategory.Magic      => MagicDetail(ds, meta),
            _                             => "No unlock data."
        };
    }

    private string CharacterDetail(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        var next = FindNextLockedCharacter(DBTool.AllPlayerData, meta)
                   ?? FindNextLockedCharacter(DBTool.AllNpcData, meta);
        if (next == null) return "Characters: all unlocked.";
        var can = ds.CanUnlockCharacter(next.f_CID, out var need);
        return $"Next: {NameOf(next)} ({need})\nClick [Characters] to unlock.";
    }

    private string DiceDetail(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        if (!TryNextLockedDice(meta, out var next)) return "Dice: all unlocked.";
        var can = ds.CanUnlockDiceType(next, out var need);
        return $"Next: {next} ({need})\nClick [Dice] to unlock.";
    }

    private string MagicDetail(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        var next = FindNextLockedMagic(meta);
        if (next == null) return "Magic: all unlocked.";
        var can = ds.CanUnlockMagicSkill(next.f_ID, out var need);
        return $"Next: {NameOf(next)} ({need})\nClick [Magic] to unlock.";
    }

    // ────────────────────────── 按钮点击 ──────────────────────
    private void OnUnlockPlayerClicked()
    {
        HideAllSubPanels();
        if (_category != MetaUnlockCategory.Characters)
        {
            _category = MetaUnlockCategory.Characters;
            RefreshMetaUnlockUi();
        }

        CharacterPanel.Init(this);
    }

    private void OnUnlockMagicClicked()
    {
        HideAllSubPanels();
        if (_category != MetaUnlockCategory.Magic)
        {
            _category = MetaUnlockCategory.Magic;
            RefreshMetaUnlockUi();
        }

        MigicPanel.Show();
    }

    private void OnUnlockDiceClicked()
    {
        HideAllSubPanels();
        if (_category != MetaUnlockCategory.Dice)
        {
            _category = MetaUnlockCategory.Dice;
            RefreshMetaUnlockUi();
        }

        DicePanel.Show();
    }

    private void OnBackFromMetaClicked()
    {
        HideMetaUnlockPanel();
        _owner?.HandleMetaBackFromPanel();
    }

    // ────────────────────────── 绑定管理 ──────────────────────
    public void BindMetaButtons()
    {
        if (_bound) return;
        _bound = true;
        Bind(unlockPlayerBtn, OnUnlockPlayerClicked);
        Bind(unlockMagicBtn,  OnUnlockMagicClicked);
        Bind(unlockDiceBtn,   OnUnlockDiceClicked);
        Bind(backFromMetaBtn, OnBackFromMetaClicked);
    }

    public void UnbindMetaButtons()
    {
        if (!_bound) return;
        _bound = false;
        Unbind(unlockPlayerBtn, OnUnlockPlayerClicked);
        Unbind(unlockMagicBtn,  OnUnlockMagicClicked);
        Unbind(unlockDiceBtn,   OnUnlockDiceClicked);
        Unbind(backFromMetaBtn, OnBackFromMetaClicked);
    }

    private static void Bind(TitleBtn btn, UnityAction action)
    {
        if (btn?.self == null) return;
        btn.self.onClick.RemoveListener(action);
        btn.self.onClick.AddListener(action);
    }

    private static void Unbind(TitleBtn btn, UnityAction action)
    {
        if (btn?.self == null) return;
        btn.self.onClick.RemoveListener(action);
    }

    // ────────────────────────── 辅助方法 ──────────────────────

    private bool ShouldShow() => _owner != null && _owner.IsMetaUnlockSceneForMetaPanel();

    private GameOperation ResolveOp()
    {
        if (_owner != null)
            return _owner.ResolveGameOperationForMetaPanel();
        if (GameManager.TryGetExisting(out var m) && m?.gameOperation != null)
            return m.gameOperation;
        return null;
    }

    private void ValidateBindings()
    {
        if (panelRoot       == null || metaCurrencyText == null || metaUnlockStatsText == null ||
            unlockPlayerBtn == null || unlockMagicBtn   == null || unlockDiceBtn == null || backFromMetaBtn == null)
            Debug.LogError("[MetaUnlock] Missing serialized bindings — some UI elements won't display.");
    }

    private static HashSet<string> AsSet(List<string> list) =>
        new(list ?? new List<string>());

    private static string NameOf(CharacterData d) =>
        string.IsNullOrWhiteSpace(d?.f_CharacterName) ? d?.f_CID ?? "?" : d.f_CharacterName;

    private static string NameOf(SkillData d) =>
        string.IsNullOrWhiteSpace(d?.f_SkillName) ? d?.f_ID ?? "?" : d.f_SkillName;

    private static string TabLabel(string label, bool selected, int owned, int total) =>
        $"{(selected ? "[*]" : "[ ]")} {label} {Mathf.Max(0, owned)}/{Mathf.Max(0, total)}";

    private static void SetBtnState(TitleBtn btn, bool interactable, string label)
    {
        if (btn      == null) return;
        if (btn.Text != null) btn.Text.text = label;
        if (btn.self == null) btn.self      = btn.GetComponent<Button>();
        if (btn.self == null) return;
        btn.self.enabled      = true;
        btn.self.interactable = interactable;
    }

    // ────────────────────────── 文本构建 ──────────────────────

    private static string BuildCurrencyLine(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        var fate   = Mathf.Max(0, meta.FatePointBalance);
        var trophy = Mathf.Max(0, meta.Trophies?.Count ?? 0);
        var ticket = Mathf.Max(0, meta.ChallengeUnlockTickets);
        return $"Fate {fate} | Trophy {trophy} | Ticket {ticket}";
    }

    private static string BuildStatsLine(SaveSystemClass.MetaProgressSaveData meta, GameOperation op)
    {
        var wl = $"W/L/D {meta.TotalTableWin}/{meta.TotalTableLose}/{meta.TotalTableDraw}";
        var fs = $"Fate {meta.FatePointLifetimeEarned}/{meta.FatePointLifetimeSpent}";
        var ul = $"Unlock {meta.TotalUnlockCount} (Auto {meta.AutoUnlockCount})";
        var mode = op == null
                       ? "Persona Unlock"
                       : $"Fate {(op.EnableFatePointSystem ? "ON" : "OFF")} Cost {(op.EnableFateUnlockCost ? "ON" : "OFF")}" +
                         $" Ticket {(op.EnableFateTicketExchange ? "ON" : "OFF")}" +
                         $" Lock M{(op.RestrictMagicByUnlock ? "ON" : "OFF")} D{(op.RestrictDiceByUnlock ? "ON" : "OFF")}" +
                         $" Auto {(op.EnableAutoUnlockByCurrency ? "ON" : "OFF")}";
        return $"{ul} | {wl}\n{fs}\nMode: {mode}";
    }

    private static (int owned, int total) CharacterOwnershipCounts(HashSet<string> unlocked)
    {
        var all   = new List<CharacterData>();
        var total = 0;
        var owned = 0;
        foreach (var list in new[] { DBTool.AllPlayerData, DBTool.AllNpcData })
        {
            if (list == null) continue;
            foreach (var d in list)
            {
                if (d == null || string.IsNullOrEmpty(d.f_CID) || d.IsBoss()) continue;
                total++;
                if (unlocked.Contains(d.f_CID)) owned++;
            }
        }

        return (owned, total);
    }

    private static (int owned, int total) MagicOwnershipCounts(HashSet<string> unlocked)
    {
        var src = DBTool.AllMagicSkillSkillData;
        if (src == null) return (0, 0);
        var ids = new HashSet<string>();
        var own = 0;
        foreach (var s in src)
        {
            if (s == null || string.IsNullOrEmpty(s.f_ID)) continue;
            ids.Add(s.f_ID);
            if (unlocked.Contains(s.f_ID)) own++;
        }

        return (own, ids.Count);
    }

    private static int CountOwned(DiceType[] order, HashSet<string> unlocked)
    {
        if (order == null || unlocked == null || unlocked.Count == 0) return 0;
        var c = 0;
        foreach (var d in order)
        {
            if (unlocked.Contains(d.ToString())) c++;
        }

        return c;
    }

    private static string BuildRewardSummary(SaveSystemClass.WorldProgressSaveData wp,
                                             SaveSystemClass.MetaProgressSaveData  meta)
    {
        var lines = new List<string>(4);
        if (meta != null)
        {
            if (meta.LastBattleObsessionGain > 0) lines.Add("Persona resonance increased.");
            if (!string.IsNullOrEmpty(meta.LastBattleTrophySummary)) lines.Add(meta.LastBattleTrophySummary);
            if (meta.LastBattleFatePointGain > 0 || !string.IsNullOrEmpty(meta.LastBattleFateSummary))
                lines.Add(meta.LastBattleFateSummary);
            if (!string.IsNullOrEmpty(meta.LastBattleChallengeSummary)) lines.Add(meta.LastBattleChallengeSummary);
        }

        if (wp != null && wp.LastChapterTo > wp.LastChapterFrom)
            lines.Add($"Chapter {Mathf.Max(1, wp.LastChapterFrom)} → {Mathf.Max(1, wp.LastChapterTo)}");
        return lines.Count > 0 ? string.Join("\n", lines) : string.Empty;
    }

    // ────────────────────────── 下一个解锁目标查询 ──────────────

    private static CharacterData FindNextLockedCharacter(List<CharacterData>                  source,
                                                         SaveSystemClass.MetaProgressSaveData meta)
    {
        if (source == null || meta == null) return null;
        var           unlocked = AsSet(meta.UnlockedCharacterCids);
        CharacterData best     = null;
        foreach (var d in source)
        {
            if (d    == null || string.IsNullOrEmpty(d.f_CID) || d.IsBoss() || unlocked.Contains(d.f_CID)) continue;
            if (best == null || string.CompareOrdinal(d.f_CID, best.f_CID) < 0) best = d;
        }

        return best;
    }

    private static SkillData FindNextLockedMagic(SaveSystemClass.MetaProgressSaveData meta)
    {
        var src = DBTool.AllMagicSkillSkillData;
        if (src == null || meta == null) return null;
        var       unlocked = AsSet(meta.UnlockedMagicSkillIds);
        SkillData best     = null;
        foreach (var s in src)
        {
            if (s    == null || string.IsNullOrEmpty(s.f_ID) || unlocked.Contains(s.f_ID)) continue;
            if (best == null || string.CompareOrdinal(s.f_ID, best.f_ID) < 0) best = s;
        }

        return best;
    }

    private static bool TryNextLockedDice(SaveSystemClass.MetaProgressSaveData meta, out DiceType next)
    {
        next = DiceType.D4;
        if (meta == null) return false;
        var unlocked = AsSet(meta.UnlockedDiceTypes);
        foreach (var d in DiceUnlockOrder)
        {
            if (unlocked.Contains(d.ToString())) continue;
            next = d;
            return true;
        }

        return false;
    }

    // ────────────────────────── 分类 ──────────────────────────
    private enum MetaUnlockCategory
    {
        Characters,
        Dice,
        Magic
    }
}
