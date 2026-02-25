using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class MagicJokerPanel : BaseUI
{
    [Header("Root")] [SerializeField] private RectTransform panelRoot;

    [Header("Texts")] [SerializeField] private TMP_Text selectedMagicText;

    [SerializeField] private TMP_Text selectedMagicDescText;
    [SerializeField] private TMP_Text magicListText;
    [SerializeField] private TMP_Text reasonText;
    [SerializeField] private TMP_Text summaryText;

    [Header("Buttons")] [SerializeField] private TitleBtn prevMagicBtn;

    [SerializeField] private TitleBtn nextMagicBtn;
    [SerializeField] private TitleBtn useMagicBtn;
    [SerializeField] private TitleBtn useSmallJokerBtn;
    [SerializeField] private TitleBtn useBigJokerBtn;
    [SerializeField] private TitleBtn closeBtn;
    private                  bool     _listenersBound;
    private                  bool     _loggedMissingBindings;
    private                  bool     _loggedMissingSummaryBinding;

    private int _selectedMagicIndex;

    protected override void Init()
    {
        base.Init();
        EnsureRuntimeWiringIfNeeded();
        BindButtonListeners();
        Hide();
    }

    public override void Show()
    {
        EnsureRuntimeWiringIfNeeded();
        BindButtonListeners();
        base.Show();
        RefreshView();
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        UnbindButtonListeners();
    }

    public void RefreshView()
    {
        var player = DataStream.I?.PlayerAtt;
        if (player == null)
        {
            SetTexts(
                     "Selected: -",
                     "No player runtime.",
                     "Magic Cards: none",
                     "Unavailable: player runtime missing."
                    );
            SetButtonState(false, false, false, false, false, true);
            return;
        }

        var cards     = player.MagicCards;
        var cardCount = cards?.Count ?? 0;
        if (cardCount <= 0)
            _selectedMagicIndex = 0;
        else
            _selectedMagicIndex = Mathf.Clamp(_selectedMagicIndex, 0, cardCount - 1);

        var selectedTitle = BuildSelectedMagicTitle(player, cards, _selectedMagicIndex);
        var selectedDesc  = BuildSelectedMagicDesc(cards, _selectedMagicIndex);
        var listText      = BuildMagicList(cards, _selectedMagicIndex);
        var reason        = BuildAvailabilityReason(player, _selectedMagicIndex);
        SetTexts(selectedTitle, selectedDesc, listText, reason);

        var canMagic  = cardCount > 0 && player.CanUseMagicCardNow(_selectedMagicIndex);
        var canSmall  = player.CanUseJoker(JokerKind.Small);
        var canBig    = player.CanUseJoker(JokerKind.Big);
        var canSwitch = cardCount > 1;
        SetButtonState(canSwitch, canSwitch, canMagic, canSmall, canBig, true);
    }

    private void OnPrevMagicClicked()
    {
        var player = DataStream.I?.PlayerAtt;
        var count  = player?.MagicCardCount ?? 0;
        if (count <= 0) return;
        _selectedMagicIndex = (_selectedMagicIndex - 1 + count) % count;
        RefreshView();
    }

    private void OnNextMagicClicked()
    {
        var player = DataStream.I?.PlayerAtt;
        var count  = player?.MagicCardCount ?? 0;
        if (count <= 0) return;
        _selectedMagicIndex = (_selectedMagicIndex + 1) % count;
        RefreshView();
    }

    private void OnUseMagicClicked()
    {
        var player = DataStream.I?.PlayerAtt;
        if (player == null) return;
        if (!player.TryUseMagicCard(_selectedMagicIndex))
        {
            RefreshView();
            return;
        }

        var count = player.MagicCardCount;
        if (count <= 0) _selectedMagicIndex = 0;
        else _selectedMagicIndex            = Mathf.Clamp(_selectedMagicIndex, 0, count - 1);

        RefreshView();
        GlobalUIManager?.gamePanel_InGame?.RequestRefresh();
    }

    private void OnUseSmallJokerClicked()
    {
        TryUseJoker(JokerKind.Small);
    }

    private void OnUseBigJokerClicked()
    {
        TryUseJoker(JokerKind.Big);
    }

    private void OnCloseClicked()
    {
        GlobalUIManager?.Close(SceneInterfacePanel.MagicJokerPanel);
    }

    private void TryUseJoker(JokerKind kind)
    {
        var player = DataStream.I?.PlayerAtt;
        if (player == null) return;
        if (!player.TryUseJokerCard(kind))
        {
            RefreshView();
            return;
        }

        RefreshView();
        GlobalUIManager?.gamePanel_InGame?.RequestRefresh();
    }

    private void SetTexts(string selectedTitle, string selectedDesc, string list, string reason)
    {
        if (selectedMagicText     != null) selectedMagicText.text     = selectedTitle;
        if (selectedMagicDescText != null) selectedMagicDescText.text = selectedDesc;
        if (magicListText         != null) magicListText.text         = list;
        if (reasonText            != null) reasonText.text            = reason;

        EnsureSummaryTextIfNeeded();
        if (summaryText != null)
            summaryText.text = $"{selectedTitle}\n{selectedDesc}\n{list}\n{reason}";
    }

    private void SetButtonState(bool canPrev, bool canNext, bool canMagic, bool canSmall, bool canBig, bool canClose)
    {
        SetButtonInteractable(prevMagicBtn,     canPrev);
        SetButtonInteractable(nextMagicBtn,     canNext);
        SetButtonInteractable(useMagicBtn,      canMagic);
        SetButtonInteractable(useSmallJokerBtn, canSmall);
        SetButtonInteractable(useBigJokerBtn,   canBig);
        SetButtonInteractable(closeBtn,         canClose);
    }

    private static void SetButtonInteractable(TitleBtn btn, bool enabled)
    {
        if (btn?.self == null) return;
        btn.self.interactable = enabled;
        btn.self.enabled      = true;
    }

    private static string BuildSelectedMagicTitle(CharacterAttribute player, List<SkillData> cards, int selectedIndex)
    {
        var count = cards?.Count ?? 0;
        if (count <= 0) return "Selected: none";

        var index    = Mathf.Clamp(selectedIndex, 0, count - 1);
        var card     = cards[index];
        var cardName = string.IsNullOrWhiteSpace(card?.f_SkillName) ? $"Card {index + 1}" : card.f_SkillName;
        var cost     = player != null ? player.GetMagicMomentumCost(index) : 0;
        return cost > 0
                   ? $"Selected [{index + 1}/{count}]: {cardName} (M-{cost})"
                   : $"Selected [{index + 1}/{count}]: {cardName}";
    }

    private static string BuildSelectedMagicDesc(List<SkillData> cards, int selectedIndex)
    {
        var count = cards?.Count ?? 0;
        if (count <= 0) return "No magic card in hand.";

        var index = Mathf.Clamp(selectedIndex, 0, count - 1);
        var card  = cards[index];
        var desc  = card?.f_SkillDis;
        if (string.IsNullOrWhiteSpace(desc))
            desc = card?.f_SkillEffect;
        if (string.IsNullOrWhiteSpace(desc))
            desc = "No description.";
        return desc;
    }

    private static string BuildMagicList(List<SkillData> cards, int selectedIndex)
    {
        var count = cards?.Count ?? 0;
        if (count <= 0) return "Magic Cards: none";

        var sb = new StringBuilder();
        for (var i = 0; i < count; i++)
        {
            var marker   = i == selectedIndex ? ">" : " ";
            var card     = cards[i];
            var cardName = string.IsNullOrWhiteSpace(card?.f_SkillName) ? $"Card {i + 1}" : card.f_SkillName;
            sb.Append(marker).Append(i + 1).Append(". ").Append(cardName);
            if (i < count - 1) sb.Append('\n');
        }

        return sb.ToString();
    }

    private static string BuildAvailabilityReason(CharacterAttribute player, int selectedIndex)
    {
        var ds = DataStream.I;
        if (player == null || ds == null) return "Unavailable: runtime missing.";
        if (ds.CurrentTurnPhase != TurnPhaseExternal.Betting) return "Unavailable: not in betting phase.";
        if (!ds.IsCurrentTurnActor(player)) return "Unavailable: not your turn.";
        if (player.ActionType is ActionType.Fold or ActionType.AllIn) return "Unavailable: already fold/all-in.";

        var canMagic = player.CanUseMagicCardNow(selectedIndex);
        var canSmall = player.CanUseJoker(JokerKind.Small);
        var canBig   = player.CanUseJoker(JokerKind.Big);
        if (canMagic || canSmall || canBig)
        {
            var available = new List<string>(3);
            if (canMagic) available.Add("Magic");
            if (canSmall) available.Add("Small Joker");
            if (canBig) available.Add("Big Joker");
            return $"Available: {string.Join(", ", available)}.";
        }

        if (player.IsSilenced)
            return "Unavailable: silenced (magic blocked).";

        if (player.MagicCardCount  <= 0 && player.SmallJokerCharges <= 0 && player.BigJokerCharges <= 0 &&
            player.ExtraJokerCount <= 0)
            return "Unavailable: no magic card or joker charge.";

        var smallNeedMomentum = player.HasJokerResourceReady(JokerKind.Small) &&
                                !player.HasEnoughMomentumForJoker(JokerKind.Small);
        var bigNeedMomentum = player.HasJokerResourceReady(JokerKind.Big) &&
                              !player.HasEnoughMomentumForJoker(JokerKind.Big);
        if (smallNeedMomentum || bigNeedMomentum)
        {
            var reasons = new List<string>(2);
            if (smallNeedMomentum)
                reasons.Add($"Small Joker need {player.GetJokerMomentumCost(JokerKind.Small)} Momentum");
            if (bigNeedMomentum)
                reasons.Add($"Big Joker need {player.GetJokerMomentumCost(JokerKind.Big)} Momentum");
            return "Unavailable: " + string.Join(", ", reasons) + ".";
        }

        if (player.MagicUsedThisBettingTurn >= player.MagicCardUsePerBettingTurn)
            return "Unavailable: magic cap reached this betting turn.";

        if (player.MagicCardCount > 0 && !player.CanUseMagicCardNow(selectedIndex))
        {
            var need = player.GetMagicMomentumCost(selectedIndex);
            if (need > 0)
                return $"Unavailable: selected magic needs {need} Momentum (now {player.Momentum}).";
        }

        return "Unavailable.";
    }

    private void EnsureRuntimeWiringIfNeeded()
    {
        if (panelRoot == null)
            panelRoot = transform as RectTransform;

        var hasBindings = panelRoot             != null &&
                          selectedMagicText     != null &&
                          selectedMagicDescText != null &&
                          magicListText         != null &&
                          reasonText            != null &&
                          prevMagicBtn          != null &&
                          nextMagicBtn          != null &&
                          useMagicBtn           != null &&
                          useSmallJokerBtn      != null &&
                          useBigJokerBtn        != null &&
                          closeBtn              != null;
        if (hasBindings)
        {
            _loggedMissingBindings = false;
            return;
        }

        if (_loggedMissingBindings) return;
        _loggedMissingBindings = true;
        Debug.LogError("[MagicJokerPanel] Missing prefab bindings. Runtime UI creation/layout is disabled.");
    }

    private void EnsureSummaryTextIfNeeded()
    {
        if (summaryText   != null || selectedMagicText != null || selectedMagicDescText != null ||
            magicListText != null || reasonText        != null)
            return;

        if (_loggedMissingSummaryBinding) return;
        _loggedMissingSummaryBinding = true;
        Debug.LogError("[MagicJokerPanel] Missing summary text bindings. Runtime UI creation is disabled.");
    }

    private void BindButtonListeners()
    {
        if (_listenersBound) return;
        _listenersBound = true;

        BindButton(prevMagicBtn,     OnPrevMagicClicked);
        BindButton(nextMagicBtn,     OnNextMagicClicked);
        BindButton(useMagicBtn,      OnUseMagicClicked);
        BindButton(useSmallJokerBtn, OnUseSmallJokerClicked);
        BindButton(useBigJokerBtn,   OnUseBigJokerClicked);
        BindButton(closeBtn,         OnCloseClicked);
    }

    private void UnbindButtonListeners()
    {
        if (!_listenersBound) return;
        _listenersBound = false;

        UnbindButton(prevMagicBtn,     OnPrevMagicClicked);
        UnbindButton(nextMagicBtn,     OnNextMagicClicked);
        UnbindButton(useMagicBtn,      OnUseMagicClicked);
        UnbindButton(useSmallJokerBtn, OnUseSmallJokerClicked);
        UnbindButton(useBigJokerBtn,   OnUseBigJokerClicked);
        UnbindButton(closeBtn,         OnCloseClicked);
    }

    private static void BindButton(TitleBtn btn, UnityAction onClick)
    {
        if (btn?.self == null) return;
        btn.self.onClick.RemoveListener(onClick);
        btn.self.onClick.AddListener(onClick);
    }

    private static void UnbindButton(TitleBtn btn, UnityAction onClick)
    {
        if (btn?.self == null) return;
        btn.self.onClick.RemoveListener(onClick);
    }
}
