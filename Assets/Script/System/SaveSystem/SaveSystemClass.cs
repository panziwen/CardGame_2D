using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum HeadsUpSettlementWinner
{
    Draw = 0,
    Player,
    Npc
}

public enum ObsessionType
{
    Madness = 0, // 狂气
    Deceit,      // 欺诈
    Paranoia,    // 偏执
    Rationality, // 理性
    Unyielding,  // 不屈
    Persistence, // 执着
    Broken,      // 破碎
    Luck,        // 幸运
    Arrogance    // 傲慢
}

public struct HeadsUpSettlementResult
{
    public int                     TotalPot;
    public int                     ContestedPot;
    public int                     RefundToPlayer;
    public int                     RefundToNpc;
    public int                     PlayerPayout;
    public int                     NpcPayout;
    public HeadsUpSettlementWinner Winner;
}

public static class SettlementMath
{
    public static HeadsUpSettlementResult ResolveHeadsUp(
        int  totalPot,
        int  playerContribution,
        int  npcContribution,
        int  playerScore,
        int  npcScore,
        bool playerIsDealer)
    {
        var safeTotalPot      = Mathf.Max(0, totalPot);
        var safePlayerContrib = Mathf.Max(0, playerContribution);
        var safeNpcContrib    = Mathf.Max(0, npcContribution);

        var result = new HeadsUpSettlementResult
        {
            TotalPot = safeTotalPot,
            Winner   = HeadsUpSettlementWinner.Draw
        };

        var unmatched = Mathf.Min(Mathf.Abs(safePlayerContrib - safeNpcContrib), safeTotalPot);
        if (unmatched > 0)
        {
            if (safePlayerContrib > safeNpcContrib)
                result.RefundToPlayer = unmatched;
            else
                result.RefundToNpc = unmatched;
        }

        var contestedPot = Mathf.Max(0, safeTotalPot - unmatched);
        result.ContestedPot = contestedPot;

        if (contestedPot <= 0)
            return result;

        if (playerScore > npcScore)
        {
            result.PlayerPayout += contestedPot;
            result.Winner       =  HeadsUpSettlementWinner.Player;
        }
        else if (npcScore > playerScore)
        {
            result.NpcPayout += contestedPot;
            result.Winner    =  HeadsUpSettlementWinner.Npc;
        }
        else
        {
            var split = contestedPot / 2;
            var odd   = contestedPot % 2;
            result.PlayerPayout += split;
            result.NpcPayout    += split;
            if (odd > 0)
            {
                if (playerIsDealer)
                    result.NpcPayout += odd;
                else
                    result.PlayerPayout += odd;
            }

            result.Winner = HeadsUpSettlementWinner.Draw;
        }

        return result;
    }

    public static bool RunSelfCheck(out string report)
    {
        var failures = new List<string>();

        ValidateCase("player_win_no_unmatched",
                     ResolveHeadsUp(100, 50, 50, 10, 1, false),
                     100,
                     0,
                     0,
                     0,
                     HeadsUpSettlementWinner.Player,
                     failures);

        ValidateCase("npc_win_no_unmatched",
                     ResolveHeadsUp(100, 50, 50, 1, 10, false),
                     0,
                     100,
                     0,
                     0,
                     HeadsUpSettlementWinner.Npc,
                     failures);

        ValidateCase("draw_odd_chip_to_non_dealer",
                     ResolveHeadsUp(101, 50, 51, 8, 8, true),
                     50,
                     50,
                     0,
                     1,
                     HeadsUpSettlementWinner.Draw,
                     failures);

        ValidateCase("refund_and_win",
                     ResolveHeadsUp(120, 80, 40, 9, 1, false),
                     80,
                     0,
                     40,
                     0,
                     HeadsUpSettlementWinner.Player,
                     failures);

        ValidateCase("all_refund_no_contested",
                     ResolveHeadsUp(40, 80, 40, 9, 1, false),
                     0,
                     0,
                     40,
                     0,
                     HeadsUpSettlementWinner.Draw,
                     failures);

        if (failures.Count == 0)
        {
            report = "[SettlementMath] self-check passed (5/5).";
            return true;
        }

        report = "[SettlementMath] self-check failed:\n" + string.Join("\n", failures);
        return false;
    }

    private static void ValidateCase(
        string                  caseName,
        HeadsUpSettlementResult result,
        int                     expectedPlayer,
        int                     expectedNpc,
        int                     expectedRefundPlayer,
        int                     expectedRefundNpc,
        HeadsUpSettlementWinner expectedWinner,
        List<string>            failures)
    {
        var ok                                                = true;
        if (result.PlayerPayout   != expectedPlayer) ok       = false;
        if (result.NpcPayout      != expectedNpc) ok          = false;
        if (result.RefundToPlayer != expectedRefundPlayer) ok = false;
        if (result.RefundToNpc    != expectedRefundNpc) ok    = false;
        if (result.Winner         != expectedWinner) ok       = false;

        var paidTotal = result.PlayerPayout + result.NpcPayout + result.RefundToPlayer + result.RefundToNpc;
        if (paidTotal != result.TotalPot) ok = false;

        if (!ok)
            failures.Add(
                         $"{caseName}: got payoutP={result.PlayerPayout}, payoutN={result.NpcPayout}, refundP={result.RefundToPlayer}, refundN={result.RefundToNpc}, winner={result.Winner}, total={result.TotalPot}");
    }
}

public class SaveSystemClass
{
    private static void MarkDirty()
    {
        if (SaveSystemSever.I == null) return;
        SaveSystemSever.I.MarkDirty();
    }

