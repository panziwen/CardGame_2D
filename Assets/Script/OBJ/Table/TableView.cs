using System;
using System.Collections;
using UnityEngine;

public class TableView : OBJ
{
    public  CardParent        playerCardBoxParent;
    public  CardParent        publicCardBoxParent;
    public  CardParent        npcCardBoxParent;
    public  bool              isShow;
    private AllGameUseDataSet _allGameUseData;
    private AnimationDisplay  _animationDisplay;
    private TableSystem       _tableSystem;
    public  TableSystem       TableSystem => _tableSystem;

    public void Init(TableSystem tableSystem, AnimationDisplay animationDisplay, AllGameUseDataSet allGameUseData,
                     Action      onInitComplete = null)
    {
        _tableSystem      = tableSystem;
        _allGameUseData   = allGameUseData;
        _animationDisplay = animationDisplay;
        CoroutineHost.I.Run(InitRoutine(onInitComplete));
    }

    private IEnumerator InitRoutine(Action onInitComplete)
    {
        yield return new WaitForSeconds(0.2f); // 模拟异步任务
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
        _animationDisplay.ClearHand();
    }

    public void CreateDice(DicePackage dicePackage)
    {
        var dice = Instantiate(_allGameUseData.Dice);
        dice.Init(dicePackage);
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

        // switch (__belongTo)
        // {
        //     case BelongTo.Player:
        //         playerCardBoxParent.Show(i);
        //         break;
        //     case BelongTo.Npc:
        //         npcCardBoxParent.Show(i);
        //         break;
        //     case BelongTo.Public:
        //         publicCardBoxParent.Show(i);
        //         break;
        //     default:
        //         $"{nameof(BelongTo)}:{__belongTo}超限".Exception();
        //         break;
        // }
    }
}