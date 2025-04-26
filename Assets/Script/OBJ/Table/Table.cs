using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

public class Table : OBJ
{
    public CardParent playerCardBoxParent;
    public CardParent publicCardBoxParent;
    public CardParent npcCardBoxParent;

    public CharacterData Player => playerCardBoxParent.Self;
    public CharacterData Npc => npcCardBoxParent.Self;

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
            case BelongTo.Npc:
                npcCardBoxParent.SetCell(__cell);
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
        npcCardBoxParent.CloseAll();
        publicCardBoxParent.CloseAll();
    }

    public void DestroyAllCard()
    {
        playerCardBoxParent.DestroyAllCard();
        npcCardBoxParent.DestroyAllCard();
        publicCardBoxParent.DestroyAllCard();
    }

    public void ShowAll()
    {
        playerCardBoxParent.ShowAll();
        npcCardBoxParent.ShowAll();
        publicCardBoxParent.ShowAll();
    }

    public void Show(BelongTo __belongTo, int i)
    {
        switch (__belongTo)
        {
            case BelongTo.Player:
                playerCardBoxParent.Show(i);
                break;
            case BelongTo.Npc:
                npcCardBoxParent.Show(i);
                break;
            case BelongTo.Public:
                publicCardBoxParent.Show(i);
                break;
            default:
                $"{nameof(BelongTo)}:{__belongTo}超限".Exception();
                break;
        }
    }

    [Button]
    public void TestPlayCard()
    {
        GM.CardSystem.GetCard(BelongTo.Player, true);
        GM.CardSystem.GetCard(BelongTo.Npc, true);
        GM.CardSystem.GetCard(BelongTo.Public, true);
        GM.CardSystem.GetCard(BelongTo.Player, true);
        GM.CardSystem.GetCard(BelongTo.Npc, true);
        for (int i = 0; i < 4; i++)
        {
            GM.CardSystem.GetCard(BelongTo.Public, true);
        }

        GM.Rule.EndRound();
    }

    [Button]
    public void NewTurn()
    {
        DestroyAllCard();
        HideAll();
    }
}