using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

public class TableSystem : BaseSystem
{
    private readonly List<CardCell>      _allCardCells = new();
    private          AllGameUseDataSet   _allGameUseDataSet;
    private          GameState           CurrentState { get; set; } = GameState.NotStarted;
    private          int                 PlayerCardCount => DataStream.I.PlayerAtt.HandCards.Count;
    private          int                 NpcCardCount    => DataStream.I.NpcAtt.HandCards.Count;
    private          CharacterAttribute  PlayerAtt       => DataStream.I.PlayerAtt;
    private          CharacterAttribute  NpcAtt          => DataStream.I.NpcAtt;
    private          TableView           Table           { get; set; }
    private          List<CardAttribute> PublicCardCells { get; } = new();
    private readonly List<DiceAttribute> _publicDiceCells  = new();
    private readonly List<DiceAttribute> _usedDiceCells    = new();
    private readonly List<BelongTo>      _lastDealBelongTo = new();
    private          BelongTo            LastDealBelongTo => _lastDealBelongTo.LastOrDefault();

    private int      _phaseTargetCount;
    private int      _phaseDealtCount;
    private BelongTo _currentBelong;
    private bool     _isDealing;

    public void Init(AllGameUseDataSet allGameUseDataSet)
    {
        _allGameUseDataSet = allGameUseDataSet;
        EventListener();
    }

    private void SetAllDice(List<DiceAttribute> dices)
    {
        _publicDiceCells.Clear();
        if (dices == null) return;

        foreach (var dice in dices)
        {
            if (dice == null) continue;
            _publicDiceCells.Add(dice);
        }
    }

    private void AddUsedDice(List<DiceAttribute> dices)
    {
        if (dices == null || dices.Count == 0) return;

        foreach (var dice in dices)
        {
            if (dice == null) continue;
            if (_usedDiceCells.Contains(dice) == false)
                _usedDiceCells.Add(dice);
            CreateDiceOBJ(dice);
        }

        Debug.Log($"Public dice left: {_publicDiceCells.Count}, used dice: {_usedDiceCells.Count}");
    }

    private void CreateDiceOBJ(DiceAttribute diceAttribute)
    {
        if (Table != null)
            Table.CreateDice(diceAttribute);
    }

    private void ReTurn()
    {
        if (Table != null)
            Table.DestroyAllCard();

        _allCardCells.Clear();
        PublicCardCells.Clear();
        _publicDiceCells.Clear();
        _usedDiceCells.Clear();
        _lastDealBelongTo.Clear();
        _isDealing = false;
        OBJAnimationUtil.ClearHand();
    }

    private void FlipAllCard()
    {
        if (PublicCardCells.Count < 5)
        {
            for (var i = PublicCardCells.Count; i < 5; i++)
            {
                GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(BelongTo.Public);
            }
        }

        foreach (var card in _allCardCells.Where(c => c.owner == BelongTo.Public))
        {
            if (card == null || card.IsFlipping || card.IsFaceUp) continue;
            card.Event.FlopCardUpOne.Invoke();
        }
    }

    private void TableNewGameInit()
    {
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke();
        GlobalEventCenter.BettingSystemNewGameInit.Invoke();
        _publicDiceCells.Clear();
        _usedDiceCells.Clear();
        _lastDealBelongTo.Clear();
        _isDealing = false;

        if (Table != null)
            Table.RecycleAllDice();
    }

    private void CreateTable()
    {
        Table = Object.Instantiate(_allGameUseDataSet.Table, Vector3.zero, Quaternion.identity);
        if (Table == null) return;

        Table.Init(_allGameUseDataSet, () =>
        {
            Table.Show();
            GlobalEventCenter.EndTableInit.Invoke();
        });
    }

