using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class CardSystem : BaseSystem
{
    private AllGameUseDataSet _allGameUseDataSet;
    private List<PokerData>   _deck = new();

    // 标记当前已经发出的牌索引
    private int           _deckIndex         = 1;
    private int           _decksOfCards      = 1;
    private BelongTo      _drawOwnerOverride = BelongTo.No;
    private int           _drawsWithoutJokerCharacter;
    private int           _drawsWithoutJokerPublic;
    private GameOperation _gameOperation;
    private int           _publicBigJokerTriggeredCount;
    private int           _publicSmallJokerTriggeredCount;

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
        var owner          = _drawOwnerOverride;
        var data           = DrawNextDeckCard();
        var jokerTriggered = TryGrantJokerOnDraw(owner);
        if (jokerTriggered)
            // Joker consumes this draw slot; deal one extra normal card to keep card count.
            data = DrawNextDeckCard();

        var card = PoolManager.Spawn(_allGameUseDataSet.Card);
        if (card == null) return;

        card.InjectAllGameUseDataSet(_allGameUseDataSet);
        card.DealStartPos = _gameOperation.DealStartPos;
        card.CardInit(data);
        if (owner != BelongTo.No)
        {
            card.owner = owner;

            // [RuleModifier] Info_OneOpen: 公开一张手牌
            // 逻辑：如果是 NPC 的手牌，且生效了 Info_OneOpen 规则，且 NPC 手牌数量还不足 1 张时，强制翻开
            if (owner == BelongTo.Npc)
                if (RuleModifierManager.I != null && RuleModifierManager.I.HasRule("Info_OneOpen"))
                {
                    var npcAtt = DataStream.I.NpcAtt;
                    if (npcAtt != null && npcAtt.HandCards.Count == 0) // 发第一张牌时
                        card.IsFaceUp = true;                          // 翻开
                }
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
        if (_deckIndex >= _deck.Count) NewGameInit();

        // 不实例化卡牌，直接丢弃一张牌（烧卡）
        if (_deckIndex < _deck.Count)
        {
            var burned = _deck[_deckIndex++];
            SkillFlow.EmitSkillTiming(TriggerTiming.BeforeBurnCard, SkillSourceType.System, burnedCard: burned);
            SkillFlow.EmitSkillTiming(TriggerTiming.OnBurnCard,     SkillSourceType.System, burnedCard: burned);
            SkillFlow.EmitSkillTiming(TriggerTiming.AfterBurnCard,  SkillSourceType.System, burnedCard: burned);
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
        _drawsWithoutJokerPublic        = 0;
        _drawsWithoutJokerCharacter     = 0;
        _publicSmallJokerTriggeredCount = 0;
        _publicBigJokerTriggeredCount   = 0;
    }

    private bool TryGrantJokerOnDraw(BelongTo owner)
    {
        if (owner == BelongTo.No) return false;
        if (!CanRollJokerNow()) return false;
        if (!ShouldTriggerJokerNow(owner))
        {
            IncreaseJokerPityCounter(owner);
            return false;
        }

        var kind = RollJokerKind();
        if (owner == BelongTo.Public)
        {
            if (!CanGrantPublicJoker(kind))
            {
                var fallbackKind = kind == JokerKind.Small ? JokerKind.Big : JokerKind.Small;
                if (CanGrantPublicJoker(fallbackKind))
                {
                    kind = fallbackKind;
                }
                else
                {
                    IncreaseJokerPityCounter(owner);
                    return false;
                }
            }

            GrantJokerToCharacter(DataStream.I?.PlayerAtt, kind);
            GrantJokerToCharacter(DataStream.I?.NpcAtt,    kind);
            MarkPublicJokerTriggered(kind);
            ResetJokerPityCounter(owner);
            GlobalEventCenter.OnPublicJokerTriggered.Invoke(kind);
            Debug.Log($"Public draw triggered {kind} Joker for both Player and NPC.");
            return true;
        }

        var target = ResolveOwnerAttribute(owner);
        if (target == null)
        {
            IncreaseJokerPityCounter(owner);
            return false;
        }

        GrantJokerToCharacter(target, kind);
        ResetJokerPityCounter(owner);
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
                        or GameState.PreFlopDice
                        or GameState.PreFlopBetting
                        or GameState.FlopBetting
                        or GameState.TurnBetting
                        or GameState.RiverBetting;
    }

    private bool ShouldTriggerJokerNow(BelongTo owner)
    {
        var drawChance = ResolveJokerDrawChance(owner);
        var pityDraws  = ResolveJokerPityDraws(owner);
        var pityCount  = GetJokerPityCounter(owner);

        if (pityDraws > 0 && pityCount >= pityDraws)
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
        var smallLimit = ResolvePublicJokerRoundLimit(JokerKind.Small);
        var bigLimit   = ResolvePublicJokerRoundLimit(JokerKind.Big);

        return kind switch
        {
            JokerKind.Small => smallLimit > 0 && _publicSmallJokerTriggeredCount < smallLimit,
            JokerKind.Big   => bigLimit   > 0 && _publicBigJokerTriggeredCount   < bigLimit,
            _               => false
        };
    }

    private void MarkPublicJokerTriggered(JokerKind kind)
    {
        switch (kind)
        {
            case JokerKind.Small:
                _publicSmallJokerTriggeredCount++;
                break;
            case JokerKind.Big:
                _publicBigJokerTriggeredCount++;
                break;
        }
    }

    private float ResolveJokerDrawChance(BelongTo owner)
    {
        if (_gameOperation == null) return 0f;
        if (owner == BelongTo.Public && _gameOperation.UseSeparatePublicJokerChance)
            return Mathf.Clamp01(_gameOperation.PublicJokerDrawChance);
        return Mathf.Clamp01(_gameOperation.JokerDrawChance);
    }

    private int ResolveJokerPityDraws(BelongTo owner)
    {
        if (_gameOperation == null) return 0;
        if (owner == BelongTo.Public && _gameOperation.UseSeparatePublicJokerPity)
            return Mathf.Max(0, _gameOperation.PublicJokerPityDraws);
        return Mathf.Max(0, _gameOperation.JokerPityDraws);
    }

    private int GetJokerPityCounter(BelongTo owner)
    {
        return owner == BelongTo.Public ? _drawsWithoutJokerPublic : _drawsWithoutJokerCharacter;
    }

    private void IncreaseJokerPityCounter(BelongTo owner)
    {
        if (owner == BelongTo.Public)
            _drawsWithoutJokerPublic++;
        else
            _drawsWithoutJokerCharacter++;
    }

    private void ResetJokerPityCounter(BelongTo owner)
    {
        if (owner == BelongTo.Public)
            _drawsWithoutJokerPublic = 0;
        else
            _drawsWithoutJokerCharacter = 0;
    }

    private int ResolvePublicJokerRoundLimit(JokerKind kind)
    {
        if (_gameOperation == null) return 1;
        return kind switch
        {
            JokerKind.Small => Mathf.Max(0, _gameOperation.PublicSmallJokerPerRoundLimit),
            JokerKind.Big   => Mathf.Max(0, _gameOperation.PublicBigJokerPerRoundLimit),
            _               => 0
        };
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
