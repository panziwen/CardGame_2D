using System;
using System.Collections.Generic;
using ExcleTool;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class CardSystem : BaseSystem
{
    private readonly TableSystem       _tableSystem;
    private readonly AllGameUseDataSet _allGameUseDataSet;
    private readonly GameOperation     _gameOperation;
    private readonly EventCenter       _eventCenter;
    public           List<CardCell>    AllCardCells  = new List<CardCell>();
    private          List<PokerData>   _deck         = new List<PokerData>();
    public           int               _decksOfCards = 1;

    // 标记当前已经发出的牌索引
    private int _deckIndex = 1;

    public CardSystem(TableSystem tableSystem, AllGameUseDataSet allGameUseDataSet, GameOperation gameOperation,
                      EventCenter eventCenter)
    {
        _tableSystem       = tableSystem;
        _allGameUseDataSet = allGameUseDataSet;
        _gameOperation     = gameOperation;
        _eventCenter       = eventCenter;
    }


    public void Init()
    {
        _deck.Clear();
        for (var i = 0; i < _decksOfCards; i++)
        {
            if (_deck.Count == 0)
            {
                _deck = new List<PokerData>(PokerData._AllCardNoJoker);
            }
            else
            {
                _deck.AddRange(new List<PokerData>(PokerData._AllCardNoJoker));
            }
        }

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
    }

    public List<CardCell> GetCard(BelongTo __belongTo, bool __flip, int __count = 1)
    {
        // switch (__belongTo)
        // {
        //     case BelongTo.Player:
        //         if (!_tableSystem.playerCardBoxParent.CanSetCard) return null;
        //         break;
        //     case BelongTo.Npc:
        //         if (!_tableSystem.npcCardBoxParent.CanSetCard) return null;
        //         break;
        //     case BelongTo.Public:
        //         if (!_tableSystem.publicCardBoxParent.CanSetCard) return null;
        //         break;
        //     default:
        //         return null;
        // }

        // 如果还没初始化或已经发完，再重新洗一次（可根据需求决定何时重新洗卡）
        if (_deck.Count == 0 || _deckIndex >= _deck.Count)
        {
            Init();
        }

        var drawnCards = new List<CardCell>();
        // for (var i = 0; i < __count; i++)
        // {
        //     // 若牌已发至末尾，重新洗牌
        //     if (_deckIndex >= _deck.Count)
        //     {
        //         Init();
        //     }
        //
        //     // 取出一张 PokerData
        //     var cardData = _deck[_deckIndex];
        //     _deckIndex++;
        //     // 实例化对应的 CardCell
        //     //NODE 需要修改
        //     var card = Object.Instantiate(_allGameUseDataSet.Card);
        //     card.CardInit(cardData, __flip);
        //     // 保存到管理列表并放在桌面
        //     AllCardCells.Add(card);
        //     _tableSystem.SetCard(__belongTo, card);
        //     drawnCards.Add(card);
        // }

        return drawnCards;
    }

    public void SetDeck(int __deck = 1)
    {
        _decksOfCards = __deck;
    }

    public void ClearDeck()
    {
        _decksOfCards = 1;
    }
}