using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using Random = UnityEngine.Random;

public class DiceSystem : BaseSystem
{
    private GameOperation       _gameOperation;
    private CharacterAttribute  PlayerAtt => DataStream.I.PlayerAtt;
    private CharacterAttribute  NpcAtt    => DataStream.I.NpcAtt;
    private List<DiceAttribute> PublicDiceCells = new();
    private List<DiceAttribute> UsedDiceCells   = new();

    // 权重表为静态只读，便于修改与复用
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

    public void Init(GameOperation gameOperation)
    {
        _gameOperation = gameOperation;
        EventListener();
    }

    #region DiceInit

    private void NewGameInit()
    {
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

        // 为了防止浮点误差，最后一个用“总数减前两者”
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
            DiceRarity.Common   => GetRandomDiceTypeByWeight(CommonDiceWeight),
            DiceRarity.Advanced => GetRandomDiceTypeByWeight(AdvancedDiceWeight),
            DiceRarity.Rare     => GetRandomDiceTypeByWeight(RareDiceWeight),
            _                   => GetRandomDiceTypeByWeight(CommonDiceWeight),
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
            _             => 4,
        };
    }

    private DiceType GetRandomDiceTypeByWeight(Dictionary<DiceType, float> diceWeight)
    {
        if (diceWeight == null || diceWeight.Count == 0)
            throw new ArgumentException("类型和权重数组不可为空，且长度必须相等");
        var rand       = Random.value;
        var cumulative = 0f;
        foreach (var o in diceWeight)
        {
            cumulative += o.Value;
            if (rand < cumulative)
                return o.Key;
        }

        // 防止因浮点数精度问题遗漏
        return diceWeight.Last().Key;
    }

    private void CreateAllDicePackage(List<DiceAttribute> commonDice, List<DiceAttribute> advancedDice,
                                      List<DiceAttribute> rareDice)
    {
        var allDiceCells = new List<DiceAttribute>(commonDice);
        allDiceCells.AddRange(advancedDice);
        allDiceCells.AddRange(rareDice);

        foreach (var o in allDiceCells.Where(o => PublicDiceCells.Contains(o) == false))
        {
            PublicDiceCells.Add(o);
        }

        SyncPublicDicePool();
        GlobalEventCenter.TableSetAllDice.Invoke(PublicDiceCells);
    }

    #endregion

    #region CharacterUseDice

    private void GetDiceToCharacter()
    {
        GetDiceToCharacter(PlayerAtt, out var playerDice, out var npcDice);

        // 分配给玩家
        foreach (var dice in playerDice)
        {
            dice.InitDice(DataStream.I.Player);
        }

        PlayerAtt.Event.CharacterSetCurrentDice.Invoke(playerDice);

        // 分配给NPC
        foreach (var dice in npcDice)
        {
            dice.InitDice(DataStream.I.Npc);
        }

        NpcAtt.Event.CharacterSetCurrentDice.Invoke(npcDice);

        // 同步公共池状态到TableSystem
        GlobalEventCenter.TableSetAllDice.Invoke(PublicDiceCells);

        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void GetDiceToCharacter(CharacterAttribute      player, out List<DiceAttribute> playerDice,
                                    out List<DiceAttribute> npcDice)
    {
        var playerCount = player.SelfSaveData.IsDealer
                              ? _gameOperation.DiceInitCount
                              : _gameOperation.DiceInitCount - 1;
        var npcCount = player.SelfSaveData.IsDealer ? _gameOperation.DiceInitCount - 1 : _gameOperation.DiceInitCount;

        // 分配玩家的骰子
        var selfDice = new List<DiceAttribute>();
        for (var i = 0; i < playerCount; i++)
        {
            var dice = GetRandomDice();
            selfDice.AddRange(dice);
            RemovePublicDice(dice);
        }

        // 分配NPC的骰子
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
        foreach (var dice in dices)
        {
            RemovePublicDice(dice);
        }
    }

    #endregion

    #region DiceSkill

    private void DiceSkillEffect(DiceSkill skill)
    {
        if (skill != null)
        {
            var beforeContext = BuildDiceSkillContext(TriggerTiming.BeforeDiceSkill, skill);
            var onContext     = BuildDiceSkillContext(TriggerTiming.OnDiceSkill,     skill);
            var afterContext  = BuildDiceSkillContext(TriggerTiming.AfterDiceSkill,  skill);

            GlobalEventCenter.OnSkillTrigger.Invoke(beforeContext);
            GlobalEventCenter.BeforeDiceSkillEff.Invoke();

            GlobalEventCenter.OnSkillTrigger.Invoke(onContext);
            skill.Trigger(onContext);
            GlobalEventCenter.OnDiceSkillEff.Invoke();

            skill.TriggerEnd();

            GlobalEventCenter.OnSkillTrigger.Invoke(afterContext);
            GlobalEventCenter.AfterDiceSkillEff.Invoke();
        }

        var actor = skill?.SkillOwner?.Attribute;
        if (actor != null)
        {
            GlobalEventCenter.TurnActionCompleted.Invoke(actor);
        }
        else
        {
            // Fallback for missing skill/owner data.
            GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Dice);
        }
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

        // 从公共池移除并加入已用池
        RemovePublicDice(dices);

        // 让 Table 创建骰子对象并展示
        GlobalEventCenter.TableGetUsedDice.Invoke(dices);

        GlobalEventCenter.OnPhaseCompleted.Invoke();
    }

    private void RemovePublicDice(DiceAttribute dice)
    {
        if (PublicDiceCells.Remove(dice))
        {
            SyncPublicDicePool();
        }
    }

    private void CharacterUseDice(CharacterAttribute characterAttribute)
    {
        if (PlayerAtt == null || NpcAtt == null) return;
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
    }

    private void SyncPublicDicePool()
    {
        var pool = DataStream.I.CurGameSaveData.PublicDicePool;
        pool.Clear();

        foreach (var dice in PublicDiceCells)
        {
            if (dice == null) continue;
            pool.Add(new SaveSystemClass.DiceInHand { DiceType = dice.DiceType });
        }
    }

    #endregion

    protected sealed override void EventListener()
    {
        GlobalEventCenter.StartGameDiceSystemInit.AddListener(NewGameInit);
        GlobalEventCenter.GetDiceToCharacter.AddListener(GetDiceToCharacter);
        GlobalEventCenter.DrawDice.AddListener(DrawDice);
        GlobalEventCenter.DiceTurn.AddListener(CharacterUseDice);
        GlobalEventCenter.DiceSkillEffect.AddListener(DiceSkillEffect);
        GlobalEventCenter.TableGetUsedDice.AddListener(AddUsedDice);
        GlobalEventCenter.DS_CurGameSaveDataReset.AddListener(SyncPublicDicePool);
    }

    private static SkillTriggerContext BuildDiceSkillContext(TriggerTiming timing, DiceSkill skill)
    {
        var context = SkillTriggerContext.Create(timing, SkillSourceType.Dice, skill?.SkillOwner);
        context.DiceSkill = skill;
        return context;
    }
}
