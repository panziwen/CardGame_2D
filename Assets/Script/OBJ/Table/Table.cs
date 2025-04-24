using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

public class Table : OBJ
{
    public CardParent playerCardBoxParent;
    public CardParent publicCardBoxParent;
    public CardParent enemyCardBoxParent;
    public CharacterData Player => playerCardBoxParent.Self;
    public CharacterData Enemy => enemyCardBoxParent.Self;

    protected override void FirstInit()
    {
        HideAll();
    }

    public void SetCard(BelongTo __belongTo, CardCell __cell)
    {
        switch (__belongTo)
        {
            case BelongTo.Player:
                playerCardBoxParent.SetCell(__cell);
                break;
            case BelongTo.Enemy:
                enemyCardBoxParent.SetCell(__cell);
                break;
            case BelongTo.Public:
                publicCardBoxParent.SetCell(__cell);
                break;
            default:
                $"{nameof(BelongTo)}:{__belongTo}超限".Exception();
                break;
        }
    }

    private void HideAll()
    {
        playerCardBoxParent.CloseAll();
        enemyCardBoxParent.CloseAll();
    }

    public void ShowAll()
    {
        playerCardBoxParent.ShowAll();
        enemyCardBoxParent.ShowAll();
    }

    public void Show(bool self, int i)
    {
        if (self)
        {
            playerCardBoxParent.Show(i);
        }
        else
        {
            enemyCardBoxParent.Show(i);
        }
    }

    [Button]
    public void TestPlayCard()
    {
        GM.CardSystem.GetCard(BelongTo.Player, true);
        GM.CardSystem.GetCard(BelongTo.Enemy, true);
        GM.CardSystem.GetCard(BelongTo.Public, true);
        GM.CardSystem.GetCard(BelongTo.Player, true);
        GM.CardSystem.GetCard(BelongTo.Enemy, true);
        for (int i = 0; i < 4; i++)
        {
            GM.CardSystem.GetCard(BelongTo.Public, true);
        }
    }
}