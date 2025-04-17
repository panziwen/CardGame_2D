using Sirenix.OdinInspector;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BaseBtn : BaseUI, ICusBtnHandler
{
    public Button self;

    [Button]
    protected override void FirstInit()
    {
        if (self == null)
        {
            self = GetComponent<Button>();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
    }

    public void OnPointerExit(PointerEventData eventData)
    {
    }
}