using System;
using System.Collections;
using System.IO;
using UnityEngine;

public class SaveSystemSever : CustomSingleton<SaveSystemSever>
{
    public string SaveSlotData      = "SaveData/Slot_0";
    public string LegacyGameData    = "SaveData/CurGameSaveData";
    public string LegacyPlayerData  = "SaveData/PlayerCharacter";
    public string LegacyNpcData     = "SaveData/NpcCharacter";
    public string LegacyGameSetting = "SaveData/GameSetting";
    public string LegacyWorldData   = "SaveData/WorldProgress";
    public string LegacyMetaData    = "SaveData/MetaProgress";

    private const string SnapshotKey      = "SaveSnapshot";
    private const string BattleShardKey   = "BattleShard";
    private const string WorldProgressKey = "WorldProgress";
    private const string MetaProgressKey  = "MetaProgress";
    private const string GameSettingKey   = "GameSetting";
    private const string SaveHeaderKey    = "SaveHeader";
    private const int    SplitFormatVer   = 1;

    private enum SaveDataSource
    {
        None = 0,
        Split,
        Snapshot,
        LegacySplit
    }

    [Serializable]
    private class BattleShard
    {
        public int                               Version = SplitFormatVer;
        public string                            SavedAt;
        public SaveSystemClass.CurGameSaveData   CurGameSaveData = new();
        public SaveSystemClass.CharacterSaveData PlayerSaveData  = new();
        public SaveSystemClass.CharacterSaveData NpcSaveData     = new();

        public void EnsureValid()
        {
            CurGameSaveData ??= new SaveSystemClass.CurGameSaveData();
            PlayerSaveData  ??= new SaveSystemClass.CharacterSaveData();
            NpcSaveData     ??= new SaveSystemClass.CharacterSaveData();
            CurGameSaveData.PlayerSaveData = PlayerSaveData;
            CurGameSaveData.NpcSaveData    = NpcSaveData;
        }
    }

    [Serializable]
    private class SaveHeader
    {
        public int    FormatVersion;
        public string SavedAt;
        public bool   HasBattle;
        public bool   HasWorld;
        public bool   HasMeta;
        public bool   HasSetting;
        public bool   IsContinueValid;
    }

    private GameOperation _gameOperation;
    private Coroutine     _autoSaveRoutine;
    private bool          _isSaving;
    private bool          _isDirty = true;
    private readonly object _saveLock = new();

    private string SlotBasePath     => Path.Combine(Application.persistentDataPath, SaveSlotData);
    private string SlotDirectory    => SlotBasePath;
    private string BattlePath       => Path.Combine(SlotDirectory, "Battle.es3");
    private string WorldPath        => Path.Combine(SlotDirectory, "World.es3");
    private string MetaPath         => Path.Combine(SlotDirectory, "Meta.es3");
    private string SettingPath      => Path.Combine(SlotDirectory, "Setting.es3");
    private string HeaderPath       => Path.Combine(SlotDirectory, "Header.es3");
    private string SnapshotPath     => SlotBasePath + ".es3";
    private string SnapshotDataPath => Path.Combine(Application.dataPath, SaveSlotData + ".es3");

    public void Connect(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
    }

    public void Init()
    {
        EnsureSaveDirectory();

        if (DataStream.I?.GameSetting != null && _gameOperation != null && DataStream.I.GameSetting.AutoSave)
            StartAutoSaveLoop();
        else
            StopAutoSaveLoop();
    }

