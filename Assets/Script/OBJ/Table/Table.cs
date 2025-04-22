using System.Collections.Generic;
using UnityEngine;

public class Table : OBJ
{
    public CardParent selfCardBoxParent;
    public CardParent enemyCardBoxParent;

    protected override void FirstInit()
    {
        HideAll();
    }

    public void SetCard(CardCell __cell)
    {
        selfCardBoxParent.SetCell(__cell);
    }

    private void HideAll()
    {
        selfCardBoxParent.CloseAll();
        enemyCardBoxParent.CloseAll();
    }

    public void ShowAll()
    {
        selfCardBoxParent.ShowAll();
        enemyCardBoxParent.ShowAll();
    }

    public void Show(bool self, int i)
    {
        if (self)
        {
            selfCardBoxParent.Show(i);
        }
        else
        {
            enemyCardBoxParent.Show(i);
        }
    }
}