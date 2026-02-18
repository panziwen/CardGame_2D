using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 角色数据包，管理如筹码、手牌、积分等基础信息
public class CharacterAttribute : BaseSystem
{
    public  EventCenter                    Event => Self.Event;
    private CharacterData                  _characterData;  
    public  string                         CharacterName;       // 角色名称（例如"Player1"、"AI1"）
    public  List<DiceAttribute>            dicePackger = new(); // 骰子
    public  CharacterAttribute             Enemy;               // 当前正在下注筹码数
    public  List<CardAttribute>            HandCards = new();   // 当前手牌列表
    public  List<SkillData>                MagicCards = new();  // 当前持有魔法卡
    public  bool                           HasUsedDice;         // 
    public  bool                           HasActed;            // 当前回合是否已行动
    public  ActionType                     ActionType;
    public  Character                      Self;
    public  AILevel                        AILevel = AILevel.Junior;
    public  CharacterData                  Data => Self?.Data;
    public  List<(Suits suit, int number)> allCardsState = new();
    public  int                            WantToBet;
    
    // 技能状态位
    public bool IsSilenced;               // 沉默状态：无法使用魔法卡
    public int  SilenceRoundsPending;     // 将在后续回合生效的沉默层数
    public int  SilenceRoundsRemaining;   // 当前回合剩余沉默层数
    public bool IsImmuneToNegativeMagic;  // 神圣庇护：不受负面魔法卡影响
    public bool IsSkipNextTurn;           // 封锁思维：跳过下一轮行动
    public bool SkipNextTurnPending;      // 封锁思维：下一个行动回合待生效
    public bool ForceNextDiceBad;         // 诅咒之触：下一次骰子必为坏事
    public bool ForceNextDiceBadPending;  // 诅咒之触：待在下一次掷骰时生效
    public bool ConvertBadToGood;         // 祝福之光：坏事骰面转化为好事
    public int  LuckBonus;                // 幸运加持/鼓舞人心：本轮掷骰增加或全体运气加成
    public int  LastBetAmount;            // 错位时空：记录上一次下注金额以供回溯
    public bool IsFirstDiceInRound = true; // HotHand: 每局第一次掷骰标志
    public bool OpeningArcanaBonusGiven;   // OpeningArcana: 每局开始额外魔法牌是否已发放
    public float RaiseLimitMultiplier = 1.0f; // DesperationRaise: 下注限额倍率
    public bool FutureGlimpseTriggered;    // FutureGlimpse: 本局是否触发了窥视
    public float MisfortuneImmunityRate = 0f; // MisfortuneImmunity: 负面免除概率
    public int ExtraJokerCount;           // BonusJoker: 每局额外鬼牌数
    public bool CanRewriteFate;           // FateRewrite: 是否可以使用命运重写
    public bool CanExchangeLife;          // LifeExchange: 是否可以使用生命交换
    public float StealProbability;        // PickpocketRoll: 偷取概率

    public int  NextDiceBonus;            // DoubleDiceLuck: 下次掷骰结果加1
    public bool IsLuckyMoment;            // LuckyMoment: 下一轮下注不受底注限制
    public bool LuckyMomentPending;       // LuckyMoment: 下回合待生效
    public bool OnlyCall;                 // MissedOpportunity: 只能跟注
    public bool LockedGame;               // LockedGame: 下一轮必须放弃手牌
    public bool LockedGamePending;        // LockedGame: 下回合待生效
    public bool LoseVision;               // LoseVision: 无法查看下一张公共牌
    public bool LoseVisionPending;        // LoseVision: 待在下一张公共牌翻开时生效
    private bool _listenerBound;

    public SaveSystemClass.CharacterSaveData SelfSaveData =>
        IsPlayer ? DataStream.I.PlayerSaveData : DataStream.I.NpcSaveData;

    public bool IsPlayer => Self.IsPlayer; // 是否是玩家本身

    public int CurrentBet { get; private set; }
    public int MaxMagicCardCount { get; private set; } = 3;

    public int Chips
    {
        get => SelfSaveData.Chips;
        set => SelfSaveData.Chips = value;
    }

    public int DiceCount => dicePackger.Count; // 当前积分（用于累计得分或升级）
    public int MagicCardCount => MagicCards.Count;

