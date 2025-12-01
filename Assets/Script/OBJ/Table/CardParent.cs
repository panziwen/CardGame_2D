using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

public class CardParent : OBJ
{
    public RectTransform CardParenTransform;
    public TableView     table;
    public CardBox       Cell1;
    public CardBox       Cell2;
    public CardBox       Cell3;
    public CardBox       Cell4;
    public CardBox       Cell5;

    private readonly List<CardBox>                  allBoxes = new();
    public           List<(Suits suit, int number)> allCards = new();
    public           int                            CurIndex   => allBoxes.FindAll(d => d.isShow).Count;
    public           bool                           CanSetCard => CurIndex < allBoxes.Count;

    protected override void FirstInit()
    {
        allBoxes.Add(Cell1);
        allBoxes.Add(Cell2);
        allBoxes.Add(Cell3);
        allBoxes.Add(Cell4);
        allBoxes.Add(Cell5);
        foreach (var o in allBoxes)
        {
            o.PosInit();
        }
    }

    public void DestroyAllCard()
    {
        foreach (var o in allBoxes)
            if (o.cell != null)
            {
                DestroyImmediate(o.cell.gameObject);
                if (o != null) o.cell = null;
            }

        allCards.Clear();
        CloseAll();
    }

    public void CloseAll()
    {
        Cell1.Hide();
        Cell2.Hide();
        Cell3.Hide();
        Cell4.Hide();
        Cell5.Hide();
    }

    public void ShowAll()
    {
        Cell1.Show();
        Cell2.Show();
        Cell3.Show();
        Cell4.Show();
        Cell5.Show();
    }

    public void SetCell(CardCell __cell)
    {
        var curBox = Show(CurIndex);
        __cell.box = curBox;
        curBox.SetCell(__cell);
        allCards.Add((__cell.Attribute.Suit, __cell.Attribute.NumberInt));
    }

    public CardBox Show(int i)
    {
        return i switch
        {
            0 => Cell1,
            1 => Cell2,
            2 => Cell3,
            3 => Cell4,
            4 => Cell5,
            _ => null
        };
    }

    [Button]
    public void SetCardBoxPTransform()
    {
        CardParenTransform = (RectTransform)GetComponent<Transform>();
    }
}