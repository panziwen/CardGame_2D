using System;
using System.Collections.Generic;
using UnityEngine;

// 角色数据包，管理如筹码、手牌、积分等基础信息
public class CharacterAttribute : BaseSystem
{
    public const int MaxMomentum              = 5;
    public const int MomentumGainCapPerStreet = 2;

    private static readonly Dictionary<string, int> MagicMomentumCostBySkill =
        new(StringComparer.OrdinalIgnoreCase)
        {
            { "LuckyBlessing", 1 },
            { "DivineProtection", 1 },
            { "Clairvoyance", 1 },
            { "MindLock", 2 },
            { "CursedTouch", 1 },
            { "MisfortuneStrikes", 2 },
            { "ComebackMoment", 1 },
            { "SpatialDisplacement", 2 },
            { "AetherShield", 1 },
            { "TemporalEdge", 2 },
            { "FortuneVeil", 1 },
            { "FateTether", 2 },
            { "MomentumSiphon", 1 },
            { "OracleSeal", 1 },
            { "ChaosLoop", 2 },
            { "InsightBargain", 1 },
            { "PressureExchange", 1 },
            { "GuardedRefill", 1 },
            { "DominionShift", 2 },
            { "DreadReprisal", 2 },
            { "ChaosDividend", 2 }
        };

    private static readonly string[] ControlArchetypeKeywords =
    {
        "control", "controller", "fieldcontroller", "telepathy", "limitedtelepathy", "behaviormanipulation",
        "advancedtactics", "strategicdice", "insight"
    };

    private static readonly string[] BurstArchetypeKeywords =
    {
        "burst", "tyrant", "jokertyrant", "dicesuppression", "riskmastery", "extremegamble", "doublegain",
        "pressure"
    };

    private static readonly string[] ComebackArchetypeKeywords =
    {
        "comeback", "victoryrecovery", "randomevent", "chaos", "chaosredistribution", "fortuneaura",
        "guard"
    };

    private static readonly string[] ControlMagicPriority =
    {
        "Clairvoyance", "LuckyBlessing", "DivineProtection", "SpatialDisplacement", "AetherShield", "FortuneVeil",
        "MomentumSiphon", "OracleSeal", "InsightBargain", "GuardedRefill"
    };

    private static readonly string[] BurstMagicPriority =
    {
        "MindLock", "MisfortuneStrikes", "CursedTouch", "SpatialDisplacement", "TemporalEdge", "FateTether",
        "ChaosLoop", "PressureExchange", "DominionShift", "ChaosDividend"
    };

    private static readonly string[] ComebackMagicPriority =
    {
        "ComebackMoment", "DivineProtection", "LuckyBlessing", "SpatialDisplacement", "AetherShield", "FortuneVeil",
        "GuardedRefill", "DreadReprisal", "InsightBargain"
    };

    private CharacterData                  _characterData;
    private GameOperation                  _gameOperation;
    private bool                           _jokerConsumedFromExtra;
    private bool                           _listenerBound;
    public  ActionType                     ActionType;
    public  AILevel                        AILevel       = AILevel.Junior;
    public  List<(Suits suit, int number)> allCardsState = new();
    public  bool                           AllDiceBadThisRound;       // MisfortuneStrikes: 本轮骰面全部视为坏事
    public  bool                           CanExchangeLife;           // LifeExchange: 是否可以使用生命交换
    public  bool                           CanRewriteFate;            // FateRewrite: 是否可以使用命运重写
    public  string                         CharacterName;             // 角色名称（例如"Player1"、"AI1"）
    public  bool                           ConvertBadToGood;          // 祝福之光：坏事骰面转化为好事
    public  List<DiceAttribute>            dicePackger = new();       // 骰子
    public  CharacterAttribute             Enemy;                     // 当前正在下注筹码数
    public  int                            ExtraJokerCount;           // BonusJoker: 每局额外鬼牌数
    public  bool                           ForceNextDiceBad;          // 诅咒之触：下一次骰子必为坏事
    public  bool                           ForceNextDiceBadPending;   // 诅咒之触：待在下一次掷骰时生效
    public  bool                           FutureGlimpseTriggered;    // FutureGlimpse: 本局是否触发了窥视
    public  List<CardAttribute>            HandCards = new();         // 当前手牌列表
    public  bool                           HasActed;                  // 当前回合是否已行动
    public  bool                           HasUsedDice;               // 
    public  bool                           IsFirstDiceInRound = true; // HotHand: 每局第一次掷骰标志
    public  bool                           IsImmuneToNegativeMagic;   // 神圣庇护：不受负面魔法卡影响
    public  bool                           IsLuckyMoment;             // LuckyMoment: 下一轮下注不受底注限制

    // 技能状态位
    public bool            IsSilenced;                     // 沉默状态：无法使用魔法卡
    public bool            IsSkipNextTurn;                 // 封锁思维：跳过下一轮行动
    public int             LastBetAmount;                  // 错位时空：记录上一次下注金额以供回溯
    public bool            LockedGame;                     // LockedGame: 下一轮必须放弃手牌
    public bool            LockedGamePending;              // LockedGame: 下回合待生效
    public bool            LoseVision;                     // LoseVision: 无法查看下一张公共牌
    public bool            LoseVisionPending;              // LoseVision: 待在下一张公共牌翻开时生效
    public int             LuckBonus;                      // 幸运加持/鼓舞人心：本轮掷骰增加或全体运气加成
    public bool            LuckyMomentPending;             // LuckyMoment: 下回合待生效
    public List<SkillData> MagicCards             = new(); // 当前持有魔法卡
    public float           MisfortuneImmunityRate = 0f;    // MisfortuneImmunity: 负面免除概率

    public int                  NextDiceBonus;               // DoubleDiceLuck: 下次掷骰结果加1
    public bool                 OnlyCall;                    // MissedOpportunity: 只能跟注
    public bool                 OpeningArcanaBonusGiven;     // OpeningArcana: 每局开始额外魔法牌是否已发放
    public float                RaiseLimitMultiplier = 1.0f; // DesperationRaise: 下注限额倍率
    public Character            Self;
    public int                  SilenceRoundsPending;   // 将在后续回合生效的沉默层数
    public int                  SilenceRoundsRemaining; // 当前回合剩余沉默层数
    public bool                 SkipNextTurnPending;    // 封锁思维：下一个行动回合待生效
    public float                StealProbability;       // PickpocketRoll: 偷取概率
    public int                  WantToBet;
    public EventCenter          Event            => Self.Event;
    public LinkageArchetypeType LinkageArchetype { get; private set; } = LinkageArchetypeType.None;
    public CharacterData        Data             => Self?.Data;

    public SaveSystemClass.CharacterSaveData SelfSaveData =>
        IsPlayer ? DataStream.I.PlayerSaveData : DataStream.I.NpcSaveData;

    public bool IsPlayer => Self.IsPlayer; // 是否是玩家本身

    public int CurrentBet                   { get; private set; }
    public int RoundContribution            { get; private set; }
    public int MaxMagicCardCount            { get; private set; } = 3;
    public int MagicCardUsePerBettingTurn   { get; private set; } = 1;
    public int SmallJokerUsePerRoundLimit   { get; private set; } = 1;
    public int BigJokerUsePerRoundLimit     { get; private set; } = 1;
    public int BigJokerBoostPerBattleLimit  { get; private set; } = 1;
    public int SmallJokerEffectTriggerCount { get; private set; } = 1;
    public int BigJokerEffectTriggerCount   { get; private set; } = 2;
    public int SmallJokerMomentumCost       { get; private set; } = 2;
    public int BigJokerMomentumCost         { get; private set; } = 4;

    public int Chips
    {
        get => SelfSaveData.Chips;
        set
        {
            if (SelfSaveData.Chips == value) return;
            SelfSaveData.Chips = value;
            MarkSaveDirty();
        }
    }

