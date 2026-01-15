using NPOI.OpenXmlFormats.Wordprocessing;
using Sirenix.OdinInspector;
using UnityEngine;

public class CardBox : OBJ
{
    public RectTransform CardBoxPTransform;
    public bool          isShow;
    public CardCell      cell;
    public TableView     Table;
    public Vector2       posOrigin;

    public void PosInit()
    {
        var pos = GetComponent<RectTransform>().anchoredPosition;
        posOrigin.x = pos.x;
    }

    public void SetCell(CardCell __cell)
    {
        cell = __cell;
        SetPosition(cell);
        Show();
    }

    public void Hide()
    {
        isShow = false;
        gameObject.SetActive(isShow);
    }

    public void Show()
    {
        isShow = true;
        gameObject.SetActive(isShow);
    }

    private void SetPosition(CardCell __cell)
    {
        __cell.transform.SetParent(transform);
        __cell.transform.localPosition = Vector3.zero;
        __cell.transform.localScale    = Vector3.one;
        __cell.transform.localRotation = Quaternion.identity;
    }

    [Button]
    public void SetCardBoxPTransform()
    {
        CardBoxPTransform = (RectTransform)GetComponent<Transform>();
    }
}