    [Serializable]
    public class SaveSnapshot
    {
        public const int                   CurrentVersion = 16;
        public       int                   Version        = CurrentVersion;
        public       string                SavedAt;
        public       CurGameSaveData       CurGameSaveData = new();
        public       CharacterSaveData     PlayerSaveData  = new();
        public       CharacterSaveData     NpcSaveData     = new();
        public       GameSettingSaveData   GameSetting     = new();
        public       WorldProgressSaveData WorldProgress   = new();
        public       MetaProgressSaveData  MetaProgress    = new();

        public void EnsureValid()
        {
            if (Version <= 0)
                Version = CurrentVersion;

            CurGameSaveData ??= new CurGameSaveData();
            PlayerSaveData  ??= new CharacterSaveData();
            NpcSaveData     ??= new CharacterSaveData();
            GameSetting     ??= new GameSettingSaveData();
            WorldProgress   ??= new WorldProgressSaveData();
            MetaProgress    ??= new MetaProgressSaveData();

            CurGameSaveData.PlayerSaveData =   PlayerSaveData;
            CurGameSaveData.NpcSaveData    =   NpcSaveData;
            CurGameSaveData.SidePot        ??= new Dictionary<string, int>();
            CurGameSaveData.SavedTurnActorRole =
                CurGameSaveData.NormalizeTurnActorRole(CurGameSaveData.SavedTurnActorRole);
            if (CurGameSaveData.SavedTurnPhase == TurnPhaseExternal.None)
                CurGameSaveData.SavedTurnActorRole = CurGameSaveData.TurnActorRoleNone;
            GameSetting.EnsureValid();
            CurGameSaveData.PublicDicePool ??= new List<DiceInHand>();
            PlayerSaveData.DiceInHand      ??= new List<DiceInHand>();
            NpcSaveData.DiceInHand         ??= new List<DiceInHand>();
            PlayerSaveData.EnsureValid();
            NpcSaveData.EnsureValid();
            EnsureDiceListValid(CurGameSaveData.PublicDicePool);
            EnsureDiceListValid(PlayerSaveData.DiceInHand);
            EnsureDiceListValid(NpcSaveData.DiceInHand);
            WorldProgress.Chapter                   =   Mathf.Max(1,   WorldProgress.Chapter);
            WorldProgress.BossPoint                 =   Mathf.Max(0,   WorldProgress.BossPoint);
            WorldProgress.BossPointThreshold        =   Mathf.Max(100, WorldProgress.BossPointThreshold);
            WorldProgress.LowSecurityPenaltyMatches =   Mathf.Max(0,   WorldProgress.LowSecurityPenaltyMatches);
            WorldProgress.BossUnlockPauseMatches    =   Mathf.Max(0,   WorldProgress.BossUnlockPauseMatches);
            WorldProgress.ChapterRestartCount       =   Mathf.Max(0,   WorldProgress.ChapterRestartCount);
            WorldProgress.LastChapterFrom           =   Mathf.Max(1,   WorldProgress.LastChapterFrom);
            WorldProgress.LastChapterTo             =   Mathf.Max(1,   WorldProgress.LastChapterTo);
            WorldProgress.LastRoundIndex            =   Mathf.Max(0,   WorldProgress.LastRoundIndex);
            WorldProgress.ChapterTerminalAt         =   Mathf.Max(0,   WorldProgress.ChapterTerminalAt);
            WorldProgress.CurrentNpcCID             ??= string.Empty;
            WorldProgress.CurrentNpcName            ??= string.Empty;
            WorldProgress.CurrentDestinyTag         ??= string.Empty;
            WorldProgress.LastBattleDestinyTag      ??= string.Empty;
            if (WorldProgress.ChapterTerminalReached && WorldProgress.ChapterTerminalAt <= 0)
                WorldProgress.ChapterTerminalAt = Mathf.Max(1, WorldProgress.Chapter);
            MetaProgress.EnsureValid();
        }

        private static void EnsureDiceListValid(List<DiceInHand> list)
        {
            if (list == null) return;

            for (var i = list.Count - 1; i >= 0; i--)
            {
                var item = list[i];
                if (item == null)
                {
                    list.RemoveAt(i);
                    continue;
                }

                item.EnsureValid();
            }
        }
    }

    [Serializable]
    public class CurGameSaveData
    {
        public const string            TurnActorRoleNone   = "";
        public const string            TurnActorRolePlayer = "player";
        public const string            TurnActorRoleNpc    = "npc";
        public       string            Time;
        public       CharacterSaveData NpcSaveData;
        public       CharacterSaveData PlayerSaveData;
        public       int               BigBlind;
        public       int               SmallBlind;
        public       int               MainPot;
        public       int               CurrentBet;
        public       int               LastBet;
        public       int               LastRaiseSize;
        public       GameState         SavedGameState     = GameState.NotStarted;
        public       TurnPhaseExternal SavedTurnPhase     = TurnPhaseExternal.None;
        public       string            SavedTurnActorRole = TurnActorRoleNone;

        public List<CardInHand> PublicCard = new();

        // Persist Dice identity + face snapshot so a mid-round save can restore deterministic dice state.
        public List<DiceInHand>        PublicDicePool = new();
        public List<string>            ActiveRuleIds  = new();
        public int                     LastRoundPlayerScore;
        public int                     LastRoundNpcScore;
        public HeadsUpSettlementWinner LastRoundWinner = HeadsUpSettlementWinner.Draw;
        public Dictionary<string, int> SidePot         = new();
        public int                     MinBet   => CurrentBet == 0 ? 0 : Math.Max(BigBlind, LastRaiseSize);
        public int                     MinRaise => Math.Max(BigBlind, LastRaiseSize);

