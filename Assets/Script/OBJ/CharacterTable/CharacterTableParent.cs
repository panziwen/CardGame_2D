using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CharacterTableParent : OBJ
{
    private GameFlowController gameFlow;
    private CharacterData      _curData;
    public  CharacterTable     cell;

    public void Connect(CharacterData characterData, GameFlowController _gameFlow, EventCenter _eventCenter)
    {
        _curData = characterData;
        gameFlow = _gameFlow;
        Init(_eventCenter);
        cell.Init(_curData, gameFlow, this);
    }
}