    // 初始化角色属性（创建角色或新游戏开始时调用）
    public void Init(CharacterData characterData, Character self)
    {
        Self           = self;
        _characterData = characterData;
        CharacterName  = _characterData.f_CharacterName;
        HandCards.Clear();
        MagicCards.Clear();
        SelfSaveData.Score = 0;
        EventListener();
        Debug.Log($"{Self.CType.ToString()},角色属性初始化完毕");
        Debug.Log($"角色名字:{characterData.f_CharacterName}");
        Debug.Log($"角色资产:{characterData.f_Chips}");
        Debug.Log($"角色能力:{characterData.f_Dis}");
    }

    public void Init(SaveSystemClass.CharacterSaveData characterSaveData)
    {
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
            if (HandCards.Contains(card.Attribute) == false)
            {
                HandCards.Add(card.Attribute);
                allCardsState.Add((card.Attribute.Suit, card.Attribute.NumberInt));
                card.owner = IsPlayer ? BelongTo.Player : BelongTo.Npc;
                DataStream.I.SetCardInHand(card.Attribute);
                if (card.owner == BelongTo.Npc)
                {
                    card.transform.rotation = Quaternion.Euler(0, 0, 180);
                }
            }
            else
            {
                Debug.LogException(new Exception("抽到了一张重复的卡"));
            }
        }
        else
        {
            Debug.LogException(new Exception("传入的卡牌为空,请假查生成卡牌的代码"));
        }
    }

    private void Bet()
    {
        if (IsPlayer)
        {
            GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingPanel);
        }
        else
            GlobalEventCenter.AIBet.Invoke(Self);
    }

    private void UseDice()
    {
        if (HasUsedDice) return;
        if (IsPlayer)
        {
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
        Debug.Log($"{CharacterName}正在使用骰子: {dice.Sides}面");
        DataStream.I.RemoveCharacterDice(IsPlayer, dice);
        dicePackger.Remove(dice);
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        dice.InitDice(Self);
        // 骰子使用后可能产生效果，比如改变手牌、增加点数等
        GlobalEventCenter.TableGetUsedDice.Invoke(new List<DiceAttribute> { dice });
    }

    public bool TryAddRandomMagicCard()
    {
        if (DBTool.AllMagicSkillSkillData == null || DBTool.AllMagicSkillSkillData.Count == 0)
            return false;

        return TryAddMagicCard(DBTool.AllMagicSkillSkillData.GetRandomElement());
    }

    public bool TryAddMagicCard(SkillData skillData)
    {
        if (skillData == null) return false;
        if (MagicCards.Count >= MaxMagicCardCount)
        {
            Debug.Log($"{CharacterName} 魔法卡已满({MagicCards.Count}/{MaxMagicCardCount})，无法获得 {skillData.f_SkillName}");
            return false;
        }

        MagicCards.Add(skillData);
        Debug.Log($"{CharacterName} 获得魔法卡: {skillData.f_SkillName} ({MagicCards.Count}/{MaxMagicCardCount})");
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return true;
    }

    public bool TryUseMagicCard(int index = 0)
    {
        if (Self == null) return false;
        if (ActionType is ActionType.Fold or ActionType.AllIn) return false;
        if (IsSilenced) return false;
        if (MagicCards.Count == 0) return false;

        if (index < 0 || index >= MagicCards.Count)
            index = 0;

        var skillData = MagicCards[index];
        MagicCards.RemoveAt(index);

        if (ExecuteMagicCard(skillData) == false)
        {
            MagicCards.Insert(index, skillData);
            return false;
        }

        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return true;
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
            Debug.LogWarning($"{CharacterName} 使用魔法卡失败，未找到技能类: {skillData.f_SkillName}");
            return false;
        }

        skill.Setup(skillData, Self, GlobalEventCenter);

        // Mirror the timing sequence used by CardCell.PushCard for magic cards.
        GlobalEventCenter.OnAnyCardPlayed.Invoke();
        var cardContext = SkillTriggerContext.Create(TriggerTiming.OnCardPlayed, SkillSourceType.Card, Self);
        cardContext.TargetCharacter = Self.Enemy;
        GlobalEventCenter.OnSkillTrigger.Invoke(cardContext);

        GlobalEventCenter.OnMagicCardPlayed.Invoke();
        var magicContext = SkillTriggerContext.Create(TriggerTiming.OnMagicCardPlayed, SkillSourceType.MagicCard, Self);
        magicContext.TargetCharacter = Self.Enemy;
        GlobalEventCenter.OnSkillTrigger.Invoke(magicContext);
        skill.Trigger(magicContext);

        GlobalEventCenter.OnAnyCardPlayedEnd.Invoke();
        var endContext = SkillTriggerContext.Create(TriggerTiming.OnMagicCardPlayedEnd, SkillSourceType.MagicCard, Self);
        endContext.TargetCharacter = Self.Enemy;
        GlobalEventCenter.OnSkillTrigger.Invoke(endContext);
        skill.TriggerEnd();
        GlobalEventCenter.OnMagicCardPlayedEnd.Invoke();
        return true;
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

        // 如果是下注（减少筹码），CurrentBet 增加实际减少的数量
        if (actualDelta < 0)
        {
            CurrentBet += -actualDelta;
            Debug.Log($"Updated CurrentBet for {CharacterName}: CurrentBet={CurrentBet}");
        }

        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    // 新回合重置手牌和积分

    private void AddChips(int delta)
    {
        Chips += delta;
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    private void ResetForNewRound()
    {
        SelfSaveData.Score = 0;
        HasActed = (ActionType is ActionType.Fold or ActionType.AllIn) ||
                   (Enemy.ActionType is ActionType.Fold);
        CurrentBet = 0;
    }

    private void SetCurrentDice(List<DiceAttribute> dice)
    {
        dicePackger.Clear();
        var saveDice = Self.IsPlayer
                           ? DataStream.I.PlayerSaveData.DiceInHand
                           : DataStream.I.NpcSaveData.DiceInHand;
        saveDice.Clear();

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

        var tupleIndex = allCardsState.FindIndex(o => o.suit == cardAttribute.Suit && o.number == cardAttribute.NumberInt);
        if (tupleIndex >= 0)
            allCardsState.RemoveAt(tupleIndex);

        var saveIndex = SelfSaveData.CardInHand.FindIndex(o => o.Suits == cardAttribute.Suit && o.Number == cardAttribute.NumberInt);
        if (saveIndex >= 0)
            SelfSaveData.CardInHand.RemoveAt(saveIndex);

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
        {
            foreach (var card in HandCards)
            {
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
            }
        }

        HandCards.Clear();
        allCardsState.Clear();
        SelfSaveData.CardInHand.Clear();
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

        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    public int RollbackBet(int amount)
    {
        if (amount <= 0) return 0;

        var rollback = Math.Min(amount, CurrentBet);
        if (rollback <= 0) return 0;

        CurrentBet = Math.Max(0, CurrentBet - rollback);
        Chips     += rollback;
        LastBetAmount = Math.Max(0, LastBetAmount - rollback);
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
        return rollback;
    }

    private void NewTurnReset()
    {
        Debug.Log($"{CharacterName} 正在重置新回合属性...");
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
        }

        ActionType  = ActionType.None;
        HasActed    = false;
        CurrentBet  = 0;
        HasUsedDice = false;
        IsFirstDiceInRound = true;
        OpeningArcanaBonusGiven = false;
        FutureGlimpseTriggered = false;

        // 重置技能状态
        if (SilenceRoundsRemaining > 0)
            SilenceRoundsRemaining = Math.Max(0, SilenceRoundsRemaining - 1);
        if (SilenceRoundsPending > 0)
        {
            SilenceRoundsRemaining = Math.Max(SilenceRoundsRemaining, SilenceRoundsPending);
            SilenceRoundsPending = 0;
        }

        IsSilenced = SilenceRoundsRemaining > 0;
        IsImmuneToNegativeMagic = false;
        IsSkipNextTurn = false;
        ForceNextDiceBad = false;
        ConvertBadToGood = false;
        LuckBonus = 0;
        RaiseLimitMultiplier = 1.0f;
        IsLuckyMoment = activateLuckyMoment;
        OnlyCall = false;
        LockedGame = activateLockedGame;
        LoseVision = false;
        NextDiceBonus = 0;
        LastBetAmount = 0;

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
}