    public int DiceCount         => dicePackger.Count; // 当前积分（用于累计得分或升级）
    public int MagicCardCount    => MagicCards.Count;
    public int SmallJokerCharges { get; private set; }

    public int BigJokerCharges { get; private set; }

    public int MagicUsedThisBettingTurn { get; private set; }

    public int SmallJokerUsedThisRoundCount { get; private set; }

    public int BigJokerUsedThisRoundCount { get; private set; }

    public int BigJokerBoostUsedThisBattleCount { get; private set; }

    public int                           Momentum          => Mathf.Clamp(SelfSaveData.Momentum, 0, MaxMomentum);
    public int                           RoundMomentumGain => Mathf.Max(0, SelfSaveData.RoundMomentumGain);
    public IReadOnlyList<LinkageTagType> LinkageTags       => GetOrCreateLinkageTags();

    private static void MarkSaveDirty()
    {
        if (SaveSystemSever.I == null) return;
        SaveSystemSever.I.MarkDirty();
    }

    private List<LinkageTagType> GetOrCreateLinkageTags()
    {
        SelfSaveData.LinkageTags ??= new List<LinkageTagType>();
        return SelfSaveData.LinkageTags;
    }

    public int SetMomentum(int value)
    {
        var clamped = Mathf.Clamp(value, 0, MaxMomentum);
        if (SelfSaveData.Momentum == clamped) return clamped;
        SelfSaveData.Momentum = clamped;
        MarkSaveDirty();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return clamped;
    }

    public void ResetRoundMomentumGain()
    {
        if (SelfSaveData.RoundMomentumGain == 0) return;
        SelfSaveData.RoundMomentumGain = 0;
        MarkSaveDirty();
    }

    public bool TryGainMomentum(int amount, string reason = "", bool ignoreRoundCap = false)
    {
        if (amount <= 0) return false;
        var current = Momentum;
        if (current >= MaxMomentum) return false;

        var capLeft = ignoreRoundCap ? amount : Mathf.Max(0, MomentumGainCapPerStreet - RoundMomentumGain);
        var delta   = Mathf.Min(amount, capLeft);
        if (delta <= 0) return false;

        var safeDelta = Mathf.Min(delta, MaxMomentum - current);
        if (safeDelta <= 0) return false;

        SelfSaveData.Momentum = current + safeDelta;
        if (!ignoreRoundCap)
            SelfSaveData.RoundMomentumGain = RoundMomentumGain + safeDelta;
        MarkSaveDirty();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        if (!string.IsNullOrWhiteSpace(reason))
            Debug.Log($"[Linkage] {CharacterName} momentum +{safeDelta} ({reason}) => {SelfSaveData.Momentum}");
        return true;
    }

    public bool TrySpendMomentum(int amount, string reason = "")
    {
        if (amount <= 0) return true;
        var current = Momentum;
        if (current < amount) return false;

        SelfSaveData.Momentum = current - amount;
        MarkSaveDirty();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        if (!string.IsNullOrWhiteSpace(reason))
            Debug.Log($"[Linkage] {CharacterName} momentum -{amount} ({reason}) => {SelfSaveData.Momentum}");
        return true;
    }

    public bool HasLinkageTag(LinkageTagType tag)
    {
        if (tag == LinkageTagType.None) return false;
        return GetOrCreateLinkageTags().Contains(tag);
    }

    public bool TryAddLinkageTag(LinkageTagType tag)
    {
        if (tag == LinkageTagType.None) return false;
        var tags = GetOrCreateLinkageTags();
        if (tags.Contains(tag)) return false;
        tags.Add(tag);
        MarkSaveDirty();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        Debug.Log($"[Linkage] {CharacterName} gains tag: {tag}");
        return true;
    }

    public bool TryConsumeLinkageTag(LinkageTagType tag)
    {
        if (tag == LinkageTagType.None) return false;
        var tags = GetOrCreateLinkageTags();
        if (!tags.Remove(tag)) return false;
        MarkSaveDirty();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        Debug.Log($"[Linkage] {CharacterName} consumes tag: {tag}");
        return true;
    }

    public bool TryConsumeAnyLinkageTag(out LinkageTagType consumedTag)
    {
        var priority = new[]
        {
            LinkageTagType.Insight,
            LinkageTagType.Pressure,
            LinkageTagType.Chaos,
            LinkageTagType.Guard
        };

        foreach (var tag in priority)
        {
            if (!TryConsumeLinkageTag(tag)) continue;
            consumedTag = tag;
            return true;
        }

        consumedTag = LinkageTagType.None;
        return false;
    }

    public void ClearLinkageTags()
    {
        var tags = GetOrCreateLinkageTags();
        if (tags.Count == 0) return;
        tags.Clear();
        MarkSaveDirty();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public void ResetLinkageForNewStreet()
    {
        ResetRoundMomentumGain();
        ClearLinkageTags();
    }

    public void ResetLinkageForNewRound()
    {
        SetMomentum(0);
        ResetLinkageForNewStreet();
    }

    public bool IsBehindByRatio(float ratio = 0.3f)
    {
        if (Enemy == null) return false;
        var safeRatio  = Mathf.Clamp01(ratio);
        var enemyChips = Mathf.Max(1, Enemy.Chips);
        return Chips < enemyChips * (1f - safeRatio);
    }

    // 初始化角色属性（创建角色或新游戏开始时调用）
    public void Init(CharacterData characterData, Character self, GameOperation gameOperation = null)
    {
        if (gameOperation != null)
            _gameOperation = gameOperation;
        Self             = self;
        _characterData   = characterData;
        CharacterName    = _characterData.f_CharacterName;
        LinkageArchetype = ResolveLinkageArchetype(_characterData);
        HandCards.Clear();
        MagicCards.Clear();
        SelfSaveData.EnsureValid();
        SelfSaveData.Score = 0;
        SelfSaveData.SetLinkageState(0, 0);
        BigJokerBoostUsedThisBattleCount              = 0;
        SelfSaveData.BigJokerBoostUsedThisBattleCount = 0;
        MarkSaveDirty();
        SyncRuleConfig();
        EventListener();
        Debug.Log($"[Linkage] {CharacterName} archetype => {LinkageArchetype}");
        Debug.Log($"{Self.CType} character attributes initialized.");
        Debug.Log($"Character name: {characterData.f_CharacterName}");
        Debug.Log($"Character chips: {characterData.f_Chips}");
        Debug.Log($"Character description: {characterData.f_Dis}");
    }

    public void Init(SaveSystemClass.CharacterSaveData characterSaveData, GameOperation gameOperation = null)
    {
        if (gameOperation != null)
            _gameOperation = gameOperation;
        if (characterSaveData != null)
        {
            characterSaveData.EnsureValid();
            LinkageArchetype                 = ResolveLinkageArchetype(Self?.Data);
            ActionType                       = characterSaveData.ActionType;
            HasActed                         = characterSaveData.HasActed;
            HasUsedDice                      = characterSaveData.HasUsedDice;
            CurrentBet                       = Mathf.Max(0, characterSaveData.CurrentBet);
            RoundContribution                = Mathf.Max(0, characterSaveData.RoundContribution);
            LastBetAmount                    = Mathf.Max(0, characterSaveData.LastBetAmount);
            BigJokerBoostUsedThisBattleCount = Mathf.Max(0, characterSaveData.BigJokerBoostUsedThisBattleCount);
            SelfSaveData.SetLinkageState(characterSaveData.Momentum, characterSaveData.RoundMomentumGain,
                                         characterSaveData.LinkageTags);
        }

        SyncRuleConfig();
        EventListener();
    }

    public void SetEnemy(CharacterAttribute enemy)
    {
        Enemy = enemy;
    }

    private void AddCardToHand(CardCell card)
    {
        if (card != null)
        {
            if (!HandCards.Contains(card.Attribute))
            {
                HandCards.Add(card.Attribute);
                allCardsState.Add((card.Attribute.Suit, card.Attribute.NumberInt));
                card.owner = IsPlayer ? BelongTo.Player : BelongTo.Npc;
                DataStream.I.SetCardInHand(card.Attribute);
                if (card.owner == BelongTo.Npc) card.transform.rotation = Quaternion.Euler(0, 0, 180);
            }
            else
            {
                Debug.LogException(new Exception("Drew a duplicate card."));
            }
        }
        else
        {
            Debug.LogException(new Exception("Input card is null. Check the card generation logic."));
        }
    }

    private void Bet()
    {
        if (IsPlayer)
        {
            if (_gameOperation != null && _gameOperation.EnableAutoPlayForPlayer)
            {
                GlobalEventCenter.AIBet.Invoke(Self);
                return;
            }

            GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingPanel);
        }
        else
        {
            GlobalEventCenter.AIBet.Invoke(Self);
        }
    }

