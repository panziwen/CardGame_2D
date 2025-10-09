using System;
using System.Collections.Generic;
using System.IO;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.U2D;

public partial class SaveSystemSever : CustomSingleton<SaveSystemSever>
{
    public           string        GameData    = "SaveData/CurGameSaveData";
    public           string        PlayerData  = "SaveData/PlayerCharacter";
    public           string        NpcData     = "SaveData/NpcCharacter";
    public           string        GameSetting = "SaveData/GameSetting";
    private          GameOperation _gameOperation;
    private          Coroutine     _autoSaveRoutine;
    private          bool          _isSaving = false;        // 防重入
    private readonly object        _saveLock = new object(); // 简单互斥

    public void Connect(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
    }


    public void Init()
    {
        if (DataStream.I.GameSetting != null && _gameOperation != null)
        {
            if (DataStream.I.GameSetting.AutoSave)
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

    private System.Collections.IEnumerator AutoSaveLoop()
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


    public void Save()
    {
        if (_isSaving) return;
        var curTime = System.DateTime.Now;
        DataStream.I.CurGameSaveData.Time = curTime.ToString("yy-MM-dd HH:mm:ss");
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

                ES3.Save("CurGameSaveData", DataStream.I.CurGameSaveData, GamePath);
                ES3.Save("PlayerCharacter", DataStream.I.PlayerSaveData,  PlayerPath);
                ES3.Save("NpcCharacter",    DataStream.I.NpcSaveData,     NpcPath);
                ES3.Save("GameSetting",     DataStream.I.GameSetting,     GameSettingPath);
            }
        }
        finally
        {
            _isSaving = false;
        }
    }

    public void Save<T>(string key, string path, T data)
    {
        ES3.Save(key, data, path);
    }

    public void Load()
    {
        var GamePath = Path.Combine(Application.dataPath, GameData + ".es3");
        var PlayerPath = Path.Combine(Application.dataPath, PlayerData + ".es3");
        var NpcPath = Path.Combine(Application.dataPath, NpcData + ".es3");
        var GameSettingPath = Path.Combine(Application.dataPath, GameSetting + ".es3");
        DataStream.I.CurGameSaveData = ES3.Load("CurGameSaveData", GamePath) as SaveSystemClass.CurGameSaveData;
        DataStream.I.PlayerSaveData  = ES3.Load("PlayerCharacter", PlayerPath) as SaveSystemClass.CharacterSaveData;
        DataStream.I.NpcSaveData     = ES3.Load("NpcCharacter", NpcPath) as SaveSystemClass.CharacterSaveData;
        DataStream.I.GameSetting     = ES3.Load("GameSetting", GameSettingPath) as SaveSystemClass.GameSettingSaveData;
    }
}