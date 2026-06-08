
public class SkillTriggerContext
{
    public TriggerTiming   Timing              { get; set; } = TriggerTiming.None;
    public SkillSourceType SourceType          { get; set; } = SkillSourceType.None;
    public Character       SourceCharacter     { get; set; }
    public Character       TargetCharacter     { get; set; }
    public CardCell        SourceCard          { get; set; }
    public PokerData       BurnedCard          { get; set; }
    public DiceSkill       DiceSkill           { get; set; }
    public JokerKind       JokerKind           { get; set; } = JokerKind.None;
    public ActionType      BettingAction       { get; set; } = ActionType.None;
    public GameState       GameState           { get; set; } = GameState.NotStarted;
    public bool            LinkageTriggered    { get; set; }
    public LinkageTagType  ProducedLinkageTag  { get; set; } = LinkageTagType.None;
    public LinkageTagType  ConsumedLinkageTag  { get; set; } = LinkageTagType.None;
    public int             MomentumDelta       { get; set; }
    public string          LinkageNote         { get; set; } = string.Empty;
    public int             EffectDispatchCount { get; set; }

    // ── Pre-Action / 技能拦截下注支持 ──

    /// <summary>
    /// 改判动作：技能可要求把当前下注动作改为其他动作。
    /// 例如 Call → Raise，Check → Fold 等。
    /// null 表示不改变。
    /// </summary>
    public ActionType? OverrideAction { get; set; }

    /// <summary>
    /// 改判时的下注金额（仅 Raise/AllIn 需要）。
    /// null 表示使用默认金额。
    /// </summary>
    public int? OverrideAmount { get; set; }

    /// <summary>
    /// 阻断：设为 true 时禁止当前动作，发射方降级处理。
    /// </summary>
    public bool BlockAction { get; set; }

    /// <summary>
    /// 下注金额倍率。技能可在 BeforeBettingAction 中设置此值来修改加注额。
    /// 默认 1.0f，DesperationRaise 设为 1.2f。
    /// </summary>
    public float BettingAmountMultiplier { get; set; } = 1f;

    private CharacterAttribute ResolveLinkageOwner(Character preferred = null)
    {
        if (preferred?.Attribute       != null) return preferred.Attribute;
        if (SourceCharacter?.Attribute != null) return SourceCharacter.Attribute;
        return TargetCharacter?.Attribute;
    }

    public bool HasLinkageTag(LinkageTagType tag, Character preferred = null)
    {
        return ResolveLinkageOwner(preferred)?.HasLinkageTag(tag) ?? false;
    }

    public bool AddLinkageTag(LinkageTagType tag, Character preferred = null)
    {
        var owner = ResolveLinkageOwner(preferred);
        if (owner == null) return false;
        var ok = owner.TryAddLinkageTag(tag);
        if (!ok) return false;

        LinkageTriggered = true;
        if (ProducedLinkageTag == LinkageTagType.None)
            ProducedLinkageTag = tag;
        return true;
    }

    public bool ConsumeLinkageTag(LinkageTagType tag, Character preferred = null)
    {
        var owner = ResolveLinkageOwner(preferred);
        if (owner == null) return false;
        var ok = owner.TryConsumeLinkageTag(tag);
        if (ok)
        {
            LinkageTriggered   = true;
            ConsumedLinkageTag = tag;
        }

        return ok;
    }

    public bool TryGainMomentum(int amount, string reason = "", Character preferred = null, bool ignoreRoundCap = false)
    {
        var ok = ResolveLinkageOwner(preferred)?.TryGainMomentum(amount, reason, ignoreRoundCap) ?? false;
        if (ok)
        {
            LinkageTriggered =  true;
            MomentumDelta    += amount;
        }

        return ok;
    }

    public bool TrySpendMomentum(int amount, string reason = "", Character preferred = null)
    {
        var ok = ResolveLinkageOwner(preferred)?.TrySpendMomentum(amount, reason) ?? false;
        if (ok)
        {
            LinkageTriggered =  true;
            MomentumDelta    -= amount;
        }

        return ok;
    }

    public static SkillTriggerContext Create(TriggerTiming timing, SkillSourceType sourceType = SkillSourceType.None,
                                             Character     sourceCharacter = null)
    {
        var gameState = DataStream.I != null ? DataStream.I.CurrentState : GameState.NotStarted;
        return new SkillTriggerContext
        {
            Timing          = timing,
            SourceType      = sourceType,
            SourceCharacter = sourceCharacter,
            GameState       = gameState
        };
    }

    public SkillTriggerContext Clone()
    {
        return new SkillTriggerContext
        {
            Timing              = Timing,
            SourceType          = SourceType,
            SourceCharacter     = SourceCharacter,
            TargetCharacter     = TargetCharacter,
            SourceCard          = SourceCard,
            BurnedCard          = BurnedCard,
            DiceSkill           = DiceSkill,
            JokerKind           = JokerKind,
            BettingAction       = BettingAction,
            GameState           = GameState,
            LinkageTriggered    = LinkageTriggered,
            ProducedLinkageTag  = ProducedLinkageTag,
            ConsumedLinkageTag  = ConsumedLinkageTag,
            MomentumDelta       = MomentumDelta,
            LinkageNote         = LinkageNote,
            EffectDispatchCount = EffectDispatchCount,
            OverrideAction      = OverrideAction,
            OverrideAmount      = OverrideAmount,
            BlockAction         = BlockAction,
            BettingAmountMultiplier = BettingAmountMultiplier
        };
    }
}

