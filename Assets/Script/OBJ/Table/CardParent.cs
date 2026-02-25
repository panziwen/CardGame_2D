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

    [Header("Fan Layout Settings")] public bool    enableFanLayout = true;
    public                                 float   radiusX         = 500f;
    public                                 float   radiusY         = 500f;
    public                                 float   angleStep       = 10f;
    public                                 float   centerAngle     = 90f; // 90 is top center
    public                                 bool    isFlipped;
    public                                 Vector2 fanOffset = Vector2.zero; // Offset from pivot

    private readonly List<CardBox> allBoxes = new();
    public           int           CurIndex   => GetOccupiedCount();
    public           bool          CanSetCard => FindNextAvailableBoxIndex() >= 0;

    protected override void FirstInit()
    {
        if (this == null) return;

        allBoxes.Clear();
        allBoxes.Add(Cell1);
        allBoxes.Add(Cell2);
        allBoxes.Add(Cell3);
        allBoxes.Add(Cell4);
        allBoxes.Add(Cell5);

        UpdateCellsLayout();

        foreach (var o in allBoxes)
        {
            if (o == null) continue;
            o.PosInit();
        }
    }

    [Button]
    public void UpdateCellsLayout()
    {
        if (!enableFanLayout) return;

        if (allBoxes.Count == 0)
        {
            allBoxes.Add(Cell1);
            allBoxes.Add(Cell2);
            allBoxes.Add(Cell3);
            allBoxes.Add(Cell4);
            allBoxes.Add(Cell5);
        }

        var count = allBoxes.Count;
        for (var i = 0; i < count; i++)
        {
            if (allBoxes[i] == null) continue;

            // Calculate angle for this cell
            // Center the cells around centerAngle
            var offset = (i - (count - 1) / 2f) * angleStep;
            var angle  = centerAngle + (isFlipped ? -offset : offset);

            var rad = angle * Mathf.Deg2Rad;
            var pos = new Vector2(Mathf.Cos(rad) * radiusX, Mathf.Sin(rad) * radiusY);

            // Adjust position relative to the pivot/center + offset
            var rect = allBoxes[i].GetComponent<RectTransform>();
            if (rect == null) continue;
            rect.anchoredPosition = pos + fanOffset;

            // Rotation to face outwards or inwards
            var rotationAngle = angle - 90f;
            rect.localRotation = Quaternion.Euler(0, 0, rotationAngle);
        }
    }

    public void DestroyAllCard()
    {
        foreach (var o in allBoxes)
        {
            if (o == null) continue;
            if (o.cell != null)
            {
                PoolManager.Recycle(o.cell);
                o.cell = null;
            }
        }

        CloseAllCell();
    }

    public void Show()
    {
        if (!this) return;
        try
        {
            var go = gameObject;
            if (!go) return;
            if (!go.activeSelf)
                go.SetActive(true);
            FirstInit();
        }
        catch (MissingReferenceException)
        {
            // Scene/object teardown may race with delayed hide/show callbacks.
        }
    }

    public void Hide()
    {
        if (!this) return;
        try
        {
            var go = gameObject;
            if (!go) return;
            if (go.activeSelf)
                go.SetActive(false);
        }
        catch (MissingReferenceException)
        {
            // Scene/object teardown may race with delayed hide/show callbacks.
        }
    }

    public void CloseAllCell()
    {
        if (Cell1 != null) Cell1.Hide();
        if (Cell2 != null) Cell2.Hide();
        if (Cell3 != null) Cell3.Hide();
        if (Cell4 != null) Cell4.Hide();
        if (Cell5 != null) Cell5.Hide();
    }

    public void ShowAllCell()
    {
        if (Cell1 != null) Cell1.Show();
        if (Cell2 != null) Cell2.Show();
        if (Cell3 != null) Cell3.Show();
        if (Cell4 != null) Cell4.Show();
        if (Cell5 != null) Cell5.Show();
    }

    public void SetCell(CardCell __cell)
    {
        if (__cell == null) return;

        var boxIndex = FindNextAvailableBoxIndex();
        if (boxIndex < 0)
        {
            Debug.LogError(
                           $"CardParent {gameObject.name} has no available box. Occupied: {GetOccupiedCount()}, Max: {allBoxes.Count}");
            return;
        }

        var curBox = Show(boxIndex);
        if (curBox == null)
        {
            Debug.LogError($"CardParent {gameObject.name} failed to get CardBox at index {boxIndex}.");
            return;
        }

        __cell.box = curBox;
        curBox.SetCell(__cell);
    }

    private CardBox Show(int i)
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

    private int GetOccupiedCount()
    {
        var count = 0;
        for (var i = 0; i < allBoxes.Count; i++)
        {
            var box = allBoxes[i];
            if (box == null) continue;
            if (box.cell != null)
                count++;
        }

        return count;
    }

    private int FindNextAvailableBoxIndex()
    {
        for (var i = 0; i < allBoxes.Count; i++)
        {
            var box = allBoxes[i];
            if (box == null) continue;
            if (box.cell == null)
                return i;
        }

        return -1;
    }

    [Button]
    public void SetCardBoxPTransform()
    {
        CardParenTransform = (RectTransform)GetComponent<Transform>();
    }
}