        public void Init()
        {
            SmallBlind         = 0;
            BigBlind           = 0;
            LastBet            = 0;
            CurrentBet         = 0;
            LastRaiseSize      = 0;
            SavedTurnPhase     = TurnPhaseExternal.None;
            SavedTurnActorRole = TurnActorRoleNone;
            MainPot            = 0;
            PublicCard.Clear();
            PublicDicePool.Clear();
            ActiveRuleIds.Clear();
            SidePot.Clear();
            LastRoundPlayerScore = 0;
            LastRoundNpcScore    = 0;
            LastRoundWinner      = HeadsUpSettlementWinner.Draw;
            if (DataStream.I.PlayerAtt != null)
                SidePot.Add(DataStream.I.PlayerAtt.CharacterName, 0);
            if (DataStream.I.NpcAtt != null)
                SidePot.Add(DataStream.I.NpcAtt.CharacterName, 0);
            MarkDirty();
        }

        public void SetBlinds(int bb, int sb)
        {
            BigBlind      = bb;
            SmallBlind    = sb;
            LastBet       = 0;
            CurrentBet    = BigBlind;
            LastRaiseSize = BigBlind;
            MarkDirty();
        }

        public void ResetBettingRound()
        {
            LastBet       = 0;
            CurrentBet    = 0;
            LastRaiseSize = BigBlind;
            MarkDirty();
        }

        public void AddToPot(int amount)
        {
            if (amount <= 0) return;
            MainPot += amount;
            MarkDirty();
        }

        public int RemoveFromPot(int amount)
        {
            if (amount <= 0) return 0;
            var removed = Math.Min(amount, MainPot);
            MainPot -= removed;
            if (removed > 0) MarkDirty();
            return removed;
        }

        public void UpdateCurrentBet(int newCurrentBet, bool isFullRaise)
        {
            if (newCurrentBet <= CurrentBet) return;
            if (isFullRaise)
            {
                LastBet       = CurrentBet;
                LastRaiseSize = newCurrentBet - CurrentBet;
            }

            CurrentBet = newCurrentBet;
            MarkDirty();
        }

        public void SetCurrentBet(int bet)
        {
            UpdateCurrentBet(bet, true);
        }

        public void ClearPot(int playerScore, int npcScore)
        {
            var player = DataStream.I?.PlayerAtt;
            var npc    = DataStream.I?.NpcAtt;
            if (player == null || npc == null)
            {
                MainPot = 0;
                SidePot.Clear();
                MarkDirty();
                return;
            }

            EnsureSidePotKey(player.CharacterName);
            EnsureSidePotKey(npc.CharacterName);

            var sideTotal = 0;
            foreach (var pair in SidePot)
                sideTotal += Mathf.Max(0, pair.Value);

            var totalPot = Mathf.Max(0, MainPot + sideTotal);
            var result = SettlementMath.ResolveHeadsUp(totalPot,
                                                       player.RoundContribution,
                                                       npc.RoundContribution,
                                                       playerScore,
                                                       npcScore,
                                                       player.SelfSaveData.IsDealer);
            LastRoundPlayerScore = playerScore;
            LastRoundNpcScore    = npcScore;
            LastRoundWinner      = result.Winner;

            if (result.RefundToPlayer > 0)
                player.Event.CharacterAddChips.Invoke(result.RefundToPlayer);
            if (result.RefundToNpc > 0)
                npc.Event.CharacterAddChips.Invoke(result.RefundToNpc);
            if (result.PlayerPayout > 0)
                player.Event.CharacterAddChips.Invoke(result.PlayerPayout);
            if (result.NpcPayout > 0)
                npc.Event.CharacterAddChips.Invoke(result.NpcPayout);

            // [RuleModifier] Buff_DoubleGain: 获胜者额外获得银行奖金 (20% 示例)
            if (RuleModifierManager.I != null && RuleModifierManager.I.HasRule("Buff_DoubleGain"))
            {
                var bonusPercent = RuleModifierManager.I.GetFloatParam("Buff_DoubleGain", "BonusPercent", 0.2f);
                if (result.Winner == HeadsUpSettlementWinner.Player && result.PlayerPayout > 0)
                {
                    var bonus = Mathf.RoundToInt(result.PlayerPayout * bonusPercent);
                    Debug.Log($"[RuleModifier] Buff_DoubleGain: Player wins extra {bonus} chips.");
                    player.Event.CharacterAddChips.Invoke(bonus);
                }
                else if (result.Winner == HeadsUpSettlementWinner.Npc && result.NpcPayout > 0)
                {
                    var bonus = Mathf.RoundToInt(result.NpcPayout * bonusPercent);
                    Debug.Log($"[RuleModifier] Buff_DoubleGain: NPC wins extra {bonus} chips.");
                    npc.Event.CharacterAddChips.Invoke(bonus);
                }
            }

            Debug.Log(
                      $"[Settlement] score Player/Npc={playerScore}/{npcScore}, totalPot={result.TotalPot}, contested={result.ContestedPot}, refundP/N={result.RefundToPlayer}/{result.RefundToNpc}, payoutP/N={result.PlayerPayout}/{result.NpcPayout}, winner={result.Winner}");

            MainPot = 0;
            var keys = SidePot.Keys.ToList();
            foreach (var key in keys)
                SidePot[key] = 0;
            MarkDirty();
        }

        private void EnsureSidePotKey(string characterName)
        {
            if (string.IsNullOrWhiteSpace(characterName)) return;
            if (SidePot.ContainsKey(characterName)) return;
            SidePot[characterName] = 0;
        }