public static class SkillFlow
{
    private static EventCenter GlobalEventCenter => DataStream.I?.EventCenter;

    public static SkillTriggerContext EmitSkillTiming(
        TriggerTiming   timing,
        SkillSourceType sourceType      = SkillSourceType.None,
        Character       sourceCharacter = null,
        Character       targetCharacter = null,
        CardCell        sourceCard      = null,
        DiceSkill       diceSkill       = null,
        JokerKind       jokerKind       = JokerKind.None,
        ActionType      bettingAction   = ActionType.None,
        PokerData       burnedCard      = null)
    {
        var eventCenter = GlobalEventCenter;
        if (eventCenter == null) return null;

        var context = SkillTriggerContext.Create(timing, sourceType, sourceCharacter);
        context.TargetCharacter = targetCharacter ?? sourceCharacter?.Enemy;
        context.SourceCard      = sourceCard;
        context.DiceSkill       = diceSkill;
        context.JokerKind       = jokerKind;
        context.BettingAction   = bettingAction;
        context.BurnedCard      = burnedCard;
        if (DataStream.I != null)
            context.GameState = DataStream.I.CurrentState;

        eventCenter.OnSkillTrigger.Invoke(context);
        if (context.EffectDispatchCount == 0 && HasLinkagePayload(context))
            eventCenter.OnSkillEffect.Invoke(context);
        return context;
    }

    private static bool HasLinkagePayload(SkillTriggerContext context)
    {
        if (context == null) return false;
        return context.LinkageTriggered                          ||
               context.ProducedLinkageTag != LinkageTagType.None ||
               context.ConsumedLinkageTag != LinkageTagType.None ||
               context.MomentumDelta      != 0                   ||
               !string.IsNullOrWhiteSpace(context.LinkageNote);
    }

    public static void EmitCardPlayStart(CardType  cardType, Character sourceCharacter, CardCell sourceCard = null,
                                         Character targetCharacter = null, JokerKind jokerKind = JokerKind.None)
    {
        var eventCenter = GlobalEventCenter;
        if (eventCenter == null) return;

        eventCenter.OnAnyCardPlayed.Invoke();
        EmitSkillTiming(TriggerTiming.OnCardPlayed, SkillSourceType.Card, sourceCharacter, targetCharacter, sourceCard,
                        jokerKind: jokerKind);
        InvokeCardLifecycleEvent(cardType, false);
    }

    public static void EmitCardPlayEnd(CardType  cardType, Character sourceCharacter, CardCell sourceCard = null,
                                       Character targetCharacter = null, JokerKind jokerKind = JokerKind.None)
    {
        var eventCenter = GlobalEventCenter;
        if (eventCenter == null) return;

        eventCenter.OnAnyCardPlayedEnd.Invoke();

        var endTiming = cardType switch
        {
            CardType.Magic => TriggerTiming.OnMagicCardPlayedEnd,
            CardType.Joker => TriggerTiming.OnJokerCardPlayedEnd,
            _              => TriggerTiming.None
        };

        if (endTiming != TriggerTiming.None)
            EmitSkillTiming(endTiming, ResolveCardSourceType(cardType), sourceCharacter, targetCharacter, sourceCard,
                            jokerKind: jokerKind);

        InvokeCardLifecycleEvent(cardType, true);
    }

    public static SkillTriggerContext EmitCardSpecificTiming(CardType  cardType, Character sourceCharacter,
                                                             CardCell  sourceCard      = null,
                                                             Character targetCharacter = null,
                                                             JokerKind jokerKind       = JokerKind.None)
    {
        var timing = cardType switch
        {
            CardType.Magic => TriggerTiming.OnMagicCardPlayed,
            CardType.Joker => TriggerTiming.OnJokerCardPlayed,
            _              => TriggerTiming.None
        };

        if (timing == TriggerTiming.None) return null;

        return EmitSkillTiming(timing, ResolveCardSourceType(cardType), sourceCharacter, targetCharacter, sourceCard,
                               jokerKind: jokerKind);
    }

    private static SkillSourceType ResolveCardSourceType(CardType cardType)
    {
        return cardType switch
        {
            CardType.Magic => SkillSourceType.MagicCard,
            CardType.Joker => SkillSourceType.Joker,
            _              => SkillSourceType.Card
        };
    }

    private static void InvokeCardLifecycleEvent(CardType cardType, bool isEnd)
    {
        var eventCenter = GlobalEventCenter;
        if (eventCenter == null) return;

        switch (cardType)
        {
            case CardType.Poker:
                if (isEnd) eventCenter.OnPokerCardPlayedEnd.Invoke();
                else eventCenter.OnPokerCardPlayed.Invoke();
                return;
            case CardType.Magic:
                if (isEnd) eventCenter.OnMagicCardPlayedEnd.Invoke();
                else eventCenter.OnMagicCardPlayed.Invoke();
                return;
            case CardType.Joker:
                if (isEnd) eventCenter.OnJokerCardPlayedEnd.Invoke();
                else eventCenter.OnJokerCardPlayed.Invoke();
                return;
            case CardType.None:
                if (isEnd) eventCenter.OnNoneCardPlayedEnd.Invoke();
                else eventCenter.OnNoneCardPlayed.Invoke();
                return;
        }
    }
}
