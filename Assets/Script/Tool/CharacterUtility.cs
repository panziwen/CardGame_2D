using System;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CharacterUtility
{
    private static AllGameUseDataSet _allGameUseDataSet;
    private static AISystem          _aiSystem;
    private static TableSystem       _tableSystem;

    public static void Init(AllGameUseDataSet allGameUseDataSet, AISystem aiSystem, TableSystem tableSystem)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _aiSystem          = aiSystem;
        _tableSystem       = tableSystem;
    }

    public static Character CreateCharacter(CharacterData data, bool isPlayer)
    {
        //bug 这里要重新调整内容了
        if (data != null)
        {
            var       character       = _allGameUseDataSet.Character.Find(d => d.Name == data.f_CID);
            Character characterPrefab = null;
            if (character != null && character.Prefab != null)
            {
                characterPrefab = Object.Instantiate(character.Prefab);
                //
                DataStream.I.CreateCharacterSaveData(isPlayer);
                characterPrefab.CharacterInit(data, _aiSystem, _tableSystem);
            }

            DataStream.I.SetCharacter(characterPrefab);
            return characterPrefab;
        }

        Debug.LogException(new Exception("当前传入数据为空,请检查表格数据"));
        return null;
    }

    public static void CreateCharacterDataByName(string characterName)
    {
        if (string.IsNullOrEmpty(characterName))
        {
            Debug.LogException(new Exception($"传入名字为空请检查调用"));
            return;
        }

        var data = DBTool.AllCharacterData.Find(d => d.f_CharacterName == characterName);
        if (data != null)
        {
            CreateCharacter(data, data.IsPlayer());
        }
        else
        {
            Debug.LogException(new Exception($"名字为{characterName}的角色数据不存在,请检查表格"));
        }
    }

    public static void CreateCharacterDataByID(string characterID)
    {
        if (string.IsNullOrEmpty(characterID))
        {
            Debug.LogException(new Exception($"传入ID为空请检查调用"));
            return;
        }

        var data = DBTool.AllCharacterData.Find(d => d.f_CID == characterID);
        if (data != null)
        {
            CreateCharacter(data, data.IsPlayer());
        }
        else
        {
            Debug.LogException(new Exception($"ID为{characterID}的角色数据不存在,请检查表格"));
        }
    }

    public static void CreateCharacterDataBySaveData(SaveSystemClass.CharacterSaveData saveData)
    {
        if (saveData == null)
        {
            Debug.LogException(new Exception("传入的存档数据为空请检查调用"));
            return;
        }

        Character character = null;
        var characterData = DBTool.AllCharacterData.Find(d => d.f_CharacterName == saveData.CharacterName) ??
                            DBTool.AllCharacterData.Find(d => d.f_CID           == saveData.CID);
        character = CreateCharacter(characterData, characterData.IsPlayer());
        if (character != null)
        {
            character.Attribute.Init(saveData);
            //todo 存档内容赋值
        }
    }
}