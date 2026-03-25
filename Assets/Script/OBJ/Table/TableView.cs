using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TableView : OBJ
{
    public           Canvas                              parent;
    public           CardParent                          playerCardBoxParent;
    public           CardParent                          publicCardBoxParent;
    public           CardParent                          npcCardBoxParent;
    public           bool                                isShow;
    private readonly Dictionary<DiceAttribute, DiceCell> _activeDiceByAttribute = new();
    private          AllGameUseDataSet                   _allGameUseData;
    private          GameOperation                       _gameOperation;

    private void OnDestroy()
    {
        GlobalEventCenter.TableShow.RemoveListener(OnTableShow);
        if (!DataStream.TryGetExisting(out var ds) || ds?.EventCenter == null) return;
        ds.EventCenter.TableShow.RemoveListener(OnTableShow);
    }

    public void Init(AllGameUseDataSet allGameUseData,
                     GameOperation     gameOperation,
                     Action            onInitComplete = null)
    {
        _allGameUseData = allGameUseData;
        _gameOperation  = gameOperation;
        CoroutineHost.I.Run(InitRoutine(onInitComplete));
        GlobalEventCenter.TableShow.RemoveListener(OnTableShow);
        GlobalEventCenter.TableShow.AddListener(OnTableShow);
    }

    private void OnTableShow()
    {
        SafeCardParentShow(publicCardBoxParent);
        SafeCardParentShow(playerCardBoxParent);
        SafeCardParentShow(npcCardBoxParent);
    }

    private IEnumerator InitRoutine(Action onInitComplete)
    {
        yield return new WaitForSeconds(0.2f); // 模拟异步任务
        if (this == null || gameObject == null) yield break;

        if (playerCardBoxParent != null)
        {
            playerCardBoxParent.centerAngle = 90f; // Bottom center facing up
            playerCardBoxParent.isFlipped   = false;
            // Radius can be adjusted so the "arc" starts below the screen/anchor
            // If radius is 500 and fanOffset.y is -500, the center of the circle is at (0, -500)
            // and the cards will appear near (0,0) fanned out.
            // Using different radiusX and radiusY to make it spread more horizontally
            playerCardBoxParent.radiusX = 500f;
            playerCardBoxParent.radiusY = 161f;
            playerCardBoxParent.UpdateCellsLayout();
        }

        if (npcCardBoxParent != null)
        {
            npcCardBoxParent.centerAngle = 270f; // Top center facing down
            npcCardBoxParent.isFlipped   = true; // Symmetrical flip
            npcCardBoxParent.radiusX     = 500f;
            // NPC 在顶部，Y 需要朝下展开到屏幕内
            npcCardBoxParent.radiusY = 161f;
            npcCardBoxParent.UpdateCellsLayout();
        }

        if (publicCardBoxParent != null) publicCardBoxParent.enableFanLayout = false;

        HideAll();
        Hide();
        onInitComplete?.Invoke();
    }


    public void HideAll()
    {
        SafeCardParentHide(publicCardBoxParent);
        SafeCardParentHide(playerCardBoxParent);
        SafeCardParentHide(npcCardBoxParent);
        SafeCardParentCloseAllCells(playerCardBoxParent);
        SafeCardParentCloseAllCells(npcCardBoxParent);
        SafeCardParentCloseAllCells(publicCardBoxParent);
        RecycleAllDice();
    }

    public void DestroyAllCard()
    {
        SafeCardParentHide(publicCardBoxParent);
        SafeCardParentHide(playerCardBoxParent);
        SafeCardParentHide(npcCardBoxParent);
        SafeCardParentDestroyAllCard(playerCardBoxParent);
        SafeCardParentDestroyAllCard(npcCardBoxParent);
        SafeCardParentDestroyAllCard(publicCardBoxParent);
        RecycleAllDice();
    }

    public void CreateDice(DiceAttribute diceAttribute)
    {
        if (diceAttribute == null || _allGameUseData == null || _allGameUseData.Dice == null) return;

        if (_activeDiceByAttribute.TryGetValue(diceAttribute, out var existingDice) && existingDice != null)
        {
            existingDice.Init(diceAttribute, OnDiceRollResolved, _gameOperation, _allGameUseData);
            return;
        }

        var parentTransform = parent != null ? parent.transform : transform;
        var dice            = PoolManager.Spawn(_allGameUseData.Dice, parentTransform);
        if (dice == null) return;
        dice.Init(diceAttribute, OnDiceRollResolved, _gameOperation, _allGameUseData);
        _activeDiceByAttribute[diceAttribute] = dice;
    }

    public void ShowAll()
    {
        playerCardBoxParent.ShowAllCell();
        npcCardBoxParent.ShowAllCell();
        publicCardBoxParent.ShowAllCell();
    }

    public void Hide()
    {
        isShow = false;
        if (!this) return;
        try
        {
            var go = gameObject;
            if (!go) return;
            go.SetActive(false);
        }
        catch (MissingReferenceException)
        {
            // Scene teardown can invalidate object before delayed callbacks complete.
        }
    }

    public void Show()
    {
        isShow = true;
        if (!this) return;
        try
        {
            var go = gameObject;
            if (!go) return;
            go.SetActive(true);
        }
        catch (MissingReferenceException)
        {
            // Scene teardown can invalidate object before delayed callbacks complete.
        }
    }

    public void RecycleAllDice()
    {
        foreach (var dice in _activeDiceByAttribute.Values)
        {
            if (dice == null) continue;
            PoolManager.Recycle(dice);
        }

        _activeDiceByAttribute.Clear();
    }

    private void OnDiceRollResolved(DiceCell diceCell)
    {
        if (diceCell == null) return;

        var attr = diceCell.DiceAttribute;
        if (attr != null                                                 &&
            _activeDiceByAttribute.TryGetValue(attr, out var mappedDice) &&
            mappedDice == diceCell)
            _activeDiceByAttribute.Remove(attr);
        else
            RemoveDiceByValue(diceCell);

        PoolManager.RecycleAfter(diceCell, GetDiceRecycleDelay());
    }

    private void RemoveDiceByValue(DiceCell diceCell)
    {
        DiceAttribute targetKey = null;
        foreach (var kv in _activeDiceByAttribute)
        {
            if (kv.Value != diceCell) continue;
            targetKey = kv.Key;
            break;
        }

        if (targetKey != null)
            _activeDiceByAttribute.Remove(targetKey);
    }

    private float GetDiceRecycleDelay()
    {
        var op = _gameOperation;
        if (op == null) return 0.18f;
        return Mathf.Max(0f, op.DiceVisualRecycleDelay);
    }

    private static void SafeCardParentShow(CardParent cardParent)
    {
        if (cardParent == null) return;
        try
        {
            cardParent.Show();
        }
        catch (MissingReferenceException)
        {
            // The card parent was destroyed between queued callback and execution.
        }
    }

    private static void SafeCardParentHide(CardParent cardParent)
    {
        if (cardParent == null) return;
        try
        {
            cardParent.Hide();
        }
        catch (MissingReferenceException)
        {
            // The card parent was destroyed between queued callback and execution.
        }
    }

    private static void SafeCardParentCloseAllCells(CardParent cardParent)
    {
        if (cardParent == null) return;
        try
        {
            cardParent.CloseAllCell();
        }
        catch (MissingReferenceException)
        {
            // The card parent was destroyed between queued callback and execution.
        }
    }

    private static void SafeCardParentDestroyAllCard(CardParent cardParent)
    {
        if (cardParent == null) return;
        try
        {
            cardParent.DestroyAllCard();
        }
        catch (MissingReferenceException)
        {
            // The card parent was destroyed between queued callback and execution.
        }
    }
}
