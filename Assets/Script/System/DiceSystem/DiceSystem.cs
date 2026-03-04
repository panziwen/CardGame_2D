using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class DiceSystem : BaseSystem
{
    // Dice type weights by rarity.
    private static readonly Dictionary<DiceType, float> CommonDiceWeight = new()
    {
        { DiceType.D4, 0.7f }, { DiceType.D6, 0.3f }
    };

    private static readonly Dictionary<DiceType, float> AdvancedDiceWeight = new()
    {
        { DiceType.D8, 0.6f }, { DiceType.D10, 0.4f }
    };

    private static readonly Dictionary<DiceType, float> RareDiceWeight = new()
    {
        { DiceType.D12, 0.65f }, { DiceType.D20, 0.35f }
    };

    private readonly List<DiceAttribute> PublicDiceCells = new();
    private readonly List<DiceAttribute> UsedDiceCells   = new();
    private          GameOperation       _gameOperation;
    private          CharacterAttribute  _pendingDiceActor;
    private          int                 _totalDiceCreated;
    private          CharacterAttribute  PlayerAtt => DataStream.I.PlayerAtt;
    private          CharacterAttribute  NpcAtt    => DataStream.I.NpcAtt;

    public void Init(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
        EventListener();
    }

    protected sealed override void EventListener()
    {
        GlobalEventCenter.StartGameDiceSystemInit.RemoveListener(NewGameInit);
        GlobalEventCenter.StartGameDiceSystemInit.AddListener(NewGameInit);
        GlobalEventCenter.GetDiceToCharacter.RemoveListener(GetDiceToCharacter);
        GlobalEventCenter.GetDiceToCharacter.AddListener(GetDiceToCharacter);
        GlobalEventCenter.DrawDice.RemoveListener(DrawDice);
        GlobalEventCenter.DrawDice.AddListener(DrawDice);
        GlobalEventCenter.DiceTurn.RemoveListener(CharacterUseDice);
        GlobalEventCenter.DiceTurn.AddListener(CharacterUseDice);
        GlobalEventCenter.DiceSkillEffect.RemoveListener(DiceSkillEffect);
        GlobalEventCenter.DiceSkillEffect.AddListener(DiceSkillEffect);
        GlobalEventCenter.TableGetUsedDice.RemoveListener(AddUsedDice);
        GlobalEventCenter.TableGetUsedDice.AddListener(AddUsedDice);
        GlobalEventCenter.RestoreGameFromSave.RemoveListener(RestoreFromSave);
        GlobalEventCenter.RestoreGameFromSave.AddListener(RestoreFromSave);
        GlobalEventCenter.DS_CurGameSaveDataReset.RemoveListener(SyncPublicDicePool);
        GlobalEventCenter.DS_CurGameSaveDataReset.AddListener(SyncPublicDicePool);
    }

    #region DiceInit

    private void NewGameInit()
    {
        _pendingDiceActor = null;
        CalculateDiceDistribution(DataStream.I.CharacterCount, out var common, out var advanced, out var rare);
        var commonDice   = GenerateDice(common,   DiceRarity.Common);
        var advancedDice = GenerateDice(advanced, DiceRarity.Advanced);
        var rareDice     = GenerateDice(rare,     DiceRarity.Rare);
        CreateAllDicePackage(commonDice, advancedDice, rareDice);
        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void CalculateDiceDistribution(
        int     playerCount,
        out int commonDice,
        out int advancedDice,
        out int rareDice,
        float   r_common   = 0.6f,
        float   r_advanced = 0.3f)
    {
        var total = CalculateTotalDice(playerCount);

        // Avoid floating point accumulation errors.
        commonDice   = (int)Math.Floor(total * r_common);
        advancedDice = (int)Math.Floor(total * r_advanced);
        rareDice     = total - commonDice - advancedDice;
    }

    private int CalculateTotalDice(int playerCount, int minTotal = 10)
    {
        if (playerCount <= 0) return minTotal;
        var a     = 1.5;
        var b     = 2.0;
        var total = (int)(a * playerCount + b * Math.Sqrt(playerCount));
        return Math.Max(total, minTotal);
    }

    private List<DiceAttribute> GenerateDice(int count, DiceRarity rarity)
    {
        var result = new List<DiceAttribute>(count);
        for (var i = 0; i < count; i++)
        {
            var type = GetRandomDiceTypeForRarity(rarity);
            var d = new DiceAttribute
            {
                DiceType = type,
                Sides    = SidesForDiceType(type)
            };
            result.Add(d);
        }

        return result;
    }

    private DiceType GetRandomDiceTypeForRarity(DiceRarity rarity)
    {
        return rarity switch
        {
            DiceRarity.Common   => GetRandomDiceTypeByWeight(GetUnlockedWeight(CommonDiceWeight)),
            DiceRarity.Advanced => GetRandomDiceTypeByWeight(GetUnlockedWeight(AdvancedDiceWeight)),
            DiceRarity.Rare     => GetRandomDiceTypeByWeight(GetUnlockedWeight(RareDiceWeight)),
            _                   => GetRandomDiceTypeByWeight(GetUnlockedWeight(CommonDiceWeight))
        };
    }

    private int SidesForDiceType(DiceType dice)
    {
        return dice switch
        {
            DiceType.D4   => 4,
            DiceType.D6   => 6,
            DiceType.D8   => 8,
            DiceType.D10  => 10,
            DiceType.D12  => 12,
            DiceType.D20  => 20,
            DiceType.D100 => 100,
            _             => 4
        };
    }

    private DiceType GetRandomDiceTypeByWeight(Dictionary<DiceType, float> diceWeight)
    {
        if (diceWeight == null || diceWeight.Count == 0)
            throw new ArgumentException("Dice weight map must not be null or empty.");

        var totalWeight = 0f;
        foreach (var o in diceWeight)
            totalWeight += Mathf.Max(0f, o.Value);
        if (totalWeight <= 0f)
            return diceWeight.First().Key;

        var rand       = Random.value * totalWeight;
        var cumulative = 0f;
        foreach (var o in diceWeight)
        {
            cumulative += Mathf.Max(0f, o.Value);
            if (rand < cumulative)
                return o.Key;
        }

        // 闃叉鍥犳诞鐐规暟绮惧害闂閬楁紡
        return diceWeight.Last().Key;
    }

    private static Dictionary<DiceType, float> GetUnlockedWeight(Dictionary<DiceType, float> source)
    {
        if (source == null || source.Count == 0)
            return source;

        var result = new Dictionary<DiceType, float>();
        foreach (var pair in source)
            if (DataStream.I == null || DataStream.I.IsDiceUnlocked(pair.Key))
                result[pair.Key] = pair.Value;

        if (result.Count > 0)
        {
            ApplyLoadoutDicePreference(result);
            return result;
        }

        // Fallback: if this rarity has no unlocked dice, use any unlocked progression dice.
        var fallback = new Dictionary<DiceType, float>();
        AddUnlockedWeight(fallback, CommonDiceWeight);
        AddUnlockedWeight(fallback, AdvancedDiceWeight);
        AddUnlockedWeight(fallback, RareDiceWeight);
        ApplyLoadoutDicePreference(fallback);
        return fallback.Count > 0 ? fallback : source;
    }

    private static void AddUnlockedWeight(Dictionary<DiceType, float> target, Dictionary<DiceType, float> source)
    {
        if (target == null || source == null) return;
        foreach (var pair in source)
        {
            if (DataStream.I != null && !DataStream.I.IsDiceUnlocked(pair.Key))
                continue;

            if (target.TryGetValue(pair.Key, out var current))
                target[pair.Key] = current + pair.Value;
            else
                target[pair.Key] = pair.Value;
        }
    }

    private static void ApplyLoadoutDicePreference(Dictionary<DiceType, float> weights)
    {
        if (weights == null || weights.Count == 0) return;

        var preferredKey = DataStream.I?.GameSetting?.LoadoutPreferredDiceType;
        if (string.IsNullOrWhiteSpace(preferredKey)) return;
        if (!Enum.TryParse(preferredKey, true, out DiceType preferredType)) return;
        if (!weights.TryGetValue(preferredType, out var currentWeight)) return;

        weights[preferredType] = Mathf.Max(0.01f, currentWeight) * 2.4f;
    }

    private void CreateAllDicePackage(List<DiceAttribute> commonDice, List<DiceAttribute> advancedDice,
                                      List<DiceAttribute> rareDice)
    {
        PublicDiceCells.Clear();
        UsedDiceCells.Clear();

        var allDiceCells = new List<DiceAttribute>(commonDice);
        allDiceCells.AddRange(advancedDice);
        allDiceCells.AddRange(rareDice);

        PublicDiceCells.AddRange(allDiceCells);
        _totalDiceCreated = allDiceCells.Count;

        SyncPublicDicePool();
        GlobalEventCenter.TableSetAllDice.Invoke(PublicDiceCells);
        VerifyDiceConservation("CreateAllDicePackage");
    }

    #endregion

    #region CharacterUseDice

    private void GetDiceToCharacter()
    {
        if (!TryGetRuntimeParticipants("GetDiceToCharacter", out var playerAtt, out var npcAtt, out var player,
                                       out var npc))
            return;

        _pendingDiceActor = null;
        ReturnCharacterDiceToPublic(playerAtt);
        ReturnCharacterDiceToPublic(npcAtt);

        GetDiceToCharacter(playerAtt, out var playerDice, out var npcDice);

        // Assign to player.
        foreach (var dice in playerDice)
        {
            if (dice == null) continue;
            dice.InitDice(player);
        }

        playerAtt.Event.CharacterSetCurrentDice.Invoke(playerDice);

        // 鍒嗛厤缁橬PC
        foreach (var dice in npcDice)
        {
            if (dice == null) continue;
            dice.InitDice(npc);
        }

        npcAtt.Event.CharacterSetCurrentDice.Invoke(npcDice);

        // 鍚屾鍏叡姹犵姸鎬佸埌TableSystem
        GlobalEventCenter.TableSetAllDice.Invoke(PublicDiceCells);
        VerifyDiceConservation("GetDiceToCharacter");

        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void GetDiceToCharacter(CharacterAttribute      player, out List<DiceAttribute> playerDice,
                                    out List<DiceAttribute> npcDice)
    {
        if (player == null || PlayerAtt == null || NpcAtt == null || _gameOperation == null)
        {
            playerDice = new List<DiceAttribute>();
            npcDice    = new List<DiceAttribute>();
            return;
        }

        var playerCount = player.SelfSaveData.IsDealer
                              ? _gameOperation.DiceInitCount
                              : _gameOperation.DiceInitCount - 1;
        var npcCount = player.SelfSaveData.IsDealer ? _gameOperation.DiceInitCount - 1 : _gameOperation.DiceInitCount;

        // Draw player dice.
        var selfDice = new List<DiceAttribute>();
        for (var i = 0; i < playerCount; i++)
        {
            var dice = GetRandomDice();
            selfDice.AddRange(dice);
            RemovePublicDice(dice);
        }

        // Draw NPC dice.
        var enemyDice = new List<DiceAttribute>();
        for (var i = 0; i < npcCount; i++)
        {
            var dice = GetRandomDice();
            enemyDice.AddRange(dice);
            RemovePublicDice(dice);
        }

        playerDice = selfDice;
        npcDice    = enemyDice;
    }

    private List<DiceAttribute> GetRandomDice(int count = 1)
    {
        var result = new List<DiceAttribute>();
        if (_gameOperation == null)
        {
            Debug.LogError("[DiceSystem] GetRandomDice failed: gameOperation is null.");
            return result;
        }

        if (PublicDiceCells.Count <= _gameOperation.PublicPoolDiceMinCount && UsedDiceCells.Any())
        {
            foreach (var usedDice in UsedDiceCells)
            {
                if (usedDice == null || PublicDiceCells.Contains(usedDice)) continue;
                PublicDiceCells.Add(usedDice);
            }

            UsedDiceCells.Clear();
            SyncPublicDicePool();
            GlobalEventCenter.TableSetAllDice.Invoke(PublicDiceCells);
            VerifyDiceConservation("RecycleUsedToPublic");
        }

        for (var i = 0; i < count; i++)
        {
            if (PublicDiceCells.Count == 0)
            {
                Debug.LogError("No public dice available to draw.");
                break;
            }

            var idx  = Random.Range(0, PublicDiceCells.Count);
            var dice = PublicDiceCells[idx];
            result.Add(dice);
        }

        return result;
    }

    private void RemovePublicDice(List<DiceAttribute> dices)
    {
        foreach (var dice in dices) RemovePublicDice(dice);
    }

    #endregion

    #region DiceSkill

    private void DiceSkillEffect(DiceSkill skill)
    {
        var actor                  = skill?.SkillOwner?.Attribute ?? _pendingDiceActor;
        var producedTag            = LinkageTagType.None;
        var gainedMomentumFromFace = 0;
        if (actor != null && IsNegativeDiceSkill(skill))
        {
            if (actor.TryGainMomentum(1, "NegativeDiceFace"))
                gainedMomentumFromFace = 1;
            if (actor.TryAddLinkageTag(LinkageTagType.Chaos))
                producedTag = LinkageTagType.Chaos;
        }
        else if (actor != null && IsPositiveDiceSkill(skill))
        {
            if (actor.TryAddLinkageTag(LinkageTagType.Insight))
                producedTag = LinkageTagType.Insight;
        }

        if (skill != null)
        {
            var sourceCharacter = skill.SkillOwner;
            SkillFlow.EmitSkillTiming(TriggerTiming.BeforeDiceSkill, SkillSourceType.Dice, sourceCharacter,
                                      sourceCharacter?.Enemy, diceSkill: skill);
            GlobalEventCenter.BeforeDiceSkillEff.Invoke();

            var onContext = SkillFlow.EmitSkillTiming(TriggerTiming.OnDiceSkill, SkillSourceType.Dice, sourceCharacter,
                                                      sourceCharacter?.Enemy, diceSkill: skill);
            if (onContext != null)
            {
                onContext.ProducedLinkageTag = producedTag;
                onContext.LinkageTriggered   = producedTag != LinkageTagType.None || gainedMomentumFromFace > 0;
                if (producedTag != LinkageTagType.None)
                    onContext.LinkageNote = $"Dice produces {producedTag}";
                if (gainedMomentumFromFace > 0)
                    onContext.MomentumDelta += gainedMomentumFromFace;
            }

            skill.Trigger(onContext);
            GlobalEventCenter.OnDiceSkillEff.Invoke();

            skill.TriggerEnd();

            SkillFlow.EmitSkillTiming(TriggerTiming.AfterDiceSkill, SkillSourceType.Dice, sourceCharacter,
                                      sourceCharacter?.Enemy, diceSkill: skill);
            GlobalEventCenter.AfterDiceSkillEff.Invoke();
        }

        if (actor != null)
        {
            _pendingDiceActor = null;
            GlobalEventCenter.TurnActionCompleted.Invoke(actor);
        }
        else
        {
            // Fallback for unexpected missing actor data.
            GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Dice);
        }
    }

    private static bool IsNegativeDiceSkill(DiceSkill skill)
    {
        var data = skill?.SkillDataEntity;
        return data != null &&
               string.Equals(data.f_EventType, "Negative", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsPositiveDiceSkill(DiceSkill skill)
    {
        var data = skill?.SkillDataEntity;
        return data != null &&
               string.Equals(data.f_EventType, "Positive", StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    #region Event

    private void DrawDice()
    {
        DrawDice(1);
    }

    private void DrawDice(int count)
    {
        var dices = GetRandomDice(count);
        if (dices == null || dices.Count == 0)
        {
            GlobalEventCenter.OnPhaseCompleted.Invoke();
            return;
        }

        // 浠庡叕鍏辨睜绉婚櫎骞跺姞鍏ュ凡鐢ㄦ睜
        RemovePublicDice(dices);
        GlobalEventCenter.TableSetAllDice.Invoke(PublicDiceCells);
        GlobalEventCenter.TableGetUsedDice.Invoke(dices);
        VerifyDiceConservation("DrawDice");

        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void RemovePublicDice(DiceAttribute dice)
    {
        if (PublicDiceCells.Remove(dice)) SyncPublicDicePool();
    }

    private void CharacterUseDice(CharacterAttribute characterAttribute)
    {
        if (PlayerAtt == null || NpcAtt == null) return;
        if (characterAttribute == null) return;

        // Safety: if actor has no dice, auto-complete this dice turn to avoid flow deadlock.
        if (characterAttribute.dicePackger == null || characterAttribute.dicePackger.Count == 0)
        {
            characterAttribute.HasUsedDice = true;
            _pendingDiceActor              = null;
            GlobalEventCenter.TurnActionCompleted.Invoke(characterAttribute);
            return;
        }

        _pendingDiceActor = characterAttribute;
        characterAttribute.Event.CharacterUseDice.Invoke();
    }

    private void AddUsedDice(List<DiceAttribute> dices)
    {
        if (dices == null || dices.Count == 0) return;

        foreach (var dice in dices)
        {
            if (dice == null || UsedDiceCells.Contains(dice)) continue;
            UsedDiceCells.Add(dice);
        }

        VerifyDiceConservation("AddUsedDice");
    }

    private void ReturnCharacterDiceToPublic(CharacterAttribute characterAttribute)
    {
        if (characterAttribute == null || characterAttribute.dicePackger == null) return;
        if (DataStream.I == null) return;

        foreach (var dice in characterAttribute.dicePackger)
        {
            if (dice == null) continue;
            if (PublicDiceCells.Contains(dice) || UsedDiceCells.Contains(dice)) continue;
            PublicDiceCells.Add(dice);
        }

        characterAttribute.dicePackger.Clear();
        var saveDice = characterAttribute.IsPlayer
                           ? DataStream.I.PlayerSaveData?.DiceInHand
                           : DataStream.I.NpcSaveData?.DiceInHand;
        saveDice?.Clear();
        characterAttribute.HasUsedDice = false;
        SyncPublicDicePool();
    }

    private void RestoreFromSave()
    {
        if (DataStream.I == null) return;

        _pendingDiceActor = null;
        PublicDiceCells.Clear();
        UsedDiceCells.Clear();

        var publicSave = DataStream.I.CurGameSaveData?.PublicDicePool;
        if (publicSave != null)
            foreach (var saveDice in publicSave)
            {
                var dice = CreateDiceAttribute(saveDice);
                PublicDiceCells.Add(dice);
            }

        RestoreCharacterDice(PlayerAtt, DataStream.I.PlayerSaveData?.DiceInHand, DataStream.I.Player);
        RestoreCharacterDice(NpcAtt,    DataStream.I.NpcSaveData?.DiceInHand,    DataStream.I.Npc);

        _totalDiceCreated = PublicDiceCells.Count
                            + (PlayerAtt?.dicePackger?.Count ?? 0)
                            + (NpcAtt?.dicePackger?.Count    ?? 0)
                            + UsedDiceCells.Count;

        GlobalEventCenter.TableSetAllDice.Invoke(PublicDiceCells);
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        VerifyDiceConservation("RestoreFromSave");
    }

    private void RestoreCharacterDice(CharacterAttribute target, List<SaveSystemClass.DiceInHand> saveDice,
                                      Character          owner)
    {
        if (target == null) return;

        target.dicePackger.Clear();
        if (saveDice == null || saveDice.Count == 0) return;

        for (var i = 0; i < saveDice.Count; i++)
        {
            var diceData = saveDice[i];
            var dice     = CreateDiceAttribute(diceData);
            if (owner != null)
                dice.InitDiceFromSave(owner, diceData);

            var normalized = DataStream.I?.BuildDiceSaveData(dice, true);
            if (normalized != null)
                saveDice[i] = normalized;

            target.dicePackger.Add(dice);
        }
    }

    private DiceAttribute CreateDiceAttribute(SaveSystemClass.DiceInHand saveDice)
    {
        var diceType = saveDice?.DiceType ?? DiceType.D4;
        var dice = new DiceAttribute
        {
            DiceType = diceType,
            Sides    = SidesForDiceType(diceType)
        };
        dice.SetDiceUid(saveDice?.DiceUid);
        return dice;
    }

    private void VerifyDiceConservation(string source)
    {
        if (_totalDiceCreated <= 0) return;

        var playerCount = PlayerAtt?.dicePackger?.Count ?? 0;
        var npcCount    = NpcAtt?.dicePackger?.Count    ?? 0;
        var total       = PublicDiceCells.Count + UsedDiceCells.Count + playerCount + npcCount;

        var overlapPublicUsed = PublicDiceCells.Intersect(UsedDiceCells).Count();
        if (overlapPublicUsed > 0)
            Debug.LogWarning(
                             $"[DiceInvariant] overlap detected public/used={overlapPublicUsed} at {source}");

        if (total != _totalDiceCreated)
            Debug.LogWarning(
                             $"[DiceInvariant] mismatch at {source}. total={total}, expected={_totalDiceCreated}, public={PublicDiceCells.Count}, used={UsedDiceCells.Count}, player={playerCount}, npc={npcCount}");
    }

    private void SyncPublicDicePool()
    {
        if (DataStream.I?.CurGameSaveData?.PublicDicePool == null) return;

        var pool = DataStream.I.CurGameSaveData.PublicDicePool;
        pool.Clear();

        foreach (var dice in PublicDiceCells)
        {
            if (dice == null) continue;
            var saveData = DataStream.I.BuildDiceSaveData(dice, true);
            if (saveData == null) continue;
            pool.Add(saveData);
        }
    }

    private static bool TryGetRuntimeParticipants(string                 source, out CharacterAttribute playerAtt,
                                                  out CharacterAttribute npcAtt, out Character          player,
                                                  out Character          npc)
    {
        playerAtt = null;
        npcAtt    = null;
        player    = null;
        npc       = null;

        var ds = DataStream.I;
        if (ds == null)
        {
            Debug.LogError($"[DiceSystem] {source} aborted: DataStream is null.");
            return false;
        }

        playerAtt = ds.PlayerAtt;
        npcAtt    = ds.NpcAtt;
        player    = ds.Player;
        npc       = ds.Npc;
        if (playerAtt != null && npcAtt != null && player != null && npc != null)
            return true;

        Debug.LogError(
                       $"[DiceSystem] {source} aborted: participant missing. playerAtt={playerAtt != null}, npcAtt={npcAtt != null}, player={player != null}, npc={npc != null}");
        return false;
    }

    #endregion
}
