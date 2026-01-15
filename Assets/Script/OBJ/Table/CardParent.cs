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
    
    [Header("Fan Layout Settings")]
    public float radius = 500f;
    public float angleStep = 10f;
    public float centerAngle = 90f; // 90 is top center
    public bool isFlipped = false;

    private readonly List<CardBox> allBoxes = new();
    public           int           CurIndex   => allBoxes.FindAll(d => d.isShow).Count;
    public           bool          CanSetCard => CurIndex < allBoxes.Count;

    protected override void FirstInit()
    {
        allBoxes.Clear();
        allBoxes.Add(Cell1);
        allBoxes.Add(Cell2);
        allBoxes.Add(Cell3);
        allBoxes.Add(Cell4);
        allBoxes.Add(Cell5);
        
        UpdateCellsLayout();

        foreach (var o in allBoxes)
        {
            o.PosInit();
        }
    }

    [Button]
    public void UpdateCellsLayout()
    {
        if (allBoxes.Count == 0)
        {
            allBoxes.Add(Cell1);
            allBoxes.Add(Cell2);
            allBoxes.Add(Cell3);
            allBoxes.Add(Cell4);
            allBoxes.Add(Cell5);
        }

        int count = allBoxes.Count;
        for (int i = 0; i < count; i++)
        {
            if (allBoxes[i] == null) continue;

            // Calculate angle for this cell
            // Center the cells around centerAngle
            float offset = (i - (count - 1) / 2f) * angleStep;
            float angle = centerAngle + (isFlipped ? -offset : offset);

            float rad = angle * Mathf.Deg2Rad;
            Vector2 pos = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
            
            // Adjust position relative to the pivot/center if needed
            // Here we assume the CardParent's origin is the center of the circle
            RectTransform rect = allBoxes[i].GetComponent<RectTransform>();
            rect.anchoredPosition = pos;

            // Rotation to face outwards or inwards
            float rotationAngle = angle - 90f; 
            rect.localRotation = Quaternion.Euler(0, 0, rotationAngle);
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