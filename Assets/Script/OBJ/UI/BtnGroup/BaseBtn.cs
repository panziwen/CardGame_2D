using Sirenix.OdinInspector;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public abstract class BaseBtn : BaseUI, ICusBtnHandler
{
    public             Button   self;
    public             TMP_Text Text;
    public abstract void     Connect(GameFlowController gameFlow);

    public void OnPointerClick(PointerEventData eventData)
    {
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
    }

    public void OnPointerExit(PointerEventData eventData)
    {
    }

    [Button]
    protected override void FirstInit()
    {
        if (self == null) self = GetComponent<Button>();
        if (Text == null) Text = GetComponentInChildren<TMP_Text>();
    }
}