using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Random = UnityEngine.Random;

public class DataStream : CustomSingleton<DataStream>
{
    private const int FateUnlockCharacterStepInterval = 3;
    private const int FateUnlockMagicStepInterval     = 4;

    private static readonly string[] ControlMagicBiasKeywords =
    {
        "Clairvoyance", "LuckyBlessing", "DivineProtection", "MindLock", "AetherShield", "FortuneVeil",
        "MomentumSiphon", "OracleSeal", "InsightBargain", "GuardedRefill"
    };

    private static readonly string[] BurstMagicBiasKeywords =
    {
        "CursedTouch", "MisfortuneStrikes", "MindLock", "SpatialDisplacement", "TemporalEdge", "FateTether",
        "ChaosLoop", "PressureExchange", "DominionShift", "ChaosDividend"
    };

    private static readonly string[] ComebackMagicBiasKeywords =
    {
        "ComebackMoment", "DivineProtection", "LuckyBlessing", "SpatialDisplacement", "AetherShield", "FortuneVeil",
        "GuardedRefill", "DreadReprisal", "InsightBargain"
    };

    private static readonly string[] DestinyMadMagicKeywords =
    {
        "ChaosLoop", "ChaosDividend", "MisfortuneStrikes", "CursedTouch", "MirrorChaos", "WheelOfFate"
    };

    private static readonly string[] DestinyCheatMagicKeywords =
    {
        "Clairvoyance", "MindLock", "SpatialDisplacement", "MomentumSiphon", "OracleSeal", "DominionShift"
    };

    private static readonly string[] DestinyDebtMagicKeywords =
    {
        "TemporalEdge", "FateTether", "FortuneVeil", "AetherShield", "DreadReprisal"
    };

    private static readonly string[] DestinyFateMagicKeywords =
    {
        "WheelOfFate", "HandReforging", "ComebackMoment", "FortuneVeil", "FateTether", "InsightBargain"
    };

    public GameState CurrentState = GameState.NotStarted;
    public Character Player;
    public Character Npc;

    [HideInInspector] public SaveSystemClass.CurGameSaveData       CurGameSaveData = new();
    [HideInInspector] public SaveSystemClass.CharacterSaveData     _playerSaveData;
    [HideInInspector] public SaveSystemClass.CharacterSaveData     _npcSaveData;
    [HideInInspector] public SaveSystemClass.GameSettingSaveData   GameSetting   = new();
    [HideInInspector] public SaveSystemClass.WorldProgressSaveData WorldProgress = new();
    [HideInInspector] public SaveSystemClass.MetaProgressSaveData  MetaProgress  = new();

    private readonly RoundBehaviorTracker _roundBehavior = new();
    private          GameOperation        _gameOperation;
    private          int                  _playerFoldStreak;
    private          int                  _playerLoseStreak;
    private          int                  _playerWinStreak;
    public           EventCenter          EventCenter = new();
    public           CharacterAttribute   CurrentTurnActor { get; private set; }
    public           TurnPhaseExternal    CurrentTurnPhase { get; private set; } = TurnPhaseExternal.None;
    public           bool                 IsResumingGame   { get; private set; }
    public           CharacterAttribute   PlayerAtt        => Player?.Attribute;
    public           CharacterAttribute   NpcAtt           => Npc?.Attribute;

    public List<(Suits suit, int number)> publicCardsState =>
        CurGameSaveData.PublicCard.Select(o => (o.Suits, o.Number)).ToList();

    public bool CanContinueThisGame =>
        PlayerAtt       != null                     &&
        NpcAtt          != null                     &&
        PlayerAtt.Chips >= CurGameSaveData.BigBlind &&
        NpcAtt.Chips    >= CurGameSaveData.BigBlind;

    public bool NextState =>
        PlayerAtt != null  &&
        NpcAtt    != null  &&
        PlayerAtt.HasActed &&
        NpcAtt.HasActed    &&
        PlayerAtt.CurrentBet == NpcAtt.CurrentBet;

