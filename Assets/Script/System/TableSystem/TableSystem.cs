using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

public class TableSystem : BaseSystem
{
    private readonly List<CardCell>      _allCardCells     = new();
    private readonly List<BelongTo>      _lastDealBelongTo = new();
    private readonly List<DiceAttribute> _publicDiceCells  = new();
    private readonly List<DiceAttribute> _usedDiceCells    = new();
    private          AllGameUseDataSet   _allGameUseDataSet;
    private          BelongTo            _currentBelong;
    private          Coroutine           _dealAckFallbackCoroutine;
    private          int                 _dealAckToken;
    private          GameOperation       _gameOperation;
    private          int                 _holeNpcDealt;
    private          int                 _holePlayerDealt;
    private          bool                _isDealing;
    private          Coroutine           _pendingDealWhenTableReadyCoroutine;
    private          int                 _phaseDealtCount;

    private int                 _phaseTargetCount;
    private bool                _waitingDealAck;
    private GameState           CurrentState     { get; set; } = GameState.NotStarted;
    private CharacterAttribute  PlayerAtt        => DataStream.I.PlayerAtt;
    private CharacterAttribute  NpcAtt           => DataStream.I.NpcAtt;
    private TableView           Table            { get; set; }
    private List<CardAttribute> PublicCardCells  { get; } = new();
    private BelongTo            LastDealBelongTo => _lastDealBelongTo.LastOrDefault();

    public void Init(AllGameUseDataSet allGameUseDataSet, GameOperation gameOperation)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _gameOperation     = gameOperation;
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
            if (!_usedDiceCells.Contains(dice))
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
        StopPendingDealWhenTableReady();
        if (Table != null)
            Table.DestroyAllCard();