        public void SetSavedGameState(GameState state)
        {
            if (SavedGameState == state) return;
            SavedGameState = state;
            MarkDirty();
        }

        public void SetSavedTurnPhase(TurnPhaseExternal phase)
        {
            if (SavedTurnPhase == phase) return;
            SavedTurnPhase = phase;
            if (phase == TurnPhaseExternal.None)
                SavedTurnActorRole = TurnActorRoleNone;
            MarkDirty();
        }

        public static string NormalizeTurnActorRole(string role)
        {
            if (string.IsNullOrWhiteSpace(role))
                return TurnActorRoleNone;

            role = role.Trim().ToLowerInvariant();
            return role switch
            {
                TurnActorRolePlayer => TurnActorRolePlayer,
                TurnActorRoleNpc    => TurnActorRoleNpc,
                _                   => TurnActorRoleNone
            };
        }

        public void SetSavedTurnActorRole(string role)
        {
            var normalized = NormalizeTurnActorRole(role);
            if (SavedTurnActorRole == normalized) return;
            SavedTurnActorRole = normalized;
            MarkDirty();
        }
    }

    [Serializable]
    public class CharacterSaveData
    {
        public string       CharacterName;
        public string       CID;
        public List<string> History = new();

        public List<CardInHand> CardInHand = new();

        // Persist Dice identity + face snapshot so a mid-round save can restore deterministic dice state.
        public List<DiceInHand>     DiceInHand = new();
        public int                  Chips      = 1000;
        public bool                 IsDealer;
        public int                  Score;
        public ActionType           ActionType = ActionType.None;
        public bool                 HasActed;
        public bool                 HasUsedDice;
        public int                  CurrentBet;
        public int                  RoundContribution;
        public int                  LastBetAmount;
        public int                  BigJokerBoostUsedThisBattleCount;
        public int                  Momentum;
        public int                  RoundMomentumGain;
        public List<LinkageTagType> LinkageTags = new();
        public int                  DiceCount => DiceInHand.Count;

        public void SetData(CharacterData characterData)
        {
            CharacterName                    = characterData.f_CharacterName;
            CID                              = characterData.f_CID;
            Chips                            = characterData.f_Chips;
            Score                            = 0;
            ActionType                       = ActionType.None;
            HasActed                         = false;
            HasUsedDice                      = false;
            CurrentBet                       = 0;
            RoundContribution                = 0;
            LastBetAmount                    = 0;
            BigJokerBoostUsedThisBattleCount = 0;
            Momentum                         = 0;
            RoundMomentumGain                = 0;
            LinkageTags.Clear();
            MarkDirty();
        }

        public void SetData(Character character)
        {
            if (character.Data != null) SetData(character.Data);
        }

        public void AddHistory(string characterName)
        {
            History.Add(characterName);
            MarkDirty();
        }

        public void SetRoundRuntimeState(ActionType actionType, bool hasActed, bool hasUsedDice, int currentBet,
                                         int        roundContribution,
                                         int        lastBetAmount,
                                         int        bigJokerBoostUsedThisBattleCount = 0)
        {
            ActionType                       = actionType;
            HasActed                         = hasActed;
            HasUsedDice                      = hasUsedDice;
            CurrentBet                       = Math.Max(0, currentBet);
            RoundContribution                = Math.Max(0, roundContribution);
            LastBetAmount                    = Math.Max(0, lastBetAmount);
            BigJokerBoostUsedThisBattleCount = Math.Max(0, bigJokerBoostUsedThisBattleCount);
            MarkDirty();
        }

        public void SetLinkageState(int momentum, int roundMomentumGain, List<LinkageTagType> linkageTags = null)
        {
            var tagsSnapshot = linkageTags != null ? new List<LinkageTagType>(linkageTags) : null;
            Momentum          =   Mathf.Clamp(momentum, 0, 5);
            RoundMomentumGain =   Mathf.Max(0, roundMomentumGain);
            LinkageTags       ??= new List<LinkageTagType>();
            LinkageTags.Clear();
            if (tagsSnapshot != null)
                foreach (var tag in tagsSnapshot)
                {
                    if (tag == LinkageTagType.None) continue;
                    if (LinkageTags.Contains(tag)) continue;
                    LinkageTags.Add(tag);
                }

            MarkDirty();
        }

        public void EnsureValid()
        {
            History     ??= new List<string>();
            CardInHand  ??= new List<CardInHand>();
            DiceInHand  ??= new List<DiceInHand>();
            LinkageTags ??= new List<LinkageTagType>();

            Chips                            = Mathf.Max(0, Chips);
            Score                            = Mathf.Max(0, Score);
            CurrentBet                       = Mathf.Max(0, CurrentBet);
            RoundContribution                = Mathf.Max(0, RoundContribution);
            LastBetAmount                    = Mathf.Max(0, LastBetAmount);
            BigJokerBoostUsedThisBattleCount = Mathf.Max(0, BigJokerBoostUsedThisBattleCount);
            Momentum                         = Mathf.Clamp(Momentum, 0, 5);
            RoundMomentumGain                = Mathf.Max(0, RoundMomentumGain);

            NormalizeLinkageTags();
        }

        private void NormalizeLinkageTags()
        {
            if (LinkageTags == null)
            {
                LinkageTags = new List<LinkageTagType>();
                return;
            }

            var unique = new HashSet<LinkageTagType>();
            for (var i = LinkageTags.Count - 1; i >= 0; i--)
            {
                var tag = LinkageTags[i];
                if (tag == LinkageTagType.None || !unique.Add(tag))
                    LinkageTags.RemoveAt(i);
            }
        }
    }

