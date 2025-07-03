using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public class CardSystem : BaseSystem
{
    private EventCenter     _eventCenter;
    private TableSystem     _tableSystem;
    private CardRule        _cardRule;
    private List<PokerData> _deck = new();

    private CharacterPackage player => _tableSystem.PlayerAtt;
    private CharacterPackage enemy  => _tableSystem.NpcAtt;

    // 标记当前已经发出的牌索引
    private int _deckIndex    = 1;
    public  int _decksOfCards = 1;

    public void Init(TableSystem tableSystem, EventCenter eventCenter, CardRule cardRule)
    {
        _tableSystem = tableSystem;
        _eventCenter = eventCenter;
        _cardRule    = cardRule;
    }

    public void ReTurn()
    {
        NewGameInit();
    }

    public void NewGameInit()
    {
        _deck.Clear();
        for (var i = 0; i < _decksOfCards; i++)
            if (_deck.Count == 0)
                _deck = new List<PokerData>(PokerData._AllCardNoJoker);
            else
                _deck.AddRange(new List<PokerData>(PokerData._AllCardNoJoker));

        Shuffle();
    }

    public void Shuffle()
    {
        for (var i = _deck.Count - 1; i > 0; i--)
        {
            var r = Random.Range(0, i + 1);
            // 交换
            (_deck[i], _deck[r]) = (_deck[r], _deck[i]);
        }

        // 重置发牌索引
        _deckIndex = 0;
        _tableSystem.SetCardData(_deck);
    }

    public List<PokerData> DrawCards(int count)
    {
        var result = new List<PokerData>();
        for (var i = 0; i < count; i++)
        {
            if (_deckIndex >= _deck.Count)
                NewGameInit();

            result.Add(_deck[_deckIndex++]);
        }

        return result;
    }

    public void SetDeck(int __deck = 1)
    {
        _decksOfCards = __deck;
    }

    public void ClearDeck()
    {
        _decksOfCards = 1;
    }

    public void PushCard(CardCell cardCell)
    {
        cardCell.FlipCard();
    }

    public void FlipCard(CardCell cardCell)
    {
        if (cardCell.Skill != null)
        {
            cardCell.Skill.EventCenter.OnMagicCardPlayed.Invoke();
        }

        cardCell.FlipCard();
    }

    public void FlipAllCard(bool isPlayer)
    {
        var cur = isPlayer ? player : enemy;
        if (cur == null) return;

        foreach (var card in cur.HandCards)
        {
            if (card.Parent.CardFont._isFaceUp == false)
            {
                FlipCard(card.Parent);
            }
        }
    }

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}