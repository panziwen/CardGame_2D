using System;
using System.Collections.Generic;
using System.Text;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MetaUnlockPanel : BaseUI
{
    private static readonly DiceType[] DiceUnlockOrder = { DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };

    private static readonly DiceType[] DiceAllOrder =
        { DiceType.D4, DiceType.D6, DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };

    [Header("Meta Progress / Unlock")] [SerializeField]
    private RectTransform panelRoot;

    [SerializeField]                  private TMP_Text metaCurrencyText;
    [SerializeField]                  private TMP_Text metaUnlockStatsText;
    [SerializeField]                  private TitleBtn unlockPlayerBtn;
    [SerializeField]                  private TitleBtn unlockMagicBtn;
    [SerializeField]                  private TitleBtn unlockDiceBtn;
    [SerializeField]                  private TitleBtn buyTicketBtn;
    [SerializeField]                  private TitleBtn backFromMetaBtn;
    [FoldoutGroup("Panel")]           public  CharacterUnlockPanel CharacterPanel;
    [FoldoutGroup("Panel")]           public  DiceUnlockPanel DicePanel;
    [FoldoutGroup("Panel")]           public  MigicUnlockPanel MigicPanel;
    [FoldoutGroup("Panel")]           public  TicketUnlockPanel ticketPanel;
    [FoldoutGroup("ChangePagePanel")] public  TitleBtn nextBtn;
    [FoldoutGroup("ChangePagePanel")] public  TitleBtn previousBtn;
    [FoldoutGroup("ChangePagePanel")] public  TMP_Text pageText;
    [FoldoutGroup("ChangePagePanel")] public  CusValue pageIndex = new CusValue();
    [FoldoutGroup("ChangePagePanel")] private int pageMax = 1;
    private                                   bool _hasNextDiceUnlock;
    private                                   string _lastMetaActionMessage = string.Empty;
    private                                   bool _loggedMissingMetaUnlockBindings;
    private                                   bool _metaButtonsBound;
    private                                   MetaUnlockCategory _metaUnlockCategory = MetaUnlockCategory.Characters;
    private                                   DiceType _nextDiceUnlock;
    private                                   SkillData _nextMagicUnlock;
    private                                   CharacterData _nextNpcUnlock;
    private                                   CharacterData _nextPlayerUnlock;
    private                                   GameSceneInterfaceNotInGame _owner;

    public void BindOwner(GameSceneInterfaceNotInGame owner)
    {
        _owner = owner;
    }

    public void ResetStateForEnter()
    {
        _lastMetaActionMessage = string.Empty;
        _metaUnlockCategory    = MetaUnlockCategory.Characters;
    }

    private bool ShouldShowMetaUnlockPanel()
    {
        return _owner != null && _owner.IsMetaUnlockSceneForMetaPanel();
    }

    private GameOperation ResolveGameOperation()
    {
        if (_owner != null)
            return _owner.ResolveGameOperationForMetaPanel();

        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.gameOperation != null)
            return manager.gameOperation;
        return null;
    }

    private void OnBackFromMetaClicked()
    {
        // Close immediately so the button always has visible effect even if scene routing fails.
        HideMetaUnlockPanel();
        _owner?.HandleMetaBackFromPanel();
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

    private static void NormalizeTitleBtn(TitleBtn btn)
    {
        if (btn == null) return;
        btn.self ??= btn.GetComponent<Button>();
        btn.Text ??= btn.GetComponentInChildren<TMP_Text>(true);
    }

    public void RefreshMetaUnlockUi()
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
            ApplyMetaTexts("Fate - | Trophy -", "Unlock -");
            SetTitleButtonState(unlockPlayerBtn, false, "Characters");
            SetTitleButtonState(unlockDiceBtn,   false, "Dice");
            SetTitleButtonState(unlockMagicBtn,  false, "Magic");
            SetTitleButtonState(buyTicketBtn,    false, "Buy Ticket");
            SetTitleButtonState(backFromMetaBtn, true,  "Back");
            return;
        }

        ResolveNextUnlockTargets(meta);
        var trophyCount = Mathf.Max(0, meta.Trophies?.Count ?? 0);
        var fate = Mathf.Max(0, meta.FatePointBalance);
        var tickets = Mathf.Max(0, meta.ChallengeUnlockTickets);
        var currency = $"Fate {fate} | Trophy {trophyCount} | Ticket {tickets}";
        var ownedLine = BuildOwnedStatusLine(meta);
        var stats =
            $"Unlock {Mathf.Max(0, meta.TotalUnlockCount)} (Auto {Mathf.Max(0, meta.AutoUnlockCount)}) | W/L/D {Mathf.Max(0, meta.TotalTableWin)}/{Mathf.Max(0, meta.TotalTableLose)}/{Mathf.Max(0, meta.TotalTableDraw)}\n" +
            $"Fate Earn/Spend {Mathf.Max(0, meta.FatePointLifetimeEarned)}/{Mathf.Max(0, meta.FatePointLifetimeSpent)}\n{BuildUnlockModeLine(op)}";
        var detail = BuildMetaCategoryDetailText(ds, meta, _metaUnlockCategory);
        var reward = BuildRewardSummary(ds.WorldProgress, meta);
        if (!string.IsNullOrWhiteSpace(ownedLine))
            detail = $"{ownedLine}\n{detail}";
        if (!string.IsNullOrWhiteSpace(_lastMetaActionMessage))
            detail = $"{_lastMetaActionMessage}\n{detail}";
        var rewardAndDetail = string.IsNullOrWhiteSpace(reward) ? detail : $"{detail}\n\n{reward}";
        ApplyMetaTexts(currency, stats);

        var unlockedCharacters = new HashSet<string>(meta.UnlockedCharacterCids ?? new List<string>());
        var unlockedMagic      = new HashSet<string>(meta.UnlockedMagicSkillIds ?? new List<string>());
        var unlockedDice       = new HashSet<string>(meta.UnlockedDiceTypes     ?? new List<string>());

        var charTotal = CountUnlockableCharacters(DBTool.AllPlayerData) + CountUnlockableCharacters(DBTool.AllNpcData);
        var charOwned = CountOwnedCharacters(DBTool.AllPlayerData, unlockedCharacters) +
                        CountOwnedCharacters(DBTool.AllNpcData,    unlockedCharacters);
        var diceTotal  = DiceAllOrder.Length;
        var diceOwned  = CountOwnedDice(DiceAllOrder, unlockedDice);
        var magicTotal = CountUnlockableMagic(DBTool.AllMagicSkillSkillData);
        var magicOwned = CountOwnedMagic(DBTool.AllMagicSkillSkillData, unlockedMagic);

        SetTitleButtonState(unlockPlayerBtn, true,
                            BuildMetaTabLabel("Characters", _metaUnlockCategory == MetaUnlockCategory.Characters,
                                              charOwned,    charTotal));
        SetTitleButtonState(unlockDiceBtn, true,
                            BuildMetaTabLabel("Dice", _metaUnlockCategory == MetaUnlockCategory.Dice, diceOwned,
                                              diceTotal));
        SetTitleButtonState(unlockMagicBtn, true,
                            BuildMetaTabLabel("Magic", _metaUnlockCategory == MetaUnlockCategory.Magic, magicOwned,
                                              magicTotal));
        ApplyTicketButtonState(ds, meta);
        SetTitleButtonState(backFromMetaBtn, true, "Back");
    }

    public void FirstEnterMetaUnlockPanel()
    {
        unlockPlayerBtn?.self?.onClick.Invoke();
    }

    private void ApplyTicketButtonState(DataStream ds, SaveSystemClass.MetaProgressSaveData meta)
    {
        if (buyTicketBtn == null) return;
        if (ds == null || meta == null)
        {
            SetTitleButtonState(buyTicketBtn, false, "Buy Ticket");
            return;
        }

        var op = ResolveGameOperation();
        if (op == null || !op.EnableFatePointSystem || !op.EnableFateTicketExchange)
        {
            SetTitleButtonState(buyTicketBtn, false, "Ticket Exchange OFF");
            return;
        }

        var cost   = ds.GetFateTicketCost();
        var label  = cost > 0 ? $"Buy Ticket (-{cost})" : "Buy Ticket";
        var canBuy = ds.CanBuyChallengeTicket(out _);
        SetTitleButtonState(buyTicketBtn, canBuy, label);
    }

    private static string BuildMetaTabLabel(string label, bool selected, int owned, int total)
    {
        var prefix = selected ? "[*] " : "[ ] ";
        return $"{prefix}{label} {Mathf.Max(0, owned)}/{Mathf.Max(0, total)}";
    }

    private string BuildMetaCategoryDetailText(DataStream         ds, SaveSystemClass.MetaProgressSaveData meta,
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
        var name = string.IsNullOrWhiteSpace(_nextMagicUnlock.f_SkillName)
                       ? _nextMagicUnlock.f_ID
                       : _nextMagicUnlock.f_SkillName;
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

    private static string BuildUnlockModeLine(GameOperation op)
    {
        if (op == null) return "Mode: Persona Unlock";
        return
            $"Mode: Persona Unlock | Fate {(op.EnableFatePointSystem ? "ON" : "OFF")} | FateCost {(op.EnableFateUnlockCost ? "ON" : "OFF")} | TicketExchange {(op.EnableFateTicketExchange ? "ON" : "OFF")} | MagicLock {(op.RestrictMagicByUnlock ? "ON" : "OFF")} | DiceLock {(op.RestrictDiceByUnlock ? "ON" : "OFF")} | AutoUnlock {(op.EnableAutoUnlockByCurrency ? "ON" : "OFF")}";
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
            if (!string.IsNullOrWhiteSpace(meta.LastBattleChallengeSummary))
                lines.Add(meta.LastBattleChallengeSummary);
        }

        if (wp != null && wp.LastChapterTo > wp.LastChapterFrom)
            lines.Add($"Chapter progress {Mathf.Max(1, wp.LastChapterFrom)} -> {Mathf.Max(1, wp.LastChapterTo)}");

        if (lines.Count == 0) return "Recent reward: -";
        return string.Join("\n", lines);
    }

    private void ApplyMetaTexts(string currency, string stats)
    {
        if (metaCurrencyText    != null) metaCurrencyText.text    = currency;
        if (metaUnlockStatsText != null) metaUnlockStatsText.text = stats;

        EnsureMetaSummaryTextIfNeeded();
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

    public void BindMetaButtons()
    {
        if (_metaButtonsBound) return;
        _metaButtonsBound = true;
        BindButton(unlockPlayerBtn, OnUnlockPlayerClicked);
        BindButton(unlockMagicBtn,  OnUnlockMagicClicked);
        BindButton(unlockDiceBtn,   OnUnlockDiceClicked);
        BindButton(buyTicketBtn,    OnBuyTicketClicked);
        BindButton(backFromMetaBtn, OnBackFromMetaClicked);
    }

    public void UnbindMetaButtons()
    {
        if (!_metaButtonsBound) return;
        _metaButtonsBound = false;
        UnbindButton(unlockPlayerBtn, OnUnlockPlayerClicked);
        UnbindButton(unlockMagicBtn,  OnUnlockMagicClicked);
        UnbindButton(unlockDiceBtn,   OnUnlockDiceClicked);
        UnbindButton(buyTicketBtn,    OnBuyTicketClicked);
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

    #region ButtonClick

    private void OnUnlockPlayerClicked()
    {
        HideAllPanel();
        if (_metaUnlockCategory != MetaUnlockCategory.Characters)
        {
            _metaUnlockCategory = MetaUnlockCategory.Characters;
            RefreshMetaUnlockUi();
        }

        CharacterPanel.Init(this);
        pageIndex.Value = 0;
        pageMax            = CharacterPanel.GetUnlockPageCount();
        RefreshPageText();
    }

    //
    private void OnUnlockMagicClicked()
    {
        HideAllPanel();
        if (_metaUnlockCategory != MetaUnlockCategory.Magic)
        {
            _metaUnlockCategory = MetaUnlockCategory.Magic;
            RefreshMetaUnlockUi();
        }

        TryUnlockNextMagic();
    }

    private void TryUnlockNextMagic()
    {
        #region old

        //
        // var ds   = DataStream.I;
        // var meta = ds?.MetaProgress;
        // if (ds == null || meta == null) return;
        //
        // ResolveNextUnlockTargets(meta);
        // if (_nextMagicUnlock == null)
        // {
        //     _lastMetaActionMessage = "Magic unlock: all unlocked.";
        //     RefreshMetaUnlockUi();
        //     return;
        // }
        //
        // var req        = ds.GetMagicUnlockRequirement(_nextMagicUnlock.f_ID);
        // var usedTicket = !req.IsSatisfied(meta) && meta.ChallengeUnlockTickets > 0;
        // if (!ds.TryUnlockMagicSkill(_nextMagicUnlock.f_ID))
        // {
        //     ds.CanUnlockMagicSkill(_nextMagicUnlock.f_ID, out var needText);
        //     _lastMetaActionMessage = $"Magic unlock failed: {needText}";
        // }
        // else
        // {
        //     var costNote   = req.FateCost > 0 ? $" (Fate -{req.FateCost})" : string.Empty;
        //     var ticketNote = usedTicket ? " (Ticket -1)" : string.Empty;
        //     _lastMetaActionMessage =
        //         $"Unlocked Magic: {_nextMagicUnlock.f_SkillName ?? _nextMagicUnlock.f_ID}{costNote}{ticketNote}";
        // }
        //
        // SaveSystemSever.I?.Save(true);
        // RefreshMetaUnlockUi();

        #endregion

        MigicPanel.Show();
    }

    //
    private void OnUnlockDiceClicked()
    {
        HideAllPanel();
        if (_metaUnlockCategory != MetaUnlockCategory.Dice)
        {
            _metaUnlockCategory = MetaUnlockCategory.Dice;
            RefreshMetaUnlockUi();
        }

        TryUnlockNextDice();
    }

    private void TryUnlockNextDice()
    {
        #region old

        // var ds   = DataStream.I;
        // var meta = ds?.MetaProgress;
        // if (ds == null || meta == null) return;
        //
        // ResolveNextUnlockTargets(meta);
        // if (!_hasNextDiceUnlock)
        // {
        //     _lastMetaActionMessage = "Dice unlock: all unlocked.";
        //     RefreshMetaUnlockUi();
        //     return;
        // }
        //
        // var req        = ds.GetDiceUnlockRequirement(_nextDiceUnlock);
        // var usedTicket = !req.IsSatisfied(meta) && meta.ChallengeUnlockTickets > 0;
        // if (!ds.TryUnlockDiceType(_nextDiceUnlock))
        // {
        //     ds.CanUnlockDiceType(_nextDiceUnlock, out var needText);
        //     _lastMetaActionMessage = $"Dice unlock failed: {needText}";
        // }
        // else
        // {
        //     var costNote   = req.FateCost > 0 ? $" (Fate -{req.FateCost})" : string.Empty;
        //     var ticketNote = usedTicket ? " (Ticket -1)" : string.Empty;
        //     _lastMetaActionMessage = $"Unlocked Dice: {_nextDiceUnlock}{costNote}{ticketNote}";
        // }
        //
        // SaveSystemSever.I?.Save(true);
        // RefreshMetaUnlockUi();

        #endregion

        DicePanel.Show();
    }
    //

    private void OnBuyTicketClicked()
    {
        HideAllPanel();
        var ds = DataStream.I;
        if (ds == null)
            return;

        _lastMetaActionMessage = !ds.TryBuyChallengeTicket(out var message) ? $"Ticket buy failed: {message}" : message;

        SaveSystemSever.I?.Save(true);
        RefreshMetaUnlockUi();
    }

    #endregion

    private void EnsureMetaSummaryTextIfNeeded()
    {
        if (metaCurrencyText != null || metaUnlockStatsText != null)
            return;

        if (_loggedMissingMetaUnlockBindings) return;
        _loggedMissingMetaUnlockBindings = true;
        Debug.LogError("[MetaUnlock] Missing summary text bindings. Runtime UI creation is disabled.");
    }

    public void EnsureMetaUnlockPanel()
    {
        pageIndex = new CusValue();
        pageMax   = 1;
        BtnOnclickListener();
        if (!ShouldShowMetaUnlockPanel()) return;
        AutoResolveMetaUnlockBindings();
        if (panelRoot != null)
            panelRoot.gameObject.SetActive(true);

        var hasBindings = panelRoot           != null &&
                          metaCurrencyText    != null &&
                          metaUnlockStatsText != null &&
                          unlockPlayerBtn     != null &&
                          unlockMagicBtn      != null &&
                          unlockDiceBtn       != null &&
                          buyTicketBtn        != null &&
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

    private void BtnOnclickListener()
    {
        nextBtn.self.onClick.RemoveAllListeners();
        previousBtn.self.onClick.RemoveAllListeners();
        nextBtn.self.onClick.AddListener(() =>
        {
            if (pageIndex.ValueInt + 1 >= pageMax) return;
            pageIndex++;
            RefreshPageText();
        });
        previousBtn.self.onClick.AddListener(() =>
        {
            if (pageIndex.ValueInt - 1 < 0) return;
            pageIndex--;
            RefreshPageText();
        });
    }

    private void RefreshPageText()
    {
        pageText.text = $"{pageIndex.ValueInt + 1}/{pageMax}";
    }

    private void AutoResolveMetaUnlockBindings()
    {
        if (panelRoot == null)
        {
            panelRoot =   FindByName<RectTransform>(transform, "MetaUnlockPanel");
            panelRoot ??= FindByName<RectTransform>(transform, "MetaUnlockPanel_Auto");
        }

        if (panelRoot == null) return;

        metaCurrencyText    ??= FindByName<TMP_Text>(panelRoot, "MetaCurrencyText");
        metaUnlockStatsText ??= FindByName<TMP_Text>(panelRoot, "MetaUnlockStatsText");
        unlockPlayerBtn     ??= FindByName<TitleBtn>(panelRoot, "UnlockPlayerBtn");
        unlockMagicBtn      ??= FindByName<TitleBtn>(panelRoot, "UnlockMagicBtn");
        unlockDiceBtn       ??= FindByName<TitleBtn>(panelRoot, "UnlockDiceBtn");
        unlockDiceBtn       ??= FindByName<TitleBtn>(panelRoot, "UnlockNpcBtn");
        buyTicketBtn        ??= FindByName<TitleBtn>(panelRoot, "BuyTicketBtn");
        backFromMetaBtn     ??= FindByName<TitleBtn>(panelRoot, "BackFromMetaBtn");

        NormalizeTitleBtn(unlockPlayerBtn);
        NormalizeTitleBtn(unlockMagicBtn);
        NormalizeTitleBtn(unlockDiceBtn);
        NormalizeTitleBtn(buyTicketBtn);
        NormalizeTitleBtn(backFromMetaBtn);
    }

    public void HideMetaUnlockPanel()
    {
        if (panelRoot != null)
            panelRoot.gameObject.SetActive(false);
    }

    private void HideAllPanel()
    {
        CharacterPanel.Hide();
        DicePanel.Hide();
        MigicPanel.Hide();
        ticketPanel.Hide();
    }

    private enum MetaUnlockCategory
    {
        Characters,
        Dice,
        Magic
    }
}
