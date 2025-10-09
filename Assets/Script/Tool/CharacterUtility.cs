using System;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CharacterUtility
{
    private static AllGameUseDataSet _allGameUseDataSet;
    private static AISystem          _aiSystem;
    private static TableSystem       _tableSystem;
    private static EventCenter       _eventCenter;

    public static void Init(AllGameUseDataSet allGameUseDataSet, AISystem aiSystem, TableSystem tableSystem,
                            EventCenter       eventCenter)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _aiSystem          = aiSystem;
        _tableSystem       = tableSystem;
        _eventCenter       = eventCenter;
    }

    public static Character CreateCharacter(CharacterData data)
    {
        if (data != null)
        {
            var       character       = _allGameUseDataSet.Character.Find(d => d.Name == data.f_CID);
            Character characterPrefab = null;
            if (character != null && character.Prefab != null)
            {
                characterPrefab = Object.Instantiate(character.Prefab);
                characterPrefab.CharacterInit(data, _aiSystem, _tableSystem, _eventCenter);
            }

            if (data.IsPlayer())
            {
                DataStream.Player = characterPrefab;
            }

            if (data.IsNpc() || data.IsBoss())
            {
                DataStream.Npc = characterPrefab;
            }

            return characterPrefab;
        }

        Debug.LogException(new Exception("当前传入数据为空,请检查表格数据"));
        return null;
    }

    public static void CreateCharacterDataByName(string characterName)
    {
    }

    public static void CreateCharacterDataByID(string characterID)
    {
    }

    public static void CreateCharacterDataBySaveData(SaveSystemClass.CharacterSaveData saveData)
    {
    }
}