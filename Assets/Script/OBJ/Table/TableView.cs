using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TableView : OBJ
{
    public           Canvas            parent;
    public           CardParent        playerCardBoxParent;
    public           CardParent        publicCardBoxParent;
    public           CardParent        npcCardBoxParent;
    public           bool              isShow;
    private          AllGameUseDataSet _allGameUseData;
    private readonly Queue<DiceCell>   _dicePool    = new();
    private readonly List<DiceCell>    _activeDices = new();

    public void Init(AllGameUseDataSet allGameUseData,
                     Action            onInitComplete = null)
    {
        _allGameUseData = allGameUseData;
        CoroutineHost.I.Run(InitRoutine(onInitComplete));
        GlobalEventCenter.TableShow.RemoveListener(OnTableShow);
        GlobalEventCenter.TableShow.AddListener(OnTableShow);
    }

    private void OnTableShow()
    {
        publicCardBoxParent.Show();
        playerCardBoxParent.Show();
        npcCardBoxParent.Show();
    }

    private IEnumerator InitRoutine(Action onInitComplete)
    {
        yield return new WaitForSeconds(0.2f); // 模拟异步任务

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

        if (publicCardBoxParent != null)
        {
            publicCardBoxParent.enableFanLayout = false;
        }

        HideAll();
        Hide();
        onInitComplete?.Invoke();
    }


    public void HideAll()
    {
        publicCardBoxParent.Hide();
        playerCardBoxParent.Hide();
        npcCardBoxParent.Hide();
        playerCardBoxParent.CloseAllCell();
        npcCardBoxParent.CloseAllCell();
        publicCardBoxParent.CloseAllCell();
        RecycleAllDice();
    }

    public void DestroyAllCard()
    {
        publicCardBoxParent.Hide();
        playerCardBoxParent.Hide();
        npcCardBoxParent.Hide();
        playerCardBoxParent.DestroyAllCard();
        npcCardBoxParent.DestroyAllCard();
        publicCardBoxParent.DestroyAllCard();
        RecycleAllDice();
    }

    public void CreateDice(DiceAttribute diceAttribute)
    {
        if (diceAttribute == null || _allGameUseData == null || _allGameUseData.Dice == null) return;

        var dice = GetDiceFromPool();
        if (dice == null) return;
        dice.transform.SetParent(parent.transform);
        dice.gameObject.SetActive(true);
        dice.Init(diceAttribute);
        _activeDices.Add(dice);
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
        gameObject.SetActive(false);
    }

    public void Show()
    {
        isShow = true;
        gameObject.SetActive(true);
    }

    public void RecycleAllDice()
    {
        for (var i = _activeDices.Count - 1; i >= 0; i--)
        {
            var dice = _activeDices[i];
            if (dice == null) continue;

            dice.ResetForPool();
            _dicePool.Enqueue(dice);
        }

        _activeDices.Clear();
    }

    private DiceCell GetDiceFromPool()
    {
        while (_dicePool.Count > 0)
        {
            var pooledDice = _dicePool.Dequeue();
            if (pooledDice != null)
                return pooledDice;
        }

        return Instantiate(_allGameUseData.Dice);
    }

    private void OnDestroy()
    {
        if (DataStream.I == null) return;
        GlobalEventCenter.TableShow.RemoveListener(OnTableShow);
    }
}