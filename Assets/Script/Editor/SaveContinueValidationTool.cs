#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class SaveContinueValidationTool
{
    [MenuItem("Tools/CardGame/Validate Continue Snapshot Rules")]
    public static void ValidateRules()
    {
        var failures = new List<string>();

        var valid = BuildBaselineSnapshot();
        AssertCase("valid_baseline", valid, true, failures);

        var oldVersion = BuildLegacyStyleSnapshot();
        AssertCase("valid_legacy_snapshot_migrates", oldVersion, true, failures);
        AssertPostValidationShape("legacy_snapshot_shape", oldVersion, failures);

        var noChallenge = BuildBaselineSnapshot();
        noChallenge.WorldProgress.HasActiveChallenge = false;
        AssertCase("invalid_no_challenge", noChallenge, false, failures);

        var negativeChip = BuildBaselineSnapshot();
        negativeChip.PlayerSaveData.Chips = -1;
        AssertCase("invalid_negative_chip", negativeChip, false, failures);

        var betExceedsContrib = BuildBaselineSnapshot();
        betExceedsContrib.PlayerSaveData.CurrentBet        = 30;
        betExceedsContrib.PlayerSaveData.RoundContribution = 20;
        AssertCase("invalid_bet_exceeds_contrib", betExceedsContrib, false, failures);

        var missingNpcTarget = BuildBaselineSnapshot();
        missingNpcTarget.WorldProgress.CurrentNpcCID  = string.Empty;
        missingNpcTarget.WorldProgress.CurrentNpcName = string.Empty;
        AssertCase("invalid_missing_npc_target", missingNpcTarget, false, failures);

        var missingFields = BuildSnapshotWithMissingFields();
        AssertNoThrow("missing_fields_should_not_throw", missingFields, failures);
        AssertCase("invalid_missing_fields", missingFields, false, failures);

        if (failures.Count == 0)
        {
            Debug.Log("[SaveValidation] continue snapshot rule check passed (8/8).");
            return;
        }

        Debug.LogError("[SaveValidation] continue snapshot rule check failed:\n" + string.Join("\n", failures));
    }

    private static SaveSystemClass.SaveSnapshot BuildBaselineSnapshot()
    {
        var snapshot = new SaveSystemClass.SaveSnapshot();
        snapshot.EnsureValid();

        snapshot.PlayerSaveData.CID               = "player_case";
        snapshot.PlayerSaveData.CharacterName     = "PlayerCase";
        snapshot.PlayerSaveData.Chips             = 1000;
        snapshot.PlayerSaveData.CurrentBet        = 10;
        snapshot.PlayerSaveData.RoundContribution = 10;

        snapshot.NpcSaveData.CID               = "npc_case";
        snapshot.NpcSaveData.CharacterName     = "NpcCase";
        snapshot.NpcSaveData.Chips             = 1000;
        snapshot.NpcSaveData.CurrentBet        = 10;
        snapshot.NpcSaveData.RoundContribution = 10;

        snapshot.CurGameSaveData.BigBlind      = 20;
        snapshot.CurGameSaveData.SmallBlind    = 10;
        snapshot.CurGameSaveData.MainPot       = 20;
        snapshot.CurGameSaveData.CurrentBet    = 10;
        snapshot.CurGameSaveData.LastBet       = 10;
        snapshot.CurGameSaveData.LastRaiseSize = 20;
        snapshot.CurGameSaveData.PublicCard.Clear();
        snapshot.CurGameSaveData.PublicDicePool.Clear();
        snapshot.CurGameSaveData.SidePot.Clear();
        snapshot.CurGameSaveData.SidePot["PlayerCase"] = 0;
        snapshot.CurGameSaveData.SidePot["NpcCase"]    = 0;

        snapshot.WorldProgress.HasActiveChallenge = true;
        snapshot.WorldProgress.CurrentNpcCID      = "npc_case";
        snapshot.WorldProgress.CurrentNpcName     = "NpcCase";

        return snapshot;
    }

    private static void AssertCase(string       caseName, SaveSystemClass.SaveSnapshot snapshot, bool shouldPass,
                                   List<string> failures)
    {
        var passed = SaveSystemSever.ValidateContinueSnapshot(snapshot, out var reason);
        if (passed == shouldPass) return;

        failures.Add($"{caseName}: expected={shouldPass}, actual={passed}, reason={reason}");
    }

    private static SaveSystemClass.SaveSnapshot BuildLegacyStyleSnapshot()
    {
        var snapshot = BuildBaselineSnapshot();

        // Simulate an old save that predates linkage and robust round fields.
        snapshot.Version                          = 1;
        snapshot.PlayerSaveData.Momentum          = -3;
        snapshot.PlayerSaveData.RoundMomentumGain = -1;
        snapshot.PlayerSaveData.LinkageTags       = null;

        snapshot.NpcSaveData.Momentum          = 999;
        snapshot.NpcSaveData.RoundMomentumGain = -9;
        snapshot.NpcSaveData.LinkageTags = new List<LinkageTagType>
            { LinkageTagType.None, LinkageTagType.Chaos, LinkageTagType.Chaos };

        snapshot.CurGameSaveData.LastRaiseSize      = 0;
        snapshot.CurGameSaveData.LastBet            = 100;
        snapshot.CurGameSaveData.CurrentBet         = 40;
        snapshot.CurGameSaveData.SidePot            = null;
        snapshot.CurGameSaveData.SavedGameState     = GameState.DealFlop;
        snapshot.CurGameSaveData.SavedTurnPhase     = TurnPhaseExternal.None;
        snapshot.CurGameSaveData.SavedTurnActorRole = null;

        return snapshot;
    }

    private static SaveSystemClass.SaveSnapshot BuildSnapshotWithMissingFields()
    {
        var snapshot = new SaveSystemClass.SaveSnapshot
        {
            Version         = SaveSystemClass.SaveSnapshot.CurrentVersion,
            CurGameSaveData = null,
            PlayerSaveData  = null,
            NpcSaveData     = null,
            WorldProgress = new SaveSystemClass.WorldProgressSaveData
            {
                HasActiveChallenge = true,
                CurrentNpcCID      = "npc_case",
                CurrentNpcName     = "NpcCase"
            },
            MetaProgress = null,
            GameSetting  = null
        };
        return snapshot;
    }

    private static void AssertNoThrow(string caseName, SaveSystemClass.SaveSnapshot snapshot, List<string> failures)
    {
        try
        {
            SaveSystemSever.ValidateContinueSnapshot(snapshot, out _);
        }
        catch (Exception e)
        {
            failures.Add($"{caseName}: threw exception={e.GetType().Name}, message={e.Message}");
        }
    }

    private static void AssertPostValidationShape(string       caseName, SaveSystemClass.SaveSnapshot snapshot,
                                                  List<string> failures)
    {
        if (!SaveSystemSever.ValidateContinueSnapshot(snapshot, out var reason))
        {
            failures.Add($"{caseName}: validate failed before shape check, reason={reason}");
            return;
        }

        if (snapshot.Version != SaveSystemClass.SaveSnapshot.CurrentVersion)
            failures.Add($"{caseName}: version not migrated to current ({snapshot.Version}).");

        if (snapshot.PlayerSaveData == null || snapshot.NpcSaveData == null || snapshot.CurGameSaveData == null)
        {
            failures.Add($"{caseName}: key runtime fields are null after migration.");
            return;
        }

        if (snapshot.PlayerSaveData.Momentum < 0 || snapshot.PlayerSaveData.Momentum > CharacterAttribute.MaxMomentum)
            failures.Add($"{caseName}: player momentum out of range after migration.");
        if (snapshot.NpcSaveData.Momentum < 0 || snapshot.NpcSaveData.Momentum > CharacterAttribute.MaxMomentum)
            failures.Add($"{caseName}: npc momentum out of range after migration.");
        if (snapshot.PlayerSaveData.RoundMomentumGain < 0 || snapshot.NpcSaveData.RoundMomentumGain < 0)
            failures.Add($"{caseName}: round momentum gain negative after migration.");

        if (snapshot.PlayerSaveData.LinkageTags == null)
            failures.Add($"{caseName}: player linkage tags still null.");
        if (snapshot.NpcSaveData.LinkageTags == null)
            failures.Add($"{caseName}: npc linkage tags still null.");
        if (snapshot.CurGameSaveData.SidePot == null)
            failures.Add($"{caseName}: sidepot still null.");
    }
}
#endif
