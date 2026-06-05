#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class ManualAcceptanceBatchRunner
{
    private const string GameOperationAssetPath         = "Assets/Resources/DataSet/GameOperation.asset";
    private const string StartScenePath                 = "Assets/Scenes/Game_Title.unity";
    private const double MaxRunMinutes                  = 10.0;
    private const string SessionKeyPrefix               = "ManualAcceptanceRunner.";
    private const string SessionKeyRunning              = SessionKeyPrefix + "Running";
    private const string SessionKeyStartedTicks         = SessionKeyPrefix + "StartedTicks";
    private const string SessionKeyPrevStartScenePath   = SessionKeyPrefix + "PrevStartScenePath";
    private const string SessionKeyContinueInvoked      = SessionKeyPrefix + "ContinueInvoked";
    private const string SessionKeySavePrepared         = SessionKeyPrefix + "SavePrepared";
    private const string SessionKeySawDeal              = SessionKeyPrefix + "SawDeal";
    private const string SessionKeySawAction            = SessionKeyPrefix + "SawAction";
    private const string SessionKeySawSettlement        = SessionKeyPrefix + "SawSettlement";
    private const string SessionKeyLockedTimeoutSeconds = SessionKeyPrefix + "LockedTimeoutSeconds";
    private const string SessionKeyLastProgressSecond   = SessionKeyPrefix + "LastProgressSecond";
    private const string SessionKeyFailureReason        = SessionKeyPrefix + "FailureReason";
    private const string SessionKeySnapshotCaptured     = SessionKeyPrefix + "SnapshotCaptured";
    private const string SessionKeySnapshotJson         = SessionKeyPrefix + "SnapshotJson";
    private const float  LockedTimeoutFailThreshold     = 0.25f;

    private static bool                  _running;
    private static bool                  _continueInvoked;
    private static bool                  _savePrepared;
    private static bool                  _sawDeal;
    private static bool                  _sawAction;
    private static bool                  _sawSettlement;
    private static bool                  _snapshotCaptured;
    private static DateTime              _startedAtUtc;
    private static string                _previousPlayModeStartScenePath = string.Empty;
    private static float                 _lockedTimeoutSeconds;
    private static float                 _startUiWaitSeconds;
    private static int                   _lastProgressSecond = -1;
    private static string                _failureReason      = string.Empty;
    private static double                _lastStartUiMissingLogAt;
    private static double                _lastContinueInvokeErrorLogAt;
    private static GameOperationSnapshot _snapshot;

    [InitializeOnLoadMethod]
    private static void ResumeAfterDomainReload()
    {
        if (!SessionState.GetBool(SessionKeyRunning, false))
            return;

        BatchPlayModeTeardownNoiseGuard.ApplyForBatchMode();

        LoadSessionState();
        if (!_running)
            return;

        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Debug.Log("[ManualAcceptance] Restored runner state after domain reload.");
    }

    // Batchmode entry point.
    public static void RunContinueTimeoutAcceptanceBatch()
    {
        if (_running)
        {
            Debug.LogWarning("[ManualAcceptance] Runner already active.");
            return;
        }

        var startScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(StartScenePath);
        if (startScene == null)
            throw new Exception($"[ManualAcceptance] Missing start scene asset: {StartScenePath}");

        var op = AssetDatabase.LoadAssetAtPath<GameOperation>(GameOperationAssetPath);
        if (op == null)
            throw new Exception($"[ManualAcceptance] Missing GameOperation asset: {GameOperationAssetPath}");

        ClearSessionState();
        CaptureSnapshot(op);
        ApplyManualAcceptanceMode(op);
        EditorUtility.SetDirty(op);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var previousPlayModeStartScene = EditorSceneManager.playModeStartScene;
        _previousPlayModeStartScenePath = previousPlayModeStartScene != null
                                              ? AssetDatabase.GetAssetPath(previousPlayModeStartScene)
                                              : string.Empty;
        EditorSceneManager.playModeStartScene = startScene;

        _running                      = true;
        _continueInvoked              = false;
        _savePrepared                 = false;
        _sawDeal                      = false;
        _sawAction                    = false;
        _sawSettlement                = false;
        _snapshotCaptured             = _snapshot != null;
        _startedAtUtc                 = DateTime.UtcNow;
        _lockedTimeoutSeconds         = 0f;
        _startUiWaitSeconds           = 0f;
        _lastProgressSecond           = -1;
        _failureReason                = string.Empty;
        _lastStartUiMissingLogAt      = 0d;
        _lastContinueInvokeErrorLogAt = 0d;
        SaveSessionState();

        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;

        BatchPlayModeTeardownNoiseGuard.ApplyForBatchMode();

        Debug.Log("[ManualAcceptance] Start run: validating Title->Continue chain and timeout lock consistency.");
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        if (!_running) return;

        if ((DateTime.UtcNow - _startedAtUtc).TotalMinutes > MaxRunMinutes)
        {
            FailAndExit($"timeout > {MaxRunMinutes:F0} minutes");
            return;
        }

        if (EditorApplication.isPlaying)
        {
            TickInPlayMode();
            SaveSessionState();
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!_running) return;

        if (!string.IsNullOrWhiteSpace(_failureReason))
        {
            CleanupAndExit(1);
            return;
        }

        if (_sawDeal && _sawAction && _sawSettlement)
        {
            Debug.Log("[ManualAcceptance] PASS: Continue chain reached deal/action/settlement and timeout lock check passed.");
            CleanupAndExit(0);
            return;
        }

        FailAndExit("playmode ended before required milestones were reached.");
    }

    private static void TickInPlayMode()
    {
        if (!DataStream.TryGetExisting(out var ds) || ds == null)
            return;

        if (!_savePrepared)
        {
            if (!PrepareValidContinueSnapshot(ds))
            {
                FailAndStopPlay("failed to prepare a valid continue snapshot.");
                return;
            }

            _savePrepared = true;
            Debug.Log("[ManualAcceptance] Prepared valid continue snapshot.");
        }

        var sceneFlow = SceneFlowController.Active;
        var scene     = sceneFlow != null ? sceneFlow.CurrentScene : ResolveSceneFallback();

        if (!_continueInvoked)
        {
            if (scene != AppScene.Start)
            {
                _startUiWaitSeconds = 0f;
                if (sceneFlow != null)
                    sceneFlow.LoadScene(AppScene.Start);
                return;
            }

            if (!TryInvokeContinueFromStartScene(scene, out var hardFail))
            {
                if (hardFail)
                    FailAndStopPlay("failed to invoke Continue from Start scene.");
                return;
            }

            _continueInvoked = true;
            Debug.Log("[ManualAcceptance] Continue clicked.");
            return;
        }

        UpdateProgressFlags(ds, scene);
        if (!ValidateTimeoutLockConsistency(ds))
        {
            FailAndStopPlay("timeout UI active while player input is locked.");
            return;
        }

        if (_sawDeal && _sawAction && _sawSettlement)
        {
            Debug.Log("[ManualAcceptance] PASS: milestones reached in playmode; stopping playmode for batch completion.");
            BatchPlayModeTeardownNoiseGuard.ApplyForBatchMode();
            EditorApplication.isPlaying = false;
            return;
        }

        if (scene == AppScene.CharacterSelect || scene == AppScene.World)
            FailAndStopPlay($"unexpected scene after continue: {scene}");
    }

    private static AppScene ResolveSceneFallback()
    {
        var sceneName = SceneManager.GetActiveScene().name;
        return sceneName switch
        {
            "Game_Start"           => AppScene.Start,
            "Game_Game"            => AppScene.Game,
            "Game_Table"           => AppScene.World,
            "Game_CharacterSelect" => AppScene.CharacterSelect,
            "Game_Title"           => AppScene.Title,
            "Game_MetaUnlock"      => AppScene.MetaUnlock,
            _                      => AppScene.Title
        };
    }

    private static bool PrepareValidContinueSnapshot(DataStream ds)
    {
        if (SaveSystemSever.I == null || ds == null)
            return false;

        var playerData = DBTool.AllUnlockedPlayerData?.Find(d => d != null && d.IsPlayer());
        playerData ??= DBTool.AllCharacterData?.Find(d => d != null && d.IsPlayer());
        var npcData = DBTool.AllCharacterData?.Find(d => d != null && !d.IsPlayer());
        if (playerData == null || npcData == null)
        {
            Debug.LogError("[ManualAcceptance] Missing player/npc character data for continue snapshot.");
            return false;
        }

        ds.EndResumeFromSave();
        ds.DestroyAllCharacterRuntimeObjects();

        ds.PlayerSaveData  ??= new SaveSystemClass.CharacterSaveData();
        ds.NpcSaveData     ??= new SaveSystemClass.CharacterSaveData();
        ds.CurGameSaveData ??= new SaveSystemClass.CurGameSaveData();
        ds.WorldProgress   ??= new SaveSystemClass.WorldProgressSaveData();
        ds.MetaProgress    ??= new SaveSystemClass.MetaProgressSaveData();
        ds.GameSetting     ??= new SaveSystemClass.GameSettingSaveData();

        ds.PlayerSaveData.SetData(playerData);
        ds.NpcSaveData.SetData(npcData);
        ds.PlayerSaveData.Chips = Mathf.Max(600, ds.PlayerSaveData.Chips);
        ds.NpcSaveData.Chips    = Mathf.Max(600, ds.NpcSaveData.Chips);
        ds.PlayerSaveData.SetRoundRuntimeState(ActionType.None, false, false, 0, 0, 0);
        ds.NpcSaveData.SetRoundRuntimeState(ActionType.None, false, false, 0, 0, 0);
        ds.PlayerSaveData.SetLinkageState(0, 0);
        ds.NpcSaveData.SetLinkageState(0, 0);

        ds.CurGameSaveData.Init();
        ds.CurGameSaveData.PlayerSaveData = ds.PlayerSaveData;
        ds.CurGameSaveData.NpcSaveData    = ds.NpcSaveData;
        ds.CurGameSaveData.BigBlind       = 20;
        ds.CurGameSaveData.SmallBlind     = 10;
        ds.CurGameSaveData.LastRaiseSize  = 20;
        ds.CurGameSaveData.MainPot        = 0;
        ds.CurGameSaveData.CurrentBet     = 0;
        ds.CurGameSaveData.LastBet        = 0;
        ds.CurGameSaveData.SetSavedGameState(GameState.NotStarted);
        ds.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
        ds.CurGameSaveData.SetSavedTurnActorRole(SaveSystemClass.CurGameSaveData.TurnActorRoleNone);
        ds.CurGameSaveData.SidePot ??= new Dictionary<string, int>();
        ds.CurGameSaveData.SidePot.Clear();
        if (!string.IsNullOrWhiteSpace(ds.PlayerSaveData.CharacterName))
            ds.CurGameSaveData.SidePot[ds.PlayerSaveData.CharacterName] = 0;
        if (!string.IsNullOrWhiteSpace(ds.NpcSaveData.CharacterName))
            ds.CurGameSaveData.SidePot[ds.NpcSaveData.CharacterName] = 0;

        ds.WorldProgress.HasActiveChallenge          = true;
        ds.WorldProgress.CurrentNpcCID               = npcData.f_CID;
        ds.WorldProgress.CurrentNpcName              = npcData.f_CharacterName;
        ds.WorldProgress.CurrentStake                = 100;
        ds.WorldProgress.CurrentPower                = 1;
        ds.WorldProgress.CurrentRewardMult           = 1f;
        ds.WorldProgress.CurrentIsBoss               = false;
        ds.WorldProgress.CurrentAiLevel              = AILevel.Junior;
        ds.WorldProgress.CurrentIsDestiny            = false;
        ds.WorldProgress.CurrentDestinyTag           = string.Empty;
        ds.WorldProgress.ContinueEntryEnabled        = true;
        ds.WorldProgress.ChapterTerminalReached      = false;
        ds.WorldProgress.ChapterTerminalPendingPopup = false;

        ds.CurrentState = GameState.NotStarted;
        ds.SetCurrentTurnActor(null);
        ds.SetCurrentTurnPhase(TurnPhaseExternal.None);

        SaveSystemSever.I.MarkDirty();
        SaveSystemSever.I.Save(true);
        var snapshot = BuildSnapshotForContinueCheck(ds);
        if (!SaveSystemSever.ValidateContinueSnapshot(snapshot, out var reason))
        {
            Debug.LogError($"[ManualAcceptance] Continue snapshot validation failed: {reason}");
            return false;
        }

        WriteLegacySnapshotFallback(snapshot);
        return ds.WorldProgress != null && ds.WorldProgress.ContinueEntryEnabled;
    }

    private static bool TryInvokeContinueFromStartScene(AppScene scene, out bool hardFail)
    {
        hardFail = false;
        if (SaveSystemSever.I == null)
        {
            hardFail = true;
            return false;
        }

        var startUi = Object.FindFirstObjectByType<StartSceneInterface>(FindObjectsInactive.Include);
        if (startUi == null)
        {
            _startUiWaitSeconds += Time.unscaledDeltaTime;
            if (EditorApplication.timeSinceStartup - _lastStartUiMissingLogAt > 1.0d)
            {
                _lastStartUiMissingLogAt = EditorApplication.timeSinceStartup;
                var activeSceneName = SceneManager.GetActiveScene().name;
                Debug.Log(
                          $"[ManualAcceptance] Waiting StartSceneInterface... wait={_startUiWaitSeconds:F1}s, sceneFlow={scene}, activeScene={activeSceneName}");
            }

            if (_startUiWaitSeconds >= 6f)
            {
                var activeSceneName = SceneManager.GetActiveScene().name;
                Debug.LogError(
                               $"[ManualAcceptance] StartSceneInterface missing too long. sceneFlow={scene}, activeScene={activeSceneName}");
                hardFail = true;
            }

            return false;
        }

        if (!startUi.gameObject.activeInHierarchy || !startUi.isActiveAndEnabled)
        {
            _startUiWaitSeconds += Time.unscaledDeltaTime;
            return false;
        }

        var flowField = typeof(BaseUI).GetField("_flow", BindingFlags.Instance | BindingFlags.NonPublic);
        var flow      = flowField?.GetValue(startUi) as SceneFlowController;
        if (flow == null)
        {
            _startUiWaitSeconds += Time.unscaledDeltaTime;
            if (_startUiWaitSeconds >= 6f)
            {
                Debug.LogError("[ManualAcceptance] StartSceneInterface flow is not ready before continue click.");
                hardFail = true;
            }

            return false;
        }

        _startUiWaitSeconds = 0f;
        if (!SaveSystemSever.I.HasContinueEntryFlag() || !EnsureContinueSaveReadable())
        {
            Debug.LogError("[ManualAcceptance] Continue entry/save invalid before continue click.");
            hardFail = true;
            return false;
        }

        if (TryInvokeContinueByButton(startUi, out var invokeReason))
            return true;

        var method = typeof(StartSceneInterface).GetMethod("OnContinueClicked",
                                                           BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null)
        {
            Debug.LogError("[ManualAcceptance] StartSceneInterface.OnContinueClicked not found.");
            hardFail = true;
            return false;
        }

        try
        {
            method.Invoke(startUi, null);
            return true;
        }
        catch (TargetInvocationException tie)
        {
            invokeReason = tie.InnerException != null
                               ? $"{tie.InnerException.GetType().Name}: {tie.InnerException.Message}"
                               : $"{tie.GetType().Name}: {tie.Message}";
        }
        catch (Exception e)
        {
            invokeReason = $"{e.GetType().Name}: {e.Message}";
        }

        if (EditorApplication.timeSinceStartup - _lastContinueInvokeErrorLogAt > 1.0d)
        {
            _lastContinueInvokeErrorLogAt = EditorApplication.timeSinceStartup;
            Debug.LogWarning($"[ManualAcceptance] Continue invoke deferred, waiting retry. reason={invokeReason}");
        }

        return false;
    }

    private static bool TryInvokeContinueByButton(StartSceneInterface startUi, out string reason)
    {
        reason = string.Empty;
        if (startUi == null)
        {
            reason = "start_ui_null";
            return false;
        }

        var field = typeof(StartSceneInterface).GetField("btnContinue", BindingFlags.Instance | BindingFlags.NonPublic);
        var titleBtn = field?.GetValue(startUi) as TitleBtn;
        var button = titleBtn?.self;
        if (button == null)
        {
            reason = "continue_button_missing";
            return false;
        }

        if (!button.gameObject.activeInHierarchy || !button.enabled || !button.interactable)
        {
            reason = "continue_button_not_clickable";
            return false;
        }

        try
        {
            button.onClick.Invoke();
            return true;
        }
        catch (Exception e)
        {
            reason = $"continue_button_click_exception:{e.GetType().Name}";
            return false;
        }
    }

    private static bool EnsureContinueSaveReadable()
    {
        if (SaveSystemSever.I == null)
            return false;

        if (SaveSystemSever.I.HasValidContinueSave())
            return true;

        if (!DataStream.TryGetExisting(out var ds) || ds == null)
            return false;

        var snapshot = BuildSnapshotForContinueCheck(ds);
        if (!SaveSystemSever.ValidateContinueSnapshot(snapshot, out var reason))
        {
            Debug.LogError($"[ManualAcceptance] Continue snapshot unreadable and fallback invalid: {reason}");
            return false;
        }

        WriteLegacySnapshotFallback(snapshot);
        return SaveSystemSever.I.HasValidContinueSave();
    }

    private static SaveSystemClass.SaveSnapshot BuildSnapshotForContinueCheck(DataStream ds)
    {
        var snapshot = new SaveSystemClass.SaveSnapshot
        {
            Version         = SaveSystemClass.SaveSnapshot.CurrentVersion,
            SavedAt         = DateTime.Now.ToString("O"),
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

    private static void WriteLegacySnapshotFallback(SaveSystemClass.SaveSnapshot snapshot)
    {
        if (SaveSystemSever.I == null || snapshot == null)
            return;

        var path = Path.Combine(Application.persistentDataPath, SaveSystemSever.I.SaveSlotData + ".es3");
        SaveSystemSever.I.Save("SaveSnapshot", path, snapshot);
    }

    private static void UpdateProgressFlags(DataStream ds, AppScene scene)
    {
        var state = ds.CurrentState;
        if (!_sawDeal &&
            state is GameState.DealHoleCards or GameState.PreFlopDice or GameState.PreFlopBetting or GameState.DealFlop or GameState.FlopBetting
                     or GameState.DealTurn or GameState.TurnBetting or GameState.DealRiver or GameState.RiverBetting)
            _sawDeal = true;

        if (!_sawAction &&
            state is GameState.PreFlopBetting or GameState.FlopBetting or GameState.TurnBetting
                     or GameState.RiverBetting)
            _sawAction = true;
        if (!_sawAction && ds.CurrentTurnActor != null &&
            ds.CurrentTurnPhase is TurnPhaseExternal.Betting or TurnPhaseExternal.Dice)
            _sawAction = true;

        if (!_sawSettlement &&
            (state == GameState.EndRound || (ds.WorldProgress?.LastRoundIndex ?? 0) > 0))
            _sawSettlement = true;

        var elapsed = (int)Mathf.Floor((float)(DateTime.UtcNow - _startedAtUtc).TotalSeconds);
        if (elapsed == _lastProgressSecond) return;
        _lastProgressSecond = elapsed;
        Debug.Log(
                  $"[ManualAcceptance] Progress t={elapsed}s scene={scene} state={state}, turn={ds.CurrentTurnPhase}, actor={ds.CurrentTurnActor?.CharacterName ?? "none"}, deal={_sawDeal}, action={_sawAction}, settlement={_sawSettlement}");
    }

    private static bool ValidateTimeoutLockConsistency(DataStream ds)
    {
        if (!TurnFlow.TryGetTurnTimeoutUiState(out _, out _, out _))
        {
            _lockedTimeoutSeconds = 0f;
            return true;
        }

        var actor = ds.CurrentTurnActor;
        var phase = ds.CurrentTurnPhase;
        if (!IsLockedForPlayerInput(actor, phase))
        {
            _lockedTimeoutSeconds = 0f;
            return true;
        }

        _lockedTimeoutSeconds += Time.unscaledDeltaTime;
        if (_lockedTimeoutSeconds < LockedTimeoutFailThreshold)
            return true;

        Debug.LogError(
                       $"[ManualAcceptance] Timeout lock inconsistency detected. actor={actor?.CharacterName ?? "null"}, phase={phase}, duration={_lockedTimeoutSeconds:F3}s");
        return false;
    }

    private static bool IsLockedForPlayerInput(CharacterAttribute actor, TurnPhaseExternal phase)
    {
        if (actor == null || !actor.IsPlayer)
            return false;

        switch (phase)
        {
            case TurnPhaseExternal.Betting:
                return actor.ActionType is ActionType.Fold or ActionType.AllIn ||
                       (actor.Enemy != null && actor.Enemy.ActionType == ActionType.Fold);
            case TurnPhaseExternal.Dice:
                if (actor.ActionType is ActionType.Fold or ActionType.AllIn)
                    return true;

                var dicePack = actor.dicePackger;
                if (dicePack == null || dicePack.Count == 0)
                    return true;

                for (var i = 0; i < dicePack.Count; i++)
                    if (dicePack[i] != null)
                        return false;

                return true;
            default:
                return false;
        }
    }

    private static void FailAndStopPlay(string reason)
    {
        _failureReason = reason ?? "unknown";
        Debug.LogError($"[ManualAcceptance] FAIL: {_failureReason}");
        if (EditorApplication.isPlaying)
        {
            BatchPlayModeTeardownNoiseGuard.ApplyForBatchMode();
            EditorApplication.isPlaying = false;
        }
    }

    private static void FailAndExit(string reason)
    {
        _failureReason = reason ?? "unknown";
        Debug.LogError($"[ManualAcceptance] FAIL: {_failureReason}");
        CleanupAndExit(1);
    }

    private static void CleanupAndExit(int code)
    {
        EditorApplication.update -= Tick;

        var previousPlayModeStartScenePath = _previousPlayModeStartScenePath;
        var snapshot                       = _snapshot;

        _running                        = false;
        _continueInvoked                = false;
        _savePrepared                   = false;
        _sawDeal                        = false;
        _sawAction                      = false;
        _sawSettlement                  = false;
        _snapshotCaptured               = false;
        _lockedTimeoutSeconds           = 0f;
        _startUiWaitSeconds             = 0f;
        _lastProgressSecond             = -1;
        _failureReason                  = string.Empty;
        _lastStartUiMissingLogAt        = 0d;
        _lastContinueInvokeErrorLogAt   = 0d;
        _snapshot                       = null;
        _previousPlayModeStartScenePath = string.Empty;

        SceneAsset previousPlayModeStartScene = null;
        if (!string.IsNullOrWhiteSpace(previousPlayModeStartScenePath))
            previousPlayModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(previousPlayModeStartScenePath);
        EditorSceneManager.playModeStartScene = previousPlayModeStartScene;

        var op = AssetDatabase.LoadAssetAtPath<GameOperation>(GameOperationAssetPath);
        if (op != null && snapshot != null)
        {
            RestoreSnapshot(op, snapshot);
            EditorUtility.SetDirty(op);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        ClearSessionState();
        BatchPlayModeTeardownNoiseGuard.RestoreAfterBatchMode();

        if (Application.isBatchMode)
            EditorApplication.Exit(code);
    }

    private static void SaveSessionState()
    {
        SessionState.SetBool(SessionKeyRunning, _running);
        SessionState.SetString(SessionKeyStartedTicks,       _startedAtUtc.Ticks.ToString());
        SessionState.SetString(SessionKeyPrevStartScenePath, _previousPlayModeStartScenePath ?? string.Empty);
        SessionState.SetBool(SessionKeyContinueInvoked, _continueInvoked);
        SessionState.SetBool(SessionKeySavePrepared,    _savePrepared);
        SessionState.SetBool(SessionKeySawDeal,         _sawDeal);
        SessionState.SetBool(SessionKeySawAction,       _sawAction);
        SessionState.SetBool(SessionKeySawSettlement,   _sawSettlement);
        SessionState.SetFloat(SessionKeyLockedTimeoutSeconds, _lockedTimeoutSeconds);
        SessionState.SetInt(SessionKeyLastProgressSecond, _lastProgressSecond);
        SessionState.SetString(SessionKeyFailureReason, _failureReason ?? string.Empty);
        SessionState.SetBool(SessionKeySnapshotCaptured, _snapshotCaptured);
        SessionState.SetString(SessionKeySnapshotJson,
                               _snapshot != null ? JsonUtility.ToJson(_snapshot) : string.Empty);
    }

    private static void LoadSessionState()
    {
        _running                        = SessionState.GetBool(SessionKeyRunning, false);
        _previousPlayModeStartScenePath = SessionState.GetString(SessionKeyPrevStartScenePath, string.Empty);
        _continueInvoked                = SessionState.GetBool(SessionKeyContinueInvoked, false);
        _savePrepared                   = SessionState.GetBool(SessionKeySavePrepared,    false);
        _sawDeal                        = SessionState.GetBool(SessionKeySawDeal,         false);
        _sawAction                      = SessionState.GetBool(SessionKeySawAction,       false);
        _sawSettlement                  = SessionState.GetBool(SessionKeySawSettlement,   false);
        _lockedTimeoutSeconds           = SessionState.GetFloat(SessionKeyLockedTimeoutSeconds, 0f);
        _lastProgressSecond             = SessionState.GetInt(SessionKeyLastProgressSecond, -1);
        _failureReason                  = SessionState.GetString(SessionKeyFailureReason, string.Empty);
        _snapshotCaptured               = SessionState.GetBool(SessionKeySnapshotCaptured, false);
        var snapshotJson = SessionState.GetString(SessionKeySnapshotJson, string.Empty);
        _snapshot = _snapshotCaptured && !string.IsNullOrWhiteSpace(snapshotJson)
                        ? JsonUtility.FromJson<GameOperationSnapshot>(snapshotJson)
                        : null;

        var startedTicksText = SessionState.GetString(SessionKeyStartedTicks, "0");
        if (long.TryParse(startedTicksText, out var ticks) && ticks > 0)
            _startedAtUtc = new DateTime(ticks, DateTimeKind.Utc);
        else
            _startedAtUtc = DateTime.UtcNow;
    }

    private static void ClearSessionState()
    {
        SessionState.EraseBool(SessionKeyRunning);
        SessionState.EraseString(SessionKeyStartedTicks);
        SessionState.EraseString(SessionKeyPrevStartScenePath);
        SessionState.EraseBool(SessionKeyContinueInvoked);
        SessionState.EraseBool(SessionKeySavePrepared);
        SessionState.EraseBool(SessionKeySawDeal);
        SessionState.EraseBool(SessionKeySawAction);
        SessionState.EraseBool(SessionKeySawSettlement);
        SessionState.EraseFloat(SessionKeyLockedTimeoutSeconds);
        SessionState.EraseInt(SessionKeyLastProgressSecond);
        SessionState.EraseString(SessionKeyFailureReason);
        SessionState.EraseBool(SessionKeySnapshotCaptured);
        SessionState.EraseString(SessionKeySnapshotJson);
    }

    private static void CaptureSnapshot(GameOperation op)
    {
        if (op == null) return;
        _snapshot = new GameOperationSnapshot
        {
            EnableAutoPlayForPlayer      = op.EnableAutoPlayForPlayer,
            AutoContinueNextRound        = op.AutoContinueNextRound,
            AutoContinueMaxRounds        = op.AutoContinueMaxRounds,
            AutoContinueDelay            = op.AutoContinueDelay,
            EnableTurnTimeoutAutoAction  = op.EnableTurnTimeoutAutoAction,
            TurnTimeoutControlPlayerByAI = op.TurnTimeoutControlPlayerByAI,
            EnableVfx                    = op.EnableVfx,
            EnableTextFx                 = op.EnableTextFx
        };
    }

    private static void ApplyManualAcceptanceMode(GameOperation op)
    {
        if (op == null) return;
        op.EnableAutoPlayForPlayer      = false;
        op.AutoContinueNextRound        = false;
        op.AutoContinueMaxRounds        = Mathf.Max(1, op.AutoContinueMaxRounds);
        op.AutoContinueDelay            = 0f;
        op.EnableTurnTimeoutAutoAction  = true;
        op.TurnTimeoutControlPlayerByAI = true;
        op.EnableVfx                    = false;
        op.EnableTextFx                 = false;
    }

    private static void RestoreSnapshot(GameOperation op, GameOperationSnapshot snapshot)
    {
        if (op == null || snapshot == null) return;
        op.EnableAutoPlayForPlayer      = snapshot.EnableAutoPlayForPlayer;
        op.AutoContinueNextRound        = snapshot.AutoContinueNextRound;
        op.AutoContinueMaxRounds        = snapshot.AutoContinueMaxRounds;
        op.AutoContinueDelay            = snapshot.AutoContinueDelay;
        op.EnableTurnTimeoutAutoAction  = snapshot.EnableTurnTimeoutAutoAction;
        op.TurnTimeoutControlPlayerByAI = snapshot.TurnTimeoutControlPlayerByAI;
        op.EnableVfx                    = snapshot.EnableVfx;
        op.EnableTextFx                 = snapshot.EnableTextFx;
    }

    [Serializable]
    private sealed class GameOperationSnapshot
    {
        public bool  EnableAutoPlayForPlayer;
        public bool  AutoContinueNextRound;
        public int   AutoContinueMaxRounds;
        public float AutoContinueDelay;
        public bool  EnableTurnTimeoutAutoAction;
        public bool  TurnTimeoutControlPlayerByAI;
        public bool  EnableVfx;
        public bool  EnableTextFx;
    }
}
#endif