    [Serializable]
    public class GameSettingSaveData
    {
        public bool     AutoSave     = true;
        public Language LanguageCode = Language.English;
        public float    MusicVolume  = 1f;
        public float    SfxVolume    = 1f;
        public bool     Mute;
        public int      ResolutionWidth              = 1920;
        public int      ResolutionHeight             = 1080;
        public bool     FullScreen                   = true;
        public string   LoadoutPreferredDiceType     = string.Empty;
        public string   LoadoutPreferredMagicSkillId = string.Empty;

        public void EnsureValid()
        {
            MusicVolume                  =   Mathf.Clamp01(MusicVolume);
            SfxVolume                    =   Mathf.Clamp01(SfxVolume);
            ResolutionWidth              =   Mathf.Max(640, ResolutionWidth);
            ResolutionHeight             =   Mathf.Max(360, ResolutionHeight);
            LoadoutPreferredDiceType     ??= string.Empty;
            LoadoutPreferredMagicSkillId ??= string.Empty;
        }
    }

    [Serializable]
    public class WorldProgressSaveData
    {
        // Controls whether Start scene Continue button should be visible.
        public bool ContinueEntryEnabled;

        // Chapter progression.
        public int  Chapter = 1;                // Current chapter index.
        public int  BossPoint;                  // Accumulated boss unlock points in current chapter.
        public int  BossPointThreshold = 100;   // Points required to unlock boss table.
        public int  BossWinCount;               // Total boss table wins.
        public bool HasActiveChallenge;         // Whether a table challenge is currently selected and pending.
        public bool LowSecurityUsedThisChapter; // Bankruptcy protection already used in this chapter.
        public int  LowSecurityPenaltyMatches;  // Remaining matches with reduced rewards after protection.
        public int  BossUnlockPauseMatches;     // Remaining matches where boss unlock is temporarily disabled.
        public int  ChapterRestartCount;        // How many times chapter restart was triggered by bankruptcy.

        // Current selected challenge snapshot.
        public string  CurrentNpcCID     = string.Empty; // Selected NPC CID.
        public string  CurrentNpcName    = string.Empty; // Selected NPC display name.
        public int     CurrentStake      = 100;          // Stake requirement of selected table.
        public int     CurrentPower      = 1;            // Power tier of selected table.
        public float   CurrentRewardMult = 1f;           // Reward multiplier of selected table.
        public bool    CurrentIsBoss;                    // Whether selected table is boss table.
        public AILevel CurrentAiLevel = AILevel.Junior;  // AI level used by selected table.
        public bool    CurrentIsDestiny;                 // Whether selected table is destiny table.
        public string  CurrentDestinyTag = string.Empty; // Destiny table tag text.

        // Last battle / last settlement result.
        public int    LastBossPointDelta;                  // Boss points gained/lost in last settled battle.
        public bool   LastBattlePlayerWin;                 // True if player won last settled battle.
        public bool   LastBattleDraw;                      // True if last settled battle was a draw.
        public bool   LastBattleWasBoss;                   // True if last settled battle was boss table.
        public bool   LastBattleWasDestiny;                // True if last settled battle was destiny table.
        public string LastBattleDestinyTag = string.Empty; // Destiny tag used in last settled battle.
        public int    LastBattleStake;                     // Stake of last settled battle.
        public int    LastBattlePower;                     // Power tier of last settled battle.
        public int    LastRoundPlayerChipDelta;            // Player chips delta in last round.
        public int    LastRoundNpcChipDelta;               // NPC chips delta in last round.
        public int    LastRoundIndex;                      // 1-based round index within current challenge.

        public string LastBankruptResolution = string.Empty; // "LowSecurity" / "RestartChapter" / empty.

        public int  LastChapterFrom = 1;         // Previous chapter index in last chapter-up event.
        public int  LastChapterTo   = 1;         // New chapter index in last chapter-up event.
        public bool ChapterTerminalReached;      // True when final chapter terminal state is reached.
        public int  ChapterTerminalAt;           // Chapter index where terminal state was reached.
        public bool ChapterTerminalPendingPopup; // Show terminal clear popup once on world HUD.

        // Boss table can be challenged only when threshold reached and no pause penalty is active.
        public bool IsBossUnlocked => !ChapterTerminalReached                                    &&
                                      BossPoint              >= Mathf.Max(1, BossPointThreshold) &&
                                      BossUnlockPauseMatches <= 0;

        public void ClearChallenge()
        {
            HasActiveChallenge = false;
            CurrentNpcCID      = string.Empty;
            CurrentNpcName     = string.Empty;
            CurrentStake       = 100;
            CurrentPower       = 1;
            CurrentRewardMult  = 1f;
            CurrentIsBoss      = false;
            CurrentAiLevel     = AILevel.Junior;
            CurrentIsDestiny   = false;
            CurrentDestinyTag  = string.Empty;
            MarkDirty();
        }
    }

    [Serializable]
    public class MetaProgressSaveData
    {
        public bool TutorialCompleted;
        public int  TutorialStage;
        public int  TotalUnlockCount;
        public int  AutoUnlockCount;
        public int  TotalTableSelected;
        public int  TotalTableSettled;
        public int  TotalTableWin;
        public int  TotalTableLose;
        public int  TotalTableDraw;
        public int  TotalBankruptTriggered;
        public int  TotalLowSecurityTriggered;
        public int  TotalRestartChapterTriggered;
        public int  LastTablePower;
        public int  LastTableStake;
        public bool LastTableWasBoss;

