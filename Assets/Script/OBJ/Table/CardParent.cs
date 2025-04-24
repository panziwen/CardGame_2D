using System.Collections.Generic;
using Org.BouncyCastle.Bcpg.OpenPgp;
using Sirenix.OdinInspector;
using UnityEngine;

public class CardParent : OBJ
{
    public RectTransform CardParenTransform;
    public CharacterData Self = new CharacterData();
    public CharacterData Enemy = new CharacterData();


    public CardBox Cell1;
    public CardBox Cell2;
    public CardBox Cell3;
    public CardBox Cell4;
    public CardBox Cell5;

    public int CurIndex => allBoxes.FindAll(d => d.isShow).Count;

    private List<CardBox> allBoxes = new List<CardBox>();

    protected override void FirstInit()
    {
        allBoxes.Add(Cell1);
        allBoxes.Add(Cell2);
        allBoxes.Add(Cell3);
        allBoxes.Add(Cell4);
        allBoxes.Add(Cell5);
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
        curBox.SetCell(__cell);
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
            _ => null,
        };
    }

    [Button]
    public void SetCardBoxPTransform()
    {
        CardParenTransform = (RectTransform)GetComponent<Transform>();
    }
}