    private void StartDealPhase(GameState phase)
    {
        _isDealing       = true;
        CurrentState     = phase;
        _phaseDealtCount = 0;
        _phaseTargetCount = GetPhaseTargetCount(phase);
        _lastDealBelongTo.Clear();
        _currentBelong = BelongTo.No;

        if (PlayerAtt != null) PlayerAtt.HasUsedDice = false;
        if (NpcAtt != null) NpcAtt.HasUsedDice = false;

        if (phase is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
        {
            GlobalEventCenter.CardSystemBurnCard.Invoke();
        }

        TryDealNext();
    }

    private static int GetPhaseTargetCount(GameState state)
    {
        return state switch
        {
            GameState.DealHoleCards => 4,
            GameState.DealFlop      => 3,
            GameState.DealTurn      => 1,
            GameState.DealRiver     => 1,
            _                       => 0
        };
    }

    private void TryDealNext()
    {
        if (_phaseDealtCount >= _phaseTargetCount)
        {
            if (CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
            {
                if (PublicCardCells.Count >= GetPublicTargetCount(CurrentState) &&
                    _allCardCells.Where(c => c.owner == BelongTo.Public)
                                 .All(c => (c.IsFaceUp || c.IsConcealedForPlayer) && !c.IsFlipping))
                {
                    OnDealPhaseFinished();
                }

                return;
            }

            OnDealPhaseFinished();
            return;
        }

        _currentBelong = CalcNextBelong();
        if (_currentBelong == BelongTo.No)
        {
            OnDealPhaseFinished();
            return;
        }

        DrawOneCard();
    }

    private static int GetPublicTargetCount(GameState state)
    {
        return state switch
        {
            GameState.DealFlop  => 3,
            GameState.DealTurn  => 4,
            GameState.DealRiver => 5,
            _                   => 0
        };
    }

    private void OnOneCardDealt()
    {
        if (!_isDealing) return;
        _phaseDealtCount++;
        _lastDealBelongTo.Add(_currentBelong);
        TryDealNext();
    }

    private void DrawOneCard()
    {
        var owner = _currentBelong == BelongTo.No ? BelongTo.Public : _currentBelong;
        GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(owner);
    }

    private BelongTo CalcNextBelong()
    {
        if (CurrentState == GameState.DealHoleCards)
        {
            if (PlayerCardCount >= 2 && NpcCardCount >= 2)
                return BelongTo.No;

            if (_lastDealBelongTo.Count == 0)
                return PlayerCardCount <= NpcCardCount ? BelongTo.Player : BelongTo.Npc;

            return LastDealBelongTo == BelongTo.Player ? BelongTo.Npc : BelongTo.Player;
        }

        if (CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
            return BelongTo.Public;

        return BelongTo.No;
    }

    private void GetCard(CardCell card)
    {
        if (card == null) return;

        _allCardCells.Add(card);
        SetOwner(card);

        if (card.box != null)
        {
            card.Event.SendCardUI.Invoke();
        }
        else
        {
            Debug.LogError($"Card {card.Attribute?.ID} could not be assigned to a box for owner {card.owner}. CurrentState: {CurrentState}");
        }
    }

    private void SetOwner(CardCell card)
    {
        var owner = _isDealing ? _currentBelong : card.owner;
        if (owner == BelongTo.No)
        {
            Debug.LogError($"Card {card.name} has no owner in SetOwner. CurrentState={CurrentState}, isDealing={_isDealing}");
            return;
        }

        card.owner = owner;
        switch (owner)
        {
            case BelongTo.Player:
                Table.playerCardBoxParent.SetCell(card);
                PlayerAtt.Event.CharacterAddCardToHand.Invoke(card);
                break;
            case BelongTo.Npc:
                Table.npcCardBoxParent.SetCell(card);
                NpcAtt.Event.CharacterAddCardToHand.Invoke(card);
                break;
            case BelongTo.Public:
                Table.publicCardBoxParent.SetCell(card);
                PublicCardCells.Add(card.Attribute);
                DataStream.I.SetCardInHand(card.Attribute);
                break;
        }
    }

    private void OnDealPhaseFinished()
    {
        _isDealing = false;

        if (CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
        {
            var publicCards = _allCardCells.Where(c => c.owner == BelongTo.Public).ToList();
            if (publicCards.Count < GetPublicTargetCount(CurrentState) ||
                publicCards.Any(c => (!c.IsFaceUp && !c.IsConcealedForPlayer) || c.IsFlipping))
            {
                return;
            }
        }

        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    protected override void EventListener()
    {
        GlobalEventCenter.StartTableInit.RemoveListener(CreateTable);
        GlobalEventCenter.StartTableInit.AddListener(CreateTable);
        GlobalEventCenter.EndTableInit.RemoveListener(OnTableInitedOnce);
        GlobalEventCenter.EndTableInit.AddListener(OnTableInitedOnce);
        GlobalEventCenter.TableCallCard.RemoveListener(StartDealPhase);
        GlobalEventCenter.TableCallCard.AddListener(StartDealPhase);
        GlobalEventCenter.TableGetCard.RemoveListener(GetCard);
        GlobalEventCenter.TableGetCard.AddListener(GetCard);
        GlobalEventCenter.TableAfterDealCheck.RemoveListener(OnOneCardDealt);
        GlobalEventCenter.TableAfterDealCheck.AddListener(OnOneCardDealt);
        GlobalEventCenter.TableNewGameInit.RemoveListener(TableNewGameInit);
        GlobalEventCenter.TableNewGameInit.AddListener(TableNewGameInit);
        GlobalEventCenter.TableFlipAllCard.RemoveListener(FlipAllCard);
        GlobalEventCenter.TableFlipAllCard.AddListener(FlipAllCard);
        GlobalEventCenter.TableReTurn.RemoveListener(ReTurn);
        GlobalEventCenter.TableReTurn.AddListener(ReTurn);
        GlobalEventCenter.TableGetUsedDice.RemoveListener(AddUsedDice);
        GlobalEventCenter.TableGetUsedDice.AddListener(AddUsedDice);
        GlobalEventCenter.TableSetAllDice.RemoveListener(SetAllDice);
        GlobalEventCenter.TableSetAllDice.AddListener(SetAllDice);
    }

    private void OnTableInitedOnce()
    {
        GlobalEventCenter.EndTableInit.RemoveListener(OnTableInitedOnce);
        if (DataStream.I != null && DataStream.I.IsResumingGame)
        {
            RestoreTableFromSave();
            GlobalEventCenter.RestoreGameFromSave.Invoke();
            return;
        }

        GlobalEventCenter.StartGameCardSystemInit.Invoke();
        GlobalEventCenter.StartGameDiceSystemInit.Invoke();
    }

    private void RestoreTableFromSave()
    {
        ReTurn();

        if (Table == null || DataStream.I == null) return;

        CurrentState = DataStream.I.CurrentState;

        ResetCharacterRuntimeCards(PlayerAtt);
        ResetCharacterRuntimeCards(NpcAtt);
        DataStream.I.PlayerSaveData?.CardInHand?.RemoveAll(c => c == null);
        DataStream.I.NpcSaveData?.CardInHand?.RemoveAll(c => c == null);
        DataStream.I.CurGameSaveData?.PublicCard?.RemoveAll(c => c == null);

        RestoreOwnerCards(DataStream.I.PlayerSaveData?.CardInHand, BelongTo.Player);
        RestoreOwnerCards(DataStream.I.NpcSaveData?.CardInHand, BelongTo.Npc);
        RestoreOwnerCards(DataStream.I.CurGameSaveData?.PublicCard, BelongTo.Public);
        RevealRestoredCards();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    private void ResetCharacterRuntimeCards(CharacterAttribute characterAttribute)
    {
        if (characterAttribute == null) return;
        characterAttribute.HandCards.Clear();
        characterAttribute.allCardsState.Clear();
    }

    private void RestoreOwnerCards(List<SaveSystemClass.CardInHand> cards, BelongTo belongTo)
    {
        if (cards == null || cards.Count == 0) return;

        foreach (var saveCard in cards)
        {
            if (!TryResolvePokerData(saveCard, out var pokerData)) continue;
            var card = PoolManager.Spawn(_allGameUseDataSet.Card);
            if (card == null) continue;

            card.DealStartPos = _allGameUseDataSet != null && GameOperation.I != null
                                    ? GameOperation.I.DealStartPos
                                    : Vector3.zero;
            card.CardInit(pokerData);
            card.owner = belongTo;
            _allCardCells.Add(card);
            ApplyRestoredCardToOwner(card, belongTo);
        }
    }

    private bool TryResolvePokerData(SaveSystemClass.CardInHand saveCard, out PokerData pokerData)
    {
        pokerData = null;
        if (saveCard == null) return false;

        var suit = saveCard.Suits.ToString();
        var number = saveCard.Number;

        if (number is 0 or 999)
            pokerData = DBTool.Joker.FirstOrDefault(d => d.f_Number == number);
        else
            pokerData = DBTool.AllCardNoJoker.FirstOrDefault(d => d.f_Number == number && d.f_Suits == suit);

        if (pokerData != null) return true;

        // Fallback: suit mismatch or legacy value corruption.
        pokerData = DBTool.AllCardNoJoker.FirstOrDefault(d => d.f_Number == number)
                    ?? DBTool.Joker.FirstOrDefault(d => d.f_Number == number);
        return pokerData != null;
    }

    private void ApplyRestoredCardToOwner(CardCell card, BelongTo belongTo)
    {
        if (card == null || Table == null) return;

        switch (belongTo)
        {
            case BelongTo.Player:
                Table.playerCardBoxParent.SetCell(card);
                if (PlayerAtt != null && PlayerAtt.HandCards.Contains(card.Attribute) == false)
                {
                    PlayerAtt.HandCards.Add(card.Attribute);
                    PlayerAtt.allCardsState.Add((card.Attribute.Suit, card.Attribute.NumberInt));
                }

                break;
            case BelongTo.Npc:
                Table.npcCardBoxParent.SetCell(card);
                if (NpcAtt != null && NpcAtt.HandCards.Contains(card.Attribute) == false)
                {
                    NpcAtt.HandCards.Add(card.Attribute);
                    NpcAtt.allCardsState.Add((card.Attribute.Suit, card.Attribute.NumberInt));
                }

                break;
            case BelongTo.Public:
                Table.publicCardBoxParent.SetCell(card);
                if (PublicCardCells.Contains(card.Attribute) == false)
                    PublicCardCells.Add(card.Attribute);
                break;
        }
    }

    private void RevealRestoredCards()
    {
        var revealNpc = DataStream.I.CurrentState == GameState.Showdown;
        foreach (var card in _allCardCells)
        {
            if (card == null) continue;

            if (card.owner is BelongTo.Player or BelongTo.Public || (revealNpc && card.owner == BelongTo.Npc))
                card.Event.FlopCardUpOne.Invoke();
        }
    }
}