        _allCardCells.Clear();
        PublicCardCells.Clear();
        _publicDiceCells.Clear();
        _usedDiceCells.Clear();
        _lastDealBelongTo.Clear();
        _isDealing       = false;
        _holePlayerDealt = 0;
        _holeNpcDealt    = 0;
        _waitingDealAck  = false;
        StopDealAckFallback();
        OBJAnimationUtil.ClearHand();
    }

    private void FlipAllCard()
    {
        if (PublicCardCells.Count < 5)
            for (var i = PublicCardCells.Count; i < 5; i++)
                GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(BelongTo.Public);

        foreach (var card in _allCardCells.Where(c => c.owner == BelongTo.Public))
        {
            if (card == null || card.IsFlipping || card.IsFaceUp) continue;
            card.Event.FlopCardUpOne.Invoke();
        }
    }

    private void TableNewGameInit()
    {
        // New battle should always start from a clean table/runtime state.
        ReTurn();
        GlobalEventCenter.DS_CurGameSaveDataReset.Invoke();
        GlobalEventCenter.BettingSystemNewGameInit.Invoke();
    }

    private void CreateTable()
    {
        if (_allGameUseDataSet == null)
        {
            Debug.LogError("CreateTable: _allGameUseDataSet is null");
            return;
        }

        if (_allGameUseDataSet.Table == null)
        {
            Debug.LogError("CreateTable: Table prefab in AllGameUseDataSet is null");
            return;
        }

        if (Table != null)
        {
            ReTurn();
            if (Table.gameObject != null)
                Object.Destroy(Table.gameObject);
            Table = null;
        }

        Table = Object.Instantiate(_allGameUseDataSet.Table, Vector3.zero, Quaternion.identity);
        if (Table == null) return;

        Table.Init(_allGameUseDataSet, _gameOperation, () =>
        {
            Table.Show();
            GlobalEventCenter.EndTableInit.Invoke();
        });
    }

    private void StartDealPhase(GameState phase)
    {
        if (!EnsureTableReadyForDeal(phase))
            return;
        StartDealPhaseInternal(phase);
    }

    private bool EnsureTableReadyForDeal(GameState phase)
    {
        if (Table != null) return true;

        Debug.LogWarning($"[TableSystem] StartDealPhase without table. Rebuilding table first. phase={phase}");
        GlobalEventCenter.StartTableInit.Invoke();
        if (Table != null) return true;

        StopPendingDealWhenTableReady();
        if (CoroutineHost.I == null)
        {
            Debug.LogError($"[TableSystem] Cannot recover deal phase: CoroutineHost missing. phase={phase}");
            return false;
        }

        _pendingDealWhenTableReadyCoroutine = CoroutineHost.I.Run(WaitForTableThenDeal(phase));
        return false;
    }

    private IEnumerator WaitForTableThenDeal(GameState phase)
    {
        var timeout = 1.6f;
        while (timeout > 0f && Table == null)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        _pendingDealWhenTableReadyCoroutine = null;
        if (Table == null)
        {
            Debug.LogError($"[TableSystem] Table recovery timed out. phase={phase}");
            yield break;
        }

        StartDealPhaseInternal(phase);
    }

    private void StopPendingDealWhenTableReady()
    {
        if (_pendingDealWhenTableReadyCoroutine == null) return;
        if (CoroutineHost.I != null)
            CoroutineHost.I.StopRunning(_pendingDealWhenTableReadyCoroutine);
        _pendingDealWhenTableReadyCoroutine = null;
    }

    private void StartDealPhaseInternal(GameState phase)
    {
        EnsureDealContainersReady();
        if (phase == GameState.DealHoleCards)
            EnsureCleanTableBeforeNewRoundDeal();

        _isDealing        = true;
        CurrentState      = phase;
        _phaseDealtCount  = 0;
        _phaseTargetCount = GetPhaseTargetCount(phase);
        _lastDealBelongTo.Clear();
        _currentBelong   = BelongTo.No;
        _holePlayerDealt = 0;
        _holeNpcDealt    = 0;
        _waitingDealAck  = false;
        StopDealAckFallback();

        if (PlayerAtt != null) PlayerAtt.HasUsedDice = false;
        if (NpcAtt    != null) NpcAtt.HasUsedDice    = false;

        if (phase is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
            GlobalEventCenter.CardSystemBurnCard.Invoke();

        TryDealNext();
    }

    private void EnsureCleanTableBeforeNewRoundDeal()
    {
        var staleCards = _allCardCells.Count > 0 || PublicCardCells.Count > 0;
        if (!staleCards && Table != null)
        {
            staleCards |= Table.playerCardBoxParent != null && Table.playerCardBoxParent.CurIndex > 0;
            staleCards |= Table.npcCardBoxParent    != null && Table.npcCardBoxParent.CurIndex    > 0;
            staleCards |= Table.publicCardBoxParent != null && Table.publicCardBoxParent.CurIndex > 0;
        }

        if (!staleCards) return;

        Debug.LogWarning("[TableSystem] Stale cards detected before DealHoleCards. Force cleanup.");
        ReTurn();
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
        if (IsRuntimeShuttingDown())
        {
            AbortDealFlowOnShutdown();
            return;
        }

        if (_phaseDealtCount >= _phaseTargetCount)
        {
            if (CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
            {
                if (PublicCardCells.Count >= GetPublicTargetCount(CurrentState) &&
                    _allCardCells.Where(c => c.owner == BelongTo.Public)
                                 .All(c => (c.IsFaceUp || c.IsConcealedForPlayer) && !c.IsFlipping))
                    OnDealPhaseFinished();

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

    private void EnsureDealContainersReady()
    {
        if (Table == null) return;

        if (!Table.isShow)
            Table.Show();

        EnsureCardParentReady(Table.playerCardBoxParent);
        EnsureCardParentReady(Table.npcCardBoxParent);
        EnsureCardParentReady(Table.publicCardBoxParent);
    }

    private static void EnsureCardParentReady(CardParent cardParent)
    {
        if (cardParent == null) return;
        if (!cardParent.gameObject.activeSelf)
            cardParent.Show();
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
        if (IsRuntimeShuttingDown())
        {
            AbortDealFlowOnShutdown();
            return;
        }

        if (!_isDealing) return;
        if (!_waitingDealAck)
        {
            if (_phaseDealtCount >= _phaseTargetCount &&
                CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
                OnDealPhaseFinished();

            return;
        }

        _waitingDealAck = false;
        StopDealAckFallback();
        _phaseDealtCount++;
        switch (_currentBelong)
        {
            case BelongTo.Player:
                _holePlayerDealt++;
                break;
            case BelongTo.Npc:
                _holeNpcDealt++;
                break;
        }

        _lastDealBelongTo.Add(_currentBelong);
        TryDealNext();
    }

    private void DrawOneCard()
    {
        if (IsRuntimeShuttingDown())
        {
            AbortDealFlowOnShutdown();
            return;
        }

        _waitingDealAck = true;
        StartDealAckFallback();
        var owner = _currentBelong == BelongTo.No ? BelongTo.Public : _currentBelong;
        GlobalEventCenter.CardSystemDrawCardToOwner.Invoke(owner);
    }

    private BelongTo CalcNextBelong()
    {
        if (CurrentState == GameState.DealHoleCards)
        {
            if (_holePlayerDealt >= 2 && _holeNpcDealt >= 2)
                return BelongTo.No;

            var playerFirst  = PlayerAtt == null || NpcAtt == null || PlayerAtt.SelfSaveData.IsDealer;
            var firstBelong  = playerFirst ? BelongTo.Player : BelongTo.Npc;
            var secondBelong = firstBelong  == BelongTo.Player ? BelongTo.Npc : BelongTo.Player;
            var firstCount   = firstBelong  == BelongTo.Player ? _holePlayerDealt : _holeNpcDealt;
            var secondCount  = secondBelong == BelongTo.Player ? _holePlayerDealt : _holeNpcDealt;

            if (firstCount < 2 && firstCount <= secondCount)
                return firstBelong;
            if (secondCount < 2)
                return secondBelong;
            if (firstCount < 2)
                return firstBelong;

            return BelongTo.No;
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
        if (card.box == null)
        {
            // One deterministic retry after ensuring card parents are initialized/visible.
            EnsureDealContainersReady();
            SetOwner(card);
        }

        if (card.box != null)
        {
            card.Event?.SendCardUI?.Invoke();
        }
        else
        {
            Debug.LogError($"Card {card.Attribute?.ID} could not be assigned to a box for owner {card.owner}. CurrentState: {CurrentState}");
            _allCardCells.Remove(card);
            PoolManager.Recycle(card);
            // Fail-safe: avoid deal flow deadlock when assignment fails.
            if (_isDealing && _waitingDealAck)
                TryInvokeDealCheck();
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

        if (Table == null)
        {
            Debug.LogError($"SetOwner: Table is null when assigning card {card.name}. CurrentState={CurrentState}, owner={owner}");
            return;
        }

        switch (owner)
        {
            case BelongTo.Player:
                if (Table.playerCardBoxParent == null || !Table.playerCardBoxParent.CanSetCard)
                    break;
                Table.playerCardBoxParent.SetCell(card);
                if (PlayerAtt != null && card.box != null)
                    PlayerAtt.Event.CharacterAddCardToHand?.Invoke(card);
                break;
            case BelongTo.Npc:
                if (Table.npcCardBoxParent == null || !Table.npcCardBoxParent.CanSetCard)
                    break;
                Table.npcCardBoxParent.SetCell(card);
                if (NpcAtt != null && card.box != null)
                    NpcAtt.Event.CharacterAddCardToHand?.Invoke(card);
                break;
            case BelongTo.Public:
                if (Table.publicCardBoxParent == null || !Table.publicCardBoxParent.CanSetCard)
                    break;
                Table.publicCardBoxParent.SetCell(card);
                if (card.box != null)
                {
                    if (card.Attribute != null && !PublicCardCells.Contains(card.Attribute))
                        PublicCardCells.Add(card.Attribute);
                    DataStream.I?.SetCardInHand(card.Attribute);
                }

                break;
        }
    }

    private void OnDealPhaseFinished()
    {
        if (IsRuntimeShuttingDown())
        {
            AbortDealFlowOnShutdown();
            return;
        }

        if (CurrentState is GameState.DealFlop or GameState.DealTurn or GameState.DealRiver)
        {
            var publicCards = _allCardCells.Where(c => c.owner == BelongTo.Public).ToList();
            if (publicCards.Count < GetPublicTargetCount(CurrentState) ||
                publicCards.Any(c => (!c.IsFaceUp && !c.IsConcealedForPlayer) || c.IsFlipping))
                return;
        }

        _isDealing      = false;
        _waitingDealAck = false;
        StopDealAckFallback();

        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void StartDealAckFallback()
    {
        if (IsRuntimeShuttingDown())
        {
            AbortDealFlowOnShutdown();
            return;
        }

        StopDealAckFallback();
        if (CoroutineHost.I == null)
        {
            Debug.LogWarning($"[DealFallback] CoroutineHost missing, force ack. state={CurrentState}, dealt={_phaseDealtCount}/{_phaseTargetCount}, owner={_currentBelong}");
            OnOneCardDealt();
            return;
        }

        var token = ++_dealAckToken;
        _dealAckFallbackCoroutine = CoroutineHost.I.Run(DealAckFallbackRoutine(token));
    }

    private void StopDealAckFallback()
    {
        if (_dealAckFallbackCoroutine == null) return;
        if (CoroutineHost.I != null)
            CoroutineHost.I.StopRunning(_dealAckFallbackCoroutine);
        _dealAckFallbackCoroutine = null;
    }

    private IEnumerator DealAckFallbackRoutine(int token)
    {
        yield return new WaitForSeconds(1.15f);
        _dealAckFallbackCoroutine = null;

        if (IsRuntimeShuttingDown())
        {
            AbortDealFlowOnShutdown();
            yield break;
        }

        if (!_isDealing) yield break;
        if (!_waitingDealAck) yield break;
        if (token != _dealAckToken) yield break;

        Debug.LogWarning($"[DealFallback] timeout ack. state={CurrentState}, dealt={_phaseDealtCount}/{_phaseTargetCount}, owner={_currentBelong}");
        OnOneCardDealt();
    }

    private bool TryInvokeDealCheck()
    {
        if (IsRuntimeShuttingDown()) return false;
        if (!DataStream.TryGetExisting(out var ds) || ds?.EventCenter == null) return false;
        ds.EventCenter.TableAfterDealCheck.Invoke();
        return true;
    }

    private void AbortDealFlowOnShutdown()
    {
        _isDealing      = false;
        _waitingDealAck = false;
        StopDealAckFallback();
        StopPendingDealWhenTableReady();
    }

    private static bool IsRuntimeShuttingDown()
    {
        return !Application.isPlaying || CardCell.IsApplicationQuitting;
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
        GlobalEventCenter.DS_BackToWorld.RemoveListener(ReTurn);
        GlobalEventCenter.DS_BackToWorld.AddListener(ReTurn);
    }

    private void OnTableInitedOnce()
    {
        if (DataStream.I != null && DataStream.I.IsResumingGame)
        {
            // Continue mode intentionally does not restore intra-round cards/phase.
            // Rebuild deck, restore dice snapshot, then let GameFlow restart from a fresh round.
            GlobalEventCenter.StartGameCardSystemInit.Invoke();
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
        DataStream.I.PlayerSaveData?.CardInHand?.RemoveAll(c => c  == null);
        DataStream.I.NpcSaveData?.CardInHand?.RemoveAll(c => c     == null);
        DataStream.I.CurGameSaveData?.PublicCard?.RemoveAll(c => c == null);

        RestoreOwnerCards(DataStream.I.PlayerSaveData?.CardInHand,  BelongTo.Player);
        RestoreOwnerCards(DataStream.I.NpcSaveData?.CardInHand,     BelongTo.Npc);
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
            if (_allGameUseDataSet == null)
            {
                Debug.LogError("RestoreOwnerCards: _allGameUseDataSet is null");
                return;
            }

            var card = PoolManager.Spawn(_allGameUseDataSet.Card);
            if (card == null) continue;

            card.InjectAllGameUseDataSet(_allGameUseDataSet);
            card.DealStartPos = _allGameUseDataSet != null && _gameOperation != null
                                    ? _gameOperation.DealStartPos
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

        var suit   = saveCard.Suits.ToString();
        var number = saveCard.Number;

        if (number is 0 or 999)
            pokerData = DBTool.Joker.FirstOrDefault(d => d.f_Number == number);
        else
            pokerData = DBTool.AllCardNoJoker.FirstOrDefault(d => d.f_Number == number && d.f_Suits == suit);

        if (pokerData != null) return true;

        // Fallback: suit mismatch or legacy value corruption.
        pokerData = DBTool.AllCardNoJoker.FirstOrDefault(d => d.f_Number == number)
                    ?? DBTool.Joker.FirstOrDefault(d => d.f_Number       == number);
        return pokerData != null;
    }

    private void ApplyRestoredCardToOwner(CardCell card, BelongTo belongTo)
    {
        if (card == null || Table == null) return;

        switch (belongTo)
        {
            case BelongTo.Player:
                Table.playerCardBoxParent.SetCell(card);
                if (PlayerAtt != null && !PlayerAtt.HandCards.Contains(card.Attribute))
                {
                    PlayerAtt.HandCards.Add(card.Attribute);
                    PlayerAtt.allCardsState.Add((card.Attribute.Suit, card.Attribute.NumberInt));
                }

                break;
            case BelongTo.Npc:
                Table.npcCardBoxParent.SetCell(card);
                if (NpcAtt != null && !NpcAtt.HandCards.Contains(card.Attribute))
                {
                    NpcAtt.HandCards.Add(card.Attribute);
                    NpcAtt.allCardsState.Add((card.Attribute.Suit, card.Attribute.NumberInt));
                }

                break;
            case BelongTo.Public:
                Table.publicCardBoxParent.SetCell(card);
                if (!PublicCardCells.Contains(card.Attribute))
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
                card.Event?.FlopCardUpOne?.Invoke();
        }
    }
}