        public ObsessionProgress  Obsession = new();
        public List<BattleTrophy> Trophies  = new();
        public int                TotalAllInActions;
        public int                TotalBluffAttempts;
        public int                TotalBluffSuccess;
        public int                TotalBluffFailure;
        public int                TotalConsecutiveFoldTriggers;
        public int                TotalComebackWins;
        public int                TotalWeakHandWins;
        public int                TotalBigHandLosses;

        public bool DestinyMadTableUnlocked;    // 多次All-in
        public bool DestinyCheaterDuelUnlocked; // 多次诈唬
        public bool DestinyDebtTableUnlocked;   // 多次破产
        public bool DestinyFateTableUnlocked;   // 多次逆转

        public int    LastBattleObsessionGain;
        public string LastBattleObsessionSummary = string.Empty;
        public string LastBattleTrophySummary    = string.Empty;
        public int    FatePointBalance;
        public int    FatePointLifetimeEarned;
        public int    FatePointLifetimeSpent;
        public int    TotalFateToObsessionSpent;
        public int    LastBattleFatePointGain;
        public string LastBattleFateSummary = string.Empty;
        public int    ChallengeUnlockTickets;
        public int    ChallengeUnlockTicketsSpent;
        public string LastBattleChallengeSummary = string.Empty;

        // Hidden accumulator for converting long-term behavior metrics to Fate points.
        public float HiddenFateFormulaScore = -1f;

        public List<string>             UnlockedCharacterCids = new();
        public List<string>             UnlockedMagicSkillIds = new();
        public List<string>             UnlockedDiceTypes     = new();
        public List<TableBattleStat>    TableStats            = new();
        public List<OpponentMemoryStat> OpponentMemoryStats   = new();

        public int TotalObsession => Obsession?.Total ?? 0;

        public void EnsureValid()
        {
            TutorialStage = Mathf.Max(0, TutorialStage);
            if (TutorialStage >= TutorialGuideProfile.StageCompleted)
                TutorialCompleted = true;
            if (TutorialCompleted)
                TutorialStage = Mathf.Max(TutorialGuideProfile.StageCompleted, TutorialStage);
            TotalUnlockCount             =   Mathf.Max(0, TotalUnlockCount);
            AutoUnlockCount              =   Mathf.Max(0, AutoUnlockCount);
            TotalTableSelected           =   Mathf.Max(0, TotalTableSelected);
            TotalTableSettled            =   Mathf.Max(0, TotalTableSettled);
            TotalTableWin                =   Mathf.Max(0, TotalTableWin);
            TotalTableLose               =   Mathf.Max(0, TotalTableLose);
            TotalTableDraw               =   Mathf.Max(0, TotalTableDraw);
            TotalBankruptTriggered       =   Mathf.Max(0, TotalBankruptTriggered);
            TotalLowSecurityTriggered    =   Mathf.Max(0, TotalLowSecurityTriggered);
            TotalRestartChapterTriggered =   Mathf.Max(0, TotalRestartChapterTriggered);
            LastTablePower               =   Mathf.Clamp(LastTablePower, 0, 5);
            LastTableStake               =   Mathf.Max(0, LastTableStake);
            TotalAllInActions            =   Mathf.Max(0, TotalAllInActions);
            TotalBluffAttempts           =   Mathf.Max(0, TotalBluffAttempts);
            TotalBluffSuccess            =   Mathf.Max(0, TotalBluffSuccess);
            TotalBluffFailure            =   Mathf.Max(0, TotalBluffFailure);
            TotalConsecutiveFoldTriggers =   Mathf.Max(0, TotalConsecutiveFoldTriggers);
            TotalComebackWins            =   Mathf.Max(0, TotalComebackWins);
            TotalWeakHandWins            =   Mathf.Max(0, TotalWeakHandWins);
            TotalBigHandLosses           =   Mathf.Max(0, TotalBigHandLosses);
            LastBattleObsessionGain      =   Mathf.Max(0, LastBattleObsessionGain);
            FatePointBalance             =   Mathf.Max(0, FatePointBalance);
            FatePointLifetimeEarned      =   Mathf.Max(0, FatePointLifetimeEarned);
            FatePointLifetimeSpent       =   Mathf.Max(0, FatePointLifetimeSpent);
            TotalFateToObsessionSpent    =   Mathf.Max(0, TotalFateToObsessionSpent);
            LastBattleFatePointGain      =   Mathf.Max(0, LastBattleFatePointGain);
            ChallengeUnlockTickets       =   Mathf.Max(0, ChallengeUnlockTickets);
            ChallengeUnlockTicketsSpent  =   Mathf.Max(0, ChallengeUnlockTicketsSpent);
            LastBattleObsessionSummary   ??= string.Empty;
            LastBattleTrophySummary      ??= string.Empty;
            LastBattleFateSummary        ??= string.Empty;
            LastBattleChallengeSummary   ??= string.Empty;
            if (float.IsNaN(HiddenFateFormulaScore) || float.IsInfinity(HiddenFateFormulaScore) ||
                HiddenFateFormulaScore < -1f)
                HiddenFateFormulaScore = -1f;

            Obsession ??= new ObsessionProgress();
            Obsession.EnsureValid();
            Trophies ??= new List<BattleTrophy>();

            UnlockedCharacterCids ??= new List<string>();
            UnlockedMagicSkillIds ??= new List<string>();
            UnlockedDiceTypes     ??= new List<string>();
            TableStats            ??= new List<TableBattleStat>();
            OpponentMemoryStats   ??= new List<OpponentMemoryStat>();

            NormalizeList(UnlockedCharacterCids);
            NormalizeList(UnlockedMagicSkillIds);
            NormalizeList(UnlockedDiceTypes);
            NormalizeTableStats(TableStats);
            NormalizeOpponentMemoryStats(OpponentMemoryStats);
            NormalizeTrophies(Trophies);
        }

