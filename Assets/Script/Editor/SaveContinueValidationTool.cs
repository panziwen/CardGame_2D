#if UNITY_EDITOR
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
        AssertCase("valid_baseline", valid, shouldPass: true, failures: failures);

        var noChallenge = BuildBaselineSnapshot();
        noChallenge.WorldProgress.HasActiveChallenge = false;
        AssertCase("invalid_no_challenge", noChallenge, shouldPass: false, failures: failures);

        var negativeChip = BuildBaselineSnapshot();
        negativeChip.PlayerSaveData.Chips = -1;
        AssertCase("invalid_negative_chip", negativeChip, shouldPass: false, failures: failures);

        var betExceedsContrib = BuildBaselineSnapshot();
        betExceedsContrib.PlayerSaveData.CurrentBet = 30;
        betExceedsContrib.PlayerSaveData.RoundContribution = 20;
        AssertCase("invalid_bet_exceeds_contrib", betExceedsContrib, shouldPass: false, failures: failures);

        var missingNpcTarget = BuildBaselineSnapshot();
        missingNpcTarget.WorldProgress.CurrentNpcCID = string.Empty;
        missingNpcTarget.WorldProgress.CurrentNpcName = string.Empty;
        AssertCase("invalid_missing_npc_target", missingNpcTarget, shouldPass: false, failures: failures);

        if (failures.Count == 0)
        {
            Debug.Log("[SaveValidation] continue snapshot rule check passed (5/5).");
            return;
        }

        Debug.LogError("[SaveValidation] continue snapshot rule check failed:\n" + string.Join("\n", failures));
    }

    private static SaveSystemClass.SaveSnapshot BuildBaselineSnapshot()
    {
        var snapshot = new SaveSystemClass.SaveSnapshot();
        snapshot.EnsureValid();

        snapshot.PlayerSaveData.CID = "player_case";
        snapshot.PlayerSaveData.CharacterName = "PlayerCase";
        snapshot.PlayerSaveData.Chips = 1000;
        snapshot.PlayerSaveData.CurrentBet = 10;
        snapshot.PlayerSaveData.RoundContribution = 10;

        snapshot.NpcSaveData.CID = "npc_case";
        snapshot.NpcSaveData.CharacterName = "NpcCase";
        snapshot.NpcSaveData.Chips = 1000;
        snapshot.NpcSaveData.CurrentBet = 10;
        snapshot.NpcSaveData.RoundContribution = 10;

        snapshot.CurGameSaveData.BigBlind = 20;
        snapshot.CurGameSaveData.SmallBlind = 10;
        snapshot.CurGameSaveData.MainPot = 20;
        snapshot.CurGameSaveData.CurrentBet = 10;
        snapshot.CurGameSaveData.LastBet = 10;
        snapshot.CurGameSaveData.LastRaiseSize = 20;
        snapshot.CurGameSaveData.PublicCard.Clear();
        snapshot.CurGameSaveData.PublicDicePool.Clear();
        snapshot.CurGameSaveData.SidePot.Clear();
        snapshot.CurGameSaveData.SidePot["PlayerCase"] = 0;
        snapshot.CurGameSaveData.SidePot["NpcCase"] = 0;

        snapshot.WorldProgress.HasActiveChallenge = true;
        snapshot.WorldProgress.CurrentNpcCID = "npc_case";
        snapshot.WorldProgress.CurrentNpcName = "NpcCase";

        return snapshot;
    }

    private static void AssertCase(string caseName, SaveSystemClass.SaveSnapshot snapshot, bool shouldPass,
                                   List<string> failures)
    {
        var passed = SaveSystemSever.ValidateContinueSnapshot(snapshot, out var reason);
        if (passed == shouldPass) return;

        failures.Add($"{caseName}: expected={shouldPass}, actual={passed}, reason={reason}");
    }
}
#endif
