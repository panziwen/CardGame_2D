using System;
using System.Collections;
using System.IO;
using UnityEngine;

public class SaveSystemSever : CustomSingleton<SaveSystemSever>
{
    // New single snapshot file.
    public string SaveSlotData = "SaveData/Slot_0";

    // Legacy split files (for migration fallback).
    public string LegacyGameData    = "SaveData/CurGameSaveData";
    public string LegacyPlayerData  = "SaveData/PlayerCharacter";
    public string LegacyNpcData     = "SaveData/NpcCharacter";
    public string LegacyGameSetting = "SaveData/GameSetting";

    private const string SnapshotKey = "SaveSnapshot";

    private GameOperation _gameOperation;
    private Coroutine     _autoSaveRoutine;
    private bool          _isSaving;
    private bool          _isDirty = true;
    private readonly object _saveLock = new();

    private string SnapshotPath => Path.Combine(Application.persistentDataPath, SaveSlotData + ".es3");
    private string SnapshotTempPath => SnapshotPath + ".tmp";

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
        if (File.Exists(SnapshotPath)) return true;
        if (HasLegacySaveData(Application.persistentDataPath)) return true;
        if (HasLegacySaveData(Application.dataPath)) return true;
        return false;
    }

    public bool HasValidContinueSave()
    {
        if (TryLoadSnapshot(SnapshotPath, out var snapshot))
            return IsValidContinueSnapshot(snapshot);

        if (TryLoadLegacy(out var legacySnapshot))
            return IsValidContinueSnapshot(legacySnapshot);

        return false;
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
                ES3.Save(SnapshotKey, snapshot, SnapshotTempPath);
                ReplaceSnapshotFile();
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
        ES3.Save(key, data, path);
        MarkDirty();
    }

    public void Load()
    {
        if (DataStream.I == null) return;

        try
        {
            if (TryLoadSnapshot(SnapshotPath, out var snapshot))
            {
                ApplySnapshot(snapshot);
                _isDirty = false;
                return;
            }

            if (TryLoadLegacy(out var legacySnapshot))
            {
                ApplySnapshot(legacySnapshot);
                Save(force: true); // migrate to new single-file format.
                _isDirty = false;
                return;
            }

            // No save data found, keep defaults.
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

    private bool TryLoadSnapshot(string path, out SaveSystemClass.SaveSnapshot snapshot)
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
        // Try migration from persistentDataPath first.
        if (TryLoadLegacyFromBasePath(Application.persistentDataPath, out snapshot))
            return true;

        // Backward compatibility with old dataPath storage.
        if (TryLoadLegacyFromBasePath(Application.dataPath, out snapshot))
            return true;

        snapshot = null;
        return false;
    }

    private bool TryLoadLegacyFromBasePath(string basePath, out SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot = new SaveSystemClass.SaveSnapshot();

        var gamePath = Path.Combine(basePath, LegacyGameData + ".es3");
        var playerPath = Path.Combine(basePath, LegacyPlayerData + ".es3");
        var npcPath = Path.Combine(basePath, LegacyNpcData + ".es3");
        var settingPath = Path.Combine(basePath, LegacyGameSetting + ".es3");

        var hasAnyFile = File.Exists(gamePath) || File.Exists(playerPath) || File.Exists(npcPath) || File.Exists(settingPath);
        if (!hasAnyFile)
        {
            snapshot = null;
            return false;
        }

        TryLoadLegacyObject("CurGameSaveData", gamePath, out SaveSystemClass.CurGameSaveData gameData);
        TryLoadLegacyObject("PlayerCharacter", playerPath, out SaveSystemClass.CharacterSaveData playerData);
        TryLoadLegacyObject("NpcCharacter", npcPath, out SaveSystemClass.CharacterSaveData npcData);
        TryLoadLegacyObject("GameSetting", settingPath, out SaveSystemClass.GameSettingSaveData gameSetting);

        snapshot.CurGameSaveData = gameData ?? new SaveSystemClass.CurGameSaveData();
        snapshot.PlayerSaveData  = playerData ?? new SaveSystemClass.CharacterSaveData();
        snapshot.NpcSaveData     = npcData ?? new SaveSystemClass.CharacterSaveData();
        snapshot.GameSetting     = gameSetting ?? new SaveSystemClass.GameSettingSaveData();
        snapshot.MetaProgress    = new SaveSystemClass.MetaProgressSaveData();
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

    private void EnsureSaveDirectory()
    {
        var dir = Path.GetDirectoryName(SnapshotPath);
        if (string.IsNullOrWhiteSpace(dir)) return;
        Directory.CreateDirectory(dir);
    }

    private bool HasLegacySaveData(string basePath)
    {
        var gamePath    = Path.Combine(basePath, LegacyGameData + ".es3");
        var playerPath  = Path.Combine(basePath, LegacyPlayerData + ".es3");
        var npcPath     = Path.Combine(basePath, LegacyNpcData + ".es3");
        var settingPath = Path.Combine(basePath, LegacyGameSetting + ".es3");
        return File.Exists(gamePath) || File.Exists(playerPath) || File.Exists(npcPath) || File.Exists(settingPath);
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

    private void ReplaceSnapshotFile()
    {
        if (File.Exists(SnapshotTempPath) == false) return;
        if (File.Exists(SnapshotPath))
            File.Delete(SnapshotPath);
        File.Move(SnapshotTempPath, SnapshotPath);
    }
}

