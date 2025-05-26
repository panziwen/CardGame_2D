using System;
using System.Collections.Generic;
using ExcleTool;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class TableSystem : BaseSystem
{
    private readonly AllGameUseDataSet _allGameUseDataSet;
    private readonly EventCenter       _eventCenter;
    private          TableView         _table;
    private          List<PokerData>   _deck;
    private          List<CardCell>    AllCardCells = new List<CardCell>();
    private          BelongTo          next;

    public TableSystem(AllGameUseDataSet allGameUseDataSet, EventCenter eventCenter)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _eventCenter       = eventCenter;
    }

    public void CreateTable()
    {
        _table = GameObject.Instantiate(_allGameUseDataSet.Table, Vector3.zero, Quaternion.identity);
        if (_table != null)
        {
            _table.Init(this, () =>
            {
                _table.Show();
                _eventCenter.TableInit.Invoke();
            });
        }
    }

    public void SetCards(List<PokerData> cards, bool flip)
    {
        foreach (var data in cards)
        {
            var card = Object.Instantiate(_allGameUseDataSet.Card);
            card.CardInit(data, flip);
            AllCardCells.Add(card);

            // 这里根据归属地，放到不同的区域
            switch (next)
            {
                case BelongTo.Player:
                    _table.playerCardBoxParent.SetCell(card);
                    break;
                case BelongTo.Npc:
                    _table.npcCardBoxParent.SetCell(card);
                    break;
                case BelongTo.Public:
                    _table.publicCardBoxParent.SetCell(card);
                    break;
            }
        }
    }

    public void SetCardData(List<PokerData> pokerData)
    {
        _deck = pokerData;
    }

    private int _playerCardCount = 0;
    private int _npcCardCount    = 0;

    public BelongTo SetBelongTo(GameState curState)
    {
        // 只处理发底牌阶段（DealHoleCards）
        if (curState != GameState.DealHoleCards)
        {
            return BelongTo.No;
        }

        // 若发牌结束直接重置并返回 No
        if (_playerCardCount >= 2 && _npcCardCount >= 2)
        {
            _playerCardCount = 0;
            _npcCardCount    = 0;
            next             = BelongTo.No;
            return BelongTo.No;
        }

        // 首次决定谁先发
        if (next == BelongTo.No)
        {
            next = Random.value > 0.5f ? BelongTo.Player : BelongTo.Npc;
        }

        BelongTo current = next;

        // 发牌 & 计数
        if (current == BelongTo.Player)
        {
            _playerCardCount++;
            // 下一个该NPC
            next = BelongTo.Npc;
        }
        else if (current == BelongTo.Npc)
        {
            _npcCardCount++;
            // 下一个该Player
            next = BelongTo.Player;
        }

        return current;
    }
}