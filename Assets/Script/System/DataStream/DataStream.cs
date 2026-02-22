using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DataStream : CustomSingleton<DataStream>
{
    public GameState          CurrentState = GameState.NotStarted;
    public EventCenter        EventCenter  = new EventCenter();
    public CharacterAttribute CurrentTurnActor { get; private set; }
    public TurnPhaseExternal  CurrentTurnPhase { get; private set; } = TurnPhaseExternal.None;
    public bool               IsResumingGame { get; private set; }
    public Character          Player;
    public CharacterAttribute PlayerAtt => Player?.Attribute;
    public Character          Npc;
    public CharacterAttribute NpcAtt => Npc?.Attribute;

    public List<(Suits suit, int number)> publicCardsState =>
        CurGameSaveData.PublicCard.Select(o => (o.Suits, o.Number)).ToList();

    public bool CanContinueThisGame =>
        PlayerAtt != null &&
        NpcAtt != null &&
        PlayerAtt.Chips >= CurGameSaveData.BigBlind &&
        NpcAtt.Chips >= CurGameSaveData.BigBlind;

    public bool NextState =>
        PlayerAtt != null &&
        NpcAtt != null &&
        PlayerAtt.HasActed &&
        NpcAtt.HasActed &&
        PlayerAtt.CurrentBet == NpcAtt.CurrentBet;

    public int CharacterCount => (PlayerAtt != null ? 1 : 0) + (NpcAtt != null ? 1 : 0);

    [HideInInspector] public SaveSystemClass.CurGameSaveData CurGameSaveData = new();
    [HideInInspector] public SaveSystemClass.CharacterSaveData _playerSaveData;
    [HideInInspector] public SaveSystemClass.CharacterSaveData _npcSaveData;
    [HideInInspector] public SaveSystemClass.GameSettingSaveData GameSetting = new();
    [HideInInspector] public SaveSystemClass.WorldProgressSaveData WorldProgress = new();
    [HideInInspector] public SaveSystemClass.MetaProgressSaveData MetaProgress = new();
    private GameOperation _gameOperation;

    public SaveSystemClass.CharacterSaveData PlayerSaveData
    {
        get
        {
            _playerSaveData ??= new SaveSystemClass.CharacterSaveData();
            return _playerSaveData;
        }
        set => _playerSaveData = value;
    }

    public SaveSystemClass.CharacterSaveData NpcSaveData
    {
        get
        {
            _npcSaveData ??= new SaveSystemClass.CharacterSaveData();
            return _npcSaveData;
        }
        set => _npcSaveData = value;
    }

    public void Init(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
        EventListener();
    }

    private static void MarkSaveDirty()
    {
        if (SaveSystemSever.I == null) return;
        SaveSystemSever.I.MarkDirty();
    }

    public void SetCurrentTurnActor(CharacterAttribute actor)
    {
        CurrentTurnActor = actor;
        CurGameSaveData?.SetSavedTurnActorRole(ResolveTurnActorRole(actor));
    }

    public bool IsCurrentTurnActor(CharacterAttribute actor)
    {
        return actor != null && actor == CurrentTurnActor;
    }

    private string ResolveTurnActorRole(CharacterAttribute actor)
    {
        if (actor == null)
            return SaveSystemClass.CurGameSaveData.TurnActorRoleNone;

        if (actor == PlayerAtt || (actor.Self != null && actor.Self.IsPlayer))
            return SaveSystemClass.CurGameSaveData.TurnActorRolePlayer;

        if (actor == NpcAtt)
            return SaveSystemClass.CurGameSaveData.TurnActorRoleNpc;

        return actor.Self != null && actor.Self.IsPlayer
                   ? SaveSystemClass.CurGameSaveData.TurnActorRolePlayer
                   : SaveSystemClass.CurGameSaveData.TurnActorRoleNpc;
    }

    public void SetCurrentTurnPhase(TurnPhaseExternal turnPhaseExternal)
    {
        CurrentTurnPhase = turnPhaseExternal;
    }

    public void BeginResumeFromSave()
    {
        IsResumingGame = true;
    }

    public void EndResumeFromSave()
    {
        IsResumingGame = false;
    }

    public bool IsTutorialCompleted()
    {
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        return MetaProgress != null && MetaProgress.TutorialCompleted;
    }

    public int GetTutorialStage()
    {
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        return Mathf.Max(0, MetaProgress?.TutorialStage ?? 0);
    }

    public bool SetTutorialProgress(int stage, bool completed, bool forceSave = false)
    {
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        if (MetaProgress == null) return false;

        var safeStage = Mathf.Max(0, stage);
        var safeCompleted = completed || MetaProgress.TutorialCompleted || safeStage >= 4;
        if (safeCompleted)
            safeStage = Mathf.Max(4, safeStage);

        var changed = false;
        if (MetaProgress.TutorialStage != safeStage)
        {
            MetaProgress.TutorialStage = safeStage;
            changed = true;
        }

        if (MetaProgress.TutorialCompleted != safeCompleted)
        {
            MetaProgress.TutorialCompleted = safeCompleted;
            changed = true;
        }

        if (!changed) return false;

        MarkSaveDirty();
        if (forceSave && SaveSystemSever.I != null)
            SaveSystemSever.I.Save(force: true);
        return true;
    }

    public void ResetTutorialProgress(bool forceSave = false)
    {
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        if (MetaProgress == null) return;
        SetTutorialProgress(0, completed: false, forceSave: forceSave);
    }

    public void CreateCharacterSaveData(bool isPlayer)
    {
        if (isPlayer)
            PlayerSaveData = new SaveSystemClass.CharacterSaveData();
        else
            NpcSaveData = new SaveSystemClass.CharacterSaveData();

        MarkSaveDirty();
    }

    public void SetCharacter(Character characterData, bool overwriteSaveData = true, bool forceSave = true)
    {
        if (characterData == null) return;

        if (characterData.IsPlayer)
        {
            Player = characterData;
            if (overwriteSaveData || string.IsNullOrWhiteSpace(PlayerSaveData.CID))
                PlayerSaveData.SetData(characterData);
            CurGameSaveData.PlayerSaveData = PlayerSaveData;
        }
        else
        {
            Npc = characterData;
            if (overwriteSaveData || string.IsNullOrWhiteSpace(NpcSaveData.CID))
                NpcSaveData.SetData(characterData);
            CurGameSaveData.NpcSaveData = NpcSaveData;
        }

        SyncCharacterHistory();
        MarkSaveDirty();
        if (forceSave && SaveSystemSever.I != null)
            SaveSystemSever.I.Save(force: true);
    }

    public void ApplyLoadedSaveData(SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot ??= new SaveSystemClass.SaveSnapshot();
        snapshot.EnsureValid();

        CurGameSaveData = snapshot.CurGameSaveData ?? new SaveSystemClass.CurGameSaveData();
        PlayerSaveData  = snapshot.PlayerSaveData ?? new SaveSystemClass.CharacterSaveData();
        NpcSaveData     = snapshot.NpcSaveData ?? new SaveSystemClass.CharacterSaveData();
        GameSetting     = snapshot.GameSetting ?? new SaveSystemClass.GameSettingSaveData();
        WorldProgress   = snapshot.WorldProgress ?? new SaveSystemClass.WorldProgressSaveData();
        MetaProgress    = snapshot.MetaProgress ?? new SaveSystemClass.MetaProgressSaveData();

        CurGameSaveData.PlayerSaveData = PlayerSaveData;
        CurGameSaveData.NpcSaveData    = NpcSaveData;
        CurrentState                   = CurGameSaveData.SavedGameState;
        CurrentTurnPhase               = CurGameSaveData.SavedTurnPhase;
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
    }

    public void BeginTableChallenge(TableChallengeInfo info)
    {
        if (info == null || info.NpcData == null) return;
        WorldProgress ??= new SaveSystemClass.WorldProgressSaveData();
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        if (WorldProgress.ChapterTerminalReached)
        {
            Debug.LogWarning("[Progress] Challenge start blocked: chapter terminal has been reached.");
            return;
        }

        WorldProgress.HasActiveChallenge = true;
        WorldProgress.CurrentNpcCID      = info.NpcData.f_CID;
        WorldProgress.CurrentNpcName     = info.NpcData.f_CharacterName;
        WorldProgress.CurrentStake       = Mathf.Max(0, info.StakeRequirement);
        WorldProgress.CurrentPower       = Mathf.Clamp(info.PowerLevel, 1, 5);
        WorldProgress.CurrentRewardMult  = Mathf.Max(1f, info.RewardMultiplier);
        WorldProgress.CurrentIsBoss      = info.IsBossTable;
        WorldProgress.CurrentAiLevel     = info.AiLevel;
        WorldProgress.LastBankruptResolution = string.Empty;
        RecordTableSelection(WorldProgress.CurrentStake, WorldProgress.CurrentPower, WorldProgress.CurrentIsBoss);
        MarkSaveDirty();
    }

    public string HandleBankruptcyIfNeeded(int minPlayableStake)
    {
        var player = PlayerAtt;
        if (player == null) return string.Empty;

        var minStake = Mathf.Max(1, minPlayableStake);
        if (player.Chips >= minStake) return string.Empty;

        WorldProgress ??= new SaveSystemClass.WorldProgressSaveData();
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        MetaProgress.TotalBankruptTriggered++;

        if (!WorldProgress.LowSecurityUsedThisChapter)
        {
            var before = player.Chips;
            player.Chips = minStake;
            WorldProgress.LowSecurityUsedThisChapter = true;
            WorldProgress.LowSecurityPenaltyMatches  = Mathf.Max(WorldProgress.LowSecurityPenaltyMatches, 2);
            WorldProgress.BossUnlockPauseMatches     = Mathf.Max(WorldProgress.BossUnlockPauseMatches, 2);
            WorldProgress.LastBankruptResolution      = "LowSecurity";
            MetaProgress.TotalLowSecurityTriggered++;
            MarkSaveDirty();
            SaveSystemSever.I?.Save(force: true);
            if (_gameOperation != null && _gameOperation.EnableRoundMetricsLog)
                Debug.Log(BuildMetaStatsSummary());
            return $"LowSecurity activated: chips {before} -> {player.Chips}, penaltyMatches=2.";
        }

        var chapterBefore = WorldProgress.Chapter;
        WorldProgress.ChapterRestartCount++;
        WorldProgress.BossPoint              = 0;
        WorldProgress.BossPointThreshold     = Mathf.Max(100, 100 + (WorldProgress.Chapter - 1) * 20);
        WorldProgress.LowSecurityUsedThisChapter = false;
        WorldProgress.LowSecurityPenaltyMatches  = 0;
        WorldProgress.BossUnlockPauseMatches     = 0;
        WorldProgress.LastBankruptResolution     = "RestartChapter";
        MetaProgress.TotalRestartChapterTriggered++;
        player.Chips = Mathf.Max(minStake, 300);
        MarkSaveDirty();
        SaveSystemSever.I?.Save(force: true);
        if (_gameOperation != null && _gameOperation.EnableRoundMetricsLog)
            Debug.Log(BuildMetaStatsSummary());
        return $"ChapterRestart triggered: chapter={chapterBefore}, chips reset to {player.Chips}.";
    }

    public void CompleteTableChallenge(bool playerWin, bool draw)
    {
        WorldProgress ??= new SaveSystemClass.WorldProgressSaveData();
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        if (!WorldProgress.HasActiveChallenge)
            return;

        var chapterBefore = Mathf.Max(1, WorldProgress.Chapter);
        var bossUnlockedBefore = WorldProgress.IsBossUnlocked;
        var chapterTerminalReachedThisBattle = false;

        var baseGain = Mathf.Max(6,
                                 Mathf.RoundToInt(WorldProgress.CurrentStake / 150f +
                                                  WorldProgress.CurrentPower * 4f +
                                                  WorldProgress.CurrentRewardMult * 2f));

        var delta = 0;
        if (WorldProgress.CurrentIsBoss)
        {
            if (playerWin)
            {
                delta = -WorldProgress.BossPoint;
                var chapterLimit = Mathf.Max(0, _gameOperation?.MaxChapterCount ?? 0);
                if (chapterLimit > 0 && WorldProgress.Chapter >= chapterLimit)
                {
                    WorldProgress.ChapterTerminalReached = true;
                    WorldProgress.ChapterTerminalAt      = Mathf.Max(1, WorldProgress.Chapter);
                    chapterTerminalReachedThisBattle     = true;
                }
                else
                {
                    WorldProgress.Chapter = Mathf.Max(1, WorldProgress.Chapter + 1);
                }

                WorldProgress.BossWinCount++;
                WorldProgress.BossPointThreshold = Mathf.Clamp(WorldProgress.BossPointThreshold + 20, 100, 9999);
                WorldProgress.LowSecurityUsedThisChapter = false;
                WorldProgress.LowSecurityPenaltyMatches  = 0;
                WorldProgress.BossUnlockPauseMatches     = 0;
            }
            else if (!draw)
            {
                delta = -Mathf.Max(10, baseGain / 2);
            }
        }
        else
        {
            if (playerWin)
                delta = baseGain;
            else if (!draw)
                delta = -Mathf.Max(5, Mathf.RoundToInt(baseGain * 0.6f));
        }

        if (WorldProgress.LowSecurityPenaltyMatches > 0 && delta > 0)
            delta = Mathf.Max(1, Mathf.RoundToInt(delta * 0.5f));

        var before = WorldProgress.BossPoint;
        WorldProgress.BossPoint = Mathf.Max(0, before + delta);
        WorldProgress.LastBossPointDelta = WorldProgress.BossPoint - before;
        WorldProgress.LastBattlePlayerWin = playerWin;
        WorldProgress.LastBattleDraw      = draw;
        WorldProgress.LastBattleWasBoss   = WorldProgress.CurrentIsBoss;
        WorldProgress.LastBattleStake     = WorldProgress.CurrentStake;
        WorldProgress.LastBattlePower     = WorldProgress.CurrentPower;

        var rpReward        = CalculateRpReward(playerWin, draw);
        var bossTokenReward = CalculateBossTokenReward(playerWin, draw);
        AddMetaCurrency(rpReward, bossTokenReward,
                        $"Battle {(WorldProgress.CurrentIsBoss ? "Boss" : "Normal")} win={playerWin} draw={draw}");

        if (WorldProgress.LowSecurityPenaltyMatches > 0) WorldProgress.LowSecurityPenaltyMatches--;
        if (WorldProgress.BossUnlockPauseMatches > 0) WorldProgress.BossUnlockPauseMatches--;

        ApplyBossUnlockRewardIfNeeded(bossUnlockedBefore);
        ApplyChapterAdvanceReward(chapterBefore, WorldProgress.Chapter);
        RecordTableSettlement(WorldProgress.CurrentStake, WorldProgress.CurrentPower, WorldProgress.CurrentIsBoss, playerWin,
                              draw);
        TryAutoUnlockByCurrency();
        if (_gameOperation != null && _gameOperation.EnableRoundMetricsLog)
            Debug.Log(BuildMetaStatsSummary());

        WorldProgress.ClearChallenge();
        if (chapterTerminalReachedThisBattle)
        {
            Debug.Log(
                $"[Progress] Chapter terminal reached at chapter {WorldProgress.ChapterTerminalAt}. World challenge generation will stop.");
        }

        MarkSaveDirty();
    }

    public SkillData GetRandomUnlockedMagicSkill()
    {
        var pool = GetUnlockedMagicSkillPool();
        if (pool == null || pool.Count == 0)
            return null;

        var preferredId = GameSetting?.LoadoutPreferredMagicSkillId;
        if (!string.IsNullOrWhiteSpace(preferredId))
        {
            SkillData preferred = null;
            for (var i = 0; i < pool.Count; i++)
            {
                var item = pool[i];
                if (item == null || string.IsNullOrWhiteSpace(item.f_ID)) continue;
                if (!string.Equals(item.f_ID, preferredId, StringComparison.Ordinal)) continue;
                preferred = item;
                break;
            }

            if (preferred != null && (pool.Count == 1 || UnityEngine.Random.value < 0.45f))
                return preferred;
        }

        return pool.GetRandomElement();
    }

    public List<SkillData> GetUnlockedMagicSkillPool()
    {
        var allMagic = DBTool.AllMagicSkillSkillData;
        if (allMagic == null || allMagic.Count == 0)
            return new List<SkillData>();

        var restrictByUnlock = _gameOperation != null && _gameOperation.RestrictMagicByUnlock;
        if (!restrictByUnlock)
            return allMagic;

        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        if (MetaProgress.UnlockedMagicSkillIds == null || MetaProgress.UnlockedMagicSkillIds.Count == 0)
            return allMagic;

        var unlocked = new HashSet<string>(MetaProgress.UnlockedMagicSkillIds);
        var result = allMagic.FindAll(d => d != null &&
                                           string.IsNullOrWhiteSpace(d.f_ID) == false &&
                                           unlocked.Contains(d.f_ID));
        return result.Count > 0 ? result : allMagic;
    }

    public bool IsDiceUnlocked(DiceType diceType)
    {
        var restrictByUnlock = _gameOperation != null && _gameOperation.RestrictDiceByUnlock;
        if (!restrictByUnlock)
            return true;

        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        if (MetaProgress.UnlockedDiceTypes == null || MetaProgress.UnlockedDiceTypes.Count == 0)
            return true;

        return MetaProgress.UnlockedDiceTypes.Contains(diceType.ToString());
    }

    public void AddMetaCurrency(int rp, int bossToken, string reason = "")
    {
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        var addRp = Mathf.Max(0, rp);
        var addBossToken = Mathf.Max(0, bossToken);
        if (addRp <= 0 && addBossToken <= 0) return;

        MetaProgress.RP        += addRp;
        MetaProgress.BossToken += addBossToken;
        MarkSaveDirty();

        if (string.IsNullOrWhiteSpace(reason))
            Debug.Log($"[Meta] +RP {addRp}, +BossToken {addBossToken} => RP={MetaProgress.RP}, BossToken={MetaProgress.BossToken}");
        else
            Debug.Log($"[Meta] +RP {addRp}, +BossToken {addBossToken} ({reason}) => RP={MetaProgress.RP}, BossToken={MetaProgress.BossToken}");
    }

    public bool TryUnlockCharacter(string cid, int rpCost = 0, bool autoUnlock = false)
    {
        if (string.IsNullOrWhiteSpace(cid)) return false;
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        if (MetaProgress.UnlockedCharacterCids.Contains(cid)) return false;
        rpCost = Mathf.Max(0, rpCost);
        if (MetaProgress.RP < rpCost) return false;

        MetaProgress.RP -= rpCost;
        MetaProgress.UnlockedCharacterCids.Add(cid);
        MetaProgress.TotalUnlockCount++;
        if (autoUnlock) MetaProgress.AutoUnlockCount++;
        ApplyCharacterUnlockFlagsToDatabase();
        MarkSaveDirty();
        return true;
    }

    public bool TryUnlockMagicSkill(string skillId, int rpCost = 0, bool autoUnlock = false)
    {
        if (string.IsNullOrWhiteSpace(skillId)) return false;
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        if (MetaProgress.UnlockedMagicSkillIds.Contains(skillId)) return false;
        rpCost = Mathf.Max(0, rpCost);
        if (MetaProgress.RP < rpCost) return false;

        MetaProgress.RP -= rpCost;
        MetaProgress.UnlockedMagicSkillIds.Add(skillId);
        MetaProgress.TotalUnlockCount++;
        if (autoUnlock) MetaProgress.AutoUnlockCount++;
        MarkSaveDirty();
        return true;
    }

    public bool TryUnlockDiceType(DiceType diceType, int rpCost = 0, int bossTokenCost = 0, bool autoUnlock = false)
    {
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        var key = diceType.ToString();
        if (MetaProgress.UnlockedDiceTypes.Contains(key)) return false;

        rpCost        = Mathf.Max(0, rpCost);
        bossTokenCost = Mathf.Max(0, bossTokenCost);
        if (MetaProgress.RP < rpCost) return false;
        if (MetaProgress.BossToken < bossTokenCost) return false;

        MetaProgress.RP        -= rpCost;
        MetaProgress.BossToken -= bossTokenCost;
        MetaProgress.UnlockedDiceTypes.Add(key);
        MetaProgress.TotalUnlockCount++;
        if (autoUnlock) MetaProgress.AutoUnlockCount++;
        MarkSaveDirty();
        return true;
    }

    public void TryAutoUnlockByCurrency()
    {
        var op = _gameOperation;
        if (op == null || !op.EnableAutoUnlockByCurrency) return;

        EnsureMetaProgressInitialized(markDirtyIfChanged: false);

        var unlocked = false;
        const int maxUnlockPerBattle = 3;
        for (var i = 0; i < maxUnlockPerBattle; i++)
        {
            if (TryAutoUnlockPlayerCharacter(op))
            {
                unlocked = true;
                continue;
            }

            if (TryAutoUnlockNpcCharacter(op))
            {
                unlocked = true;
                continue;
            }

            if (TryAutoUnlockDice(op))
            {
                unlocked = true;
                continue;
            }

            if (TryAutoUnlockMagic(op))
            {
                unlocked = true;
                continue;
            }

            break;
        }

        if (unlocked)
        {
            ApplyCharacterUnlockFlagsToDatabase();
            MarkSaveDirty();
        }
    }

    public string BuildMetaStatsSummary()
    {
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        var total = Mathf.Max(0, MetaProgress.TotalTableSettled);
        var bankruptRate = total > 0
                               ? MetaProgress.TotalBankruptTriggered * 100f / total
                               : 0f;
        var lowSecurityRate = MetaProgress.TotalBankruptTriggered > 0
                                  ? MetaProgress.TotalLowSecurityTriggered * 100f /
                                    MetaProgress.TotalBankruptTriggered
                                  : 0f;

        var powerSegments = new List<string>();
        for (var p = 1; p <= 5; p++)
        {
            var settled = 0;
            var win = 0;
            foreach (var stat in MetaProgress.TableStats)
            {
                if (stat == null || stat.Power != p) continue;
                settled += stat.Settled;
                win += stat.Win;
            }

            if (settled <= 0) continue;
            var rate = win * 100f / settled;
            powerSegments.Add($"P{p}:{win}/{settled}({rate:F1}%)");
        }

        var sb = new System.Text.StringBuilder();
        sb.Append("[MetaStats] ");
        sb.Append($"selected={MetaProgress.TotalTableSelected}, ");
        sb.Append($"settled={MetaProgress.TotalTableSettled}, ");
        sb.Append($"W/L/D={MetaProgress.TotalTableWin}/{MetaProgress.TotalTableLose}/{MetaProgress.TotalTableDraw}, ");
        sb.Append($"bankrupt={MetaProgress.TotalBankruptTriggered}({bankruptRate:F1}%), ");
        sb.Append($"lowSec={MetaProgress.TotalLowSecurityTriggered}({lowSecurityRate:F1}%), ");
        sb.Append($"restart={MetaProgress.TotalRestartChapterTriggered}");

        if (powerSegments.Count > 0)
            sb.Append(", powerWin=").Append(string.Join("|", powerSegments));

        return sb.ToString();
    }

    private void SyncCharacterHistory()
    {
        AddHistoryIfMissing(PlayerSaveData, NpcSaveData);
        AddHistoryIfMissing(NpcSaveData, PlayerSaveData);
    }

    private void RecordTableSelection(int stake, int power, bool isBoss)
    {
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        var stat = GetOrCreateTableStat(stake, power, isBoss);
        stat.Selected++;
        MetaProgress.TotalTableSelected++;
        MetaProgress.LastTableStake   = stake;
        MetaProgress.LastTablePower   = power;
        MetaProgress.LastTableWasBoss = isBoss;
    }

    private void RecordTableSettlement(int stake, int power, bool isBoss, bool playerWin, bool draw)
    {
        EnsureMetaProgressInitialized(markDirtyIfChanged: false);
        var stat = GetOrCreateTableStat(stake, power, isBoss);
        stat.Settled++;
        MetaProgress.TotalTableSettled++;

        if (draw)
        {
            stat.Draw++;
            MetaProgress.TotalTableDraw++;
            return;
        }

        if (playerWin)
        {
            stat.Win++;
            MetaProgress.TotalTableWin++;
        }
        else
        {
            stat.Lose++;
            MetaProgress.TotalTableLose++;
        }
    }

    private SaveSystemClass.MetaProgressSaveData.TableBattleStat GetOrCreateTableStat(int stake, int power, bool isBoss)
    {
        var safeStake = Mathf.Max(0, stake);
        var safePower = Mathf.Clamp(power, 1, 5);
        MetaProgress.TableStats ??= new List<SaveSystemClass.MetaProgressSaveData.TableBattleStat>();

        var find = MetaProgress.TableStats.FirstOrDefault(s => s != null &&
                                                               s.Stake == safeStake &&
                                                               s.Power == safePower &&
                                                               s.IsBoss == isBoss);
        if (find != null) return find;

        find = new SaveSystemClass.MetaProgressSaveData.TableBattleStat
        {
            Stake  = safeStake,
            Power  = safePower,
            IsBoss = isBoss
        };
        MetaProgress.TableStats.Add(find);
        return find;
    }

    private void EnsureMetaProgressInitialized(bool markDirtyIfChanged)
    {
        var changed = false;
        if (MetaProgress == null)
        {
            MetaProgress = new SaveSystemClass.MetaProgressSaveData();
            changed = true;
        }

        MetaProgress.EnsureValid();

        if (MetaProgress.UnlockedCharacterCids.Count == 0 && DBTool.AllCharacterData != null)
        {
            foreach (var data in DBTool.AllCharacterData)
            {
                if (data == null || string.IsNullOrWhiteSpace(data.f_CID)) continue;
                if (!data.f_Unlocked) continue;
                if (data.IsBoss()) continue;
                if (MetaProgress.UnlockedCharacterCids.Contains(data.f_CID)) continue;
                MetaProgress.UnlockedCharacterCids.Add(data.f_CID);
                changed = true;
            }
        }

        if (MetaProgress.UnlockedDiceTypes.Count == 0)
        {
            MetaProgress.UnlockedDiceTypes.Add(DiceType.D4.ToString());
            MetaProgress.UnlockedDiceTypes.Add(DiceType.D6.ToString());
            changed = true;
        }

        if (MetaProgress.UnlockedMagicSkillIds.Count == 0 && DBTool.AllMagicSkillSkillData != null)
        {
            var defaultCount = Mathf.Max(1, _gameOperation?.DefaultInitialMagicUnlockCount ?? 8);
            foreach (var data in DBTool.AllMagicSkillSkillData
                         .Where(d => d != null && string.IsNullOrWhiteSpace(d.f_ID) == false)
                         .OrderBy(d => d.f_ID)
                         .Take(defaultCount))
            {
                if (MetaProgress.UnlockedMagicSkillIds.Contains(data.f_ID)) continue;
                MetaProgress.UnlockedMagicSkillIds.Add(data.f_ID);
                changed = true;
            }
        }

        if (EnsureMinimumCharacterUnlocks())
            changed = true;

        if (ApplyCharacterUnlockFlagsToDatabase())
            changed = true;

        if (changed && markDirtyIfChanged)
            MarkSaveDirty();
    }

    private bool EnsureMinimumCharacterUnlocks()
    {
        var changed = false;
        if (DBTool.AllCharacterData == null || DBTool.AllCharacterData.Count == 0)
            return false;

        bool HasUnlocked(Predicate<CharacterData> filter)
        {
            return DBTool.AllCharacterData.Any(d =>
                                                   d != null &&
                                                   filter(d) &&
                                                   string.IsNullOrWhiteSpace(d.f_CID) == false &&
                                                   MetaProgress.UnlockedCharacterCids.Contains(d.f_CID));
        }

        if (!HasUnlocked(d => d.IsPlayer()))
        {
            var firstPlayer = DBTool.AllCharacterData.FirstOrDefault(d => d != null &&
                                                                           d.IsPlayer() &&
                                                                           string.IsNullOrWhiteSpace(d.f_CID) ==
                                                                           false);
            if (firstPlayer != null)
            {
                MetaProgress.UnlockedCharacterCids.Add(firstPlayer.f_CID);
                changed = true;
            }
        }

        if (!HasUnlocked(d => d.IsNpc()))
        {
            var firstNpc = DBTool.AllCharacterData.FirstOrDefault(d => d != null &&
                                                                        d.IsNpc() &&
                                                                        string.IsNullOrWhiteSpace(d.f_CID) ==
                                                                        false);
            if (firstNpc != null)
            {
                MetaProgress.UnlockedCharacterCids.Add(firstNpc.f_CID);
                changed = true;
            }
        }

        return changed;
    }

    private bool ApplyCharacterUnlockFlagsToDatabase()
    {
        if (DBTool.AllCharacterData == null || DBTool.AllCharacterData.Count == 0)
            return false;

        var changed = false;
        var unlocked = new HashSet<string>(MetaProgress.UnlockedCharacterCids ?? new List<string>());
        foreach (var data in DBTool.AllCharacterData)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.f_CID)) continue;
            if (data.IsBoss()) continue;
            var shouldUnlock = unlocked.Contains(data.f_CID);
            if (data.f_Unlocked == shouldUnlock) continue;
            data.f_Unlocked = shouldUnlock;
            changed = true;
        }

        return changed;
    }

    private bool TryAutoUnlockPlayerCharacter(GameOperation op)
    {
        if (DBTool.AllPlayerData == null || DBTool.AllPlayerData.Count == 0) return false;

        var next = DBTool.AllPlayerData.Where(d => d != null &&
                                                   string.IsNullOrWhiteSpace(d.f_CID) == false &&
                                                   MetaProgress.UnlockedCharacterCids.Contains(d.f_CID) == false)
                         .OrderBy(d => d.f_CID)
                         .FirstOrDefault();
        if (next == null) return false;

        var cost = Mathf.Max(0, op.PlayerCharacterUnlockCostRp);
        if (!TryUnlockCharacter(next.f_CID, cost, autoUnlock: true)) return false;
        Debug.Log($"[Meta] Auto unlock player: {next.f_CharacterName} (RP-{cost})");
        return true;
    }

    private bool TryAutoUnlockNpcCharacter(GameOperation op)
    {
        if (DBTool.AllNpcData == null || DBTool.AllNpcData.Count == 0) return false;

        var next = DBTool.AllNpcData.Where(d => d != null &&
                                                string.IsNullOrWhiteSpace(d.f_CID) == false &&
                                                MetaProgress.UnlockedCharacterCids.Contains(d.f_CID) == false)
                        .OrderBy(d => d.f_CID)
                        .FirstOrDefault();
        if (next == null) return false;

        var cost = Mathf.Max(0, op.NpcCharacterUnlockCostRp);
        if (!TryUnlockCharacter(next.f_CID, cost, autoUnlock: true)) return false;
        Debug.Log($"[Meta] Auto unlock npc: {next.f_CharacterName} (RP-{cost})");
        return true;
    }

    private bool TryAutoUnlockMagic(GameOperation op)
    {
        if (DBTool.AllMagicSkillSkillData == null || DBTool.AllMagicSkillSkillData.Count == 0) return false;

        var next = DBTool.AllMagicSkillSkillData.Where(d => d != null &&
                                                            string.IsNullOrWhiteSpace(d.f_ID) == false &&
                                                            MetaProgress.UnlockedMagicSkillIds.Contains(d.f_ID) ==
                                                            false)
                        .OrderBy(d => d.f_ID)
                        .FirstOrDefault();
        if (next == null) return false;

        var cost = Mathf.Max(0, op.MagicUnlockCostRp);
        if (!TryUnlockMagicSkill(next.f_ID, cost, autoUnlock: true)) return false;
        Debug.Log($"[Meta] Auto unlock magic: {next.f_SkillName} (RP-{cost})");
        return true;
    }

    private bool TryAutoUnlockDice(GameOperation op)
    {
        var order = new[] { DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };
        var costRp = Mathf.Max(0, op.DiceUnlockCostRp);
        var costBossToken = Mathf.Max(0, op.DiceUnlockCostBossToken);

        foreach (var dice in order)
        {
            if (MetaProgress.UnlockedDiceTypes.Contains(dice.ToString())) continue;
            if (!TryUnlockDiceType(dice, costRp, costBossToken, autoUnlock: true)) return false;
            Debug.Log($"[Meta] Auto unlock dice: {dice} (RP-{costRp}, BossToken-{costBossToken})");
            return true;
        }

        return false;
    }

    private int CalculateRpReward(bool playerWin, bool draw)
    {
        var op = _gameOperation;
        var stake = Mathf.Max(0, WorldProgress.CurrentStake);
        var power = Mathf.Clamp(WorldProgress.CurrentPower, 1, 5);
        var stakeFactor = op?.MetaRpStakeFactor ?? 0.03f;
        var powerFactor = op?.MetaRpPowerFactor ?? 2f;
        var baseAdd = Mathf.RoundToInt(stake * stakeFactor + power * powerFactor);
        var floor = playerWin
                        ? (op?.MetaRpWinBase ?? 12)
                        : draw
                            ? (op?.MetaRpDrawBase ?? 7)
                            : (op?.MetaRpLoseBase ?? 4);
        var reward = Mathf.Max(1, floor + baseAdd);

        if (!playerWin && !draw)
            reward = Mathf.Max(1, Mathf.RoundToInt(reward * 0.5f));

        if (WorldProgress.LowSecurityPenaltyMatches > 0)
            reward = Mathf.Max(1, Mathf.RoundToInt(reward * 0.5f));

        return reward;
    }

    private int CalculateBossTokenReward(bool playerWin, bool draw)
    {
        if (!WorldProgress.CurrentIsBoss) return 0;

        var op = _gameOperation;
        if (playerWin) return Mathf.Max(0, op?.MetaBossWinToken ?? 1);
        if (draw) return Mathf.Max(0, op?.MetaBossDrawToken ?? 0);
        return Mathf.Max(0, op?.MetaBossLoseToken ?? 0);
    }

    private void ApplyBossUnlockRewardIfNeeded(bool bossUnlockedBefore)
    {
        WorldProgress.LastBossUnlockRewardRp = 0;
        WorldProgress.LastBossUnlockRewardBossToken = 0;

        if (bossUnlockedBefore) return;
        if (!WorldProgress.IsBossUnlocked) return;

        var chapter = Mathf.Max(1, WorldProgress.Chapter);
        if (WorldProgress.BossUnlockRewardClaimedChapter == chapter) return;

        var op = _gameOperation;
        if (op == null || !op.EnableBossUnlockReward) return;

        var rp = Mathf.Max(0, op.BossUnlockRewardRp);
        var token = Mathf.Max(0, op.BossUnlockRewardBossToken);
        if (rp <= 0 && token <= 0) return;

        AddMetaCurrency(rp, token, $"BossUnlocked chapter={chapter}");
        WorldProgress.BossUnlockRewardClaimedChapter = chapter;
        WorldProgress.LastBossUnlockRewardRp = rp;
        WorldProgress.LastBossUnlockRewardBossToken = token;
    }

    private void ApplyChapterAdvanceReward(int chapterBefore, int chapterAfter)
    {
        chapterBefore = Mathf.Max(1, chapterBefore);
        chapterAfter  = Mathf.Max(1, chapterAfter);
        WorldProgress.LastChapterFrom = chapterBefore;
        WorldProgress.LastChapterTo   = chapterAfter;
        WorldProgress.LastChapterRewardRp = 0;
        WorldProgress.LastChapterRewardBossToken = 0;

        if (chapterAfter <= chapterBefore) return;

        var op = _gameOperation;
        if (op == null || !op.EnableChapterAdvanceReward) return;

        var rp = 0;
        var token = 0;
        var extraEvery = Mathf.Max(0, op.ChapterAdvanceExtraTokenEveryNChapter);
        var extraToken = Mathf.Max(0, op.ChapterAdvanceExtraBossToken);

        for (var chapter = chapterBefore + 1; chapter <= chapterAfter; chapter++)
        {
            rp += Mathf.Max(0, op.ChapterAdvanceBaseRp + (chapter - 1) * op.ChapterAdvanceRpPerChapter);
            token += Mathf.Max(0, op.ChapterAdvanceBaseBossToken);
            if (extraEvery > 0 && chapter % extraEvery == 0)
                token += extraToken;
        }

        if (rp <= 0 && token <= 0) return;

        AddMetaCurrency(rp, token, $"ChapterAdvance {chapterBefore}->{chapterAfter}");
        WorldProgress.LastChapterRewardRp = rp;
        WorldProgress.LastChapterRewardBossToken = token;
    }

    private static void AddHistoryIfMissing(SaveSystemClass.CharacterSaveData source, SaveSystemClass.CharacterSaveData target)
    {
        if (source == null || target == null || string.IsNullOrWhiteSpace(target.CharacterName)) return;
        if (source.History.Contains(target.CharacterName)) return;
        source.AddHistory(target.CharacterName);
    }

    public void SetCardInHand(CardAttribute cardAttribute)
    {
        if (cardAttribute?.Parent == null) return;

        if (cardAttribute.Parent.owner is BelongTo.Player or BelongTo.Npc)
            AddCardInHand(cardAttribute.Suit, cardAttribute.NumberInt, cardAttribute.Parent.owner == BelongTo.Player);
        else
            AddPublicCard(cardAttribute);
    }

    private void AddCardInHand(Suits suit, int card, bool player)
    {
        var list = player ? PlayerSaveData.CardInHand : NpcSaveData.CardInHand;
        list.Add(new SaveSystemClass.CardInHand
        {
            Suits  = suit,
            Number = card
        });

        MarkSaveDirty();
    }

    private void AddPublicCard(CardAttribute card)
    {
        CurGameSaveData.PublicCard.Add(new SaveSystemClass.CardInHand
        {
            Suits  = card.Suit,
            Number = card.NumberInt
        });

        MarkSaveDirty();
    }

    public void AddPublicDice(DiceAttribute dice)
    {
        if (dice == null) return;

        CurGameSaveData.PublicDicePool.Add(BuildDiceSaveData(dice, includeFaces: true));

        MarkSaveDirty();
    }

    public void RemovePublicDice(DiceAttribute dice)
    {
        if (dice == null) return;
        var data = FindDiceSaveData(CurGameSaveData.PublicDicePool, dice);
        if (data == null)
        {
            Debug.LogError($"SaveData has no public dice {dice.DiceType} ({dice.DiceUid})");
            return;
        }

        CurGameSaveData.PublicDicePool.Remove(data);
        MarkSaveDirty();
    }

    public void AddCharacterDice(bool player, DiceAttribute dice)
    {
        if (dice == null) return;
        var diceList = player ? PlayerSaveData.DiceInHand : NpcSaveData.DiceInHand;
        diceList.Add(BuildDiceSaveData(dice, includeFaces: true));

        MarkSaveDirty();
    }

    public void RemoveCharacterDice(bool player, DiceAttribute dice)
    {
        if (dice == null) return;
        var curDice = player ? PlayerSaveData.DiceInHand : NpcSaveData.DiceInHand;
        if (curDice.Count == 0) return;

        var data = FindDiceSaveData(curDice, dice);
        if (data == null)
        {
            Debug.LogError($"SaveData has no character dice {dice.DiceType} ({dice.DiceUid})");
            return;
        }

        curDice.Remove(data);
        MarkSaveDirty();
    }

    public SaveSystemClass.DiceInHand BuildDiceSaveData(DiceAttribute dice, bool includeFaces = true)
    {
        if (dice == null) return null;
        var data = dice.ToSaveData(includeFaces);
        data?.EnsureValid();
        return data;
    }

    private static SaveSystemClass.DiceInHand FindDiceSaveData(List<SaveSystemClass.DiceInHand> saveList, DiceAttribute runtimeDice)
    {
        if (saveList == null || saveList.Count == 0 || runtimeDice == null)
            return null;

        var runtimeUid = runtimeDice.DiceUid;
        if (!string.IsNullOrWhiteSpace(runtimeUid))
        {
            var byUid = saveList.FirstOrDefault(d => d != null &&
                                                     string.IsNullOrWhiteSpace(d.DiceUid) == false &&
                                                     string.Equals(d.DiceUid, runtimeUid, StringComparison.Ordinal));
            if (byUid != null)
                return byUid;
        }

        return saveList.FirstOrDefault(d => d != null && d.DiceType == runtimeDice.DiceType);
    }

    public void DestroyNpcRuntimeObject()
    {
        var currentNpcAtt = NpcAtt;

        if (Npc != null)
        {
            UnityEngine.Object.Destroy(Npc.gameObject);
            Npc = null;
        }

        if (CurrentTurnActor != null && CurrentTurnActor == currentNpcAtt)
            CurrentTurnActor = null;
    }

    public void DestroyAllCharacterRuntimeObjects()
    {
        if (Player != null)
        {
            UnityEngine.Object.Destroy(Player.gameObject);
            Player = null;
        }

        DestroyNpcRuntimeObject();
        CurrentTurnActor  = null;
        CurrentTurnPhase  = TurnPhaseExternal.None;
        IsResumingGame    = false;
    }

    private void EventListener()
    {
        EventCenter.DS_CurGameSaveDataReset.RemoveListener(OnCurGameSaveDataReset);
        EventCenter.DS_CurGameSaveDataReset.AddListener(OnCurGameSaveDataReset);
        EventCenter.DS_BackToWorld.RemoveListener(DestroyNpcRuntimeObject);
        EventCenter.DS_BackToWorld.AddListener(DestroyNpcRuntimeObject);
    }

    private void OnCurGameSaveDataReset()
    {
        CurGameSaveData.Init();
        MarkSaveDirty();
    }
}
