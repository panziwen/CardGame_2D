using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CharacterTable : OBJ, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    private GameFlowController gameFlow;
    public  Image              CharacterImage;
    public  Image              TableImage;
    private CharacterData      _curData;

    public void Init(CharacterData characterData)
    {
        _curData = characterData;
    }

    public void Connect(GameFlowController _gameFlow, EventCenter _eventCenter)
    {
        gameFlow = _gameFlow;
        Init(_eventCenter);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log("点击");
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Debug.Log("进入");
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Debug.Log("推出");
    }
}