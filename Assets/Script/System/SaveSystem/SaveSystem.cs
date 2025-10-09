using System;
using System.Collections.Generic;
using System.IO;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.U2D;

public static partial class SaveSystem
{
    public static           string        GameData    = "SaveData/CurGameSaveData";
    public static           string        PlayerData  = "SaveData/PlayerCharacter";
    public static           string        NpcData     = "SaveData/NpcCharacter";
    public static           string        GameSetting = "SaveData/GameSetting";
    private static          GameOperation _gameOperation;
    private static          Coroutine     _autoSaveRoutine;
    private static          bool          _isSaving = false;        // 防重入
    private static readonly object        _saveLock = new object(); // 简单互斥

    public static void Connect(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
    }


    public static void Init()
    {
        if (DataStream.GameSetting != null && _gameOperation != null)
        {
            if (DataStream.GameSetting.AutoSave)
            {
                // 启动自动存档协程（若已存在则先停止）
                if (_autoSaveRoutine != null)
                {
                    CoroutineHost.I.StopCoroutine(_autoSaveRoutine);
                }

                _autoSaveRoutine = CoroutineHost.I.StartCoroutine(AutoSaveLoop());
            }
            else
            {
                // 关闭自动存档
                if (_autoSaveRoutine != null)
                {
                    CoroutineHost.I.StopCoroutine(_autoSaveRoutine);
                    _autoSaveRoutine = null;
                }
            }
        }
    }

    private static System.Collections.IEnumerator AutoSaveLoop()
    {
        // 初次延迟可选：yield return null;
        while (true)
        {
            yield return new WaitForSeconds(_gameOperation.AutoSaveTime);
            // 可根据游戏状态判断是否允许保存，如在战斗/加载中跳过
            Save();
            // 也可在这里做日志或提示：Debug.Log("Auto-saved");
        }
    }


    public static void Save()
    {
        if (_isSaving) return;
        var curTime = System.DateTime.Now;
        DataStream.CurGameSaveData.Time = curTime.ToString("yy-MM-dd HH:mm:ss");
        _isSaving                       = true;
        try
        {
            lock (_saveLock)
            {
                var GamePath        = Path.Combine(Application.dataPath, GameData    + ".es3");
                var PlayerPath      = Path.Combine(Application.dataPath, PlayerData  + ".es3");
                var NpcPath         = Path.Combine(Application.dataPath, NpcData     + ".es3");
                var GameSettingPath = Path.Combine(Application.dataPath, GameSetting + ".es3");

                Directory.CreateDirectory(Path.GetDirectoryName(GamePath));
                Directory.CreateDirectory(Path.GetDirectoryName(PlayerPath));
                Directory.CreateDirectory(Path.GetDirectoryName(NpcPath));
                Directory.CreateDirectory(Path.GetDirectoryName(GameSettingPath));

                ES3.Save("CurGameSaveData", DataStream.CurGameSaveData, GamePath);
                ES3.Save("PlayerCharacter", DataStream.PlayerSaveData,  PlayerPath);
                ES3.Save("NpcCharacter",    DataStream.NpcSaveData,     NpcPath);
                ES3.Save("GameSetting",     DataStream.GameSetting,     GameSettingPath);
            }
        }
        finally
        {
            _isSaving = false;
        }
    }

    public static void Save<T>(string key, string path, T data)
    {
        ES3.Save(key, data, path);
    }

    public static void Load()
    {
        var GamePath = Path.Combine(Application.dataPath, GameData + ".es3");
        var PlayerPath = Path.Combine(Application.dataPath, PlayerData + ".es3");
        var NpcPath = Path.Combine(Application.dataPath, NpcData + ".es3");
        var GameSettingPath = Path.Combine(Application.dataPath, GameSetting + ".es3");
        DataStream.CurGameSaveData = ES3.Load("CurGameSaveData", GamePath) as SaveSystemClass.CurGameSaveData;
        DataStream.PlayerSaveData  = ES3.Load("PlayerCharacter", PlayerPath) as SaveSystemClass.CharacterSaveData;
        DataStream.NpcSaveData     = ES3.Load("NpcCharacter", NpcPath) as SaveSystemClass.CharacterSaveData;
        DataStream.GameSetting     = ES3.Load("GameSetting", GameSettingPath) as SaveSystemClass.GameSettingSaveData;
    }
}