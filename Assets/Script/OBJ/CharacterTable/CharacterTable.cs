using NPOI.POIFS.Properties;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CharacterTable : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public  Canvas               canvas;
    public  Image                CharacterImage;
    public  Image                TableImage;
    private CharacterData        curData;
    private CharacterTableParent parent;
    private GameFlowController   gameFlow;

    public void Init(CharacterData _data, GameFlowController _gameFlow, CharacterTableParent _parent)
    {
        curData  = _data;
        parent   = _parent;
        gameFlow = _gameFlow;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        gameObject.SetActive(false);
        CharacterUtility.CreateCharacter(curData, curData.IsPlayer());
        gameFlow.GlobalUIManager.SceneFlow.LoadScene(AppScene.Game);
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