    private void UseDice()
    {
        if (HasUsedDice) return;

        if (dicePackger == null || dicePackger.Count == 0)
        {
            HasUsedDice = true;
            GlobalUIManager.I.gamePanel_InGame?.DisableDiceBtn();
            GlobalEventCenter.TurnActionCompleted.Invoke(this);
            return;
        }

        if (IsPlayer)
        {
            if (_gameOperation != null && _gameOperation.EnableAutoPlayForPlayer)
            {
                GlobalEventCenter.AIUseDice.Invoke(Self);
                return;
            }

            if (dicePackger.Count > 0)
            {
                GlobalUIManager.I.gamePanel_InGame.EnableDiceBtn();
                GlobalUIManager.ShowPanel(SceneInterfacePanel.DicePanel);
            }
        }
        else
        {
            GlobalEventCenter.AIUseDice.Invoke(Self);
        }
    }

    public void ExecuteUseDice(DiceAttribute dice)
    {
        if (dice == null) return;
        Debug.Log($"{CharacterName} is using a {dice.Sides}-sided dice.");
        DataStream.I.RemoveCharacterDice(IsPlayer, dice);
        dicePackger.Remove(dice);
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        dice.InitDice(Self);
        // 骰子使用后可能产生效果，比如改变手牌、增加点数等
        GlobalEventCenter.TableGetUsedDice.Invoke(new List<DiceAttribute> { dice });
    }

    public bool TryAddRandomMagicCard()
    {
        var skill = DataStream.I?.GetRandomUnlockedMagicSkill();
        if (skill == null) return false;
        return TryAddMagicCard(skill);
    }

    public bool TryAddMagicCard(SkillData skillData)
    {
        if (skillData == null) return false;
        if (!IsMagicSkillExecutable(skillData))
        {
            Debug.LogWarning($"{CharacterName} failed to gain magic card. Skill not implemented: {skillData.f_SkillName}");
            return false;
        }

        if (MagicCards.Count >= MaxMagicCardCount)
        {
        Debug.Log($"{CharacterName} magic cards full ({MagicCards.Count}/{MaxMagicCardCount}). Cannot add {skillData.f_SkillName}.");
            return false;
        }

        MagicCards.Add(skillData);
        Debug.Log($"{CharacterName} gained magic card: {skillData.f_SkillName} ({MagicCards.Count}/{MaxMagicCardCount}).");
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return true;
    }

    public bool TryUseMagicCard(int index = 0)
    {
        PruneInvalidMagicCards();
        if (!CanUseMagicCardNow())
        {
            BattleAnalyticsSystem.I?.ReportActionReject("Magic", BuildMagicRejectCode(index));
            return false;
        }

        if (index < 0 || index >= MagicCards.Count)
            index = 0;

        if (!CanUseMagicCardNow(index))
        {
            var fallback = -1;
            for (var i = 0; i < MagicCards.Count; i++)
            {
                if (!CanUseMagicCardNow(i)) continue;
                fallback = i;
                break;
            }

            if (fallback < 0)
            {
                BattleAnalyticsSystem.I?.ReportActionReject("Magic", BuildMagicRejectCode(index));
                return false;
            }

            index = fallback;
        }

        var skillData = MagicCards[index];
        MagicCards.RemoveAt(index);

        if (!ExecuteMagicCard(skillData))
        {
            BattleAnalyticsSystem.I?.ReportActionReject("Magic", "execute_failed");
            MagicCards.Insert(index, skillData);
            return false;
        }

        MagicUsedThisBettingTurn++;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return true;
    }

    public bool TryUseMagicCardByArchetype()
    {
        var index = SelectBestMagicCardIndexByArchetype();
        if (index < 0) return false;
        return TryUseMagicCard(index);
    }

    public bool CanUseMagicCardNow(int index = -1)
    {
        if (Self == null) return false;
        if (ActionType is ActionType.Fold or ActionType.AllIn) return false;
        if (IsSilenced) return false;
        if (MagicCards.Count         == 0) return false;
        if (MagicUsedThisBettingTurn >= MagicCardUsePerBettingTurn) return false;
        if (!IsInBettingState(DataStream.I?.CurrentState ?? GameState.NotStarted)) return false;
        if (DataStream.I == null || !DataStream.I.IsCurrentTurnActor(this)) return false;

        if (index >= 0 && index < MagicCards.Count)
            return IsMagicSkillExecutable(MagicCards[index]) &&
                   HasEnoughMomentumForMagicCard(MagicCards[index]);

        for (var i = 0; i < MagicCards.Count; i++)
            if (IsMagicSkillExecutable(MagicCards[i]) &&
                HasEnoughMomentumForMagicCard(MagicCards[i]))
                return true;

        return false;
    }

    public int GetMagicMomentumCost(int index = 0)
    {
        if (MagicCards == null || MagicCards.Count == 0)
            return 0;
        if (index < 0 || index >= MagicCards.Count)
            index = 0;
        return GetMagicMomentumCost(MagicCards[index]);
    }

    public int GetMagicMomentumCost(SkillData skillData)
    {
        if (skillData == null) return 0;
        var name = skillData.f_SkillName;
        if (string.IsNullOrWhiteSpace(name)) return 0;
        return MagicMomentumCostBySkill.TryGetValue(name, out var cost)
                   ? Mathf.Max(0, cost)
                   : 0;
    }

    public bool HasEnoughMomentumForMagicCard(int index = 0)
    {
        if (MagicCards == null || MagicCards.Count == 0) return false;
        if (index < 0 || index >= MagicCards.Count)
            index = 0;
        return HasEnoughMomentumForMagicCard(MagicCards[index]);
    }

    public int GetMissingMagicMomentum(int index = 0)
    {
        if (MagicCards == null || MagicCards.Count == 0) return 0;
        if (index < 0 || index >= MagicCards.Count)
            index = 0;
        return Mathf.Max(0, GetMagicMomentumCost(MagicCards[index]) - Momentum);
    }

    public int GetCheapestMagicMomentumCost()
    {
        if (MagicCards == null || MagicCards.Count == 0) return 0;
        var min = int.MaxValue;
        for (var i = 0; i < MagicCards.Count; i++)
        {
            var cost = GetMagicMomentumCost(MagicCards[i]);
            if (cost < min)
                min = cost;
        }

        return min == int.MaxValue ? 0 : min;
    }