    public void ApplyAutoSaveSetting()
    {
        if (DataStream.I?.GameSetting != null && _gameOperation != null && DataStream.I.GameSetting.AutoSave)
            StartAutoSaveLoop();
        else
            StopAutoSaveLoop();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus) return;
        Save(force: true);
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        if (DataStream.TryGetExisting(out var ds) && ds != null)
            Save(force: true);
    }

    public void MarkDirty()
    {
        _isDirty = true;
    }

    public bool HasAnySaveData()
    {
        if (HasSplitSaveData()) return true;
        if (File.Exists(SnapshotPath) || File.Exists(SnapshotDataPath)) return true;

        if (HasLegacySaveData(Application.persistentDataPath)) return true;
        if (HasLegacySaveData(Application.dataPath)) return true;
        return false;
    }

    public bool HasValidContinueSave()
    {
        if (!TryLoadBestAvailable(out var snapshot, out _))
            return false;

        return IsValidContinueSnapshot(snapshot);
    }

    private void StartAutoSaveLoop()
    {
        if (_autoSaveRoutine != null)
            CoroutineHost.I.StopCoroutine(_autoSaveRoutine);

        _autoSaveRoutine = CoroutineHost.I.StartCoroutine(AutoSaveLoop());
    }

    private void StopAutoSaveLoop()
    {
        if (_autoSaveRoutine == null) return;
        CoroutineHost.I.StopCoroutine(_autoSaveRoutine);
        _autoSaveRoutine = null;
    }

    private IEnumerator AutoSaveLoop()
    {
        while (true)
        {
            var interval = _gameOperation != null ? Mathf.Max(5f, _gameOperation.AutoSaveTime) : 30f;
            yield return new WaitForSeconds(interval);
            Save();
        }
    }

    public void Save(bool force = false)
    {
        if (_isSaving) return;
        if (!force && !_isDirty) return;
        if (!TryGetDataStream(out var ds)) return;

        _isSaving = true;
        try
        {
            lock (_saveLock)
            {
                EnsureSaveDirectory();
                var snapshot = BuildSnapshotFromRuntime(ds);
                if (WriteSplitSnapshot(snapshot))
                    _isDirty = false;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Save failed: {e.Message}");
        }
        finally
        {
            _isSaving = false;
        }
    }

    public void Save<T>(string key, string path, T data)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        ES3.Save(key, data, path);
        MarkDirty();
    }

    public void Load()
    {
        if (DataStream.I == null) return;

        try
        {
            if (TryLoadBestAvailable(out var snapshot, out var source))
            {
                ApplySnapshot(snapshot);
                _isDirty = false;

                if (source != SaveDataSource.Split)
                {
                    Save(force: true);
                    Debug.Log($"[SaveSystem] Migrated save data to split format. source={source}");
                }

                return;
            }

            var defaultSnapshot = new SaveSystemClass.SaveSnapshot();
            defaultSnapshot.EnsureValid();
            ApplySnapshot(defaultSnapshot);
            _isDirty = true;
            Save(force: true);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Load failed: {e.Message}");
            var fallback = new SaveSystemClass.SaveSnapshot();
            fallback.EnsureValid();
            ApplySnapshot(fallback);
            _isDirty = true;
            Save(force: true);
        }
    }

    private bool WriteSplitSnapshot(SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot ??= new SaveSystemClass.SaveSnapshot();
        snapshot.EnsureValid();

        var savedAt = DateTime.Now.ToString("O");
        var battle = new BattleShard
        {
            SavedAt         = savedAt,
            CurGameSaveData = snapshot.CurGameSaveData,
            PlayerSaveData  = snapshot.PlayerSaveData,
            NpcSaveData     = snapshot.NpcSaveData
        };
        battle.EnsureValid();

        var header = new SaveHeader
        {
            FormatVersion   = SplitFormatVer,
            SavedAt         = savedAt,
            HasBattle       = true,
            HasWorld        = true,
            HasMeta         = true,
            HasSetting      = true,
            IsContinueValid = IsValidContinueSnapshot(snapshot)
        };

        try
        {
            SaveAtomic(BattleShardKey,   battle,                                                                  BattlePath);
            SaveAtomic(WorldProgressKey, snapshot.WorldProgress ?? new SaveSystemClass.WorldProgressSaveData(), WorldPath);
            SaveAtomic(MetaProgressKey,  snapshot.MetaProgress  ?? new SaveSystemClass.MetaProgressSaveData(),  MetaPath);
            SaveAtomic(GameSettingKey,   snapshot.GameSetting   ?? new SaveSystemClass.GameSettingSaveData(),   SettingPath);
            SaveAtomic(SaveHeaderKey,    header,                                                                 HeaderPath);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Split save failed: {e.Message}");
            return false;
        }
    }

    private static void SaveAtomic<T>(string key, T data, string targetPath)
    {
        var dir = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var tempPath = targetPath + ".tmp";
        if (File.Exists(tempPath))
            File.Delete(tempPath);

        ES3.Save(key, data, tempPath);
        if (File.Exists(targetPath))
            File.Delete(targetPath);
        File.Move(tempPath, targetPath);
    }

    private bool TryLoadBestAvailable(out SaveSystemClass.SaveSnapshot snapshot, out SaveDataSource source)
    {
        if (TryLoadSplit(out snapshot))
        {
            source = SaveDataSource.Split;
            return true;
        }

        if (TryLoadSnapshotFile(SnapshotPath, out snapshot) || TryLoadSnapshotFile(SnapshotDataPath, out snapshot))
        {
            source = SaveDataSource.Snapshot;
            return true;
        }

        if (TryLoadLegacy(out snapshot))
        {
            source = SaveDataSource.LegacySplit;
            return true;
        }

        source   = SaveDataSource.None;
        snapshot = null;
        return false;
    }

    private bool TryLoadSplit(out SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot = null;
        if (!File.Exists(BattlePath)) return false;

        if (!TryLoadObject(BattleShardKey, BattlePath, out BattleShard battle) || battle == null)
            return false;

        battle.EnsureValid();

        var loaded = new SaveSystemClass.SaveSnapshot
        {
            SavedAt         = battle.SavedAt,
            CurGameSaveData = battle.CurGameSaveData,
            PlayerSaveData  = battle.PlayerSaveData,
            NpcSaveData     = battle.NpcSaveData,
            GameSetting     = LoadOptional(GameSettingKey, SettingPath, new SaveSystemClass.GameSettingSaveData()),
            WorldProgress   = LoadOptional(WorldProgressKey, WorldPath, new SaveSystemClass.WorldProgressSaveData()),
            MetaProgress    = LoadOptional(MetaProgressKey, MetaPath, new SaveSystemClass.MetaProgressSaveData())
        };

        if (TryLoadObject(SaveHeaderKey, HeaderPath, out SaveHeader header) &&
            header != null &&
            !string.IsNullOrWhiteSpace(header.SavedAt))
            loaded.SavedAt = header.SavedAt;

        loaded.EnsureValid();
        snapshot = loaded;
        return true;
    }

    private bool TryLoadSnapshotFile(string path, out SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot = null;
        if (string.IsNullOrWhiteSpace(path) || File.Exists(path) == false) return false;

        try
        {
            var loaded = ES3.Load<SaveSystemClass.SaveSnapshot>(SnapshotKey, path);
            if (loaded == null) return false;
            loaded.EnsureValid();
            snapshot = loaded;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] Snapshot load skipped ({path}): {e.Message}");
            return false;
        }
    }

    private bool TryLoadLegacy(out SaveSystemClass.SaveSnapshot snapshot)
    {
        if (TryLoadLegacyFromBasePath(Application.persistentDataPath, out snapshot))
            return true;

        if (TryLoadLegacyFromBasePath(Application.dataPath, out snapshot))
            return true;

        snapshot = null;
        return false;
    }

    private bool TryLoadLegacyFromBasePath(string basePath, out SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot = new SaveSystemClass.SaveSnapshot();

        var gamePath    = Path.Combine(basePath, LegacyGameData    + ".es3");
        var playerPath  = Path.Combine(basePath, LegacyPlayerData  + ".es3");
        var npcPath     = Path.Combine(basePath, LegacyNpcData     + ".es3");
        var settingPath = Path.Combine(basePath, LegacyGameSetting + ".es3");
        var worldPath   = Path.Combine(basePath, LegacyWorldData   + ".es3");
        var metaPath    = Path.Combine(basePath, LegacyMetaData    + ".es3");

        var hasAnyFile = File.Exists(gamePath) || File.Exists(playerPath) || File.Exists(npcPath) ||
                         File.Exists(settingPath) || File.Exists(worldPath) || File.Exists(metaPath);
        if (!hasAnyFile)
        {
            snapshot = null;
            return false;
        }

        TryLoadLegacyObject("CurGameSaveData", gamePath, out SaveSystemClass.CurGameSaveData gameData);
        TryLoadLegacyObject("PlayerCharacter", playerPath, out SaveSystemClass.CharacterSaveData playerData);
        TryLoadLegacyObject("NpcCharacter", npcPath, out SaveSystemClass.CharacterSaveData npcData);
        TryLoadLegacyObject("GameSetting", settingPath, out SaveSystemClass.GameSettingSaveData gameSetting);
        TryLoadLegacyObject(WorldProgressKey, worldPath, out SaveSystemClass.WorldProgressSaveData worldData);
        TryLoadLegacyObject(MetaProgressKey, metaPath, out SaveSystemClass.MetaProgressSaveData metaData);

        snapshot.CurGameSaveData = gameData    ?? new SaveSystemClass.CurGameSaveData();
        snapshot.PlayerSaveData  = playerData  ?? new SaveSystemClass.CharacterSaveData();
        snapshot.NpcSaveData     = npcData     ?? new SaveSystemClass.CharacterSaveData();
        snapshot.GameSetting     = gameSetting ?? new SaveSystemClass.GameSettingSaveData();
        snapshot.WorldProgress   = worldData   ?? new SaveSystemClass.WorldProgressSaveData();
        snapshot.MetaProgress    = metaData    ?? new SaveSystemClass.MetaProgressSaveData();
        snapshot.SavedAt         = DateTime.Now.ToString("O");
        snapshot.EnsureValid();
        return true;
    }

    private static bool TryLoadLegacyObject<T>(string key, string path, out T data) where T : class
    {
        data = null;
        if (File.Exists(path) == false) return false;

        try
        {
            data = ES3.Load<T>(key, path);
            return data != null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] Legacy load skipped ({key}@{path}): {e.Message}");
            return false;
        }
    }

    private static bool TryLoadObject<T>(string key, string path, out T data) where T : class
    {
        data = null;
        if (File.Exists(path) == false) return false;

        try
        {
            data = ES3.Load<T>(key, path);
            return data != null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] Split load skipped ({key}@{path}): {e.Message}");
            return false;
        }
    }

    private static T LoadOptional<T>(string key, string path, T fallback) where T : class
    {
        if (fallback == null) return null;
        if (!TryLoadObject(key, path, out T data) || data == null)
            return fallback;
        return data;
    }

    private static void ApplySnapshot(SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot ??= new SaveSystemClass.SaveSnapshot();
        snapshot.EnsureValid();
        DataStream.I.ApplyLoadedSaveData(snapshot);
    }

    private static SaveSystemClass.SaveSnapshot BuildSnapshotFromRuntime(DataStream ds)
    {
        var now = DateTime.Now;
        if (ds.CurGameSaveData != null)
        {
            ds.CurGameSaveData.Time = now.ToString("yy-MM-dd HH:mm:ss");
            ds.CurGameSaveData.SetSavedGameState(ds.CurrentState);
            ds.CurGameSaveData.SetSavedTurnPhase(ds.CurrentTurnPhase);
        }

        SyncCharacterRuntimeStateToSaveData(ds.PlayerAtt, ds.PlayerSaveData);
        SyncCharacterRuntimeStateToSaveData(ds.NpcAtt, ds.NpcSaveData);

        var snapshot = new SaveSystemClass.SaveSnapshot
        {
            SavedAt         = now.ToString("O"),
            CurGameSaveData = ds.CurGameSaveData,
            PlayerSaveData  = ds.PlayerSaveData,
            NpcSaveData     = ds.NpcSaveData,
            GameSetting     = ds.GameSetting,
            WorldProgress   = ds.WorldProgress,
            MetaProgress    = ds.MetaProgress
        };

        snapshot.EnsureValid();
        return snapshot;
    }

    private static bool TryGetDataStream(out DataStream ds)
    {
        ds = null;
        if (!DataStream.TryGetExisting(out var existing) || existing == null)
            return false;
        ds = existing;
        return true;
    }

    private static void SyncCharacterRuntimeStateToSaveData(CharacterAttribute attribute,
                                                            SaveSystemClass.CharacterSaveData saveData)
    {
        if (attribute == null || saveData == null) return;

        saveData.SetRoundRuntimeState(attribute.ActionType, attribute.HasActed, attribute.HasUsedDice,
                                      attribute.CurrentBet, attribute.RoundContribution, attribute.LastBetAmount);
    }

    private void EnsureSaveDirectory()
    {
        if (!string.IsNullOrWhiteSpace(SlotDirectory))
            Directory.CreateDirectory(SlotDirectory);

        var snapshotDir = Path.GetDirectoryName(SnapshotPath);
        if (!string.IsNullOrWhiteSpace(snapshotDir))
            Directory.CreateDirectory(snapshotDir);
    }

    private bool HasSplitSaveData()
    {
        return File.Exists(BattlePath) || File.Exists(WorldPath) || File.Exists(MetaPath) || File.Exists(SettingPath);
    }

    private bool HasLegacySaveData(string basePath)
    {
        var gamePath    = Path.Combine(basePath, LegacyGameData    + ".es3");
        var playerPath  = Path.Combine(basePath, LegacyPlayerData  + ".es3");
        var npcPath     = Path.Combine(basePath, LegacyNpcData     + ".es3");
        var settingPath = Path.Combine(basePath, LegacyGameSetting + ".es3");
        var worldPath   = Path.Combine(basePath, LegacyWorldData   + ".es3");
        var metaPath    = Path.Combine(basePath, LegacyMetaData    + ".es3");

        return File.Exists(gamePath) || File.Exists(playerPath) || File.Exists(npcPath) ||
               File.Exists(settingPath) || File.Exists(worldPath) || File.Exists(metaPath);
    }

    private static bool IsValidContinueSnapshot(SaveSystemClass.SaveSnapshot snapshot)
    {
        if (snapshot == null) return false;
        snapshot.EnsureValid();
        return IsValidCharacterSave(snapshot.PlayerSaveData) &&
               IsValidCharacterSave(snapshot.NpcSaveData);
    }

    private static bool IsValidCharacterSave(SaveSystemClass.CharacterSaveData saveData)
    {
        if (saveData == null) return false;
        return !string.IsNullOrWhiteSpace(saveData.CID) || !string.IsNullOrWhiteSpace(saveData.CharacterName);
    }
}
