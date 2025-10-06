using System.Collections.Generic;
using System.IO;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.U2D;

public static partial class SaveSystem
{
    public static string GameData   = "SaveData/CurGameSaveData";
    public static string PlayerData = "SaveData/PlayerCharacter";
    public static string NpcData    = "SaveData/NpcCharacter";

    public static void Save()
    {
        var GamePath   = Path.Combine(Application.dataPath, GameData   + ".es3");
        var PlayerPath = Path.Combine(Application.dataPath, PlayerData + ".es3");
        var NpcPath    = Path.Combine(Application.dataPath, NpcData    + ".es3");
        ES3.Save("CurGameSaveData", DataStream.CurGameSaveData, GamePath);
        ES3.Save("PlayerCharacter", DataStream.PlayerCharacter, PlayerPath);
        ES3.Save("NpcCharacter",    DataStream.NpcCharacter,    NpcPath);
    }

    public static void Save<T>(string key, string path, T data)
    {
        ES3.Save(key, data, path);
    }

    public static void Load()
    {
        var GamePath   = Path.Combine(Application.dataPath, GameData   + ".es3");
        var PlayerPath = Path.Combine(Application.dataPath, PlayerData + ".es3");
        var NpcPath    = Path.Combine(Application.dataPath, NpcData    + ".es3");
        DataStream.CurGameSaveData = ES3.Load("CurGameSaveData", GamePath) as SaveSystemClass.CurGameSaveData;
        DataStream.PlayerCharacter = ES3.Load("PlayerCharacter", PlayerPath) as SaveSystemClass.CharacterSaveData;
        DataStream.NpcCharacter    = ES3.Load("NpcCharacter",    NpcPath) as SaveSystemClass.CharacterSaveData;
    }
}