    public int SelectBestMagicCardIndexByArchetype()
    {
        if (!CanUseMagicCardNow()) return -1;
        if (MagicCards == null || MagicCards.Count == 0) return -1;

        var hasInsight      = HasLinkageTag(LinkageTagType.Insight);
        var hasPressure     = HasLinkageTag(LinkageTagType.Pressure);
        var hasChaos        = HasLinkageTag(LinkageTagType.Chaos);
        var hasGuard        = HasLinkageTag(LinkageTagType.Guard);
        var behind          = IsBehindByRatio();
        var currentMomentum = Momentum;

        var bestIndex = -1;
        var bestScore = float.NegativeInfinity;

        for (var i = 0; i < MagicCards.Count; i++)
        {
            if (!CanUseMagicCardNow(i)) continue;
            var skill = MagicCards[i];
            if (skill == null) continue;
            if (!IsMagicSkillExecutable(skill)) continue;

            var skillName = skill.f_SkillName ?? string.Empty;
            var cost      = GetMagicMomentumCost(skill);
            var score     = 1f;

            if (IsPreferredMagicForArchetype(skillName, LinkageArchetype))
                score += 2.2f;

            score += ScoreMagicTagSynergy(skillName, hasInsight, hasPressure, hasChaos, hasGuard);

            if (LinkageArchetype == LinkageArchetypeType.Comeback && behind)
            {
                if (ContainsAnyKeyword(skillName, ComebackMagicPriority))
                    score += 1.2f;
                if (hasGuard && string.Equals(skillName, "ComebackMoment", StringComparison.OrdinalIgnoreCase))
                    score += 0.8f;
            }

            if (currentMomentum <= 2)
                score += Mathf.Clamp(2 - cost, -1f, 1f) * 0.35f;
            else
                score += Mathf.Clamp(4 - cost, -2f, 2f) * 0.12f;

            // Deterministic tiebreaker: avoid random card picks between equal-score cards.
            score += (MagicCards.Count - i) * 0.001f;

            if (score <= bestScore) continue;
            bestScore = score;
            bestIndex = i;
        }

        if (bestIndex >= 0) return bestIndex;

        for (var i = 0; i < MagicCards.Count; i++)
            if (CanUseMagicCardNow(i))
                return i;

        return -1;
    }

    private bool HasEnoughMomentumForMagicCard(SkillData skillData)
    {
        if (skillData   == null) return false;
        return Momentum >= GetMagicMomentumCost(skillData);
    }

    public void OnTurnStart(TurnPhaseExternal phase)
    {
        if (phase == TurnPhaseExternal.Betting)
            MagicUsedThisBettingTurn = 0;
    }

    public bool CanUseJoker(JokerKind kind)
    {
        if (kind == JokerKind.None) return false;
        if (Self == null) return false;
        if (kind == JokerKind.Big && BattleAnalyticsSystem.I?.IsMetricsActive == true)
            return false;
        if (ActionType is ActionType.Fold or ActionType.AllIn) return false;
        if (!IsInBettingState(DataStream.I?.CurrentState ?? GameState.NotStarted)) return false;
        if (DataStream.I == null || !DataStream.I.IsCurrentTurnActor(this)) return false;
        if (!HasJokerResourceReady(kind)) return false;
        return HasEnoughMomentumForJoker(kind);
    }

    public bool CanUseAnyJoker()
    {
        return CanUseJoker(JokerKind.Small) || CanUseJoker(JokerKind.Big);
    }

