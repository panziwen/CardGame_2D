using System.Collections.Generic;
using ExcleTool;
using UnityEngine;

public class TableSystem : BaseSystem
{
    private readonly AllGameUseDataSet _allGameUseDataSet;
    private readonly EventCenter       _eventCenter;
    private          TableView         _table;
    private          List<PokerData>   _deck;
    private          List<CardCell>    AllCardCells = new List<CardCell>();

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

    public void SetCards(BelongTo owner, List<PokerData> cards, bool flip)
    {
        foreach (var data in cards)
        {
            var card = Object.Instantiate(_allGameUseDataSet.Card);
            card.CardInit(data, flip);
            AllCardCells.Add(card);

            // 这里根据归属地，放到不同的区域
            switch (owner)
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
}