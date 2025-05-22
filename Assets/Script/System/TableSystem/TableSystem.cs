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

    public BelongTo SetBelongTo(GameState __curState)
    {
        //node 不完善
        if (next == BelongTo.No)
        {
            var data = Random.Range(0, 1f);
            next = data > 0.5 ? BelongTo.Player : BelongTo.Npc;
            switch (next)
            {
                case BelongTo.Player:
                    _playerCardCount += 1;
                    break;
                case BelongTo.Npc:
                    _npcCardCount += 1;
                    break;
            }

            return next;
        }

        if (__curState == GameState.DealHoleCards && _playerCardCount == 2 && _npcCardCount == 2)
        {
            next             = BelongTo.No;
            _playerCardCount = _npcCardCount = 0;
            return next;
        }

        if (next == BelongTo.Player)
        {
            _playerCardCount += 1;
            next             =  BelongTo.Npc;
        }
        else if (next == BelongTo.Npc)
        {
            _npcCardCount += 1;
            next          =  BelongTo.Player;
        }

        return next;
    }
}