    public void AddJokerCharge(JokerKind kind, int count = 1)
    {
        if (kind == JokerKind.None || count <= 0) return;

        switch (kind)
        {
            case JokerKind.Small:
                SmallJokerCharges += count;
                break;
            case JokerKind.Big:
                BigJokerCharges += count;
                break;
        }

        Debug.Log($"{CharacterName} gained {kind} joker charges +{count} (Small={SmallJokerCharges}, Big={BigJokerCharges}).");
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public bool TryUseJokerCard(JokerKind preferred = JokerKind.None)
    {
        if (Self == null)
        {
            BattleAnalyticsSystem.I?.ReportActionReject("Joker", "invalid_actor");
            return false;
        }

        var kindToUse = ResolveJokerToUse(preferred);
        if (kindToUse == JokerKind.None)
        {
            BattleAnalyticsSystem.I?.ReportActionReject("Joker", BuildJokerRejectCode(preferred));
            return false;
        }

        var momentumCost = GetJokerMomentumCost(kindToUse);
        if (momentumCost > 0 && !TrySpendMomentum(momentumCost, $"{kindToUse}Joker"))
        {
            BattleAnalyticsSystem.I?.ReportActionReject("Joker", "momentum_insufficient");
            return false;
        }

        if (!ConsumeJokerCharge(kindToUse))
        {
            BattleAnalyticsSystem.I?.ReportActionReject("Joker", "charge_unavailable");
            RefundJokerMomentum(momentumCost);
            return false;
        }

        if (!ExecuteJokerCard(kindToUse, momentumCost))
        {
            BattleAnalyticsSystem.I?.ReportActionReject("Joker", "execute_failed");
            RestoreJokerAfterFailedUse(kindToUse);
            RefundJokerMomentum(momentumCost);
            return false;
        }

        if (kindToUse == JokerKind.Big)
            SetBigJokerBoostUsedThisBattleCount(BigJokerBoostUsedThisBattleCount + 1);

        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return true;
    }

    private JokerKind ResolveJokerToUse(JokerKind preferred)
    {
        if (preferred != JokerKind.None && CanUseJoker(preferred))
            return preferred;

        if (CanUseJoker(JokerKind.Small))
            return JokerKind.Small;
        if (CanUseJoker(JokerKind.Big))
            return JokerKind.Big;

        return JokerKind.None;
    }

    public int GetJokerMomentumCost(JokerKind kind)
    {
        return kind switch
        {
            JokerKind.Small => Mathf.Max(0, SmallJokerMomentumCost),
            JokerKind.Big   => Mathf.Max(0, BigJokerMomentumCost),
            _               => 0
        };
    }

    public bool HasEnoughMomentumForJoker(JokerKind kind)
    {
        var cost = GetJokerMomentumCost(kind);
        return Momentum >= cost;
    }

    public bool HasJokerResourceReady(JokerKind kind)
    {
        var hasExtra = ExtraJokerCount > 0;
        return kind switch
        {
            JokerKind.Small => (SmallJokerCharges > 0 && SmallJokerUsedThisRoundCount < SmallJokerUsePerRoundLimit) ||
                               hasExtra,
            JokerKind.Big => BigJokerBoostUsedThisBattleCount < BigJokerBoostPerBattleLimit &&
                             ((BigJokerCharges > 0 && BigJokerUsedThisRoundCount < BigJokerUsePerRoundLimit) ||
                              hasExtra),
            _ => false
        };
    }

    public int GetMissingJokerMomentum(JokerKind kind)
    {
        var cost = GetJokerMomentumCost(kind);
        return Mathf.Max(0, cost - Momentum);
    }

    private void RefundJokerMomentum(int amount)
    {
        if (amount <= 0) return;
        SetMomentum(Momentum + amount);
    }

    private void SetBigJokerBoostUsedThisBattleCount(int value)
    {
        var safe = Mathf.Max(0, value);
        if (BigJokerBoostUsedThisBattleCount == safe)
            return;

        BigJokerBoostUsedThisBattleCount = safe;
        if (SelfSaveData.BigJokerBoostUsedThisBattleCount == safe)
            return;

        SelfSaveData.BigJokerBoostUsedThisBattleCount = safe;
        MarkSaveDirty();
    }

    private string BuildMagicRejectCode(int index = -1)
    {
        if (Self == null) return "invalid_actor";
        if (ActionType is ActionType.Fold or ActionType.AllIn) return "inactive_actor_state";
        if (IsSilenced) return "silenced";
        if (MagicCards == null || MagicCards.Count == 0) return "no_magic_card";
        if (MagicUsedThisBettingTurn >= MagicCardUsePerBettingTurn) return "magic_cap_reached";
        if (!IsInBettingState(DataStream.I?.CurrentState ?? GameState.NotStarted)) return "outside_betting_phase";
        if (DataStream.I == null || !DataStream.I.IsCurrentTurnActor(this)) return "not_current_actor";

        if (index >= 0 && index < MagicCards.Count && !IsMagicSkillExecutable(MagicCards[index]))
            return "magic_skill_invalid";

        if (index >= 0 && index < MagicCards.Count && !HasEnoughMomentumForMagicCard(index))
            return "momentum_insufficient";

        var hasExecutableCard = false;
        for (var i = 0; i < MagicCards.Count; i++)
        {
            if (!IsMagicSkillExecutable(MagicCards[i]))
                continue;

            hasExecutableCard = true;
            if (HasEnoughMomentumForMagicCard(i))
                return "unavailable";
        }

        if (!hasExecutableCard)
            return "magic_skill_invalid";

        return "momentum_insufficient";
    }

    private string BuildJokerRejectCode(JokerKind preferred)
    {
        if (Self == null) return "invalid_actor";
        if (ActionType is ActionType.Fold or ActionType.AllIn) return "inactive_actor_state";
        if (!IsInBettingState(DataStream.I?.CurrentState ?? GameState.NotStarted)) return "outside_betting_phase";
        if (DataStream.I == null || !DataStream.I.IsCurrentTurnActor(this)) return "not_current_actor";

        var hasSmallReady = HasJokerResourceReady(JokerKind.Small);
        var hasBigReady   = HasJokerResourceReady(JokerKind.Big);
        if (!hasSmallReady && !hasBigReady)
            return "no_joker_charge";

        if (preferred != JokerKind.None)
        {
            if (!HasJokerResourceReady(preferred))
                return "preferred_joker_unavailable";
            if (!HasEnoughMomentumForJoker(preferred))
                return "momentum_insufficient";
        }

        if (!CanUseJoker(JokerKind.Small) && !CanUseJoker(JokerKind.Big))
            return "momentum_insufficient";

        return "unavailable";
    }

    private bool ConsumeJokerCharge(JokerKind kind)
    {
        _jokerConsumedFromExtra = false;

        switch (kind)
        {
            case JokerKind.Small:
                if (SmallJokerCharges > 0 && SmallJokerUsedThisRoundCount < SmallJokerUsePerRoundLimit)
                {
                    SmallJokerCharges--;
                    SmallJokerUsedThisRoundCount++;
                    return true;
                }

                break;
            case JokerKind.Big:
                if (BigJokerCharges > 0 && BigJokerUsedThisRoundCount < BigJokerUsePerRoundLimit)
                {
                    BigJokerCharges--;
                    BigJokerUsedThisRoundCount++;
                    return true;
                }

                break;
            default:
                return false;
        }

        if (ExtraJokerCount <= 0) return false;
        ExtraJokerCount--;
        _jokerConsumedFromExtra = true;
        return true;
    }

    private void RestoreJokerAfterFailedUse(JokerKind kind)
    {
        if (_jokerConsumedFromExtra)
        {
            ExtraJokerCount++;
            _jokerConsumedFromExtra = false;
            return;
        }

        switch (kind)
        {
            case JokerKind.Small:
                SmallJokerUsedThisRoundCount = Math.Max(0, SmallJokerUsedThisRoundCount - 1);
                SmallJokerCharges++;
                break;
            case JokerKind.Big:
                BigJokerUsedThisRoundCount = Math.Max(0, BigJokerUsedThisRoundCount - 1);
                BigJokerCharges++;
                break;
        }
    }

    private bool ExecuteJokerCard(JokerKind kind, int spentMomentum = 0)
    {
        if (Self == null) return false;
        var magicPool = BuildExecutableMagicPool(DataStream.I?.GetUnlockedMagicSkillPool());

        var triggerCount = kind == JokerKind.Big ? BigJokerEffectTriggerCount : SmallJokerEffectTriggerCount;

        SkillFlow.EmitCardPlayStart(CardType.Joker, Self, targetCharacter: Self.Enemy, jokerKind: kind);
        var jokerContext = SkillFlow.EmitCardSpecificTiming(CardType.Joker, Self, targetCharacter: Self.Enemy,
                                                            jokerKind: kind);

        if (jokerContext != null && spentMomentum > 0)
            jokerContext.MomentumDelta -= spentMomentum;

        ApplyArchetypeJokerBonus(kind, ref triggerCount, jokerContext);

        if (magicPool.Count == 0)
        {
            SkillFlow.EmitCardPlayEnd(CardType.Joker, Self, targetCharacter: Self.Enemy, jokerKind: kind);
            return ApplyJokerFallback(kind, jokerContext, "no_executable_magic");
        }

        var executedCount = 0;
        for (var i = 0; i < triggerCount; i++)
        {
            var skillData = magicPool.GetRandomElement();
            if (skillData == null) continue;

            var skill = SkillLibrary.GenSKillByCellName(skillData);
            if (skill == null) continue;

            skill.Setup(skillData, Self, GlobalEventCenter);
            var effectContext = jokerContext?.Clone() ??
                                SkillFlow.EmitSkillTiming(TriggerTiming.OnJokerCardPlayed, SkillSourceType.Joker, Self,
                                                          Self.Enemy, jokerKind: kind);
            try
            {
                effectContext.JokerKind = kind;
                skill.Trigger(effectContext);
                skill.TriggerEnd();
                executedCount++;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{CharacterName} joker {kind} skill error: {e.Message}");
            }
        }

        SkillFlow.EmitCardPlayEnd(CardType.Joker, Self, targetCharacter: Self.Enemy, jokerKind: kind);

        if (executedCount <= 0)
            return ApplyJokerFallback(kind, jokerContext, "execute_failed");

        Debug.Log($"{CharacterName} used {kind} joker. Triggered {executedCount} effects.");
        return true;
    }

    private void ApplyArchetypeJokerBonus(JokerKind kind, ref int triggerCount, SkillTriggerContext context)
    {
        if (kind == JokerKind.None) return;

        switch (LinkageArchetype)
        {
            case LinkageArchetypeType.Control when kind == JokerKind.Small:
                if (!TryConsumeLinkageTag(LinkageTagType.Insight)) return;
                MarkContextConsumedTag(context, LinkageTagType.Insight);
                if (TryAddLinkageTag(LinkageTagType.Guard))
                    MarkContextProducedTag(context, LinkageTagType.Guard);
                if (TryGainMomentum(1, "ControlSmallJoker", true))
                    MarkContextMomentumDelta(context, 1);
                AppendContextLinkageNote(context, "Control Joker: INS -> GRD (+1M).");
                return;
            case LinkageArchetypeType.Burst when kind == JokerKind.Big:
                if (!TryConsumeLinkageTag(LinkageTagType.Pressure)) return;
                MarkContextConsumedTag(context, LinkageTagType.Pressure);
                triggerCount = Mathf.Min(triggerCount + 1, BigJokerEffectTriggerCount + 1);
                AppendContextLinkageNote(context, "Burst Joker: PRS boosts +1 trigger.");
                return;
            case LinkageArchetypeType.Comeback:
                if (!IsBehindByRatio()) return;
                var consumed = LinkageTagType.None;
                if (TryConsumeLinkageTag(LinkageTagType.Guard))
                    consumed = LinkageTagType.Guard;
                else if (TryConsumeLinkageTag(LinkageTagType.Chaos))
                    consumed = LinkageTagType.Chaos;

                if (consumed == LinkageTagType.None) return;
                MarkContextConsumedTag(context, consumed);
                if (TryGainMomentum(1, "ComebackJoker", true))
                    MarkContextMomentumDelta(context, 1);
                if (TryAddLinkageTag(LinkageTagType.Guard))
                    MarkContextProducedTag(context, LinkageTagType.Guard);
                AppendContextLinkageNote(context, $"Comeback Joker: {consumed} stabilizes (+1M, GRD).");
                return;
            default:
                return;
        }
    }

    private static void MarkContextConsumedTag(SkillTriggerContext context, LinkageTagType tag)
    {
        if (context == null || tag == LinkageTagType.None) return;
        context.LinkageTriggered = true;
        if (context.ConsumedLinkageTag == LinkageTagType.None)
            context.ConsumedLinkageTag = tag;
    }

    private static void MarkContextProducedTag(SkillTriggerContext context, LinkageTagType tag)
    {
        if (context == null || tag == LinkageTagType.None) return;
        context.LinkageTriggered = true;
        if (context.ProducedLinkageTag == LinkageTagType.None)
            context.ProducedLinkageTag = tag;
    }

    private static void MarkContextMomentumDelta(SkillTriggerContext context, int delta)
    {
        if (context == null || delta == 0) return;
        context.LinkageTriggered =  true;
        context.MomentumDelta    += delta;
    }

    private static void AppendContextLinkageNote(SkillTriggerContext context, string note)
    {
        if (context == null || string.IsNullOrWhiteSpace(note)) return;
        context.LinkageTriggered = true;
        if (string.IsNullOrWhiteSpace(context.LinkageNote))
        {
            context.LinkageNote = note.Trim();
            return;
        }

        context.LinkageNote += $" | {note.Trim()}";
    }

    private static bool IsInBettingState(GameState state)
    {
        return state is GameState.PreFlopBetting
                        or GameState.FlopBetting
                        or GameState.TurnBetting
                        or GameState.RiverBetting;
    }

    private static LinkageArchetypeType ResolveLinkageArchetype(CharacterData data)
    {
        if (data == null) return LinkageArchetypeType.None;

        var source = $"{data.f_PositiveEffect} {data.f_CharacterName} {data.f_Dis} {data.f_CID}";
        source = source.ToLowerInvariant();

        if (ContainsAnyKeyword(source, ControlArchetypeKeywords))
            return LinkageArchetypeType.Control;
        if (ContainsAnyKeyword(source, BurstArchetypeKeywords))
            return LinkageArchetypeType.Burst;
        if (ContainsAnyKeyword(source, ComebackArchetypeKeywords))
            return LinkageArchetypeType.Comeback;

        var seed   = string.IsNullOrWhiteSpace(data.f_CID) ? data.f_CharacterName : data.f_CID;
        var hash   = StableHash(seed);
        var bucket = Mathf.Abs(hash % 3);
        return bucket switch
        {
            0 => LinkageArchetypeType.Control,
            1 => LinkageArchetypeType.Burst,
            _ => LinkageArchetypeType.Comeback
        };
    }

    private static bool ContainsAnyKeyword(string source, IEnumerable<string> keys)
    {
        if (string.IsNullOrWhiteSpace(source) || keys == null) return false;
        foreach (var key in keys)
        {
            if (string.IsNullOrWhiteSpace(key)) continue;
            if (source.Contains(key.ToLowerInvariant()))
                return true;
        }

        return false;
    }

    private static bool IsPreferredMagicForArchetype(string skillName, LinkageArchetypeType archetype)
    {
        if (string.IsNullOrWhiteSpace(skillName)) return false;
        return archetype switch
        {
            LinkageArchetypeType.Control  => ContainsAnyKeyword(skillName, ControlMagicPriority),
            LinkageArchetypeType.Burst    => ContainsAnyKeyword(skillName, BurstMagicPriority),
            LinkageArchetypeType.Comeback => ContainsAnyKeyword(skillName, ComebackMagicPriority),
            _                             => false
        };
    }

    private static float ScoreMagicTagSynergy(string skillName, bool hasInsight, bool hasPressure, bool hasChaos,
                                              bool   hasGuard)
    {
        if (string.IsNullOrWhiteSpace(skillName)) return 0f;

        var score = 0f;
        if (hasInsight && (string.Equals(skillName, "Clairvoyance",  StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(skillName, "LuckyBlessing", StringComparison.OrdinalIgnoreCase)))
            score += 1.25f;

        if (hasPressure && (string.Equals(skillName, "MindLock",            StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(skillName, "SpatialDisplacement", StringComparison.OrdinalIgnoreCase)))
            score += 1.15f;

        if (hasChaos && (string.Equals(skillName, "CursedTouch",       StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(skillName, "MisfortuneStrikes", StringComparison.OrdinalIgnoreCase)))
            score += 1.15f;

        if (hasGuard && (string.Equals(skillName, "DivineProtection",    StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(skillName, "ComebackMoment",      StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(skillName, "SpatialDisplacement", StringComparison.OrdinalIgnoreCase)))
            score += 1.2f;

        return score;
    }

    private static int StableHash(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;
        unchecked
        {
            var hash = 17;
            for (var i = 0; i < text.Length; i++)
                hash = hash * 31 + text[i];
            return hash;
        }
    }

    private void SyncRuleConfig()
    {
        var op = _gameOperation;
        if (op == null)
        {
            MaxMagicCardCount            = Math.Max(1, MaxMagicCardCount);
            MagicCardUsePerBettingTurn   = Math.Max(1, MagicCardUsePerBettingTurn);
            SmallJokerUsePerRoundLimit   = Math.Max(1, SmallJokerUsePerRoundLimit);
            BigJokerUsePerRoundLimit     = Math.Max(1, BigJokerUsePerRoundLimit);
            BigJokerBoostPerBattleLimit  = 1;
            SmallJokerEffectTriggerCount = Math.Max(1, SmallJokerEffectTriggerCount);
            BigJokerEffectTriggerCount   = Math.Max(1, BigJokerEffectTriggerCount);
            SmallJokerMomentumCost       = Math.Max(0, SmallJokerMomentumCost);
            BigJokerMomentumCost         = Math.Max(0, BigJokerMomentumCost);
            return;
        }

        MaxMagicCardCount            = Math.Max(1, op.MaxMagicCardCount);
        MagicCardUsePerBettingTurn   = Math.Max(1, op.MagicCardUsePerBettingTurn);
        SmallJokerUsePerRoundLimit   = Math.Max(1, op.SmallJokerUsePerRoundLimit);
        BigJokerUsePerRoundLimit     = Math.Max(1, op.BigJokerUsePerRoundLimit);
        BigJokerBoostPerBattleLimit  = 1;
        SmallJokerEffectTriggerCount = Math.Max(1, op.SmallJokerEffectTriggerCount);
        BigJokerEffectTriggerCount   = Math.Max(1, op.BigJokerEffectTriggerCount);
        SmallJokerMomentumCost       = Math.Max(0, op.SmallJokerMomentumCost);
        BigJokerMomentumCost         = Math.Max(0, op.BigJokerMomentumCost);
    }

    public void ApplySilenceNextRound(int rounds = 1)
    {
        if (rounds <= 0) return;
        SilenceRoundsPending = Math.Max(SilenceRoundsPending, rounds);
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public void ApplyLuckyMomentNextRound()
    {
        LuckyMomentPending = true;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public void ApplyLockedGameNextRound()
    {
        LockedGamePending = true;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public void ApplySkipNextTurn()
    {
        SkipNextTurnPending = true;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public void ApplyForceNextDiceBad()
    {
        ForceNextDiceBadPending = true;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public bool ConsumeForceNextDiceBad()
    {
        if (!ForceNextDiceBad && !ForceNextDiceBadPending) return false;
        ForceNextDiceBad        = false;
        ForceNextDiceBadPending = false;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return true;
    }

    public void ApplyLoseVision()
    {
        LoseVisionPending = true;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public bool ConsumeLoseVision()
    {
        if (!LoseVision && !LoseVisionPending) return false;
        LoseVision        = false;
        LoseVisionPending = false;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return true;
    }

    private bool ExecuteMagicCard(SkillData skillData)
    {
        if (skillData == null || Self == null) return false;

        var skill = SkillLibrary.GenSKillByCellName(skillData);
        if (skill == null)
        {
            Debug.LogWarning($"{CharacterName} failed to use magic card. Skill class not found: {skillData.f_SkillName}");
            return ApplyMagicFallback(skillData, "missing_skill_impl");
        }

        skill.Setup(skillData, Self, GlobalEventCenter);

        var linkageTriggered = TryConsumeAnyLinkageTag(out var consumedTag);
        var momentumDelta    = 0;
        if (linkageTriggered && TryGainMomentum(1, $"MagicLinkage({consumedTag})", true))
            momentumDelta += 1;

        SkillFlow.EmitCardPlayStart(CardType.Magic, Self, targetCharacter: Self.Enemy);
        var magicContext = SkillFlow.EmitCardSpecificTiming(CardType.Magic, Self, targetCharacter: Self.Enemy);
        if (magicContext != null)
        {
            magicContext.LinkageTriggered   = linkageTriggered;
            magicContext.ConsumedLinkageTag = linkageTriggered ? consumedTag : LinkageTagType.None;
            magicContext.MomentumDelta      = momentumDelta;
            magicContext.LinkageNote = linkageTriggered
                                           ? $"Magic consumes {consumedTag}"
                                           : "Linkage miss: no tag to consume";
        }

        ApplyArchetypeMagicBonus(linkageTriggered, consumedTag, magicContext);

        if (!linkageTriggered)
            GlobalUIManager.I?.gamePanel_InGame?.BetDis?.PushExternalToast("Linkage miss: no tag to consume.");

        try
        {
            skill.Trigger(magicContext);
            SkillFlow.EmitCardPlayEnd(CardType.Magic, Self, targetCharacter: Self.Enemy);
            skill.TriggerEnd();
            return true;
        }
        catch (Exception e)
        {
        Debug.LogWarning($"{CharacterName} magic card exception: {e.Message}");
            return ApplyMagicFallback(skillData, $"runtime_exception:{e.GetType().Name}");
        }
    }

    private static bool IsMagicSkillExecutable(SkillData skillData)
    {
        return skillData != null                                 &&
               !string.IsNullOrWhiteSpace(skillData.f_SkillName) &&
               SkillLibrary.HasSkillImplementation(skillData);
    }

    private int PruneInvalidMagicCards()
    {
        if (MagicCards == null || MagicCards.Count == 0)
            return 0;

        var removed = 0;
        for (var i = MagicCards.Count - 1; i >= 0; i--)
        {
            if (IsMagicSkillExecutable(MagicCards[i]))
                continue;

            removed++;
            MagicCards.RemoveAt(i);
        }

        if (removed <= 0)
            return 0;

        Debug.LogWarning($"{CharacterName} cleaned up {removed} invalid magic cards.");
        GlobalUIManager.I?.gamePanel_InGame?.RequestRefresh();
        return removed;
    }

    private static List<SkillData> BuildExecutableMagicPool(List<SkillData> source)
    {
        var result = new List<SkillData>();
        if (source == null || source.Count == 0)
            return result;

        for (var i = 0; i < source.Count; i++)
        {
            var skillData = source[i];
            if (!IsMagicSkillExecutable(skillData))
                continue;
            result.Add(skillData);
        }

        return result;
    }

    private bool ApplyMagicFallback(SkillData skillData, string reason)
    {
        var gained    = TryGainMomentum(1, $"MagicFallback:{reason}", true);
        var tagged    = TryAddLinkageTag(LinkageTagType.Guard);
        var skillName = skillData?.f_SkillName ?? "<null>";
        var seeded    = false;
        if (!string.IsNullOrWhiteSpace(reason) &&
            (reason.StartsWith("missing_skill_impl", StringComparison.OrdinalIgnoreCase) ||
             reason.StartsWith("runtime_exception", StringComparison.OrdinalIgnoreCase)  ||
             reason.StartsWith("execute_failed", StringComparison.OrdinalIgnoreCase)))
        {
            seeded = TryAddRandomMagicCard();
        }

        if (gained || tagged)
            GlobalUIManager.I?.gamePanel_InGame?.BetDis?.PushExternalToast("Magic fallback: +1M / +GRD");
        Debug.LogWarning($"{CharacterName} magic card downgrade applied ({skillName}), reason={reason}, gainM={gained}, gainTag={tagged}, seededMagic={seeded}");
        return true;
    }

    private bool ApplyJokerFallback(JokerKind kind, SkillTriggerContext context, string reason)
    {
        var fallbackMomentum = kind == JokerKind.Big ? 2 : 1;
        var fallbackTag      = kind == JokerKind.Big ? LinkageTagType.Pressure : LinkageTagType.Insight;
        var gained           = TryGainMomentum(fallbackMomentum, $"{kind}JokerFallback:{reason}", true);
        var tagged           = TryAddLinkageTag(fallbackTag);
        var seeded           = false;
        if (!string.IsNullOrWhiteSpace(reason) &&
            (reason.StartsWith("no_executable_magic", StringComparison.OrdinalIgnoreCase) ||
             reason.StartsWith("execute_failed", StringComparison.OrdinalIgnoreCase)))
        {
            seeded = TryAddRandomMagicCard();
        }

        if (gained)
            MarkContextMomentumDelta(context, fallbackMomentum);
        if (tagged)
            MarkContextProducedTag(context, fallbackTag);
        AppendContextLinkageNote(context, $"Fallback:{reason}");

        if (gained || tagged)
        {
            var toast = kind == JokerKind.Big
                            ? "Big Joker fallback: +2M / +PRS"
                            : "Small Joker fallback: +1M / +INS";
            GlobalUIManager.I?.gamePanel_InGame?.BetDis?.PushExternalToast(toast);
        }

        Debug.LogWarning($"{CharacterName} joker {kind} downgrade applied, reason={reason}, gainM={gained}, gainTag={tagged}, seededMagic={seeded}");
        return true;
    }

    private void ApplyArchetypeMagicBonus(bool                linkageTriggered, LinkageTagType consumedTag,
                                          SkillTriggerContext context)
    {
        if (!linkageTriggered) return;

        switch (LinkageArchetype)
        {
            case LinkageArchetypeType.Control when consumedTag == LinkageTagType.Insight:
                if (TryAddLinkageTag(LinkageTagType.Insight))
                    MarkContextProducedTag(context, LinkageTagType.Insight);
                if (TryGainMomentum(1, "ControlMagic", true))
                    MarkContextMomentumDelta(context, 1);
                AppendContextLinkageNote(context, "Control chain: INS retained (+1M).");
                return;
            case LinkageArchetypeType.Burst when consumedTag == LinkageTagType.Pressure:
                if (TryAddLinkageTag(LinkageTagType.Pressure))
                    MarkContextProducedTag(context, LinkageTagType.Pressure);
                NextDiceBonus += 1;
                AppendContextLinkageNote(context, "Burst chain: PRS retained, next dice +1.");
                return;
            case LinkageArchetypeType.Comeback
                when consumedTag == LinkageTagType.Guard || consumedTag == LinkageTagType.Chaos:
                if (!IsBehindByRatio()) return;
                if (TryGainMomentum(1, "ComebackMagic", true))
                    MarkContextMomentumDelta(context, 1);
                if (TryAddLinkageTag(LinkageTagType.Guard))
                    MarkContextProducedTag(context, LinkageTagType.Guard);
                AppendContextLinkageNote(context, "Comeback chain: stabilize with GRD (+1M).");
                return;
            default:
                return;
        }
    }

    // 修改筹码数（下注、结算等增减筹码时使用）
    // delta为变更值，可正可负，筹码不会低于0
    private void ModifyChips(int delta)
    {
        var oldChips = Chips;
        Chips += delta;
        if (Chips < 0) Chips = 0;
        var actualDelta      = Chips - oldChips; // 实际变化量

        Debug.Log($"ModifyChips called on {CharacterName}: delta={delta}, oldChips={oldChips}, newChips={Chips}, actualDelta={actualDelta}");

        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    // 新回合重置手牌和积分

    private void AddChips(int delta)
    {
        Chips += delta;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public int CommitBet(int amount)
    {
        if (amount <= 0 || Chips <= 0) return 0;

        var paid = Math.Min(amount, Chips);
        Chips             -= paid;
        CurrentBet        += paid;
        RoundContribution += paid;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return paid;
    }

    private void ResetForNewRound()
    {
        SelfSaveData.Score = 0;
        MarkSaveDirty();
        HasActed = ActionType is ActionType.Fold or ActionType.AllIn ||
                   Enemy.ActionType is ActionType.Fold;
        CurrentBet = 0;
    }

    private void SetCurrentDice(List<DiceAttribute> dice)
    {
        dicePackger.Clear();
        var saveDice = Self.IsPlayer
                           ? DataStream.I.PlayerSaveData.DiceInHand
                           : DataStream.I.NpcSaveData.DiceInHand;
        saveDice.Clear();
        MarkSaveDirty();

        if (dice == null || dice.Count == 0)
        {
            GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
            return;
        }

        foreach (var o in dice)
        {
            if (o == null) continue;
            dicePackger.Add(o);
            DataStream.I.AddCharacterDice(Self.IsPlayer, o);
        }

        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public bool RemoveCardFromHand(CardAttribute cardAttribute, bool destroyVisual = true)
    {
        if (cardAttribute == null) return false;
        if (!HandCards.Remove(cardAttribute)) return false;

        var tupleIndex =
            allCardsState.FindIndex(o => o.suit == cardAttribute.Suit && o.number == cardAttribute.NumberInt);
        if (tupleIndex >= 0)
            allCardsState.RemoveAt(tupleIndex);

        var saveIndex =
            SelfSaveData.CardInHand.FindIndex(o => o.Suits  == cardAttribute.Suit &&
                                                   o.Number == cardAttribute.NumberInt);
        if (saveIndex >= 0)
        {
            SelfSaveData.CardInHand.RemoveAt(saveIndex);
            MarkSaveDirty();
        }

        if (destroyVisual && cardAttribute.Parent != null)
        {
            if (cardAttribute.Parent.box != null)
            {
                cardAttribute.Parent.box.cell = null;
                cardAttribute.Parent.box.Hide();
            }

            OBJAnimationUtil.RemoveCard(cardAttribute.Parent);
            PoolManager.Recycle(cardAttribute.Parent);
        }

        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return true;
    }

    public void ClearHandCards(bool destroyVisual = true)
    {
        if (destroyVisual)
            foreach (var card in HandCards)
                if (card?.Parent != null)
                {
                    if (card.Parent.box != null)
                    {
                        card.Parent.box.cell = null;
                        card.Parent.box.Hide();
                    }

                    OBJAnimationUtil.RemoveCard(card.Parent);
                    PoolManager.Recycle(card.Parent);
                }

        HandCards.Clear();
        allCardsState.Clear();
        SelfSaveData.CardInHand.Clear();
        MarkSaveDirty();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public void SyncHandStateFromCards()
    {
        allCardsState.Clear();
        SelfSaveData.CardInHand.Clear();
        foreach (var card in HandCards)
        {
            if (card == null) continue;
            allCardsState.Add((card.Suit, card.NumberInt));
            SelfSaveData.CardInHand.Add(new SaveSystemClass.CardInHand
            {
                Suits  = card.Suit,
                Number = card.NumberInt
            });
        }

        MarkSaveDirty();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public int RollbackBet(int amount)
    {
        if (amount <= 0) return 0;

        var rollback = Math.Min(amount, CurrentBet);
        if (rollback <= 0) return 0;

        CurrentBet        =  Math.Max(0, CurrentBet        - rollback);
        RoundContribution =  Math.Max(0, RoundContribution - rollback);
        Chips             += rollback;
        LastBetAmount     =  Math.Max(0, LastBetAmount - rollback);
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return rollback;
    }

    private void NewTurnReset()
    {
        Debug.Log($"{CharacterName} resetting attributes for new round...");
        var activateLuckyMoment = LuckyMomentPending;
        var activateLockedGame  = LockedGamePending;
        LuckyMomentPending = false;
        LockedGamePending  = false;
        HandCards.Clear();
        allCardsState.Clear();
        if (SelfSaveData != null)
        {
            SelfSaveData.CardInHand.Clear();
            SelfSaveData.Score = 0;
            MarkSaveDirty();
        }

        ActionType              = ActionType.None;
        HasActed                = false;
        CurrentBet              = 0;
        RoundContribution       = 0;
        HasUsedDice             = false;
        IsFirstDiceInRound      = true;
        OpeningArcanaBonusGiven = false;
        FutureGlimpseTriggered  = false;

        // 重置技能状态
        if (SilenceRoundsRemaining > 0)
            SilenceRoundsRemaining = Math.Max(0, SilenceRoundsRemaining - 1);
        if (SilenceRoundsPending > 0)
        {
            SilenceRoundsRemaining = Math.Max(SilenceRoundsRemaining, SilenceRoundsPending);
            SilenceRoundsPending   = 0;
        }

        IsSilenced                   = SilenceRoundsRemaining > 0;
        IsImmuneToNegativeMagic      = false;
        IsSkipNextTurn               = false;
        ForceNextDiceBad             = false;
        ConvertBadToGood             = false;
        AllDiceBadThisRound          = false;
        LuckBonus                    = 0;
        RaiseLimitMultiplier         = 1.0f;
        IsLuckyMoment                = activateLuckyMoment;
        OnlyCall                     = false;
        LockedGame                   = activateLockedGame;
        LoseVision                   = false;
        NextDiceBonus                = 0;
        LastBetAmount                = 0;
        SmallJokerCharges            = 0;
        BigJokerCharges              = 0;
        SmallJokerUsedThisRoundCount = 0;
        BigJokerUsedThisRoundCount   = 0;
        SetBigJokerBoostUsedThisBattleCount(0);
        MagicUsedThisBettingTurn = 0;
        ResetLinkageForNewRound();
        SyncRuleConfig();

        GlobalEventCenter.CharacterAfterNewTurnReset.Invoke();
    }

    protected sealed override void EventListener()
    {
        if (_listenerBound) return;
        _listenerBound = true;
        GlobalEventCenter.CharacterNewTurnReset.AddListener(NewTurnReset);
        Event.CharacterAddChips.AddListener(AddChips);
        Event.CharacterModifyChips.AddListener(ModifyChips);
        Event.CharacterResetForNewRound.AddListener(ResetForNewRound);
        Event.CharacterSetCurrentDice.AddListener(SetCurrentDice);
        Event.CharacterBet.AddListener(Bet);
        Event.CharacterAddCardToHand.AddListener(AddCardToHand);
        Event.CharacterUseDice.AddListener(UseDice);
    }

    public void UnbindListeners()
    {
        if (!_listenerBound) return;
        _listenerBound = false;

        var global = DataStream.I?.EventCenter;
        if (global != null)
            global.CharacterNewTurnReset.RemoveListener(NewTurnReset);

        var evt = Self?.Event;
        if (evt == null) return;
        evt.CharacterAddChips.RemoveListener(AddChips);
        evt.CharacterModifyChips.RemoveListener(ModifyChips);
        evt.CharacterResetForNewRound.RemoveListener(ResetForNewRound);
        evt.CharacterSetCurrentDice.RemoveListener(SetCurrentDice);
        evt.CharacterBet.RemoveListener(Bet);
        evt.CharacterAddCardToHand.RemoveListener(AddCardToHand);
        evt.CharacterUseDice.RemoveListener(UseDice);
    }
}
