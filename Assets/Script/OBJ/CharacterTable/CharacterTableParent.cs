using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CharacterTableParent : OBJ
{
    private GameFlow gameFlow;
    private CharacterData      _curData;
    public  CharacterTable     cell;

    public void Connect(CharacterData characterData, GameFlow _gameFlow)
    {
        _curData = characterData;
        gameFlow = _gameFlow;
        cell.Init(_curData, gameFlow, this);
    }
}