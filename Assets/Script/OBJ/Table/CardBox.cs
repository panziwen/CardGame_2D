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
        posOrigin = GetComponent<RectTransform>().anchoredPosition;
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
        if (__cell.owner == BelongTo.Npc)
        {
            __cell.transform.localRotation = Quaternion.Euler(0, 0, 180);
        }
    }

    [Button]
    public void SetCardBoxPTransform()
    {
        CardBoxPTransform = (RectTransform)GetComponent<Transform>();
    }
}