        private static void NormalizeList(List<string> list)
        {
            if (list == null) return;
            for (var i = list.Count - 1; i >= 0; i--)
                if (string.IsNullOrWhiteSpace(list[i]))
                    list.RemoveAt(i);

            var distinct = list.Distinct().ToList();
            list.Clear();
            list.AddRange(distinct);
        }

        private static void NormalizeTableStats(List<TableBattleStat> list)
        {
            if (list == null) return;

            var merged = new Dictionary<string, TableBattleStat>();
            foreach (var item in list)
            {
                if (item == null) continue;

                item.Stake    = Mathf.Max(0, item.Stake);
                item.Power    = Mathf.Clamp(item.Power, 1, 5);
                item.Selected = Mathf.Max(0, item.Selected);
                item.Settled  = Mathf.Max(0, item.Settled);
                item.Win      = Mathf.Max(0, item.Win);
                item.Lose     = Mathf.Max(0, item.Lose);
                item.Draw     = Mathf.Max(0, item.Draw);

                var key = $"{item.Stake}|{item.Power}|{item.IsBoss}";
                if (!merged.TryGetValue(key, out var m))
                {
                    merged[key] = new TableBattleStat
                    {
                        Stake    = item.Stake,
                        Power    = item.Power,
                        IsBoss   = item.IsBoss,
                        Selected = item.Selected,
                        Settled  = item.Settled,
                        Win      = item.Win,
                        Lose     = item.Lose,
                        Draw     = item.Draw
                    };
                    continue;
                }

                m.Selected += item.Selected;
                m.Settled  += item.Settled;
                m.Win      += item.Win;
                m.Lose     += item.Lose;
                m.Draw     += item.Draw;
            }

            list.Clear();
            list.AddRange(merged.Values.OrderBy(v => v.Stake).ThenBy(v => v.Power).ThenBy(v => v.IsBoss ? 1 : 0));
        }

        private static void NormalizeTrophies(List<BattleTrophy> list)
        {
            if (list == null) return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = list.Count - 1; i >= 0; i--)
            {
                var t = list[i];
                if (t == null)
                {
                    list.RemoveAt(i);
                    continue;
                }

                t.TrophyId   ??= string.Empty;
                t.TrophyName ??= string.Empty;
                t.BossCid    ??= string.Empty;
                t.ObtainedAt ??= string.Empty;
                t.Chapter    =   Mathf.Max(1, t.Chapter);
                if (string.IsNullOrWhiteSpace(t.TrophyId))
                {
                    list.RemoveAt(i);
                    continue;
                }

                if (!seen.Add(t.TrophyId))
                    list.RemoveAt(i);
            }
        }

        private static void NormalizeOpponentMemoryStats(List<OpponentMemoryStat> list)
        {
            if (list == null) return;

            var merged = new Dictionary<string, OpponentMemoryStat>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in list)
            {
                if (item == null) continue;

                item.OpponentKey = item.OpponentKey?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(item.OpponentKey))
                    continue;

                item.Aggression          = Mathf.Clamp01(item.Aggression);
                item.FoldTendency        = Mathf.Clamp01(item.FoldTendency);
                item.RaiseRate           = Mathf.Clamp01(item.RaiseRate);
                item.CallRate            = Mathf.Clamp01(item.CallRate);
                item.VoluntaryCommitRate = Mathf.Clamp01(item.VoluntaryCommitRate);
                item.AggroCommitRate     = Mathf.Clamp01(item.AggroCommitRate);
                item.Rounds              = Mathf.Max(0, item.Rounds);
                item.Matches             = Mathf.Max(0, item.Matches);

                if (!merged.TryGetValue(item.OpponentKey, out var existing))
                {
                    merged[item.OpponentKey] = new OpponentMemoryStat
                    {
                        OpponentKey         = item.OpponentKey,
                        Aggression          = item.Aggression,
                        FoldTendency        = item.FoldTendency,
                        RaiseRate           = item.RaiseRate,
                        CallRate            = item.CallRate,
                        VoluntaryCommitRate = item.VoluntaryCommitRate,
                        AggroCommitRate     = item.AggroCommitRate,
                        Rounds              = item.Rounds,
                        Matches             = item.Matches
                    };
                    continue;
                }