    public int CharacterCount => (PlayerAtt != null ? 1 : 0) + (NpcAtt != null ? 1 : 0);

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
        if (CurGameSaveData.ActiveRuleIds != null && CurGameSaveData.ActiveRuleIds.Count > 0)
            if (RuleModifierManager.I != null)
                RuleModifierManager.I.RestoreRulesFromSave();
        EventListener();
    }

    public static void MarkSaveDirty()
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
        EnsureMetaProgressInitialized(false);
        return MetaProgress != null && MetaProgress.TutorialCompleted;
    }

    public int GetTutorialStage()
    {
        EnsureMetaProgressInitialized(false);
        return Mathf.Max(0, MetaProgress?.TutorialStage ?? 0);
    }

    public bool SetTutorialProgress(int stage, bool completed, bool forceSave = false)
    {
        EnsureMetaProgressInitialized(false);
        if (MetaProgress == null) return false;

        var safeStage      = Mathf.Max(0, stage);
        var completedStage = TutorialGuideProfile.StageCompleted;
        var safeCompleted  = completed || MetaProgress.TutorialCompleted || safeStage >= completedStage;
        if (safeCompleted)
            safeStage = Mathf.Max(completedStage, safeStage);

        var changed = false;
        if (MetaProgress.TutorialStage != safeStage)
        {
            MetaProgress.TutorialStage = safeStage;
            changed                    = true;
        }

        if (MetaProgress.TutorialCompleted != safeCompleted)
        {
            MetaProgress.TutorialCompleted = safeCompleted;
            changed                        = true;
        }

        if (!changed) return false;

        MarkSaveDirty();
        if (forceSave && SaveSystemSever.I != null)
            SaveSystemSever.I.Save(true);
        return true;
    }

    public void ResetTutorialProgress(bool forceSave = false)
    {
        EnsureMetaProgressInitialized(false);
        if (MetaProgress == null) return;
        SetTutorialProgress(0, false, forceSave);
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
            SaveSystemSever.I.Save(true);
    }

    public void ApplyLoadedSaveData(SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot ??= new SaveSystemClass.SaveSnapshot();
        snapshot.EnsureValid();

        CurGameSaveData = snapshot.CurGameSaveData ?? new SaveSystemClass.CurGameSaveData();
        PlayerSaveData  = snapshot.PlayerSaveData  ?? new SaveSystemClass.CharacterSaveData();
        NpcSaveData     = snapshot.NpcSaveData     ?? new SaveSystemClass.CharacterSaveData();
        GameSetting     = snapshot.GameSetting     ?? new SaveSystemClass.GameSettingSaveData();
        WorldProgress   = snapshot.WorldProgress   ?? new SaveSystemClass.WorldProgressSaveData();
        MetaProgress    = snapshot.MetaProgress    ?? new SaveSystemClass.MetaProgressSaveData();

        CurGameSaveData.PlayerSaveData = PlayerSaveData;
        CurGameSaveData.NpcSaveData    = NpcSaveData;
        CurrentState                   = CurGameSaveData.SavedGameState;
        CurrentTurnPhase               = CurGameSaveData.SavedTurnPhase;
        EnsureMetaProgressInitialized(false);
        ResetRoundBehaviorFromRuntime();
    }

    public void BeginTableChallenge(TableChallengeInfo info)
    {
        if (info == null || info.NpcData == null) return;
        WorldProgress ??= new SaveSystemClass.WorldProgressSaveData();
        EnsureMetaProgressInitialized(false);
        if (WorldProgress.ChapterTerminalReached)
        {
            Debug.LogWarning("[Progress] Challenge start blocked: chapter terminal has been reached.");
            return;
        }

        WorldProgress.HasActiveChallenge     = true;
        WorldProgress.CurrentNpcCID          = info.NpcData.f_CID;
        WorldProgress.CurrentNpcName         = info.NpcData.f_CharacterName;
        WorldProgress.CurrentStake           = Mathf.Max(0, info.StakeRequirement);
        WorldProgress.CurrentPower           = Mathf.Clamp(info.PowerLevel, 1, 5);
        WorldProgress.CurrentRewardMult      = Mathf.Max(1f, info.RewardMultiplier);
        WorldProgress.CurrentIsBoss          = info.IsBossTable;
        WorldProgress.CurrentAiLevel         = info.AiLevel;
        WorldProgress.CurrentIsDestiny       = info.IsDestinyTable && !string.IsNullOrWhiteSpace(info.DestinyTag);
        WorldProgress.CurrentDestinyTag      = WorldProgress.CurrentIsDestiny ? info.DestinyTag.Trim() : string.Empty;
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
        EnsureMetaProgressInitialized(false);
        MetaProgress.TotalBankruptTriggered++;
        UpdateDestinyFlags();

        if (!WorldProgress.LowSecurityUsedThisChapter)
        {
            var before = player.Chips;
            player.Chips                             = minStake;
            WorldProgress.LowSecurityUsedThisChapter = true;
            WorldProgress.LowSecurityPenaltyMatches  = Mathf.Max(WorldProgress.LowSecurityPenaltyMatches, 2);
            WorldProgress.BossUnlockPauseMatches     = Mathf.Max(WorldProgress.BossUnlockPauseMatches,    2);
            WorldProgress.LastBankruptResolution     = "LowSecurity";
            MetaProgress.TotalLowSecurityTriggered++;
            UpdateDestinyFlags();
            MarkSaveDirty();
            SaveSystemSever.I?.Save(true);
            if (_gameOperation != null && _gameOperation.EnableRoundMetricsLog)
                Debug.Log(BuildMetaStatsSummary());
            return $"LowSecurity activated: chips {before} -> {player.Chips}, penaltyMatches=2.";
        }

        var chapterBefore = WorldProgress.Chapter;
        WorldProgress.ChapterRestartCount++;
        WorldProgress.BossPoint                  = 0;
        WorldProgress.BossPointThreshold         = Mathf.Max(100, 100 + (WorldProgress.Chapter - 1) * 20);
        WorldProgress.LowSecurityUsedThisChapter = false;
        WorldProgress.LowSecurityPenaltyMatches  = 0;
        WorldProgress.BossUnlockPauseMatches     = 0;
        WorldProgress.LastBankruptResolution     = "RestartChapter";
        MetaProgress.TotalRestartChapterTriggered++;
        UpdateDestinyFlags();
        player.Chips = Mathf.Max(minStake, 300);
        MarkSaveDirty();
        SaveSystemSever.I?.Save(true);
        if (_gameOperation != null && _gameOperation.EnableRoundMetricsLog)
            Debug.Log(BuildMetaStatsSummary());
        return $"ChapterRestart triggered: chapter={chapterBefore}, chips reset to {player.Chips}.";
    }

    public void CompleteTableChallenge(bool playerWin, bool draw)
    {
        WorldProgress ??= new SaveSystemClass.WorldProgressSaveData();
        EnsureMetaProgressInitialized(false);
        if (!WorldProgress.HasActiveChallenge)
            return;

        var chapterBefore                    = Mathf.Max(1, WorldProgress.Chapter);
        var chapterTerminalReachedThisBattle = false;

        var baseGain = Mathf.Max(6,
                                 Mathf.RoundToInt(WorldProgress.CurrentStake      / 150f +
                                                  WorldProgress.CurrentPower      * 4f   +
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
                    WorldProgress.ChapterTerminalReached      = true;
                    WorldProgress.ChapterTerminalAt           = Mathf.Max(1, WorldProgress.Chapter);
                    WorldProgress.ChapterTerminalPendingPopup = true;
                    chapterTerminalReachedThisBattle          = true;
                }
                else
                {
                    WorldProgress.Chapter = Mathf.Max(1, WorldProgress.Chapter + 1);
                }

                WorldProgress.BossWinCount++;
                WorldProgress.BossPointThreshold = Mathf.Clamp(WorldProgress.BossPointThreshold + 20, 100, 9999);
                WorldProgress.LowSecurityUsedThisChapter = false;
                WorldProgress.LowSecurityPenaltyMatches = 0;
                WorldProgress.BossUnlockPauseMatches = 0;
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

        var destinyTag = WorldProgress.CurrentIsDestiny
                             ? NormalizeDestinyTagForMeta(WorldProgress.CurrentDestinyTag)
                             : string.Empty;
        var destinyBossDelta = ResolveDestinyBossPointDelta(destinyTag, playerWin, draw);
        if (destinyBossDelta != 0)
            delta += destinyBossDelta;

        if (WorldProgress.LowSecurityPenaltyMatches > 0 && delta > 0)
            delta = Mathf.Max(1, Mathf.RoundToInt(delta * 0.5f));

        var before = WorldProgress.BossPoint;
        WorldProgress.BossPoint            = Mathf.Max(0, before + delta);
        WorldProgress.LastBossPointDelta   = WorldProgress.BossPoint - before;
        WorldProgress.LastBattlePlayerWin  = playerWin;
        WorldProgress.LastBattleDraw       = draw;
        WorldProgress.LastBattleWasBoss    = WorldProgress.CurrentIsBoss;
        WorldProgress.LastBattleWasDestiny = WorldProgress.CurrentIsDestiny;
        WorldProgress.LastBattleDestinyTag = WorldProgress.CurrentDestinyTag;
        WorldProgress.LastBattleStake      = WorldProgress.CurrentStake;
        WorldProgress.LastBattlePower      = WorldProgress.CurrentPower;
        WorldProgress.LastChapterFrom      = chapterBefore;
        WorldProgress.LastChapterTo        = Mathf.Max(1, WorldProgress.Chapter);

        if (WorldProgress.LowSecurityPenaltyMatches > 0) WorldProgress.LowSecurityPenaltyMatches--;
        if (WorldProgress.BossUnlockPauseMatches    > 0) WorldProgress.BossUnlockPauseMatches--;

        var trophySummary = GrantBattleTrophyIfNeeded(playerWin, chapterBefore);
        if (!string.IsNullOrWhiteSpace(trophySummary))
            MetaProgress.LastBattleTrophySummary = trophySummary;

        RecordTableSettlement(WorldProgress.CurrentStake, WorldProgress.CurrentPower, WorldProgress.CurrentIsBoss,
                              playerWin,
                              draw);
        UpdateFatePointAfterSettlement(playerWin, draw);

        if (chapterTerminalReachedThisBattle)
        {
            var terminalRewardSummary = ApplyChapterTerminalRewards(chapterBefore, out var terminalFateGain,
                                                                    out var terminalObsessionGain);
            if (terminalFateGain > 0)
            {
                MetaProgress.LastBattleFatePointGain += terminalFateGain;
                MetaProgress.LastBattleFateSummary =
                    AppendSummaryLine(MetaProgress.LastBattleFateSummary, $"Terminal clear +{terminalFateGain}");
            }

            if (terminalObsessionGain > 0)
            {
                MetaProgress.LastBattleObsessionGain += terminalObsessionGain;
                MetaProgress.LastBattleObsessionSummary = AppendSummaryLine(MetaProgress.LastBattleObsessionSummary,
                                                                            $"Terminal +{terminalObsessionGain} Persistence");
            }

            if (!string.IsNullOrWhiteSpace(terminalRewardSummary))
                MetaProgress.LastBattleTrophySummary = AppendSummaryLine(MetaProgress.LastBattleTrophySummary,
                                                                         terminalRewardSummary);
        }

        TryAutoUnlockByCurrency();
        if (_gameOperation != null && _gameOperation.EnableRoundMetricsLog)
            Debug.Log(BuildMetaStatsSummary());

        WorldProgress.ClearChallenge();
        if (chapterTerminalReachedThisBattle)
            Debug.Log(
                      $"[Progress] Chapter terminal reached at chapter {WorldProgress.ChapterTerminalAt}. World challenge generation will stop.");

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

            if (preferred != null && (pool.Count == 1 || Random.value < 0.45f))
                return preferred;
        }

        var personaPreferred = PickPersonaBiasedMagicSkill(pool);
        if (personaPreferred != null && (pool.Count == 1 || Random.value < 0.35f))
            return personaPreferred;

        var destinyPreferred = PickDestinyBiasedMagicSkill(pool);
        if (destinyPreferred != null && (pool.Count == 1 || Random.value < 0.5f))
            return destinyPreferred;

        return pool.GetRandomElement();
    }

    public List<SkillData> GetUnlockedMagicSkillPool()
    {
        var allMagic = DBTool.AllMagicSkillSkillData;
        if (allMagic == null || allMagic.Count == 0)
            return new List<SkillData>();

        var executableAllMagic = allMagic.FindAll(d => d != null                                 &&
                                                       !string.IsNullOrWhiteSpace(d.f_SkillName) &&
                                                       SkillLibrary.HasSkillImplementation(d));
        if (executableAllMagic.Count == 0)
            return new List<SkillData>();

        var chapter          = Mathf.Max(1, WorldProgress?.Chapter ?? 1);
        var chapterFiltered  = SkillChapterGate.Filter(executableAllMagic, chapter);
        var restrictByUnlock = _gameOperation != null && _gameOperation.RestrictMagicByUnlock;
        if (!restrictByUnlock)
            return chapterFiltered;

        EnsureMetaProgressInitialized(false);
        if (MetaProgress.UnlockedMagicSkillIds == null || MetaProgress.UnlockedMagicSkillIds.Count == 0)
            return chapterFiltered;

        var unlocked = new HashSet<string>(MetaProgress.UnlockedMagicSkillIds);
        var result = chapterFiltered.FindAll(d => !string.IsNullOrWhiteSpace(d.f_ID) &&
                                                  unlocked.Contains(d.f_ID));
        return result.Count > 0 ? result : chapterFiltered;
    }

    private SkillData PickPersonaBiasedMagicSkill(List<SkillData> pool)
    {
        if (pool == null || pool.Count == 0 || MetaProgress == null)
            return null;

        var controlScore = MetaProgress.GetObsession(ObsessionType.Rationality) +
                           MetaProgress.GetObsession(ObsessionType.Luck)        +
                           Mathf.RoundToInt(MetaProgress.GetObsession(ObsessionType.Paranoia) * 0.5f);
        var burstScore = MetaProgress.GetObsession(ObsessionType.Madness) +
                         MetaProgress.GetObsession(ObsessionType.Deceit)  +
                         MetaProgress.GetObsession(ObsessionType.Arrogance);
        var comebackScore = MetaProgress.GetObsession(ObsessionType.Unyielding)  +
                            MetaProgress.GetObsession(ObsessionType.Persistence) +
                            MetaProgress.GetObsession(ObsessionType.Broken);

        string[] targetKeywords;
        if (burstScore >= controlScore && burstScore >= comebackScore)
            targetKeywords = BurstMagicBiasKeywords;
        else if (comebackScore >= controlScore && comebackScore >= burstScore)
            targetKeywords = ComebackMagicBiasKeywords;
        else
            targetKeywords = ControlMagicBiasKeywords;

        var candidates = new List<SkillData>();
        for (var i = 0; i < pool.Count; i++)
        {
            var skill = pool[i];
            if (skill == null || string.IsNullOrWhiteSpace(skill.f_SkillName))
                continue;
            if (!ContainsAnyKeyword(skill.f_SkillName, targetKeywords))
                continue;
            candidates.Add(skill);
        }

        return candidates.Count > 0 ? candidates.GetRandomElement() : null;
    }

    private SkillData PickDestinyBiasedMagicSkill(List<SkillData> pool)
    {
        if (pool == null || pool.Count == 0 || WorldProgress == null)
            return null;

        if (!WorldProgress.CurrentIsDestiny || string.IsNullOrWhiteSpace(WorldProgress.CurrentDestinyTag))
            return null;

        var keywords = ResolveDestinyMagicKeywords(WorldProgress.CurrentDestinyTag);
        if (keywords == null || keywords.Length == 0)
            return null;

        var candidates = new List<SkillData>();
        for (var i = 0; i < pool.Count; i++)
        {
            var skill = pool[i];
            if (skill == null || string.IsNullOrWhiteSpace(skill.f_SkillName))
                continue;
            if (!ContainsAnyKeyword(skill.f_SkillName, keywords))
                continue;
            candidates.Add(skill);
        }

        return candidates.Count > 0 ? candidates.GetRandomElement() : null;
    }

    private static string[] ResolveDestinyMagicKeywords(string destinyTag)
    {
        if (ContainsAnyKeyword(destinyTag, new[] { "mad", "chaos", "crazy" }))
            return DestinyMadMagicKeywords;
        if (ContainsAnyKeyword(destinyTag, new[] { "cheat", "trick", "rig" }))
            return DestinyCheatMagicKeywords;
        if (ContainsAnyKeyword(destinyTag, new[] { "debt", "loan", "greed" }))
            return DestinyDebtMagicKeywords;
        if (ContainsAnyKeyword(destinyTag, new[] { "fate", "destiny", "oracle" }))
            return DestinyFateMagicKeywords;
        return Array.Empty<string>();
    }

    private static bool ContainsAnyKeyword(string source, IReadOnlyList<string> keywords)
    {
        if (string.IsNullOrWhiteSpace(source) || keywords == null || keywords.Count == 0)
            return false;

        for (var i = 0; i < keywords.Count; i++)
        {
            var key = keywords[i];
            if (string.IsNullOrWhiteSpace(key)) continue;
            if (source.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    public bool IsDiceUnlocked(DiceType diceType)
    {
        var restrictByUnlock = _gameOperation != null && _gameOperation.RestrictDiceByUnlock;
        if (!restrictByUnlock)
            return true;

        EnsureMetaProgressInitialized(false);
        if (MetaProgress.UnlockedDiceTypes == null || MetaProgress.UnlockedDiceTypes.Count == 0)
            return true;

        return MetaProgress.UnlockedDiceTypes.Contains(diceType.ToString());
    }

    public bool TryUnlockCharacter(string cid, bool autoUnlock = false)
    {
        if (string.IsNullOrWhiteSpace(cid)) return false;
        EnsureMetaProgressInitialized(false);
        if (MetaProgress.UnlockedCharacterCids.Contains(cid)) return false;

        var requirement = GetCharacterUnlockRequirement(cid);
        var needTicket  = !requirement.IsSatisfied(MetaProgress);
        if (needTicket && !TrySpendChallengeTicketForUnlock($"UnlockCharacter:{cid}", out _))
            return false;
        if (!TrySpendFateForUnlock(requirement.FateCost, $"UnlockCharacter:{cid}", out _))
            return false;

        MetaProgress.UnlockedCharacterCids.Add(cid);
        MetaProgress.TotalUnlockCount++;
        if (autoUnlock) MetaProgress.AutoUnlockCount++;
        ApplyCharacterUnlockFlagsToDatabase();
        MarkSaveDirty();
        return true;
    }

    public bool TryUnlockMagicSkill(string skillId, bool autoUnlock = false)
    {
        if (string.IsNullOrWhiteSpace(skillId)) return false;
        EnsureMetaProgressInitialized(false);
        if (MetaProgress.UnlockedMagicSkillIds.Contains(skillId)) return false;

        var requirement = GetMagicUnlockRequirement(skillId);
        var needTicket  = !requirement.IsSatisfied(MetaProgress);
        if (needTicket && !TrySpendChallengeTicketForUnlock($"UnlockMagic:{skillId}", out _))
            return false;
        if (!TrySpendFateForUnlock(requirement.FateCost, $"UnlockMagic:{skillId}", out _))
            return false;

        MetaProgress.UnlockedMagicSkillIds.Add(skillId);
        MetaProgress.TotalUnlockCount++;
        if (autoUnlock) MetaProgress.AutoUnlockCount++;
        MarkSaveDirty();
        return true;
    }

    public bool TryUnlockDiceType(DiceType diceType, bool autoUnlock = false)
    {
        EnsureMetaProgressInitialized(false);
        var key = diceType.ToString();
        if (MetaProgress.UnlockedDiceTypes.Contains(key)) return false;

        var requirement = GetDiceUnlockRequirement(diceType);
        var needTicket  = !requirement.IsSatisfied(MetaProgress);
        if (needTicket && !TrySpendChallengeTicketForUnlock($"UnlockDice:{diceType}", out _))
            return false;
        if (!TrySpendFateForUnlock(requirement.FateCost, $"UnlockDice:{diceType}", out _))
            return false;

        MetaProgress.UnlockedDiceTypes.Add(key);
        MetaProgress.TotalUnlockCount++;
        if (autoUnlock) MetaProgress.AutoUnlockCount++;
        MarkSaveDirty();
        return true;
    }

    private bool TrySpendFateForUnlock(int cost, string reason, out string message)
    {
        message = string.Empty;
        if (cost <= 0) return true;

        var op = _gameOperation;
        if (op == null || !op.EnableFatePointSystem || !op.EnableFateUnlockCost)
            return true;

        EnsureMetaProgressInitialized(false);
        if (MetaProgress == null)
        {
            message = "Meta progress is missing.";
            return false;
        }

        if (MetaProgress.FatePointBalance < cost)
        {
            message = $"Not enough Fate ({MetaProgress.FatePointBalance}/{cost}).";
            return false;
        }

        MetaProgress.FatePointBalance       = Mathf.Max(0, MetaProgress.FatePointBalance       - cost);
        MetaProgress.FatePointLifetimeSpent = Mathf.Max(0, MetaProgress.FatePointLifetimeSpent + cost);
        Debug.Log($"[Meta] Fate spend {cost} for {reason}. balance={MetaProgress.FatePointBalance}");
        return true;
    }

    private static bool HasChallengeTicket(SaveSystemClass.MetaProgressSaveData meta)
    {
        return meta != null && meta.ChallengeUnlockTickets > 0;
    }

    private bool TrySpendChallengeTicketForUnlock(string reason, out string message)
    {
        message = string.Empty;
        EnsureMetaProgressInitialized(false);
        if (MetaProgress == null)
        {
            message = "Meta progress is missing.";
            return false;
        }

        if (!HasChallengeTicket(MetaProgress))
        {
            message = "Need challenge ticket.";
            return false;
        }

        MetaProgress.ChallengeUnlockTickets      = Mathf.Max(0, MetaProgress.ChallengeUnlockTickets      - 1);
        MetaProgress.ChallengeUnlockTicketsSpent = Mathf.Max(0, MetaProgress.ChallengeUnlockTicketsSpent + 1);
        Debug.Log($"[Meta] Challenge ticket spend for {reason}. tickets={MetaProgress.ChallengeUnlockTickets}");
        return true;
    }

    private int ResolveFateUnlockCostForCharacter(CharacterData data, int index)
    {
        var op = _gameOperation;
        if (op == null || !op.EnableFatePointSystem || !op.EnableFateUnlockCost)
            return 0;

        var baseCost = Mathf.Max(0, op.FateUnlockCharacterBaseCost);
        var step     = Mathf.Max(0, op.FateUnlockStepCost);
        var stepTier = FateUnlockCharacterStepInterval > 0
                           ? Mathf.Max(0, index) / FateUnlockCharacterStepInterval
                           : 0;
        var cost = baseCost + stepTier * step;

        if (data != null && data.IsBoss())
            cost = Mathf.RoundToInt(cost * Mathf.Max(1f, op.FateUnlockBossMultiplier));

        return ClampFateUnlockCost(cost, op);
    }

    private int ResolveFateUnlockCostForMagic(int index)
    {
        var op = _gameOperation;
        if (op == null || !op.EnableFatePointSystem || !op.EnableFateUnlockCost)
            return 0;

        var baseCost = Mathf.Max(0, op.FateUnlockMagicBaseCost);
        var step     = Mathf.Max(0, op.FateUnlockStepCost);
        var stepTier = FateUnlockMagicStepInterval > 0
                           ? Mathf.Max(0, index) / FateUnlockMagicStepInterval
                           : 0;
        var cost = baseCost + stepTier * step;
        return ClampFateUnlockCost(cost, op);
    }

    private int ResolveFateUnlockCostForDice(DiceType diceType)
    {
        var op = _gameOperation;
        if (op == null || !op.EnableFatePointSystem || !op.EnableFateUnlockCost)
            return 0;

        var baseCost         = Mathf.Max(0, op.FateUnlockDiceBaseCost);
        var step             = Mathf.Max(0, op.FateUnlockStepCost);
        var order            = new[] { DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };
        var index            = Array.IndexOf(order, diceType);
        if (index < 0) index = 0;
        var cost             = baseCost + index * step;
        return ClampFateUnlockCost(cost, op);
    }

    private static int ResolveFateTicketCost(GameOperation op, SaveSystemClass.MetaProgressSaveData meta)
    {
        if (op == null || meta == null) return 0;
        var baseCost = Mathf.Max(0, op.FateTicketBaseCost);
        var step     = Mathf.Max(0, op.FateTicketStepCost);
        var tier     = Mathf.Max(0, meta.ChallengeUnlockTicketsSpent);
        var cost     = baseCost + step * tier;
        if (op.FateTicketCostCap > 0)
            cost = Mathf.Min(cost, op.FateTicketCostCap);
        return cost;
    }

    private static int ClampFateUnlockCost(int cost, GameOperation op)
    {
        if (op != null && op.FateUnlockCostCap > 0)
            cost = Mathf.Min(cost, op.FateUnlockCostCap);
        return Mathf.Max(0, cost);
    }

    public void TryAutoUnlockByCurrency()
    {
        var op = _gameOperation;
        if (op == null || !op.EnableAutoUnlockByCurrency) return;

        EnsureMetaProgressInitialized(false);

        var       unlocked           = false;
        const int maxUnlockPerBattle = 3;
        for (var i = 0; i < maxUnlockPerBattle; i++)
        {
            if (TryAutoUnlockPlayerCharacter())
            {
                unlocked = true;
                continue;
            }

            if (TryAutoUnlockNpcCharacter())
            {
                unlocked = true;
                continue;
            }

            if (TryAutoUnlockDice())
            {
                unlocked = true;
                continue;
            }

            if (TryAutoUnlockMagic())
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
        EnsureMetaProgressInitialized(false);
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
            var win     = 0;
            foreach (var stat in MetaProgress.TableStats)
            {
                if (stat == null || stat.Power != p) continue;
                settled += stat.Settled;
                win     += stat.Win;
            }

            if (settled <= 0) continue;
            var rate = win * 100f / settled;
            powerSegments.Add($"P{p}:{win}/{settled}({rate:F1}%)");
        }

        var sb = new StringBuilder();
        sb.Append("[MetaStats] ");
        sb.Append($"selected={MetaProgress.TotalTableSelected}, ");
        sb.Append($"settled={MetaProgress.TotalTableSettled}, ");
        sb.Append($"W/L/D={MetaProgress.TotalTableWin}/{MetaProgress.TotalTableLose}/{MetaProgress.TotalTableDraw}, ");
        sb.Append($"bankrupt={MetaProgress.TotalBankruptTriggered}({bankruptRate:F1}%), ");
        sb.Append($"lowSec={MetaProgress.TotalLowSecurityTriggered}({lowSecurityRate:F1}%), ");
        sb.Append($"restart={MetaProgress.TotalRestartChapterTriggered}, ");
        sb.Append("persona=hidden, ");
        sb.Append($"trophy={MetaProgress.Trophies?.Count ?? 0}, ");
        sb.Append($"fate={MetaProgress.FatePointBalance} (+{MetaProgress.LastBattleFatePointGain}), ");
        sb.Append($"ticket={MetaProgress.ChallengeUnlockTickets}");

        if (powerSegments.Count > 0)
            sb.Append(", powerWin=").Append(string.Join("|", powerSegments));

        return sb.ToString();
    }

    public string BuildObsessionSummary()
    {
        EnsureMetaProgressInitialized(false);
        if (MetaProgress?.Obsession == null) return "Obsession -";
        return MetaProgress.Obsession.ToSummary();
    }

    public int GetObsessionValue(ObsessionType type)
    {
        EnsureMetaProgressInitialized(false);
        return MetaProgress?.GetObsession(type) ?? 0;
    }

    public int GetFatePointBalance()
    {
        EnsureMetaProgressInitialized(false);
        return Mathf.Max(0, MetaProgress?.FatePointBalance ?? 0);
    }

    // Optional conversion: the player may spend Fate points to buy obsession tendency.
    public bool TryConvertFatePointToObsession(ObsessionType type, int spendPoints, out int gain, out string message)
    {
        gain = 0;
        EnsureMetaProgressInitialized(false);
        if (MetaProgress == null)
        {
            message = "Meta progress is missing.";
            return false;
        }

        var op = _gameOperation;
        if (op == null || !op.EnableFatePointSystem)
        {
            message = "Fate point system is disabled.";
            return false;
        }

        var minSpend = Mathf.Max(1, op.FateConvertMinSpend);
        if (spendPoints < minSpend)
        {
            message = $"Spend at least {minSpend} Fate.";
            return false;
        }

        if (MetaProgress.FatePointBalance < spendPoints)
        {
            message = $"Not enough Fate ({MetaProgress.FatePointBalance}/{spendPoints}).";
            return false;
        }

        var ratio = Mathf.Max(0f, op.GetFateToObsessionRatio(type));
        gain = Mathf.FloorToInt(spendPoints * ratio);
        if (gain <= 0)
        {
            message = "Current conversion ratio gives zero gain.";
            return false;
        }

        MetaProgress.FatePointBalance          =  Mathf.Max(0, MetaProgress.FatePointBalance - spendPoints);
        MetaProgress.FatePointLifetimeSpent    += spendPoints;
        MetaProgress.TotalFateToObsessionSpent += spendPoints;
        MetaProgress.AddObsession(type, gain);
        UpdateDestinyFlags();
        MarkSaveDirty();

        message = $"Converted Fate {spendPoints} -> {type} +{gain}.";
        return true;
    }

    public int GetFateTicketCost()
    {
        EnsureMetaProgressInitialized(false);
        return ResolveFateTicketCost(_gameOperation, MetaProgress);
    }

    public bool CanBuyChallengeTicket(out string message)
    {
        EnsureMetaProgressInitialized(false);
        var op = _gameOperation;
        if (op == null || !op.EnableFatePointSystem)
        {
            message = "Fate point system is disabled.";
            return false;
        }

        if (!op.EnableFateTicketExchange)
        {
            message = "Ticket exchange disabled.";
            return false;
        }

        var cost = ResolveFateTicketCost(op, MetaProgress);
        if (cost <= 0)
        {
            message = "Ticket cost invalid.";
            return false;
        }

        if (MetaProgress.FatePointBalance < cost)
        {
            message = $"Not enough Fate ({MetaProgress.FatePointBalance}/{cost}).";
            return false;
        }

        message = $"READY (Fate -{cost})";
        return true;
    }

    public bool TryBuyChallengeTicket(out string message)
    {
        EnsureMetaProgressInitialized(false);
        var op = _gameOperation;
        if (op == null || !op.EnableFatePointSystem)
        {
            message = "Fate point system is disabled.";
            return false;
        }

        if (!op.EnableFateTicketExchange)
        {
            message = "Ticket exchange disabled.";
            return false;
        }

        var cost = ResolveFateTicketCost(op, MetaProgress);
        if (cost <= 0)
        {
            message = "Ticket cost invalid.";
            return false;
        }

        if (MetaProgress.FatePointBalance < cost)
        {
            message = $"Not enough Fate ({MetaProgress.FatePointBalance}/{cost}).";
            return false;
        }

        MetaProgress.FatePointBalance            = Mathf.Max(0, MetaProgress.FatePointBalance            - cost);
        MetaProgress.FatePointLifetimeSpent      = Mathf.Max(0, MetaProgress.FatePointLifetimeSpent      + cost);
        MetaProgress.ChallengeUnlockTickets      = Mathf.Max(0, MetaProgress.ChallengeUnlockTickets      + 1);
        MetaProgress.ChallengeUnlockTicketsSpent = Mathf.Max(0, MetaProgress.ChallengeUnlockTicketsSpent + 1);
        UpdateDestinyFlags();
        MarkSaveDirty();

        Debug.Log($"[Meta] Fate spend {cost} for ticket. balance={MetaProgress.FatePointBalance}");
        message = $"Purchased Ticket (-{cost} Fate).";
        return true;
    }

    public MetaUnlockRequirement GetCharacterUnlockRequirement(string cid)
    {
        var req = new MetaUnlockRequirement();
        if (string.IsNullOrWhiteSpace(cid)) return req;

        var data = DBTool.AllCharacterData?.FirstOrDefault(d => d != null &&
                                                                string.Equals(d.f_CID, cid, StringComparison.Ordinal));
        if (data == null) return req;
        if (data.IsBoss())
        {
            req.TrophyCount    = 1;
            req.TotalObsession = 20;
            req.FateCost       = ResolveFateUnlockCostForCharacter(data, 6);
            return req;
        }

        var source           = data.IsPlayer() ? DBTool.AllPlayerData : DBTool.AllNpcData;
        var index            = ResolveCharacterOrderIndex(source, cid);
        if (index < 0) index = 0;

        if (data.IsPlayer())
        {
            req.TotalObsession = 6 + index * 4;
            switch (index % 4)
            {
                case 0:  req.Rationality = 4 + index * 2; break;
                case 1:  req.Madness     = 4 + index * 2; break;
                case 2:  req.Deceit      = 4 + index * 2; break;
                default: req.Unyielding  = 4 + index * 2; break;
            }
        }
        else
        {
            req.TotalObsession = 5 + index * 4;
            switch (index % 4)
            {
                case 0:  req.Paranoia    = 4 + index * 2; break;
                case 1:  req.Broken      = 4 + index * 2; break;
                case 2:  req.Persistence = 4 + index * 2; break;
                default: req.Luck        = 4 + index * 2; break;
            }
        }

        if (index >= 4) req.TrophyCount = 1;
        req.FateCost = ResolveFateUnlockCostForCharacter(data, index);
        return req;
    }

    public MetaUnlockRequirement GetMagicUnlockRequirement(string skillId)
    {
        var req = new MetaUnlockRequirement();
        if (string.IsNullOrWhiteSpace(skillId)) return req;

        var all = DBTool.AllMagicSkillSkillData?
                        .Where(d => d != null && !string.IsNullOrWhiteSpace(d.f_ID))
                        .OrderBy(d => d.f_ID)
                        .ToList();
        if (all == null || all.Count <= 0) return req;

        var index            = all.FindIndex(d => string.Equals(d.f_ID, skillId, StringComparison.Ordinal));
        if (index < 0) index = 0;

        req.TotalObsession = 8 + index * 2;
        switch (index % 4)
        {
            case 0:
                req.Deceit            = 3 + index;
                req.BluffSuccessCount = 1 + index / 3;
                break;
            case 1:
                req.Rationality = 3 + index;
                break;
            case 2:
                req.Luck       = 3 + index;
                req.AllInCount = 1 + index / 4;
                break;
            default:
                req.Madness    = 3 + index;
                req.AllInCount = 2 + index / 3;
                break;
        }

        if (index >= 6) req.ComebackCount = 1 + index / 5;
        req.FateCost = ResolveFateUnlockCostForMagic(index);
        return req;
    }

    public MetaUnlockRequirement GetDiceUnlockRequirement(DiceType diceType)
    {
        var req = new MetaUnlockRequirement();
        switch (diceType)
        {
            case DiceType.D8:
                req.Madness        = 10;
                req.AllInCount     = 3;
                req.TotalObsession = 12;
                break;
            case DiceType.D10:
                req.Deceit            = 10;
                req.BluffSuccessCount = 3;
                req.TotalObsession    = 18;
                break;
            case DiceType.D12:
                req.Unyielding     = 12;
                req.ComebackCount  = 2;
                req.TotalObsession = 24;
                break;
            case DiceType.D20:
                req.Broken         = 12;
                req.TrophyCount    = 1;
                req.TotalObsession = 32;
                break;
        }

        req.FateCost = ResolveFateUnlockCostForDice(diceType);
        return req;
    }

    public bool CanUnlockCharacter(string cid, out string needText)
    {
        EnsureMetaProgressInitialized(false);
        var req = GetCharacterUnlockRequirement(cid);
        var ok  = req.IsSatisfied(MetaProgress);
        if (!ok && HasChallengeTicket(MetaProgress))
        {
            needText = "Ticket ready";
            return true;
        }

        needText = ok ? "OK" : req.BuildNeedText(MetaProgress);
        return ok;
    }

    public bool CanUnlockMagicSkill(string skillId, out string needText)
    {
        EnsureMetaProgressInitialized(false);
        var req = GetMagicUnlockRequirement(skillId);
        var ok  = req.IsSatisfied(MetaProgress);
        if (!ok && HasChallengeTicket(MetaProgress))
        {
            needText = "Ticket ready";
            return true;
        }

        needText = ok ? "OK" : req.BuildNeedText(MetaProgress);
        return ok;
    }

    public bool CanUnlockDiceType(DiceType diceType, out string needText)
    {
        EnsureMetaProgressInitialized(false);
        var req = GetDiceUnlockRequirement(diceType);
        var ok  = req.IsSatisfied(MetaProgress);
        if (!ok && HasChallengeTicket(MetaProgress))
        {
            needText = "Ticket ready";
            return true;
        }

        needText = ok ? "OK" : req.BuildNeedText(MetaProgress);
        return ok;
    }

    private static int ResolveCharacterOrderIndex(List<CharacterData> source, string cid)
    {
        if (source == null || source.Count <= 0 || string.IsNullOrWhiteSpace(cid)) return -1;
        var ordered = source
                      .Where(d => d != null && !string.IsNullOrWhiteSpace(d.f_CID) && !d.IsBoss())
                      .OrderBy(d => d.f_CID)
                      .Select(d => d.f_CID)
                      .ToList();
        return ordered.FindIndex(id => string.Equals(id, cid, StringComparison.Ordinal));
    }

    private void SyncCharacterHistory()
    {
        AddHistoryIfMissing(PlayerSaveData, NpcSaveData);
        AddHistoryIfMissing(NpcSaveData,    PlayerSaveData);
    }

    private void RecordTableSelection(int stake, int power, bool isBoss)
    {
        EnsureMetaProgressInitialized(false);
        var stat = GetOrCreateTableStat(stake, power, isBoss);
        stat.Selected++;
        MetaProgress.TotalTableSelected++;
        MetaProgress.LastTableStake   = stake;
        MetaProgress.LastTablePower   = power;
        MetaProgress.LastTableWasBoss = isBoss;
    }

    private void RecordTableSettlement(int stake, int power, bool isBoss, bool playerWin, bool draw)
    {
        EnsureMetaProgressInitialized(false);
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

        var find = MetaProgress.TableStats.FirstOrDefault(s => s        != null      &&
                                                               s.Stake  == safeStake &&
                                                               s.Power  == safePower &&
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
            changed      = true;
        }

        MetaProgress.EnsureValid();

        if (MetaProgress.UnlockedCharacterCids.Count == 0 && DBTool.AllCanUseCharacterData != null)
            foreach (var data in DBTool.AllCanUseCharacterData)
            {   
                if (data == null || string.IsNullOrWhiteSpace(data.f_CID)) continue;
                if (!data.f_Unlocked) continue;
                if (data.IsBoss()) continue;
                if (MetaProgress.UnlockedCharacterCids.Contains(data.f_CID)) continue;
                MetaProgress.UnlockedCharacterCids.Add(data.f_CID);
                changed = true;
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
                                       .Where(d => d != null && !string.IsNullOrWhiteSpace(d.f_ID))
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

        var oldMad   = MetaProgress.DestinyMadTableUnlocked;
        var oldCheat = MetaProgress.DestinyCheaterDuelUnlocked;
        var oldDebt  = MetaProgress.DestinyDebtTableUnlocked;
        var oldFate  = MetaProgress.DestinyFateTableUnlocked;
        UpdateDestinyFlags();
        if (oldMad   != MetaProgress.DestinyMadTableUnlocked    ||
            oldCheat != MetaProgress.DestinyCheaterDuelUnlocked ||
            oldDebt  != MetaProgress.DestinyDebtTableUnlocked   ||
            oldFate  != MetaProgress.DestinyFateTableUnlocked)
            changed = true;

        if (MetaProgress.HiddenFateFormulaScore < 0f)
        {
            MetaProgress.HiddenFateFormulaScore = ComputeHiddenFateFormulaScore(MetaProgress);
            changed                             = true;
        }

        if (changed && markDirtyIfChanged)
            MarkSaveDirty();
    }

    private void UpdateFatePointAfterSettlement(bool playerWin, bool draw)
    {
        EnsureMetaProgressInitialized(false);
        if (MetaProgress == null) return;

        var op = _gameOperation;
        if (op == null || !op.EnableFatePointSystem)
        {
            MetaProgress.LastBattleFatePointGain = 0;
            MetaProgress.LastBattleFateSummary   = "Fate disabled.";
            return;
        }

        var currentScore = ComputeHiddenFateFormulaScore(MetaProgress);
        var baseline     = MetaProgress.HiddenFateFormulaScore;
        if (baseline < 0f)
            baseline = currentScore;

        var hiddenDelta = Mathf.Max(0f, currentScore - baseline);
        var hiddenGain  = Mathf.FloorToInt(hiddenDelta * Mathf.Max(0f, op.FateHiddenDeltaToPointScale));
        var resultBonus = op.FatePointBasePerSettlement;
        resultBonus += playerWin
                           ? Mathf.Max(0, op.FatePointWinBonus)
                           : draw
                               ? Mathf.Max(0, op.FatePointDrawBonus)
                               : Mathf.Max(0, op.FatePointLoseBonus);
        var destinyTag = WorldProgress != null && WorldProgress.CurrentIsDestiny
                             ? NormalizeDestinyTagForMeta(WorldProgress.CurrentDestinyTag)
                             : string.Empty;
        var destinyBonus = ResolveDestinyFatePointBonus(destinyTag, playerWin, draw);
        var cap          = Mathf.Max(0, op.FatePointMaxPerSettlement) + Mathf.Max(0, destinyBonus);
        var gain         = Mathf.Clamp(hiddenGain + resultBonus + Mathf.Max(0, destinyBonus), 0, cap);

        MetaProgress.HiddenFateFormulaScore  = currentScore;
        MetaProgress.LastBattleFatePointGain = gain;
        MetaProgress.LastBattleFateSummary =
            $"Fate +{gain} (hiddenDelta {hiddenDelta:F2}, score {currentScore:F2}{(destinyBonus > 0 ? $", destiny +{destinyBonus}" : string.Empty)})";

        if (gain > 0)
        {
            MetaProgress.FatePointBalance        += gain;
            MetaProgress.FatePointLifetimeEarned += gain;
        }

        MarkSaveDirty();
    }

    private string ApplyChapterTerminalRewards(int chapter, out int fateGain, out int obsessionGain)
    {
        fateGain      = 0;
        obsessionGain = 0;
        EnsureMetaProgressInitialized(false);
        if (MetaProgress == null)
            return string.Empty;

        var safeChapter = Mathf.Max(1, chapter);
        obsessionGain = Mathf.Clamp(1 + (safeChapter - 1) / 2, 1, 3);
        if (obsessionGain > 0)
            MetaProgress.AddObsession(ObsessionType.Persistence, obsessionGain);

        if (_gameOperation != null && _gameOperation.EnableFatePointSystem)
        {
            fateGain = Mathf.Clamp(6 + safeChapter * 2, 6, 18);
            if (fateGain > 0)
            {
                MetaProgress.FatePointBalance        += fateGain;
                MetaProgress.FatePointLifetimeEarned += fateGain;
            }
        }

        var rewardParts = new List<string>(2)
        {
            $"Terminal clear reward: Persistence +{obsessionGain}"
        };
        if (fateGain > 0)
            rewardParts.Add($"Fate +{fateGain}");
        return string.Join(", ", rewardParts);
    }

    private static string NormalizeDestinyTagForMeta(string raw)
    {
        return string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim();
    }

    private static int ResolveDestinyBossPointDelta(string destinyTag, bool playerWin, bool draw)
    {
        if (string.IsNullOrWhiteSpace(destinyTag) || draw)
            return 0;

        if (ContainsAnyDestinyKeywordForMeta(destinyTag, "mad", "chaos", "crazy"))
            return playerWin ? 12 : -12;
        if (ContainsAnyDestinyKeywordForMeta(destinyTag, "cheat", "trick", "rig"))
            return playerWin ? 10 : -8;
        if (ContainsAnyDestinyKeywordForMeta(destinyTag, "debt", "loan", "greed"))
            return playerWin ? 16 : -15;
        if (ContainsAnyDestinyKeywordForMeta(destinyTag, "fate", "destiny", "oracle"))
            return playerWin ? 14 : -10;

        return 0;
    }

    private static int ResolveDestinyFatePointBonus(string destinyTag, bool playerWin, bool draw)
    {
        if (string.IsNullOrWhiteSpace(destinyTag))
            return 0;

        if (ContainsAnyDestinyKeywordForMeta(destinyTag, "mad", "chaos", "crazy"))
            return playerWin ? 1 : 0;
        if (ContainsAnyDestinyKeywordForMeta(destinyTag, "cheat", "trick", "rig"))
            return playerWin ? 2 : 0;
        if (ContainsAnyDestinyKeywordForMeta(destinyTag, "debt", "loan", "greed"))
            return playerWin ? 3 : 1;
        if (ContainsAnyDestinyKeywordForMeta(destinyTag, "fate", "destiny", "oracle"))
            return playerWin ? 2 : draw ? 2 : 1;

        return 0;
    }

    private static bool ContainsAnyDestinyKeywordForMeta(string source, params string[] keywords)
    {
        if (string.IsNullOrWhiteSpace(source) || keywords == null || keywords.Length == 0)
            return false;

        for (var i = 0; i < keywords.Length; i++)
        {
            var key = keywords[i];
            if (string.IsNullOrWhiteSpace(key)) continue;
            if (source.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    private static string AppendSummaryLine(string source, string addition)
    {
        if (string.IsNullOrWhiteSpace(addition))
            return source ?? string.Empty;
        if (string.IsNullOrWhiteSpace(source))
            return addition;
        return $"{source} | {addition}";
    }

    // Hidden formula that folds all core obsession/meta behavior values into one score.
    private float ComputeHiddenFateFormulaScore(SaveSystemClass.MetaProgressSaveData meta)
    {
        if (meta == null) return 0f;
        var op = _gameOperation;
        if (op == null) return 0f;

        float WeightedRoot(int value, float weight)
        {
            if (value <= 0 || weight <= 0f) return 0f;
            return Mathf.Sqrt(value) * weight;
        }

        var score = 0f;
        score += WeightedRoot(meta.GetObsession(ObsessionType.Madness),     op.FateWeightMadness);
        score += WeightedRoot(meta.GetObsession(ObsessionType.Deceit),      op.FateWeightDeceit);
        score += WeightedRoot(meta.GetObsession(ObsessionType.Paranoia),    op.FateWeightParanoia);
        score += WeightedRoot(meta.GetObsession(ObsessionType.Rationality), op.FateWeightRationality);
        score += WeightedRoot(meta.GetObsession(ObsessionType.Unyielding),  op.FateWeightUnyielding);
        score += WeightedRoot(meta.GetObsession(ObsessionType.Persistence), op.FateWeightPersistence);
        score += WeightedRoot(meta.GetObsession(ObsessionType.Broken),      op.FateWeightBroken);
        score += WeightedRoot(meta.GetObsession(ObsessionType.Luck),        op.FateWeightLuck);
        score += WeightedRoot(meta.GetObsession(ObsessionType.Arrogance),   op.FateWeightArrogance);

        score += WeightedRoot(meta.TotalObsession,         op.FateWeightTotalObsession);
        score += WeightedRoot(meta.Trophies?.Count ?? 0,   op.FateWeightTrophyCount);
        score += WeightedRoot(meta.TotalAllInActions,      op.FateWeightAllInCount);
        score += WeightedRoot(meta.TotalBluffSuccess,      op.FateWeightBluffSuccessCount);
        score += WeightedRoot(meta.TotalComebackWins,      op.FateWeightComebackCount);
        score += WeightedRoot(meta.TotalBankruptTriggered, op.FateWeightBankruptcyCount);

        return Mathf.Max(0f, score);
    }

    private bool EnsureMinimumCharacterUnlocks()
    {
        var changed = false;
        if (DBTool.AllCharacterData == null || DBTool.AllCharacterData.Count == 0)
            return false;

        bool HasUnlocked(Predicate<CharacterData> filter)
        {
            return DBTool.AllCharacterData.Any(d =>
                                                   d != null                           &&
                                                   filter(d)                           &&
                                                   !string.IsNullOrWhiteSpace(d.f_CID) &&
                                                   MetaProgress.UnlockedCharacterCids.Contains(d.f_CID));
        }

        if (!HasUnlocked(d => d.IsPlayer()))
        {
            var firstPlayer = DBTool.AllCharacterData.FirstOrDefault(d => d != null    &&
                                                                          d.IsPlayer() &&
                                                                          !string.IsNullOrWhiteSpace(d.f_CID));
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
                                                                       !string.IsNullOrWhiteSpace(d.f_CID));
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

        var changed  = false;
        var unlocked = new HashSet<string>(MetaProgress.UnlockedCharacterCids ?? new List<string>());
        foreach (var data in DBTool.AllCharacterData)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.f_CID)) continue;
            if (data.IsBoss()) continue;
            var shouldUnlock = unlocked.Contains(data.f_CID);
            if (data.f_Unlocked == shouldUnlock) continue;
            data.f_Unlocked = shouldUnlock;
            changed         = true;
        }

        return changed;
    }

    private bool TryAutoUnlockPlayerCharacter()
    {
        if (DBTool.AllPlayerData == null || DBTool.AllPlayerData.Count == 0) return false;

        var next = DBTool.AllPlayerData.Where(d => d != null                           &&
                                                   !string.IsNullOrWhiteSpace(d.f_CID) &&
                                                   !MetaProgress.UnlockedCharacterCids.Contains(d.f_CID))
                         .OrderBy(d => d.f_CID)
                         .FirstOrDefault();
        if (next == null) return false;

        if (!TryUnlockCharacter(next.f_CID, true)) return false;
        Debug.Log($"[Meta] Auto unlock player: {next.f_CharacterName} (persona requirement satisfied)");
        return true;
    }

    private bool TryAutoUnlockNpcCharacter()
    {
        if (DBTool.AllNpcData == null || DBTool.AllNpcData.Count == 0) return false;

        var next = DBTool.AllNpcData.Where(d => d != null                           &&
                                                !string.IsNullOrWhiteSpace(d.f_CID) &&
                                                !MetaProgress.UnlockedCharacterCids.Contains(d.f_CID))
                         .OrderBy(d => d.f_CID)
                         .FirstOrDefault();
        if (next == null) return false;

        if (!TryUnlockCharacter(next.f_CID, true)) return false;
        Debug.Log($"[Meta] Auto unlock npc: {next.f_CharacterName} (persona requirement satisfied)");
        return true;
    }

    private bool TryAutoUnlockMagic()
    {
        if (DBTool.AllMagicSkillSkillData == null || DBTool.AllMagicSkillSkillData.Count == 0) return false;

        var next = DBTool.AllMagicSkillSkillData.Where(d => d != null                          &&
                                                            !string.IsNullOrWhiteSpace(d.f_ID) &&
                                                            !MetaProgress.UnlockedMagicSkillIds.Contains(d.f_ID))
                         .OrderBy(d => d.f_ID)
                         .FirstOrDefault();
        if (next == null) return false;

        if (!TryUnlockMagicSkill(next.f_ID, true)) return false;
        Debug.Log($"[Meta] Auto unlock magic: {next.f_SkillName} (persona requirement satisfied)");
        return true;
    }

    private bool TryAutoUnlockDice()
    {
        var order = new[] { DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };

        foreach (var dice in order)
        {
            if (MetaProgress.UnlockedDiceTypes.Contains(dice.ToString())) continue;
            if (!TryUnlockDiceType(dice, true)) return false;
            Debug.Log($"[Meta] Auto unlock dice: {dice} (persona requirement satisfied)");
            return true;
        }

        return false;
    }

    private static void AddHistoryIfMissing(SaveSystemClass.CharacterSaveData source,
                                            SaveSystemClass.CharacterSaveData target)
    {
        if (source == null || target == null || string.IsNullOrWhiteSpace(target.CharacterName)) return;
        if (source.History.Contains(target.CharacterName)) return;
        source.AddHistory(target.CharacterName);
    }

    private string GrantBattleTrophyIfNeeded(bool playerWin, int chapterBefore)
    {
        if (!playerWin) return string.Empty;
        if (WorldProgress == null || MetaProgress == null) return string.Empty;
        if (!WorldProgress.CurrentIsBoss) return string.Empty;

        var bossCid  = WorldProgress.CurrentNpcCID  ?? string.Empty;
        var bossName = WorldProgress.CurrentNpcName ?? bossCid;
        if (string.IsNullOrWhiteSpace(bossCid))
            return string.Empty;

        MetaProgress.Trophies ??= new List<SaveSystemClass.MetaProgressSaveData.BattleTrophy>();
        var chapter  = Mathf.Max(1, chapterBefore);
        var trophyId = $"boss_{chapter}_{bossCid}";
        if (MetaProgress.Trophies.Any(t => t != null && string.Equals(t.TrophyId, trophyId, StringComparison.Ordinal)))
            return string.Empty;

        MetaProgress.Trophies.Add(new SaveSystemClass.MetaProgressSaveData.BattleTrophy
        {
            TrophyId   = trophyId,
            TrophyName = string.IsNullOrWhiteSpace(bossName) ? $"Chapter {chapter} Trophy" : $"{bossName} Trophy",
            BossCid    = bossCid,
            Chapter    = chapter,
            ObtainedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
        });
        MarkSaveDirty();
        return $"Trophy +1: {bossName}";
    }

    private void UpdateDestinyFlags()
    {
        if (MetaProgress == null) return;
        if (!MetaProgress.DestinyMadTableUnlocked && MetaProgress.TotalAllInActions >= 6)
            MetaProgress.DestinyMadTableUnlocked = true;
        if (!MetaProgress.DestinyCheaterDuelUnlocked && MetaProgress.TotalBluffAttempts >= 8)
            MetaProgress.DestinyCheaterDuelUnlocked = true;
        if (!MetaProgress.DestinyDebtTableUnlocked && MetaProgress.TotalBankruptTriggered >= 3)
            MetaProgress.DestinyDebtTableUnlocked = true;
        if (!MetaProgress.DestinyFateTableUnlocked && MetaProgress.TotalComebackWins >= 3)
            MetaProgress.DestinyFateTableUnlocked = true;
    }

    private void EnsureRoundBehaviorInitialized()
    {
        if (_roundBehavior.Initialized) return;
        _roundBehavior.Reset(PlayerAtt?.Chips ?? 0, NpcAtt?.Chips ?? 0);
    }

    private void ResetRoundBehaviorFromRuntime()
    {
        _roundBehavior.Reset(PlayerAtt?.Chips ?? 0, NpcAtt?.Chips ?? 0);
    }

    private void OnTurnStartForBehavior(TurnPhaseExternal phase)
    {
        if (phase        != TurnPhaseExternal.Betting) return;
        if (CurrentState != GameState.PreFlopBetting) return;
        ResetRoundBehaviorFromRuntime();
    }

    private void OnBettingCheckForBehavior(Character actor)
    {
        RecordPlayerBettingAction(actor, ActionType.Check);
    }

    private void OnBettingCallForBehavior(Character actor)
    {
        RecordPlayerBettingAction(actor, ActionType.Call);
    }

    private void OnBettingRaiseForBehavior(Character actor)
    {
        RecordPlayerBettingAction(actor, ActionType.Raise);
    }

    private void OnBettingFoldForBehavior(Character actor)
    {
        RecordPlayerBettingAction(actor, ActionType.Fold);
    }

    private void OnBettingAllInForBehavior(Character actor)
    {
        RecordPlayerBettingAction(actor, ActionType.AllIn);
    }

    private void RecordPlayerBettingAction(Character actor, ActionType actionType)
    {
        if (actor == null || !actor.IsPlayer) return;
        EnsureMetaProgressInitialized(false);
        EnsureRoundBehaviorInitialized();

        switch (actionType)
        {
            case ActionType.AllIn:
                _roundBehavior.PlayerAllInActions++;
                _roundBehavior.PlayerAttemptedBluff = true;
                MetaProgress.TotalAllInActions++;
                MetaProgress.TotalBluffAttempts++;
                break;
            case ActionType.Raise:
                _roundBehavior.PlayerRaiseActions++;
                _roundBehavior.PlayerAttemptedBluff = true;
                MetaProgress.TotalBluffAttempts++;
                break;
            case ActionType.Fold:
                _roundBehavior.PlayerFolded = true;
                break;
        }
    }

    private void OnGameFlowEndRoundForBehavior()
    {
        EnsureMetaProgressInitialized(false);
        if (MetaProgress == null) return;

        EnsureRoundBehaviorInitialized();

        var gainMap         = new Dictionary<ObsessionType, int>();
        var gainReasons     = new List<string>();
        var winner          = CurGameSaveData?.LastRoundWinner ?? HeadsUpSettlementWinner.Draw;
        var playerWinRound  = winner == HeadsUpSettlementWinner.Player;
        var playerLoseRound = winner == HeadsUpSettlementWinner.Npc;
        var drawRound       = winner == HeadsUpSettlementWinner.Draw;
        MetaProgress.LastBattleChallengeSummary = string.Empty;

        if (_roundBehavior.PlayerAllInActions > 0)
        {
            var add = _roundBehavior.PlayerAllInActions * 3;
            AddGain(gainMap, ObsessionType.Madness, add,
                    $"All-in x{_roundBehavior.PlayerAllInActions} (+{add} Madness)",
                    gainReasons);
        }

        if (_roundBehavior.PlayerAttemptedBluff)
        {
            if (playerWinRound)
            {
                AddGain(gainMap, ObsessionType.Deceit, 2, "Bluff success (+2 Deceit)", gainReasons);
                MetaProgress.TotalBluffSuccess++;
            }
            else if (playerLoseRound)
            {
                AddGain(gainMap, ObsessionType.Paranoia, 2, "Bluff failed (+2 Paranoia)", gainReasons);
                MetaProgress.TotalBluffFailure++;
            }
        }

        if (_roundBehavior.PlayerFolded)
        {
            _playerFoldStreak++;
            if (_playerFoldStreak >= 2)
            {
                AddGain(gainMap, ObsessionType.Rationality, 1, "Consecutive folds (+1 Rationality)", gainReasons);
                MetaProgress.TotalConsecutiveFoldTriggers++;
            }
        }
        else
        {
            _playerFoldStreak = 0;
        }

        if (playerWinRound)
        {
            _playerWinStreak++;
            _playerLoseStreak = 0;
            if (_playerWinStreak >= 2)
                AddGain(gainMap, ObsessionType.Arrogance, 2, "Win streak (+2 Arrogance)", gainReasons);
        }
        else if (playerLoseRound)
        {
            _playerLoseStreak++;
            _playerWinStreak = 0;
            if (_playerLoseStreak >= 2)
                AddGain(gainMap, ObsessionType.Persistence, 2, "Lose streak (+2 Persistence)", gainReasons);
        }
        else
        {
            _playerWinStreak  = 0;
            _playerLoseStreak = 0;
        }

        if (playerWinRound && _roundBehavior.StartPlayerChips < _roundBehavior.StartNpcChips)
        {
            AddGain(gainMap, ObsessionType.Unyielding, 4, "Comeback (+4 Unyielding)", gainReasons);
            MetaProgress.TotalComebackWins++;
        }

        var playerTier = ResolveHandTier(CurGameSaveData?.LastRoundPlayerScore ?? 0);
        if (playerWinRound && playerTier <= 1)
        {
            AddGain(gainMap, ObsessionType.Luck, 3, "Weak hand win (+3 Luck)", gainReasons);
            MetaProgress.TotalWeakHandWins++;
        }

        if (playerLoseRound && playerTier >= 4)
        {
            AddGain(gainMap, ObsessionType.Broken, 3, "Strong hand loss (+3 Broken)", gainReasons);
            MetaProgress.TotalBigHandLosses++;
        }

        var ticketReason = string.Empty;
        if (playerWinRound && _roundBehavior.StartPlayerChips < _roundBehavior.StartNpcChips)
            ticketReason = "Challenge ticket +1: Comeback win";
        else if (playerWinRound && _roundBehavior.PlayerAllInActions > 0)
            ticketReason = "Challenge ticket +1: All-in win";
        else if (playerWinRound && playerTier <= 1)
            ticketReason = "Challenge ticket +1: Weak hand win";

        if (!string.IsNullOrWhiteSpace(ticketReason))
        {
            MetaProgress.ChallengeUnlockTickets = Mathf.Max(0, MetaProgress.ChallengeUnlockTickets + 1);
            MetaProgress.LastBattleChallengeSummary =
                AppendSummaryLine(MetaProgress.LastBattleChallengeSummary, ticketReason);
        }

        MetaProgress.LastBattleObsessionGain    = 0;
        MetaProgress.LastBattleObsessionSummary = "Obsession changes: -";
        if (gainMap.Count > 0)
        {
            foreach (var pair in gainMap)
            {
                MetaProgress.AddObsession(pair.Key, pair.Value);
                MetaProgress.LastBattleObsessionGain += Mathf.Max(0, pair.Value);
            }

            MetaProgress.LastBattleObsessionSummary = string.Join(" | ", gainReasons);
        }
        else if (!drawRound)
        {
            MetaProgress.LastBattleObsessionSummary = "Obsession changes: no trigger this round";
        }

        UpdateDestinyFlags();
        ResetRoundBehaviorFromRuntime();
        MarkSaveDirty();
    }

    private static void AddGain(Dictionary<ObsessionType, int> map, ObsessionType type, int amount, string reason,
                                List<string>                   reasons)
    {
        if (map == null || amount <= 0) return;
        if (!map.ContainsKey(type))
            map[type] = 0;
        map[type] += amount;
        if (reasons != null && !string.IsNullOrWhiteSpace(reason))
            reasons.Add(reason);
    }

    private static int ResolveHandTier(int score)
    {
        if (score <= 0) return 0;

        int SafePoint(CardPoints cardPoint)
        {
            var data = DBTool.GetCardPointData(cardPoint);
            return data?.f_Point ?? 0;
        }

        var rankBases = new[]
        {
            SafePoint(CardPoints.RoyalFlush),
            SafePoint(CardPoints.StraightFlush),
            SafePoint(CardPoints.FourOfAKind),
            SafePoint(CardPoints.FullHouse),
            SafePoint(CardPoints.Flush),
            SafePoint(CardPoints.Straight),
            SafePoint(CardPoints.ThreeOfAKind),
            SafePoint(CardPoints.TwoPair),
            SafePoint(CardPoints.Pair),
            SafePoint(CardPoints.HighCard)
        };

        for (var i = 0; i < rankBases.Length; i++)
        {
            if (score < rankBases[i]) continue;
            return rankBases.Length - 1 - i;
        }

        return 0;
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

        CurGameSaveData.PublicDicePool.Add(BuildDiceSaveData(dice));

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
        diceList.Add(BuildDiceSaveData(dice));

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

    private static SaveSystemClass.DiceInHand FindDiceSaveData(List<SaveSystemClass.DiceInHand> saveList,
                                                               DiceAttribute                    runtimeDice)
    {
        if (saveList == null || saveList.Count == 0 || runtimeDice == null)
            return null;

        var runtimeUid = runtimeDice.DiceUid;
        if (!string.IsNullOrWhiteSpace(runtimeUid))
        {
            var byUid = saveList.FirstOrDefault(d => d != null                             &&
                                                     !string.IsNullOrWhiteSpace(d.DiceUid) &&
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
            Destroy(Npc.gameObject);
            Npc = null;
        }

        if (CurrentTurnActor != null && CurrentTurnActor == currentNpcAtt)
            CurrentTurnActor = null;
    }

    public void DestroyAllCharacterRuntimeObjects()
    {
        if (Player != null)
        {
            Destroy(Player.gameObject);
            Player = null;
        }

        DestroyNpcRuntimeObject();
        CurrentTurnActor = null;
        CurrentTurnPhase = TurnPhaseExternal.None;
        IsResumingGame   = false;
    }

    private void EventListener()
    {
        EventCenter.DS_CurGameSaveDataReset.RemoveListener(OnCurGameSaveDataReset);
        EventCenter.DS_CurGameSaveDataReset.AddListener(OnCurGameSaveDataReset);
        EventCenter.DS_BackToWorld.RemoveListener(DestroyNpcRuntimeObject);
        EventCenter.DS_BackToWorld.AddListener(DestroyNpcRuntimeObject);
        EventCenter.DS_BackToWorld.RemoveListener(ResetRoundBehaviorFromRuntime);
        EventCenter.DS_BackToWorld.AddListener(ResetRoundBehaviorFromRuntime);

        EventCenter.TurnStart.RemoveListener(OnTurnStartForBehavior);
        EventCenter.TurnStart.AddListener(OnTurnStartForBehavior);
        EventCenter.BettingSystemCheck.RemoveListener(OnBettingCheckForBehavior);
        EventCenter.BettingSystemCheck.AddListener(OnBettingCheckForBehavior);
        EventCenter.BettingSystemCall.RemoveListener(OnBettingCallForBehavior);
        EventCenter.BettingSystemCall.AddListener(OnBettingCallForBehavior);
        EventCenter.BettingSystemRaise.RemoveListener(OnBettingRaiseForBehavior);
        EventCenter.BettingSystemRaise.AddListener(OnBettingRaiseForBehavior);
        EventCenter.BettingSystemFold.RemoveListener(OnBettingFoldForBehavior);
        EventCenter.BettingSystemFold.AddListener(OnBettingFoldForBehavior);
        EventCenter.BettingSystemAllIn.RemoveListener(OnBettingAllInForBehavior);
        EventCenter.BettingSystemAllIn.AddListener(OnBettingAllInForBehavior);
        EventCenter.GameFlowEndRound.RemoveListener(OnGameFlowEndRoundForBehavior);
        EventCenter.GameFlowEndRound.AddListener(OnGameFlowEndRoundForBehavior);
    }

    private void OnCurGameSaveDataReset()
    {
        CurGameSaveData.Init();
        ResetRoundBehaviorFromRuntime();
        MarkSaveDirty();
    }

    private sealed class RoundBehaviorTracker
    {
        public bool Initialized;
        public int  PlayerAllInActions;
        public bool PlayerAttemptedBluff;
        public bool PlayerFolded;
        public int  PlayerRaiseActions;
        public int  StartNpcChips;
        public int  StartPlayerChips;

        public void Reset(int playerChips, int npcChips)
        {
            Initialized          = true;
            StartPlayerChips     = Mathf.Max(0, playerChips);
            StartNpcChips        = Mathf.Max(0, npcChips);
            PlayerAllInActions   = 0;
            PlayerRaiseActions   = 0;
            PlayerAttemptedBluff = false;
            PlayerFolded         = false;
        }
    }

    public sealed class MetaUnlockRequirement
    {
        public int AllInCount;
        public int Arrogance;
        public int BankruptcyCount;
        public int BluffSuccessCount;
        public int Broken;
        public int ComebackCount;
        public int Deceit;
        public int FateCost;
        public int Luck;
        public int Madness;
        public int Paranoia;
        public int Persistence;
        public int Rationality;
        public int TotalObsession;
        public int TrophyCount;
        public int Unyielding;

        public bool IsSatisfied(SaveSystemClass.MetaProgressSaveData meta)
        {
            if (meta                                         == null) return false;
            if (meta.GetObsession(ObsessionType.Madness)     < Madness) return false;
            if (meta.GetObsession(ObsessionType.Deceit)      < Deceit) return false;
            if (meta.GetObsession(ObsessionType.Paranoia)    < Paranoia) return false;
            if (meta.GetObsession(ObsessionType.Rationality) < Rationality) return false;
            if (meta.GetObsession(ObsessionType.Unyielding)  < Unyielding) return false;
            if (meta.GetObsession(ObsessionType.Persistence) < Persistence) return false;
            if (meta.GetObsession(ObsessionType.Broken)      < Broken) return false;
            if (meta.GetObsession(ObsessionType.Luck)        < Luck) return false;
            if (meta.GetObsession(ObsessionType.Arrogance)   < Arrogance) return false;
            if (meta.TotalObsession                          < TotalObsession) return false;
            if (meta.FatePointBalance                        < FateCost) return false;
            if ((meta.Trophies?.Count ?? 0)                  < TrophyCount) return false;
            if (meta.TotalAllInActions                       < AllInCount) return false;
            if (meta.TotalBluffSuccess                       < BluffSuccessCount) return false;
            if (meta.TotalComebackWins                       < ComebackCount) return false;
            if (meta.TotalBankruptTriggered                  < BankruptcyCount) return false;
            return true;
        }

        public string BuildNeedText(SaveSystemClass.MetaProgressSaveData meta)
        {
            if (meta == null) return "Need progress";
            var needs = new List<string>();
            if (!IsHiddenPersonaGateSatisfied(meta))
                needs.Add("Persona");
            AppendNeed(needs, "Trophy:",       meta.Trophies?.Count ?? 0,   TrophyCount);
            AppendNeed(needs, "Fate:",         meta.FatePointBalance,       FateCost);
            AppendNeed(needs, "AllIn:",        meta.TotalAllInActions,      AllInCount);
            AppendNeed(needs, "BluffSuccess:", meta.TotalBluffSuccess,      BluffSuccessCount);
            AppendNeed(needs, "Comeback:",     meta.TotalComebackWins,      ComebackCount);
            AppendNeed(needs, "Bankruptcy:",   meta.TotalBankruptTriggered, BankruptcyCount);
            return needs.Count <= 0 ? "OK" : $"Need {string.Join(" ", needs)}";
        }

        private bool IsHiddenPersonaGateSatisfied(SaveSystemClass.MetaProgressSaveData meta)
        {
            if (meta                                         == null) return false;
            if (meta.GetObsession(ObsessionType.Madness)     < Madness) return false;
            if (meta.GetObsession(ObsessionType.Deceit)      < Deceit) return false;
            if (meta.GetObsession(ObsessionType.Paranoia)    < Paranoia) return false;
            if (meta.GetObsession(ObsessionType.Rationality) < Rationality) return false;
            if (meta.GetObsession(ObsessionType.Unyielding)  < Unyielding) return false;
            if (meta.GetObsession(ObsessionType.Persistence) < Persistence) return false;
            if (meta.GetObsession(ObsessionType.Broken)      < Broken) return false;
            if (meta.GetObsession(ObsessionType.Luck)        < Luck) return false;
            if (meta.GetObsession(ObsessionType.Arrogance)   < Arrogance) return false;
            if (meta.TotalObsession                          < TotalObsession) return false;
            return true;
        }

        private static void AppendNeed(List<string> needs, string label, int current, int required)
        {
            if (required <= 0) return;
            if (current  >= required) return;
            needs.Add($"{label}{required - current}");
        }
    }
}
