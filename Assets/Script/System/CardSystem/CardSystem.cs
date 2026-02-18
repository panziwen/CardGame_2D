using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class CardSystem : BaseSystem
{
    private GameOperation     _gameOperation;
    private AllGameUseDataSet _allGameUseDataSet;
    private List<PokerData>   _deck = new();
    private BelongTo          _drawOwnerOverride = BelongTo.No;
    private int               _drawsWithoutJoker;
    private bool              _publicSmallJokerTriggered;
    private bool              _publicBigJokerTriggered;

    // 标记当前已经发出的牌索引
    private int _deckIndex    = 1;
    private int _decksOfCards = 1;

    public void Init(GameOperation gameOperation, AllGameUseDataSet allGameUseDataSet)
    {
        _gameOperation     = gameOperation;
        _allGameUseDataSet = allGameUseDataSet;
        EventListener();
    }

    private void NewGameInit()
    {
        _deck.Clear();
        for (var i = 0; i < _decksOfCards; i++)
            if (_deck.Count == 0)
                _deck = new List<PokerData>(DBTool.AllCardNoJoker);
            else
                _deck.AddRange(new List<PokerData>(DBTool.AllCardNoJoker));

        Shuffle();
    }

    private void Shuffle()
    {
        for (var i = _deck.Count - 1; i > 0; i--)
        {
            var r = Random.Range(0, i + 1);
            // 交换
            (_deck[i], _deck[r]) = (_deck[r], _deck[i]);
        }

        // 重置发牌索引
        _deckIndex = 0;
    }

    private void DrawCards()
    {
        var owner = _drawOwnerOverride;
        var data = DrawNextDeckCard();
        var jokerTriggered = TryGrantJokerOnDraw(owner);
        if (jokerTriggered)
        {
            // Joker consumes this draw slot; deal one extra normal card to keep card count.
            data = DrawNextDeckCard();
        }

        var card = PoolManager.Spawn(_allGameUseDataSet.Card);
        if (card == null) return;

        card.DealStartPos = _gameOperation.DealStartPos;
        card.CardInit(data);
        if (owner != BelongTo.No)
        {
            card.owner = owner;
        }

        GlobalEventCenter.TableGetCard.Invoke(card);
    }

    private void DrawCardsToOwner(BelongTo owner)
    {
        _drawOwnerOverride = owner;
        try
        {
            DrawCards();
        }
        finally
        {
            _drawOwnerOverride = BelongTo.No;
        }
    }

    private void BurnOneCard()
    {
        if (_deckIndex >= _deck.Count)
        {
            NewGameInit();
        }

        // 不实例化卡牌，直接丢弃一张牌（烧卡）
        if (_deckIndex < _deck.Count)
        {
            var burned = _deck[_deckIndex++];
            var context = SkillTriggerContext.Create(TriggerTiming.OnBurnCard, SkillSourceType.System);
            context.BurnedCard = burned;
            context.GameState  = DataStream.I.CurrentState;
            GlobalEventCenter.OnSkillTrigger.Invoke(context);
            Debug.Log($"Burned card: {burned.f_Suits}-{burned.f_Number} (index {_deckIndex - 1})");
        }
    }

    private void SetDeck(int __deck = 1)
    {
        _decksOfCards = __deck;
    }

    private void CardAndDiceInit()
    {
        SetDeck();
        NewGameInit();
        ResetJokerRoundState();
    }

    private void ResetJokerRoundState()
    {
        _drawsWithoutJoker         = 0;
        _publicSmallJokerTriggered = false;
        _publicBigJokerTriggered   = false;
    }

    private bool TryGrantJokerOnDraw(BelongTo owner)
    {
        if (owner == BelongTo.No) return false;
        if (!CanRollJokerNow()) return false;
        if (!ShouldTriggerJokerNow())
        {
            _drawsWithoutJoker++;
            return false;
        }

        var kind = RollJokerKind();
        if (owner == BelongTo.Public)
        {
            if (CanGrantPublicJoker(kind) == false)
            {
                var fallbackKind = kind == JokerKind.Small ? JokerKind.Big : JokerKind.Small;
                if (CanGrantPublicJoker(fallbackKind))
                    kind = fallbackKind;
                else
                {
                    _drawsWithoutJoker++;
                    return false;
                }
            }

            GrantJokerToCharacter(DataStream.I?.PlayerAtt, kind);
            GrantJokerToCharacter(DataStream.I?.NpcAtt, kind);
            MarkPublicJokerTriggered(kind);
            _drawsWithoutJoker = 0;
            Debug.Log($"Public draw triggered {kind} Joker for both Player and NPC.");
            return true;
        }

        var target = ResolveOwnerAttribute(owner);
        if (target == null)
        {
            _drawsWithoutJoker++;
            return false;
        }

        GrantJokerToCharacter(target, kind);
        _drawsWithoutJoker = 0;
        Debug.Log($"{target.CharacterName} draw triggered {kind} Joker.");
        return true;
    }

    private bool CanRollJokerNow()
    {
        if (DBTool.Joker == null || DBTool.Joker.Count == 0) return false;

        var state = DataStream.I != null ? DataStream.I.CurrentState : GameState.NotStarted;
        return state is GameState.DealHoleCards
            or GameState.DealFlop
            or GameState.DealTurn
            or GameState.DealRiver
            or GameState.PreFlopBetting
            or GameState.FlopBetting
            or GameState.TurnBetting
            or GameState.RiverBetting;
    }

    private bool ShouldTriggerJokerNow()
    {
        var drawChance = Mathf.Clamp01(_gameOperation != null ? _gameOperation.JokerDrawChance : 0f);
        var pityDraws  = Mathf.Max(0, _gameOperation != null ? _gameOperation.JokerPityDraws : 0);

        if (pityDraws > 0 && _drawsWithoutJoker >= pityDraws)
            return true;

        return Random.value <= drawChance;
    }

    private JokerKind RollJokerKind()
    {
        var bigRate = Mathf.Clamp01(_gameOperation != null ? _gameOperation.BigJokerRate : 0.5f);
        return Random.value <= bigRate ? JokerKind.Big : JokerKind.Small;
    }

    private bool CanGrantPublicJoker(JokerKind kind)
    {
        return kind switch
        {
            JokerKind.Small => !_publicSmallJokerTriggered,
            JokerKind.Big   => !_publicBigJokerTriggered,
            _               => false
        };
    }

    private void MarkPublicJokerTriggered(JokerKind kind)
    {
        switch (kind)
        {
            case JokerKind.Small:
                _publicSmallJokerTriggered = true;
                break;
            case JokerKind.Big:
                _publicBigJokerTriggered = true;
                break;
        }
    }

    private static void GrantJokerToCharacter(CharacterAttribute character, JokerKind kind)
    {
        if (character == null || kind == JokerKind.None) return;
        character.AddJokerCharge(kind);
    }

    private static CharacterAttribute ResolveOwnerAttribute(BelongTo owner)
    {
        return owner switch
        {
            BelongTo.Player => DataStream.I?.PlayerAtt,
            BelongTo.Npc    => DataStream.I?.NpcAtt,
            _               => null
        };
    }

    private PokerData DrawNextDeckCard()
    {
        if (_deckIndex >= _deck.Count)
            NewGameInit();

        return _deck[_deckIndex++];
    }

    protected override void EventListener()
    {
        GlobalEventCenter.StartGameCardSystemInit.RemoveListener(CardAndDiceInit);
        GlobalEventCenter.StartGameCardSystemInit.AddListener(CardAndDiceInit);
        GlobalEventCenter.CardSystemDrawCard.RemoveListener(DrawCards);
        GlobalEventCenter.CardSystemDrawCard.AddListener(DrawCards);
        GlobalEventCenter.CardSystemDrawCardToOwner.RemoveListener(DrawCardsToOwner);
        GlobalEventCenter.CardSystemDrawCardToOwner.AddListener(DrawCardsToOwner);
        GlobalEventCenter.CardSystemBurnCard.RemoveListener(BurnOneCard);
        GlobalEventCenter.CardSystemBurnCard.AddListener(BurnOneCard);
        GlobalEventCenter.CardSystemSetDeck.RemoveListener(SetDeck);
        GlobalEventCenter.CardSystemSetDeck.AddListener(SetDeck);
    }
}