                var totalRounds = Mathf.Max(1, existing.Rounds + item.Rounds);
                var oldWeight   = existing.Rounds / (float)totalRounds;
                var newWeight   = item.Rounds     / (float)totalRounds;
                existing.Aggression = Mathf.Clamp01(existing.Aggression * oldWeight + item.Aggression * newWeight);
                existing.FoldTendency =
                    Mathf.Clamp01(existing.FoldTendency * oldWeight + item.FoldTendency * newWeight);
                existing.RaiseRate = Mathf.Clamp01(existing.RaiseRate * oldWeight + item.RaiseRate * newWeight);
                existing.CallRate  = Mathf.Clamp01(existing.CallRate  * oldWeight + item.CallRate  * newWeight);
                existing.VoluntaryCommitRate =
                    Mathf.Clamp01(existing.VoluntaryCommitRate * oldWeight + item.VoluntaryCommitRate * newWeight);
                existing.AggroCommitRate =
                    Mathf.Clamp01(existing.AggroCommitRate * oldWeight + item.AggroCommitRate * newWeight);
                existing.Rounds          = Mathf.Max(existing.Rounds,  item.Rounds);
                existing.Matches         = Mathf.Max(existing.Matches, item.Matches);
                merged[item.OpponentKey] = existing;
            }

            list.Clear();
            list.AddRange(merged.Values.OrderBy(v => v.OpponentKey, StringComparer.OrdinalIgnoreCase));
        }

        public int GetObsession(ObsessionType type)
        {
            Obsession ??= new ObsessionProgress();
            Obsession.EnsureValid();
            return Mathf.Max(0, Obsession.Get(type));
        }

        public void AddObsession(ObsessionType type, int amount)
        {
            if (amount <= 0) return;
            Obsession ??= new ObsessionProgress();
            Obsession.Add(type, amount);
            Obsession.EnsureValid();
        }

        public bool CheckUnlocked(string cid)
        {
            var data = UnlockedCharacterCids.Find(d => d == cid);
            return !string.IsNullOrEmpty(data);
        }

        [Serializable]
        public class ObsessionProgress
        {
            public int Madness;     // 狂气
            public int Deceit;      // 欺诈
            public int Paranoia;    // 偏执
            public int Rationality; // 理性
            public int Unyielding;  // 不屈
            public int Persistence; // 执着
            public int Broken;      // 破碎
            public int Luck;        // 幸运
            public int Arrogance;   // 傲慢

            public int Total => Mathf.Max(0,
                                          Madness    + Deceit      + Paranoia + Rationality +
                                          Unyielding + Persistence + Broken   + Luck        + Arrogance);

            public int Get(ObsessionType type)
            {
                return type switch
                {
                    ObsessionType.Madness     => Madness,
                    ObsessionType.Deceit      => Deceit,
                    ObsessionType.Paranoia    => Paranoia,
                    ObsessionType.Rationality => Rationality,
                    ObsessionType.Unyielding  => Unyielding,
                    ObsessionType.Persistence => Persistence,
                    ObsessionType.Broken      => Broken,
                    ObsessionType.Luck        => Luck,
                    ObsessionType.Arrogance   => Arrogance,
                    _                         => 0
                };
            }

            public void Add(ObsessionType type, int amount)
            {
                if (amount <= 0) return;
                switch (type)
                {
                    case ObsessionType.Madness:     Madness     += amount; break;
                    case ObsessionType.Deceit:      Deceit      += amount; break;
                    case ObsessionType.Paranoia:    Paranoia    += amount; break;
                    case ObsessionType.Rationality: Rationality += amount; break;
                    case ObsessionType.Unyielding:  Unyielding  += amount; break;
                    case ObsessionType.Persistence: Persistence += amount; break;
                    case ObsessionType.Broken:      Broken      += amount; break;
                    case ObsessionType.Luck:        Luck        += amount; break;
                    case ObsessionType.Arrogance:   Arrogance   += amount; break;
                }
            }

            public void EnsureValid()
            {
                Madness     = Mathf.Max(0, Madness);
                Deceit      = Mathf.Max(0, Deceit);
                Paranoia    = Mathf.Max(0, Paranoia);
                Rationality = Mathf.Max(0, Rationality);
                Unyielding  = Mathf.Max(0, Unyielding);
                Persistence = Mathf.Max(0, Persistence);
                Broken      = Mathf.Max(0, Broken);
                Luck        = Mathf.Max(0, Luck);
                Arrogance   = Mathf.Max(0, Arrogance);
            }

            public string ToSummary()
            {
                return
                    $"Mad{Madness} Dec{Deceit} Par{Paranoia} Rat{Rationality} Uny{Unyielding} Per{Persistence} Bro{Broken} Luc{Luck} Arr{Arrogance}";
            }
        }

        [Serializable]
        public class BattleTrophy
        {
            public string TrophyId   = string.Empty;
            public string TrophyName = string.Empty;
            public string BossCid    = string.Empty;
            public int    Chapter    = 1;
            public string ObtainedAt = string.Empty;
        }

        [Serializable]
        public class TableBattleStat
        {
            public int  Stake;
            public int  Power;
            public bool IsBoss;
            public int  Selected;
            public int  Settled;
            public int  Win;
            public int  Lose;
            public int  Draw;
        }

        [Serializable]
        public class OpponentMemoryStat
        {
            public string OpponentKey = string.Empty;
            public float  Aggression;
            public float  FoldTendency;
            public float  RaiseRate;
            public float  CallRate;
            public float  VoluntaryCommitRate;
            public float  AggroCommitRate;
            public int    Rounds;
            public int    Matches;
        }
    }

    [Serializable]
    public class CardInHand
    {
        public Suits Suits;
        public int   Number;
    }

    [Serializable]
    public class DiceFaceInHand
    {
        public int    FaceValue = 1;
        public string SkillId   = string.Empty;
    }

    [Serializable]
    public class DiceInHand
    {
        public string               DiceUid = string.Empty;
        public DiceType             DiceType;
        public List<DiceFaceInHand> Faces = new();

        public void EnsureValid()
        {
            if (string.IsNullOrWhiteSpace(DiceUid))
                DiceUid = Guid.NewGuid().ToString("N");

            Faces ??= new List<DiceFaceInHand>();
            for (var i = Faces.Count - 1; i >= 0; i--)
            {
                var item = Faces[i];
                if (item == null || item.FaceValue <= 0)
                {
                    Faces.RemoveAt(i);
                    continue;
                }

                item.SkillId ??= string.Empty;
            }
        }
    }
}
