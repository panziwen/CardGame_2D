using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public class SaveSystemSever : CustomSingleton<SaveSystemSever>
{
    private const    string    SnapshotKey       = "SaveSnapshot";
    private const    string    BattleShardKey    = "BattleShard";
    private const    string    WorldProgressKey  = "WorldProgress";
    private const    string    MetaProgressKey   = "MetaProgress";
    private const    string    GameSettingKey    = "GameSetting";
    private const    string    SaveHeaderKey     = "SaveHeader";
    private const    int       SplitFormatVer    = 1;
    private const    int       MinSnapshotVer    = 1;
    private const    int       CurSnapshotVer    = SaveSystemClass.SaveSnapshot.CurrentVersion;
    public           string    SaveSlotData      = "SaveData/Slot_0";
    public           string    LegacyGameData    = "SaveData/CurGameSaveData";
    public           string    LegacyPlayerData  = "SaveData/PlayerCharacter";
    public           string    LegacyNpcData     = "SaveData/NpcCharacter";
    public           string    LegacyGameSetting = "SaveData/GameSetting";
    public           string    LegacyWorldData   = "SaveData/WorldProgress";
    public           string    LegacyMetaData    = "SaveData/MetaProgress";
    private readonly object    _saveLock         = new();
    private          Coroutine _autoSaveRoutine;

    private GameOperation _gameOperation;
    private bool          _isDirty = true;
    private bool          _isSaving;

    private string SlotBasePath      => Path.Combine(Application.persistentDataPath, SaveSlotData);
    private string SlotDirectory     => SlotBasePath;
    private string BattlePath        => Path.Combine(SlotDirectory, "Battle.es3");
    private string WorldPath         => Path.Combine(SlotDirectory, "World.es3");
    private string MetaPath          => Path.Combine(SlotDirectory, "Meta.es3");
    private string SettingPath       => Path.Combine(SlotDirectory, "Setting.es3");
    private string HeaderPath        => Path.Combine(SlotDirectory, "Header.es3");
    private string BattleBackupPath  => Path.Combine(SlotDirectory, "Battle.bak.es3");
    private string WorldBackupPath   => Path.Combine(SlotDirectory, "World.bak.es3");
    private string MetaBackupPath    => Path.Combine(SlotDirectory, "Meta.bak.es3");
    private string SettingBackupPath => Path.Combine(SlotDirectory, "Setting.bak.es3");
    private string HeaderBackupPath  => Path.Combine(SlotDirectory, "Header.bak.es3");
    private string SnapshotPath      => SlotBasePath + ".es3";
    private string SnapshotDataPath  => Path.Combine(Application.dataPath, SaveSlotData + ".es3");

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus) return;
        Save(true);
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        if (DataStream.TryGetExisting(out var ds) && ds != null)
            Save(true);
    }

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

    public bool HasContinueEntryFlag()
    {
        if (TryGetDataStream(out var ds) && ds != null && ds.WorldProgress != null)
            return ds.WorldProgress.ContinueEntryEnabled;

        if (!TryLoadBestAvailable(out var snapshot, out _))
            return false;

        snapshot.EnsureValid();
        return snapshot.WorldProgress != null && snapshot.WorldProgress.ContinueEntryEnabled;
    }

    public void SetContinueEntryFlag(bool enabled, bool saveImmediately = true)
    {
        if (!TryGetDataStream(out var ds) || ds == null)
            return;

        ds.WorldProgress ??= new SaveSystemClass.WorldProgressSaveData();
        if (ds.WorldProgress.ContinueEntryEnabled == enabled)
            return;

        ds.WorldProgress.ContinueEntryEnabled = enabled;
        MarkDirty();
        if (saveImmediately)
            Save(true);
    }

    public bool AbandonActiveChallenge(string reason = "", bool saveImmediately = true)
    {
        if (!TryGetDataStream(out var ds) || ds == null)
            return false;

        var hadActiveChallenge = ds.WorldProgress != null && ds.WorldProgress.HasActiveChallenge;
        InvalidateContinueSave(reason, true, saveImmediately);
        return hadActiveChallenge;
    }

    public void InvalidateContinueSave(string reason          = "", bool clearActiveChallenge = true,
                                       bool   saveImmediately = true)
    {
        if (!TryGetDataStream(out var ds) || ds == null)
            return;

        ds.CurGameSaveData                    ??= new SaveSystemClass.CurGameSaveData();
        ds.PlayerSaveData                     ??= new SaveSystemClass.CharacterSaveData();
        ds.NpcSaveData                        ??= new SaveSystemClass.CharacterSaveData();
        ds.WorldProgress                      ??= new SaveSystemClass.WorldProgressSaveData();
        ds.WorldProgress.ContinueEntryEnabled =   false;

        ds.CurGameSaveData.Init();
        ds.CurGameSaveData.SetSavedGameState(GameState.NotStarted);
        ds.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
        ds.CurGameSaveData.SetSavedTurnActorRole(SaveSystemClass.CurGameSaveData.TurnActorRoleNone);

        ResetCharacterRoundSave(ds.PlayerSaveData);
        ResetCharacterRoundSave(ds.NpcSaveData);

        if (clearActiveChallenge)
            ds.WorldProgress.ClearChallenge();

        ds.CurrentState = GameState.NotStarted;
        ds.SetCurrentTurnActor(null);
        ds.SetCurrentTurnPhase(TurnPhaseExternal.None);
        ds.EndResumeFromSave();

        MarkDirty();
        if (saveImmediately)
            Save(true);

        if (!string.IsNullOrWhiteSpace(reason))
            Debug.Log($"[SaveSystem] Continue save invalidated ({reason}).");
    }

    private void StartAutoSaveLoop()
    {
        if (!TryResolveCoroutineHost(out var host))
        {
            _autoSaveRoutine = null;
            return;
        }

        if (_autoSaveRoutine != null)
            host.StopRunning(_autoSaveRoutine);

        _autoSaveRoutine = host.Run(AutoSaveLoop());
    }

    private void StopAutoSaveLoop()
    {
        if (_autoSaveRoutine == null) return;
        if (TryResolveCoroutineHost(out var host))
            host.StopRunning(_autoSaveRoutine);
        _autoSaveRoutine = null;
    }

    private static bool TryResolveCoroutineHost(out CoroutineHost host)
    {
        host = null;
        if (CoroutineHost.TryGetExisting(out host) && host != null)
            return true;
        host = CoroutineHost.I;
        return host != null;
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
                    Save(true);
                    Debug.Log($"[SaveSystem] Migrated save data to split format. source={source}");
                }

                return;
            }

            var defaultSnapshot = new SaveSystemClass.SaveSnapshot();
            defaultSnapshot.EnsureValid();
            ApplySnapshot(defaultSnapshot);
            _isDirty = true;
            Save(true);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Load failed: {e.Message}");
            var fallback = new SaveSystemClass.SaveSnapshot();
            fallback.EnsureValid();
            ApplySnapshot(fallback);
            _isDirty = true;
            Save(true);
        }
    }

    private bool WriteSplitSnapshot(SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot         ??= new SaveSystemClass.SaveSnapshot();
        snapshot.Version =   CurSnapshotVer;
        snapshot.EnsureValid();

        var savedAt       = DateTime.Now.ToString("O");
        var snapshotId    = Guid.NewGuid().ToString("N");
        var integrityHash = BuildIntegrityHash(snapshot);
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
            SnapshotId      = snapshotId,
            IntegrityHash   = integrityHash,
            HasBattle       = true,
            HasWorld        = true,
            HasMeta         = true,
            HasSetting      = true,
            IsContinueValid = IsValidContinueSnapshot(snapshot)
        };

        try
        {
            SaveAtomic(BattleShardKey, battle, BattlePath);
            SaveAtomic(WorldProgressKey, snapshot.WorldProgress ?? new SaveSystemClass.WorldProgressSaveData(),
                       WorldPath);
            SaveAtomic(MetaProgressKey, snapshot.MetaProgress ?? new SaveSystemClass.MetaProgressSaveData(), MetaPath);
            SaveAtomic(GameSettingKey,  snapshot.GameSetting ?? new SaveSystemClass.GameSettingSaveData(), SettingPath);
            SaveAtomic(SaveHeaderKey,   header, HeaderPath);

            SaveAtomic(BattleShardKey, battle, BattleBackupPath);
            SaveAtomic(WorldProgressKey, snapshot.WorldProgress ?? new SaveSystemClass.WorldProgressSaveData(),
                       WorldBackupPath);
            SaveAtomic(MetaProgressKey, snapshot.MetaProgress ?? new SaveSystemClass.MetaProgressSaveData(),
                       MetaBackupPath);
            SaveAtomic(GameSettingKey, snapshot.GameSetting ?? new SaveSystemClass.GameSettingSaveData(),
                       SettingBackupPath);
            SaveAtomic(SaveHeaderKey, header, HeaderBackupPath);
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

    private static bool IsIntegrityValid(SaveHeader header, SaveSystemClass.SaveSnapshot snapshot)
    {
        if (header == null || string.IsNullOrWhiteSpace(header.IntegrityHash))
            return true;
        if (snapshot == null)
            return false;

        var actual = BuildIntegrityHash(snapshot);
        return string.Equals(header.IntegrityHash, actual, StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildIntegrityHash(SaveSystemClass.SaveSnapshot snapshot)
    {
        if (snapshot == null) return string.Empty;

        try
        {
            snapshot.CurGameSaveData ??= new SaveSystemClass.CurGameSaveData();
            snapshot.PlayerSaveData  ??= new SaveSystemClass.CharacterSaveData();
            snapshot.NpcSaveData     ??= new SaveSystemClass.CharacterSaveData();
            // Canonicalize key runtime refs to avoid hash drift caused by object reference aliasing.
            snapshot.CurGameSaveData.PlayerSaveData = snapshot.PlayerSaveData;
            snapshot.CurGameSaveData.NpcSaveData    = snapshot.NpcSaveData;
            var    json  = JsonUtility.ToJson(snapshot, false);
            var    bytes = Encoding.UTF8.GetBytes(json);
            byte[] hash;
            using (var sha = SHA256.Create())
            {
                hash = sha.ComputeHash(bytes);
            }

            var sb = new StringBuilder(hash.Length * 2);
            for (var i = 0; i < hash.Length; i++)
                sb.Append(hash[i].ToString("x2"));
            return sb.ToString();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] BuildIntegrityHash failed: {e.Message}");
            return string.Empty;
        }
    }

    private bool TryLoadBestAvailable(out SaveSystemClass.SaveSnapshot snapshot, out SaveDataSource source)
    {
        if (TryLoadSplit(out snapshot, out var fromBackup))
        {
            source = fromBackup ? SaveDataSource.SplitBackup : SaveDataSource.Split;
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

    private bool TryLoadSplit(out SaveSystemClass.SaveSnapshot snapshot, out bool fromBackup)
    {
        if (TryLoadSplitInternal(BattlePath, WorldPath, MetaPath, SettingPath, HeaderPath, "split", out snapshot))
        {
            fromBackup = false;
            return true;
        }

        if (TryLoadSplitInternal(BattleBackupPath, WorldBackupPath, MetaBackupPath, SettingBackupPath, HeaderBackupPath,
                                 "split-backup",   out snapshot))
        {
            fromBackup = true;
            return true;
        }

        fromBackup = false;
        snapshot   = null;
        return false;
    }

    private bool TryLoadSplitInternal(string battlePath, string worldPath, string metaPath, string settingPath,
                                      string headerPath, string sourceTag, out SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot = null;
        if (!File.Exists(battlePath)) return false;

        if (!TryLoadObject(BattleShardKey, battlePath, out BattleShard battle) || battle == null)
            return false;

        battle.EnsureValid();

        var loaded = new SaveSystemClass.SaveSnapshot
        {
            SavedAt         = battle.SavedAt,
            CurGameSaveData = battle.CurGameSaveData,
            PlayerSaveData  = battle.PlayerSaveData,
            NpcSaveData     = battle.NpcSaveData,
            GameSetting     = LoadOptional(GameSettingKey,   settingPath, new SaveSystemClass.GameSettingSaveData()),
            WorldProgress   = LoadOptional(WorldProgressKey, worldPath,   new SaveSystemClass.WorldProgressSaveData()),
            MetaProgress    = LoadOptional(MetaProgressKey,  metaPath,    new SaveSystemClass.MetaProgressSaveData())
        };

        SaveHeader header = null;
        if (TryLoadObject(SaveHeaderKey, headerPath, out SaveHeader loadedHeader))
            header = loadedHeader;

        if (header != null && !string.IsNullOrWhiteSpace(header.SavedAt))
            loaded.SavedAt = header.SavedAt;

        if (!IsIntegrityValid(header, loaded))
        {
            Debug.LogWarning($"[SaveSystem] Integrity check failed. source={sourceTag}");
            return false;
        }

        PrepareSnapshotForUse(loaded, sourceTag);
        snapshot = loaded;
        return true;
    }

    private bool TryLoadSnapshotFile(string path, out SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot = null;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;

        try
        {
            var loaded = ES3.Load<SaveSystemClass.SaveSnapshot>(SnapshotKey, path);
            if (loaded == null) return false;
            PrepareSnapshotForUse(loaded, path);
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

        var hasAnyFile = File.Exists(gamePath)    || File.Exists(playerPath) || File.Exists(npcPath) ||
                         File.Exists(settingPath) || File.Exists(worldPath)  || File.Exists(metaPath);
        if (!hasAnyFile)
        {
            snapshot = null;
            return false;
        }

        TryLoadLegacyObject("CurGameSaveData", gamePath,    out SaveSystemClass.CurGameSaveData gameData);
        TryLoadLegacyObject("PlayerCharacter", playerPath,  out SaveSystemClass.CharacterSaveData playerData);
        TryLoadLegacyObject("NpcCharacter",    npcPath,     out SaveSystemClass.CharacterSaveData npcData);
        TryLoadLegacyObject("GameSetting",     settingPath, out SaveSystemClass.GameSettingSaveData gameSetting);
        TryLoadLegacyObject(WorldProgressKey,  worldPath,   out SaveSystemClass.WorldProgressSaveData worldData);
        TryLoadLegacyObject(MetaProgressKey,   metaPath,    out SaveSystemClass.MetaProgressSaveData metaData);

        snapshot.CurGameSaveData = gameData    ?? new SaveSystemClass.CurGameSaveData();
        snapshot.PlayerSaveData  = playerData  ?? new SaveSystemClass.CharacterSaveData();
        snapshot.NpcSaveData     = npcData     ?? new SaveSystemClass.CharacterSaveData();
        snapshot.GameSetting     = gameSetting ?? new SaveSystemClass.GameSettingSaveData();
        snapshot.WorldProgress   = worldData   ?? new SaveSystemClass.WorldProgressSaveData();
        snapshot.MetaProgress    = metaData    ?? new SaveSystemClass.MetaProgressSaveData();
        snapshot.Version         = CurSnapshotVer;
        snapshot.SavedAt         = DateTime.Now.ToString("O");
        PrepareSnapshotForUse(snapshot, $"legacy@{basePath}");
        return true;
    }

    private static bool TryLoadLegacyObject<T>(string key, string path, out T data) where T : class
    {
        data = null;
        if (!File.Exists(path)) return false;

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
        if (!File.Exists(path)) return false;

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
        PrepareSnapshotForUse(snapshot, "apply");
        DataStream.I.ApplyLoadedSaveData(snapshot);
    }

    private static SaveSystemClass.SaveSnapshot BuildSnapshotFromRuntime(DataStream ds)
    {
        var now = DateTime.Now;
        SyncCharacterRuntimeStateToSaveData(ds.PlayerAtt, ds.PlayerSaveData);
        SyncCharacterRuntimeStateToSaveData(ds.NpcAtt,    ds.NpcSaveData);

        var playerSave = CloneCharacterSaveDataForContinue(ds.PlayerSaveData);
        var npcSave    = CloneCharacterSaveDataForContinue(ds.NpcSaveData);
        var gameSave   = CloneCurGameSaveDataForContinue(ds.CurGameSaveData, playerSave, npcSave, now);

        var snapshot = new SaveSystemClass.SaveSnapshot
        {
            Version         = CurSnapshotVer,
            SavedAt         = now.ToString("O"),
            CurGameSaveData = gameSave,
            PlayerSaveData  = playerSave,
            NpcSaveData     = npcSave,
            GameSetting     = ds.GameSetting,
            WorldProgress   = ds.WorldProgress,
            MetaProgress    = ds.MetaProgress
        };

        // Once entering battle runtime with valid participants, enable Continue entry on Start scene.
        if (snapshot.WorldProgress != null && ds.PlayerAtt != null && ds.NpcAtt != null)
            snapshot.WorldProgress.ContinueEntryEnabled = true;

        snapshot.EnsureValid();
        return snapshot;
    }

    private static SaveSystemClass.CharacterSaveData CloneCharacterSaveDataForContinue(
        SaveSystemClass.CharacterSaveData source)
    {
        source ??= new SaveSystemClass.CharacterSaveData();
        var clone = new SaveSystemClass.CharacterSaveData
        {
            CharacterName = source.CharacterName,
            CID = source.CID,
            History = source.History != null ? new List<string>(source.History) : new List<string>(),
            CardInHand = new List<SaveSystemClass.CardInHand>(), // Continue does not persist intra-round hand cards.
            DiceInHand = CloneDiceList(source.DiceInHand),
            Chips = Mathf.Max(0, source.Chips),
            IsDealer = source.IsDealer,
            Score = source.Score,
            ActionType = source.ActionType,
            HasActed = source.HasActed,
            HasUsedDice = source.HasUsedDice,
            CurrentBet = Mathf.Max(0, source.CurrentBet),
            RoundContribution = Mathf.Max(0, source.RoundContribution),
            LastBetAmount = Mathf.Max(0, source.LastBetAmount),
            BigJokerBoostUsedThisBattleCount = Mathf.Max(0, source.BigJokerBoostUsedThisBattleCount),
            Momentum = 0,
            RoundMomentumGain = 0,
            LinkageTags = new List<LinkageTagType>()
        };
        return clone;
    }

    private static SaveSystemClass.CurGameSaveData CloneCurGameSaveDataForContinue(
        SaveSystemClass.CurGameSaveData   source,
        SaveSystemClass.CharacterSaveData playerSave,
        SaveSystemClass.CharacterSaveData npcSave,
        DateTime                          now)
    {
        source ??= new SaveSystemClass.CurGameSaveData();
        var clone = new SaveSystemClass.CurGameSaveData
        {
            Time               = now.ToString("yy-MM-dd HH:mm:ss"),
            PlayerSaveData     = playerSave,
            NpcSaveData        = npcSave,
            BigBlind           = Mathf.Max(0, source.BigBlind),
            SmallBlind         = Mathf.Max(0, source.SmallBlind),
            MainPot            = 0,
            CurrentBet         = 0,
            LastBet            = 0,
            LastRaiseSize      = 0,
            SavedGameState     = GameState.NotStarted,
            SavedTurnPhase     = TurnPhaseExternal.None,
            SavedTurnActorRole = SaveSystemClass.CurGameSaveData.TurnActorRoleNone,
            PublicCard         = new List<SaveSystemClass.CardInHand>(), // Continue does not restore public cards.
            PublicDicePool     = CloneDiceList(source.PublicDicePool),
            SidePot            = new Dictionary<string, int>()
        };

        if (source.SidePot != null)
            foreach (var pair in source.SidePot)
            {
                if (string.IsNullOrWhiteSpace(pair.Key)) continue;
                clone.SidePot[pair.Key] = 0;
            }

        return clone;
    }

    private static List<SaveSystemClass.DiceInHand> CloneDiceList(List<SaveSystemClass.DiceInHand> source)
    {
        var list = new List<SaveSystemClass.DiceInHand>();
        if (source == null || source.Count == 0) return list;

        for (var i = 0; i < source.Count; i++)
        {
            var dice = CloneDice(source[i]);
            if (dice != null) list.Add(dice);
        }

        return list;
    }

    private static SaveSystemClass.DiceInHand CloneDice(SaveSystemClass.DiceInHand source)
    {
        if (source == null) return null;
        var clone = new SaveSystemClass.DiceInHand
        {
            DiceUid  = source.DiceUid,
            DiceType = source.DiceType,
            Faces    = new List<SaveSystemClass.DiceFaceInHand>()
        };

        if (source.Faces != null)
            for (var i = 0; i < source.Faces.Count; i++)
            {
                var face = source.Faces[i];
                if (face == null) continue;
                clone.Faces.Add(new SaveSystemClass.DiceFaceInHand
                {
                    FaceValue = face.FaceValue,
                    SkillId   = face.SkillId
                });
            }

        return clone;
    }

    private static bool TryGetDataStream(out DataStream ds)
    {
        ds = null;
        if (!DataStream.TryGetExisting(out var existing) || existing == null)
            return false;
        ds = existing;
        return true;
    }

    private static void ResetCharacterRoundSave(SaveSystemClass.CharacterSaveData saveData)
    {
        if (saveData == null) return;
        saveData.CardInHand?.Clear();
        saveData.DiceInHand?.Clear();
        saveData.Score = 0;
        saveData.SetRoundRuntimeState(ActionType.None, false, false, 0, 0, 0);
        saveData.SetLinkageState(0, 0);
    }

    private static void SyncCharacterRuntimeStateToSaveData(CharacterAttribute                attribute,
                                                            SaveSystemClass.CharacterSaveData saveData)
    {
        if (attribute == null || saveData == null) return;

        saveData.SetRoundRuntimeState(attribute.ActionType, attribute.HasActed, attribute.HasUsedDice,
                                      attribute.CurrentBet, attribute.RoundContribution, attribute.LastBetAmount,
                                      attribute.BigJokerBoostUsedThisBattleCount);
        saveData.SetLinkageState(attribute.Momentum, attribute.RoundMomentumGain,
                                 new List<LinkageTagType>(attribute.LinkageTags));
    }

    private static string ResolveTurnActorRole(CharacterAttribute actor, CharacterAttribute playerAtt,
                                               CharacterAttribute npcAtt)
    {
        if (actor == null)
            return SaveSystemClass.CurGameSaveData.TurnActorRoleNone;
        if (actor == playerAtt || (actor.Self != null && actor.Self.IsPlayer))
            return SaveSystemClass.CurGameSaveData.TurnActorRolePlayer;
        if (actor == npcAtt)
            return SaveSystemClass.CurGameSaveData.TurnActorRoleNpc;
        return actor.Self != null && actor.Self.IsPlayer
                   ? SaveSystemClass.CurGameSaveData.TurnActorRolePlayer
                   : SaveSystemClass.CurGameSaveData.TurnActorRoleNpc;
    }

    private static void PrepareSnapshotForUse(SaveSystemClass.SaveSnapshot snapshot, string source)
    {
        if (snapshot == null) return;
        snapshot.EnsureValid();

        var loadedVer = snapshot.Version;
        if (snapshot.Version < MinSnapshotVer)
            snapshot.Version = MinSnapshotVer;

        if (loadedVer > CurSnapshotVer)
            Debug.LogWarning($"[SaveSystem] Snapshot version {loadedVer} is newer than runtime {CurSnapshotVer}. source={source}");

        MigrateSnapshotToCurrent(snapshot);
        NormalizeRoundStateForSnapshot(snapshot);
        snapshot.Version = Mathf.Max(snapshot.Version, CurSnapshotVer);
        snapshot.EnsureValid();
    }

    private static void MigrateSnapshotToCurrent(SaveSystemClass.SaveSnapshot snapshot)
    {
        if (snapshot == null) return;
        snapshot.EnsureValid();

        if (snapshot.Version < 7)
        {
            snapshot.CurGameSaveData.SavedTurnActorRole = SaveSystemClass.CurGameSaveData.TurnActorRoleNone;
            snapshot.Version                            = 7;
        }

        if (snapshot.Version < 8)
        {
            var game = snapshot.CurGameSaveData;
            if (game != null)
            {
                if (game.LastRaiseSize <= 0 && game.BigBlind > 0)
                    game.LastRaiseSize = game.BigBlind;
                if (game.CurrentBet < game.LastBet)
                    game.LastBet = game.CurrentBet;
                NormalizeSidePot(snapshot);
            }

            var world = snapshot.WorldProgress;
            var npc   = snapshot.NpcSaveData;
            if (world != null && npc != null && world.HasActiveChallenge)
            {
                if (string.IsNullOrWhiteSpace(world.CurrentNpcCID) && !string.IsNullOrWhiteSpace(npc.CID))
                    world.CurrentNpcCID = npc.CID;
                if (string.IsNullOrWhiteSpace(world.CurrentNpcName) && !string.IsNullOrWhiteSpace(npc.CharacterName))
                    world.CurrentNpcName = npc.CharacterName;
            }

            snapshot.Version = 8;
        }

        if (snapshot.Version < 9)
        {
            snapshot.PlayerSaveData?.EnsureValid();
            snapshot.NpcSaveData?.EnsureValid();
            snapshot.Version = 9;
        }

        if (snapshot.Version < 10)
        {
            snapshot.PlayerSaveData?.EnsureValid();
            snapshot.NpcSaveData?.EnsureValid();
            snapshot.Version = 10;
        }

        if (snapshot.Version < 11)
        {
            if (snapshot.PlayerSaveData != null)
                snapshot.PlayerSaveData.BigJokerBoostUsedThisBattleCount =
                    Mathf.Max(0, snapshot.PlayerSaveData.BigJokerBoostUsedThisBattleCount);
            if (snapshot.NpcSaveData != null)
                snapshot.NpcSaveData.BigJokerBoostUsedThisBattleCount =
                    Mathf.Max(0, snapshot.NpcSaveData.BigJokerBoostUsedThisBattleCount);
            snapshot.Version = 11;
        }

        if (snapshot.Version < 12)
        {
            // Ensure momentum and round momentum are sane and clamp to allowed range.
            if (snapshot.PlayerSaveData != null)
            {
                snapshot.PlayerSaveData.Momentum =
                    Mathf.Clamp(snapshot.PlayerSaveData.Momentum, 0, CharacterAttribute.MaxMomentum);
                snapshot.PlayerSaveData.RoundMomentumGain = Mathf.Max(0, snapshot.PlayerSaveData.RoundMomentumGain);
                if (snapshot.PlayerSaveData.LinkageTags == null)
                    snapshot.PlayerSaveData.LinkageTags = new List<LinkageTagType>();
                var usedP    = new HashSet<LinkageTagType>();
                var cleanedP = new List<LinkageTagType>();
                for (var i = 0; i < snapshot.PlayerSaveData.LinkageTags.Count; i++)
                {
                    var t = snapshot.PlayerSaveData.LinkageTags[i];
                    if (t == LinkageTagType.None) continue;
                    if (usedP.Add(t)) cleanedP.Add(t);
                }

                snapshot.PlayerSaveData.LinkageTags = cleanedP;
            }

            if (snapshot.NpcSaveData != null)
            {
                snapshot.NpcSaveData.Momentum =
                    Mathf.Clamp(snapshot.NpcSaveData.Momentum, 0, CharacterAttribute.MaxMomentum);
                snapshot.NpcSaveData.RoundMomentumGain = Mathf.Max(0, snapshot.NpcSaveData.RoundMomentumGain);
                if (snapshot.NpcSaveData.LinkageTags == null)
                    snapshot.NpcSaveData.LinkageTags = new List<LinkageTagType>();
                var usedN    = new HashSet<LinkageTagType>();
                var cleanedN = new List<LinkageTagType>();
                for (var i = 0; i < snapshot.NpcSaveData.LinkageTags.Count; i++)
                {
                    var t = snapshot.NpcSaveData.LinkageTags[i];
                    if (t == LinkageTagType.None) continue;
                    if (usedN.Add(t)) cleanedN.Add(t);
                }

                snapshot.NpcSaveData.LinkageTags = cleanedN;
            }

            snapshot.Version = 12;
        }

        if (snapshot.Version < 13)
        {
            if (snapshot.WorldProgress != null)
            {
                var legacyCanContinue = snapshot.WorldProgress.HasActiveChallenge     &&
                                        IsValidCharacterSave(snapshot.PlayerSaveData) &&
                                        IsValidCharacterSave(snapshot.NpcSaveData);
                if (legacyCanContinue)
                    snapshot.WorldProgress.ContinueEntryEnabled = true;
            }

            snapshot.Version = 13;
        }
    }

    private static void NormalizeSidePot(SaveSystemClass.SaveSnapshot snapshot)
    {
        if (snapshot?.CurGameSaveData == null)
            return;

        var source     = snapshot.CurGameSaveData.SidePot ?? new Dictionary<string, int>();
        var normalized = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var pair in source)
        {
            var key = pair.Key?.Trim();
            if (string.IsNullOrWhiteSpace(key))
                continue;

            var safeValue = Mathf.Max(0, pair.Value);
            if (normalized.TryGetValue(key, out var existing))
                normalized[key] = existing + safeValue;
            else
                normalized[key] = safeValue;
        }

        EnsureSidePotEntry(normalized, snapshot.PlayerSaveData?.CharacterName);
        EnsureSidePotEntry(normalized, snapshot.NpcSaveData?.CharacterName);
        snapshot.CurGameSaveData.SidePot = normalized;
    }

    private static void EnsureSidePotEntry(Dictionary<string, int> sidePot, string key)
    {
        if (sidePot == null || string.IsNullOrWhiteSpace(key))
            return;
        if (!sidePot.ContainsKey(key))
            sidePot[key] = 0;
    }

    private static void NormalizeRoundStateForSnapshot(SaveSystemClass.SaveSnapshot snapshot)
    {
        if (snapshot?.CurGameSaveData == null) return;

        var game            = snapshot.CurGameSaveData;
        var publicCardCount = game.PublicCard?.Count ?? 0;
        var hasBattleRuntimeState =
            HasBattleRuntimeState(game, snapshot.PlayerSaveData, snapshot.NpcSaveData, publicCardCount);
        var hasHoleCards = HasCompleteHoleCards(snapshot.PlayerSaveData, snapshot.NpcSaveData);
        game.SavedGameState =
            NormalizeSavedGameState(game.SavedGameState, publicCardCount, hasBattleRuntimeState, hasHoleCards);
        game.SavedTurnPhase = NormalizeSavedTurnPhase(game.SavedGameState,     game.SavedTurnPhase,
                                                      snapshot.PlayerSaveData, snapshot.NpcSaveData);

        if (game.SavedTurnPhase == TurnPhaseExternal.None)
        {
            game.SavedTurnActorRole = SaveSystemClass.CurGameSaveData.TurnActorRoleNone;
            return;
        }

        var role = SaveSystemClass.CurGameSaveData.NormalizeTurnActorRole(game.SavedTurnActorRole);
        if (string.IsNullOrWhiteSpace(role))
            role = InferSavedTurnActorRole(game.SavedTurnPhase, snapshot.PlayerSaveData, snapshot.NpcSaveData);
        game.SavedTurnActorRole = role;
    }

    private static GameState NormalizeSavedGameState(GameState saved, int publicCardCount, bool hasBattleRuntimeState,
                                                     bool      hasHoleCards)
    {
        var normalized = saved switch
        {
            GameState.NotStarted => hasBattleRuntimeState
                                        ? InferStateByPublicCardCount(publicCardCount)
                                        : GameState.NotStarted,
            GameState.StartRound    => hasHoleCards ? GameState.PreFlopBetting : GameState.StartRound,
            GameState.DealHoleCards => hasHoleCards ? GameState.PreFlopBetting : GameState.StartRound,
            GameState.PreFlopDice   => GameState.PreFlopBetting,
            GameState.DealFlop      => GameState.FlopBetting,
            GameState.DealTurn      => GameState.TurnBetting,
            GameState.DealRiver     => GameState.RiverBetting,
            GameState.EndRound      => GameState.PreFlopBetting,
            GameState.SomeOneAllIn  => GameState.Showdown,
            _                       => saved
        };

        if (!hasHoleCards &&
            normalized is GameState.PreFlopBetting or GameState.FlopBetting or GameState.TurnBetting
                          or GameState.RiverBetting or GameState.Showdown)
            return GameState.StartRound;

        if (publicCardCount == 0 &&
            normalized is GameState.FlopBetting or GameState.TurnBetting or GameState.RiverBetting
                          or GameState.Showdown)
            return GameState.PreFlopBetting;
        if (publicCardCount <= 3 && normalized is GameState.TurnBetting or GameState.RiverBetting or GameState.Showdown)
            return GameState.FlopBetting;
        if (publicCardCount == 4 && normalized is GameState.RiverBetting or GameState.Showdown)
            return GameState.TurnBetting;
        if (publicCardCount >= 5 && normalized == GameState.PreFlopBetting)
            return GameState.RiverBetting;

        return normalized;
    }

    private static bool HasCompleteHoleCards(SaveSystemClass.CharacterSaveData playerSaveData,
                                             SaveSystemClass.CharacterSaveData npcSaveData)
    {
        var playerCount = playerSaveData?.CardInHand?.Count ?? 0;
        var npcCount    = npcSaveData?.CardInHand?.Count    ?? 0;
        return playerCount >= 2 && npcCount >= 2;
    }

    private static bool HasBattleRuntimeState(SaveSystemClass.CurGameSaveData   gameSaveData,
                                              SaveSystemClass.CharacterSaveData playerSaveData,
                                              SaveSystemClass.CharacterSaveData npcSaveData,
                                              int                               publicCardCount)
    {
        if (gameSaveData == null) return false;
        if (publicCardCount > 0) return true;
        if (gameSaveData.BigBlind > 0 || gameSaveData.SmallBlind > 0) return true;
        if (gameSaveData.MainPot > 0 || gameSaveData.CurrentBet > 0 || gameSaveData.LastBet > 0) return true;
        if ((playerSaveData?.CurrentBet ?? 0) > 0 || (npcSaveData?.CurrentBet ?? 0) > 0) return true;
        if ((playerSaveData?.HasActed    ?? false) || (npcSaveData?.HasActed ?? false)) return true;
        if ((playerSaveData?.HasUsedDice ?? false) || (npcSaveData?.HasUsedDice ?? false)) return true;
        return false;
    }

    private static GameState InferStateByPublicCardCount(int publicCardCount)
    {
        return publicCardCount switch
        {
            <= 0 => GameState.PreFlopBetting,
            <= 3 => GameState.FlopBetting,
            4    => GameState.TurnBetting,
            _    => GameState.RiverBetting
        };
    }

    private static TurnPhaseExternal NormalizeSavedTurnPhase(GameState state, TurnPhaseExternal savedPhase,
                                                             SaveSystemClass.CharacterSaveData playerSaveData,
                                                             SaveSystemClass.CharacterSaveData npcSaveData)
    {
        if (!IsTurnDrivenState(state))
            return TurnPhaseExternal.None;

        if (savedPhase == TurnPhaseExternal.Betting)
            return TurnPhaseExternal.Betting;

        if (savedPhase == TurnPhaseExternal.Dice)
            return NeedsDiceSubPhase(state) ? TurnPhaseExternal.Dice : TurnPhaseExternal.Betting;

        if (!NeedsDiceSubPhase(state))
            return TurnPhaseExternal.Betting;

        var playerUsedDice = playerSaveData?.HasUsedDice ?? false;
        var npcUsedDice    = npcSaveData?.HasUsedDice    ?? false;
        return playerUsedDice && npcUsedDice ? TurnPhaseExternal.Betting : TurnPhaseExternal.Dice;
    }

    private static string InferSavedTurnActorRole(TurnPhaseExternal                 phase,
                                                  SaveSystemClass.CharacterSaveData playerSaveData,
                                                  SaveSystemClass.CharacterSaveData npcSaveData)
    {
        if (phase == TurnPhaseExternal.None || playerSaveData == null || npcSaveData == null)
            return SaveSystemClass.CurGameSaveData.TurnActorRoleNone;

        if (phase == TurnPhaseExternal.Dice)
        {
            if (!playerSaveData.HasUsedDice && npcSaveData.HasUsedDice)
                return SaveSystemClass.CurGameSaveData.TurnActorRolePlayer;
            if (playerSaveData.HasUsedDice && !npcSaveData.HasUsedDice)
                return SaveSystemClass.CurGameSaveData.TurnActorRoleNpc;
            if (!playerSaveData.HasUsedDice && !npcSaveData.HasUsedDice)
                return SaveSystemClass.CurGameSaveData.TurnActorRolePlayer;
            return SaveSystemClass.CurGameSaveData.TurnActorRoleNone;
        }

        if (!playerSaveData.HasActed && npcSaveData.HasActed)
            return SaveSystemClass.CurGameSaveData.TurnActorRolePlayer;
        if (playerSaveData.HasActed && !npcSaveData.HasActed)
            return SaveSystemClass.CurGameSaveData.TurnActorRoleNpc;
        if (playerSaveData.CurrentBet < npcSaveData.CurrentBet)
            return SaveSystemClass.CurGameSaveData.TurnActorRolePlayer;
        if (npcSaveData.CurrentBet < playerSaveData.CurrentBet)
            return SaveSystemClass.CurGameSaveData.TurnActorRoleNpc;
        if (!playerSaveData.HasActed && !npcSaveData.HasActed)
            return SaveSystemClass.CurGameSaveData.TurnActorRolePlayer;

        return SaveSystemClass.CurGameSaveData.TurnActorRoleNone;
    }

    private static bool NeedsDiceSubPhase(GameState state)
    {
        return state is GameState.FlopBetting or GameState.TurnBetting or GameState.RiverBetting;
    }

    private static bool IsTurnDrivenState(GameState state)
    {
        return state is GameState.PreFlopBetting or GameState.FlopBetting or GameState.TurnBetting
                        or GameState.RiverBetting;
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
        return File.Exists(BattlePath) || File.Exists(WorldPath) || File.Exists(MetaPath) || File.Exists(SettingPath) ||
               File.Exists(BattleBackupPath) || File.Exists(WorldBackupPath) || File.Exists(MetaBackupPath) ||
               File.Exists(SettingBackupPath);
    }

    private bool HasLegacySaveData(string basePath)
    {
        var gamePath    = Path.Combine(basePath, LegacyGameData    + ".es3");
        var playerPath  = Path.Combine(basePath, LegacyPlayerData  + ".es3");
        var npcPath     = Path.Combine(basePath, LegacyNpcData     + ".es3");
        var settingPath = Path.Combine(basePath, LegacyGameSetting + ".es3");
        var worldPath   = Path.Combine(basePath, LegacyWorldData   + ".es3");
        var metaPath    = Path.Combine(basePath, LegacyMetaData    + ".es3");

        return File.Exists(gamePath)    || File.Exists(playerPath) || File.Exists(npcPath) ||
               File.Exists(settingPath) || File.Exists(worldPath)  || File.Exists(metaPath);
    }

    public static bool ValidateContinueSnapshot(SaveSystemClass.SaveSnapshot snapshot, out string reason)
    {
        reason = string.Empty;
        if (snapshot == null)
        {
            reason = "snapshot_null";
            return false;
        }

        // Hard-fail obviously corrupted runtime values before migration/normalization
        // so invalid saves do not get silently clamped into "valid" continue entries.
        if (HasFatalCharacterRuntimeState(snapshot.PlayerSaveData) ||
            HasFatalCharacterRuntimeState(snapshot.NpcSaveData))
        {
            reason = "character_runtime_invalid";
            return false;
        }

        PrepareSnapshotForUse(snapshot, "continue-check");

        if (!IsValidCharacterSave(snapshot.PlayerSaveData) || !IsValidCharacterSave(snapshot.NpcSaveData))
        {
            reason = "character_identity_invalid";
            return false;
        }

        if (!IsSaneCharacterRuntimeState(snapshot.PlayerSaveData) ||
            !IsSaneCharacterRuntimeState(snapshot.NpcSaveData))
        {
            reason = "character_runtime_invalid";
            return false;
        }

        var game = snapshot.CurGameSaveData;
        if (game == null)
        {
            reason = "game_null";
            return false;
        }

        if (game.BigBlind < 0 || game.SmallBlind < 0)
        {
            reason = "blind_negative";
            return false;
        }

        if (game.MainPot < 0 || game.CurrentBet < 0 || game.LastBet < 0 || game.LastRaiseSize < 0)
        {
            reason = "pot_or_bet_negative";
            return false;
        }

        if (game.BigBlind > 0 && game.SmallBlind > game.BigBlind)
        {
            reason = "blind_order_invalid";
            return false;
        }

        if (game.CurrentBet < game.LastBet)
        {
            reason = "current_bet_lower_than_last";
            return false;
        }

        if (game.PublicCard == null || game.PublicCard.Count > 5)
        {
            reason = "public_cards_invalid";
            return false;
        }

        if (game.PublicDicePool == null || game.SidePot == null)
        {
            reason = "dice_or_sidepot_null";
            return false;
        }

        var world = snapshot.WorldProgress;
        if (world == null)
        {
            reason = "world_null";
            return false;
        }

        if (!world.HasActiveChallenge)
        {
            reason = "challenge_inactive";
            return false;
        }

        if (string.IsNullOrWhiteSpace(world.CurrentNpcCID) &&
            string.IsNullOrWhiteSpace(world.CurrentNpcName))
        {
            reason = "challenge_target_missing";
            return false;
        }

        foreach (var pair in game.SidePot)
        {
            if (string.IsNullOrWhiteSpace(pair.Key))
            {
                reason = "sidepot_key_invalid";
                return false;
            }

            if (pair.Value < 0)
            {
                reason = "sidepot_value_negative";
                return false;
            }
        }

        if (snapshot.PlayerSaveData.CurrentBet > snapshot.PlayerSaveData.RoundContribution)
        {
            reason = "player_bet_exceeds_contrib";
            return false;
        }

        if (snapshot.NpcSaveData.CurrentBet > snapshot.NpcSaveData.RoundContribution)
        {
            reason = "npc_bet_exceeds_contrib";
            return false;
        }

        return true;
    }

    private static bool IsValidContinueSnapshot(SaveSystemClass.SaveSnapshot snapshot)
    {
        return ValidateContinueSnapshot(snapshot, out _);
    }

    private static bool HasFatalCharacterRuntimeState(SaveSystemClass.CharacterSaveData saveData)
    {
        if (saveData       == null) return false;
        if (saveData.Chips < 0) return true;
        if (saveData.CurrentBet < 0 || saveData.RoundContribution < 0 || saveData.LastBetAmount < 0) return true;
        if (saveData.BigJokerBoostUsedThisBattleCount < 0) return true;
        return false;
    }

    private static bool IsValidCharacterSave(SaveSystemClass.CharacterSaveData saveData)
    {
        if (saveData == null) return false;
        return !string.IsNullOrWhiteSpace(saveData.CID) || !string.IsNullOrWhiteSpace(saveData.CharacterName);
    }

    private static bool IsSaneCharacterRuntimeState(SaveSystemClass.CharacterSaveData saveData)
    {
        if (saveData       == null) return false;
        if (saveData.Chips < 0) return false;
        if (saveData.CurrentBet < 0 || saveData.RoundContribution < 0 || saveData.LastBetAmount < 0) return false;
        if (saveData.BigJokerBoostUsedThisBattleCount < 0) return false;
        if (saveData.Momentum < 0 || saveData.Momentum > CharacterAttribute.MaxMomentum) return false;
        if (saveData.RoundMomentumGain < 0) return false;
        if (!AreLinkageTagsValid(saveData.LinkageTags)) return false;
        return true;
    }

    private static bool AreLinkageTagsValid(List<LinkageTagType> tags)
    {
        if (tags == null) return true;
        var used = new HashSet<LinkageTagType>();
        foreach (var tag in tags)
        {
            if (tag == LinkageTagType.None) return false;
            if (!used.Add(tag)) return false;
        }

        return true;
    }

    private enum SaveDataSource
    {
        None = 0,
        Split,
        SplitBackup,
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
            CurGameSaveData                ??= new SaveSystemClass.CurGameSaveData();
            PlayerSaveData                 ??= new SaveSystemClass.CharacterSaveData();
            NpcSaveData                    ??= new SaveSystemClass.CharacterSaveData();
            CurGameSaveData.PlayerSaveData =   PlayerSaveData;
            CurGameSaveData.NpcSaveData    =   NpcSaveData;
        }
    }

    [Serializable]
    private class SaveHeader
    {
        public int    FormatVersion;
        public string SavedAt;
        public string SnapshotId;
        public string IntegrityHash;
        public bool   HasBattle;
        public bool   HasWorld;
        public bool   HasMeta;
        public bool   HasSetting;
        public bool   IsContinueValid;
    }
}
