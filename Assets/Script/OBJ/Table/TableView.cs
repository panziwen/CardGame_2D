using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TableView : OBJ
{
    public  CardParent        playerCardBoxParent;
    public  CardParent        publicCardBoxParent;
    public  CardParent        npcCardBoxParent;
    public  bool              isShow;
    private AllGameUseDataSet _allGameUseData;
    private TableSystem       _tableSystem;

    public void Init(TableSystem tableSystem, AllGameUseDataSet allGameUseData,
                     Action      onInitComplete = null)
    {
        _tableSystem    = tableSystem;
        _allGameUseData = allGameUseData;
        CoroutineHost.I.Run(InitRoutine(onInitComplete));
    }

    private IEnumerator InitRoutine(Action onInitComplete)
    {
        yield return new WaitForSeconds(0.2f); // 模拟异步任务

        if (playerCardBoxParent != null)
        {
            playerCardBoxParent.centerAngle = 90f; // Bottom center facing up
            playerCardBoxParent.isFlipped = false;
            playerCardBoxParent.UpdateCellsLayout();
        }

        if (npcCardBoxParent != null)
        {
            npcCardBoxParent.centerAngle = 270f; // Top center facing down
            npcCardBoxParent.isFlipped = true; // Symmetrical flip
            npcCardBoxParent.UpdateCellsLayout();
        }

        HideAll();
        Hide();
        onInitComplete?.Invoke();
    }


    public void HideAll()
    {
        playerCardBoxParent.CloseAll();
        npcCardBoxParent.CloseAll();
        publicCardBoxParent.CloseAll();
    }

    public void DestroyAllCard()
    {
        playerCardBoxParent.DestroyAllCard();
        npcCardBoxParent.DestroyAllCard();
        publicCardBoxParent.DestroyAllCard();
        // OBJAnimationUtil.ClearHand();
    }

    public void CreateDice(DiceAttribute diceAttribute)
    {
        var dice = Instantiate(_allGameUseData.Dice);
        dice.Init(diceAttribute);
    }

    public void ShowAll()
    {
        playerCardBoxParent.ShowAll();
        npcCardBoxParent.ShowAll();
        publicCardBoxParent.ShowAll();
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
}