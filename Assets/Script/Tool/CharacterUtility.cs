using System;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CharacterUtility
{
    private static AllGameUseDataSet _allGameUseDataSet;
    private static GameOperation _gameOperation;

    public static void Init(AllGameUseDataSet allGameUseDataSet, GameOperation gameOperation)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _gameOperation = gameOperation;
    }

    public static Character CreateCharacter(CharacterData data, bool isPlayer)
    {
        if (data == null)
        {
            Debug.LogException(new Exception("CharacterData is null."));
            return null;
        }

        var characterRef = _allGameUseDataSet.Character.Find(d => d.Name == data.f_CID);
        if (characterRef == null || characterRef.Prefab == null)
        {
            Debug.LogException(new Exception($"Character prefab missing: CID={data.f_CID}"));
            return null;
        }

        var characterPrefab = Object.Instantiate(characterRef.Prefab);
        DataStream.I.CreateCharacterSaveData(isPlayer);
        characterPrefab.CharacterInit(data, _gameOperation);
        DataStream.I.SetCharacter(characterPrefab);
        return characterPrefab;
    }

    public static void CreateCharacterDataByName(string characterName)
    {
        if (string.IsNullOrEmpty(characterName))
        {
            Debug.LogException(new Exception("characterName is null or empty."));
            return;
        }

        var data = DBTool.AllCharacterData.Find(d => d.f_CharacterName == characterName);
        if (data != null)
        {
            CreateCharacter(data, data.IsPlayer());
        }
        else
        {
            Debug.LogException(new Exception($"Character data not found by name: {characterName}"));
        }
    }

    public static void CreateCharacterDataByID(string characterID)
    {
        if (string.IsNullOrEmpty(characterID))
        {
            Debug.LogException(new Exception("characterID is null or empty."));
            return;
        }

        var data = DBTool.AllCharacterData.Find(d => d.f_CID == characterID);
        if (data != null)
        {
            CreateCharacter(data, data.IsPlayer());
        }
        else
        {
            Debug.LogException(new Exception($"Character data not found by id: {characterID}"));
        }
    }

    public static void CreateCharacterDataBySaveData(SaveSystemClass.CharacterSaveData saveData)
    {
        if (saveData == null)
        {
            Debug.LogException(new Exception("Save data is null."));
            return;
        }

        var characterData = DBTool.AllCharacterData.Find(d => d.f_CharacterName == saveData.CharacterName) ??
                            DBTool.AllCharacterData.Find(d => d.f_CID == saveData.CID);
        if (characterData == null)
        {
            Debug.LogException(new Exception($"No character data matched save: CID={saveData.CID}, Name={saveData.CharacterName}"));
            return;
        }

        var characterRef = _allGameUseDataSet.Character.Find(d => d.Name == characterData.f_CID);
        if (characterRef == null || characterRef.Prefab == null)
        {
            Debug.LogException(new Exception($"Character prefab missing: CID={characterData.f_CID}"));
            return;
        }

        var characterPrefab = Object.Instantiate(characterRef.Prefab);
        characterPrefab.CharacterInit(characterData, _gameOperation);

        // Continue mode: keep loaded save values (chips/history/etc.) and only bind runtime object.
        DataStream.I.SetCharacter(characterPrefab, overwriteSaveData: false, forceSave: false);
        characterPrefab.Attribute.Init(saveData);
    }
}
