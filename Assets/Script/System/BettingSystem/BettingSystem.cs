using System;
using UnityEngine;
using Random = UnityEngine.Random;

public static class BettingTerminology
{
    public static string ToTerm(this ActionType actionType)
    {
        return actionType switch
        {
            ActionType.Check => "Check",
            ActionType.Call  => "Call",
            ActionType.Raise => "Raise",
            ActionType.Fold  => "Fold",
            ActionType.AllIn => "All-In",
            _                => "None"
        };
    }

    public static string RejectReasonToCode(BettingRejectReason reason)
    {
        return reason switch
        {
            BettingRejectReason.InvalidActor        => "invalid_actor",
            BettingRejectReason.OutsideBettingPhase => "outside_betting_phase",
            BettingRejectReason.NotCurrentActor     => "not_current_actor",
            BettingRejectReason.AlreadyActed        => "already_acted",
            BettingRejectReason.InactiveActorState  => "inactive_actor_state",
            BettingRejectReason.EnemyAlreadyFolded  => "enemy_already_folded",
            BettingRejectReason.CheckRequiresCall   => "check_requires_call",
            BettingRejectReason.OnlyCallRestricted  => "only_call_restricted",
            BettingRejectReason.NoRaiseCapacity     => "no_raise_capacity",
            BettingRejectReason.NoAllInChips        => "no_allin_chips",
            _                                       => "none"
        };
    }

    public static string RejectReasonToText(BettingRejectReason reason)
    {
        return reason switch
        {
            BettingRejectReason.InvalidActor        => "actor is null or missing enemy/attribute",
            BettingRejectReason.OutsideBettingPhase => "action attempted outside betting phase",
            BettingRejectReason.NotCurrentActor     => "actor is not the current turn actor",
            BettingRejectReason.AlreadyActed        => "actor has already acted",
            BettingRejectReason.InactiveActorState  => "actor state is Fold/All-In",
            BettingRejectReason.EnemyAlreadyFolded  => "enemy already folded",
            BettingRejectReason.CheckRequiresCall   => "toCall > 0, check is invalid",
            BettingRejectReason.OnlyCallRestricted  => "OnlyCall state forbids Raise/All-In",
            BettingRejectReason.NoRaiseCapacity     => "not enough stack to complete raise",
            BettingRejectReason.NoAllInChips        => "no chips left for all-in",
            _                                       => "none"
        };
    }

    public static string BuildRejectMessage(Character character, ActionType actionType, BettingRejectReason reason,
                                            string    extra = "")
    {
        var actorName = character == null ? "Unknown" : character.CharacterName;
        var code      = RejectReasonToCode(reason);
        var text      = RejectReasonToText(reason);
        if (string.IsNullOrWhiteSpace(extra))
            return $"[Betting] REJECT actor={actorName}, action={actionType.ToTerm()}, reason={code} ({text})";
        return
            $"[Betting] REJECT actor={actorName}, action={actionType.ToTerm()}, reason={code} ({text}), detail={extra}";
    }

    public static string BuildActionMessage(Character character, ActionType actionType, string detail = "")
    {
        var actorName = character == null ? "Unknown" : character.CharacterName;
        if (string.IsNullOrWhiteSpace(detail))
            return $"[Betting] ACT actor={actorName}, action={actionType.ToTerm()}";
        return $"[Betting] ACT actor={actorName}, action={actionType.ToTerm()}, detail={detail}";
    }
}

public class BettingSystem : BaseSystem
{
    private bool               _thisGameFirst = true;
    private CharacterAttribute PlayerAtt  => DataStream.I.PlayerAtt;
    private CharacterAttribute NpcAtt     => DataStream.I.NpcAtt;
    private int                BigBlind   => DataStream.I.CurGameSaveData.BigBlind;
    private int                SmallBlind => DataStream.I.CurGameSaveData.SmallBlind;

    public void Init()
    {
        EventListener();
    }

    private static void LogReject(Character character, ActionType actionType, BettingRejectReason reason,
                                  string    extra = "")
    {
        Debug.LogWarning(BettingTerminology.BuildRejectMessage(character, actionType, reason, extra));
        BattleAnalyticsSystem.I?.ReportActionReject("Betting", BettingTerminology.RejectReasonToCode(reason));
    }

    private static void LogAction(Character character, ActionType actionType, string detail = "")
    {
        Debug.Log(BettingTerminology.BuildActionMessage(character, actionType, detail));
    }

    private static bool IsValidActor(Character character)
    {
        return character                 != null &&
               character.Attribute       != null &&
               character.Enemy           != null &&
               character.Enemy.Attribute != null;
    }

    private bool TryGetBettingContext(Character character, ActionType actionType, out Character enemy, out int toCall)
    {
        enemy  = null;
        toCall = 0;
        if (!IsValidActor(character))
        {
            LogReject(character, actionType, BettingRejectReason.InvalidActor);
            return false;
        }

        if (DataStream.I == null || DataStream.I.CurrentTurnPhase != TurnPhaseExternal.Betting)
        {
            LogReject(character, actionType, BettingRejectReason.OutsideBettingPhase);
            return false;
        }

        if (!DataStream.I.IsCurrentTurnActor(character.Attribute))
        {
            LogReject(character, actionType, BettingRejectReason.NotCurrentActor);
            return false;
        }

        if (character.HasActed)
        {
            LogReject(character, actionType, BettingRejectReason.AlreadyActed);
            return false;
        }

        if (character.ActionType is ActionType.Fold or ActionType.AllIn)
        {
            LogReject(character, actionType, BettingRejectReason.InactiveActorState,
                      $"state={character.ActionType.ToTerm()}");
            return false;
        }

        enemy = character.Enemy;
        if (enemy.ActionType == ActionType.Fold)
        {
            LogReject(character, actionType, BettingRejectReason.EnemyAlreadyFolded);
            return false;
        }

        toCall = Mathf.Max(0, enemy.CurrentBet - character.CurrentBet);
        return true;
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

    private static void DispatchBettingLinkageEffect(SkillTriggerContext context)
    {
        if (!HasLinkagePayload(context)) return;
        var ec = DataStream.I?.EventCenter;
        if (ec == null) return;

        context.EffectDispatchCount++;
        ec.OnSkillEffect.Invoke(context);
    }

    private void CompleteBettingAction(Character character, SkillTriggerContext context = null)
    {
        if (character?.Attribute == null) return;
        DispatchBettingLinkageEffect(context);
        character.WantToBet = 0;
        EmitBettingSkillTiming(character, TriggerTiming.OnBettingAction,    character.ActionType);
        EmitBettingSkillTiming(character, TriggerTiming.AfterBettingAction, character.ActionType);
        GlobalEventCenter.TurnActionCompleted.Invoke(character.Attribute);
    }

    private void Check(Character character)
    {
        if (!TryGetBettingContext(character, ActionType.Check, out _, out var toCall))
            return;

        // [RuleModifier] Proc_ForceBet: 禁止 Check，必须下注或弃牌
        if (RuleModifierManager.I != null && toCall == 0 && RuleModifierManager.I.HasRule("Proc_ForceBet"))
        {
            // 如果玩家尝试 Check 且当前不需要跟注（即原本可以 Check），由于规则限制，强制其进行最小下注
            var minBet = DataStream.I.CurGameSaveData.BigBlind;
            if (character.Chips >= minBet)
            {
                Debug.Log($"[RuleModifier] Proc_ForceBet: Check replaced by Raise {minBet}");
                character.WantToBet = minBet;
                Raise(character);
            }
            else
            {
                Debug.Log("[RuleModifier] Proc_ForceBet: Not enough chips to force bet, folding instead.");
                Fold(character);
            }

            return;
        }

        if (toCall > 0)
        {
            if (!character.IsPlayer)
            {
                LogReject(character, ActionType.Check, BettingRejectReason.CheckRequiresCall, $"toCall={toCall}");
                Call(character);
            }
            else
            {
                LogReject(character, ActionType.Check, BettingRejectReason.CheckRequiresCall, $"toCall={toCall}");
            }

            return;
        }

        var ctx = EmitBettingSkillTiming(character, TriggerTiming.BeforeBettingAction, ActionType.Check);

        // Pre-Action：技能改判/阻断
        if (ctx?.OverrideAction != null) { DispatchByAction(character, ctx.OverrideAction.Value); return; }
        if (ctx is { BlockAction: true }) { Debug.Log("[PreAction] Check blocked by skill."); return; }

        character.HasActed   = true;
        character.ActionType = ActionType.Check;
        ctx?.TryGainMomentum(1, "Check");
        ctx?.AddLinkageTag(LinkageTagType.Guard);
        if (character.Attribute.LinkageArchetype == LinkageArchetypeType.Control)
            ctx?.AddLinkageTag(LinkageTagType.Insight);
        LogAction(character, ActionType.Check, $"toCall={toCall}");
        CompleteBettingAction(character, ctx);
    }

    private void Fold(Character character)
    {
        if (!TryGetBettingContext(character, ActionType.Fold, out _, out _))
            return;

        var ctx = EmitBettingSkillTiming(character, TriggerTiming.BeforeBettingAction, ActionType.Fold);

        // Pre-Action：技能改判/阻断
        if (ctx?.OverrideAction != null) { DispatchByAction(character, ctx.OverrideAction.Value); return; }
        if (ctx is { BlockAction: true }) { Debug.Log("[PreAction] Fold blocked by skill."); return; }

        // Fold 表示弃牌，玩家不参与本轮
        character.HasActed   = true;
        character.ActionType = ActionType.Fold;

        // 触发弃牌事件（不要在这里直接触发 OnPhaseCompleted，
        // 否则可能导致 GameFlow 被推进多次或跳过阶段）
        character.Event.CharacterFold.Invoke();
        LogAction(character, ActionType.Fold);
        CompleteBettingAction(character);
    }

    private void Call(Character character)
    {
        if (!TryGetBettingContext(character, ActionType.Call, out _, out var diff))
            return;

        // 如果没有需要跟注的数额，视为 Check
        if (diff == 0)
        {
            Check(character);
            return;
        }

        var ctx = EmitBettingSkillTiming(character, TriggerTiming.BeforeBettingAction, ActionType.Call);

        // Pre-Action：技能改判
        if (ctx?.OverrideAction != null)
        {
            character.WantToBet = ctx.OverrideAmount ?? diff;
            DispatchByAction(character, ctx.OverrideAction.Value);
            return;
        }
        if (ctx is { BlockAction: true })
        {
            Debug.Log("[PreAction] Call blocked by skill.");
            return;
        }

        var intended  = diff;
        var actualBet = Math.Min(intended, character.Chips);

        LogAction(character, ActionType.Call,
                  $"attempt intended={intended}, actualBet={actualBet}, beforeChips={character.Chips}");

        character.LastBetAmount = actualBet;                        // 记录本次下注，供错位时空回溯
        var contributed = character.Attribute.CommitBet(actualBet); // 实际贡献（考虑 all-in 或受限筹码）
        if (contributed > 0)
            DataStream.I.CurGameSaveData.AddToPot(contributed);

        LogAction(character, ActionType.Call,
                  $"result chips={character.Chips}, currentBet={character.CurrentBet}, contributed={contributed}");

        character.HasActed   = true;
        character.ActionType = character.Chips == 0 ? ActionType.AllIn : ActionType.Call;
        ctx?.TryGainMomentum(1, "Call");
        ctx?.AddLinkageTag(LinkageTagType.Guard);
        if (character.Attribute.LinkageArchetype == LinkageArchetypeType.Control)
            ctx?.AddLinkageTag(LinkageTagType.Insight);
        if (character.Attribute.LinkageArchetype == LinkageArchetypeType.Comeback &&
            character.Attribute.IsBehindByRatio())
            ctx?.TryGainMomentum(1, "ComebackCall", ignoreRoundCap: true);
        if (character.ActionType == ActionType.AllIn)
        {
            GlobalEventCenter.AllIn.Invoke();
            character.Event.AllIn.Invoke();
        }

        LogAction(character, character.ActionType, $"finalBet={character.CurrentBet}");
        CompleteBettingAction(character, ctx);
    }

    private void Raise(Character character)
    {
        if (!TryGetBettingContext(character, ActionType.Raise, out var enemy, out var toCall))
            return;

        // [RuleModifier] Proc_NoRaise: 禁加注轮
        if (RuleModifierManager.I != null && RuleModifierManager.I.HasRule("Proc_NoRaise"))
        {
            Debug.Log("[RuleModifier] Proc_NoRaise: Raise blocked, falling back to Call/Check.");
            Call(character);
            return;
        }

        if (character.Attribute.OnlyCall)
        {
            LogReject(character, ActionType.Raise, BettingRejectReason.OnlyCallRestricted);
            Call(character);
            return;
        }

        var minRaise        = Math.Max(1, DataStream.I.CurGameSaveData.MinRaise);
        var desiredRaise    = Math.Max(0, character.WantToBet);
        var maxRaiseByStack = Mathf.Max(0, character.Chips - toCall);
        if (maxRaiseByStack <= 0)
        {
            Call(character);
            return;
        }

        if (maxRaiseByStack < minRaise)
        {
            LogReject(character, ActionType.Raise, BettingRejectReason.NoRaiseCapacity,
                      $"toCall={toCall}, minRaise={minRaise}, stack={character.Chips}");
            AllIn(character);
            return;
        }

        // ── 先发事件，让技能有机会修改 ──
        var ctx = EmitBettingSkillTiming(character, TriggerTiming.BeforeBettingAction, ActionType.Raise);

        // 检查技能改判
        if (ctx?.OverrideAction != null)
        {
            character.WantToBet = ctx.OverrideAmount ?? desiredRaise;
            DispatchByAction(character, ctx.OverrideAction.Value);
            return;
        }

        // 检查阻断
        if (ctx is { BlockAction: true })
        {
            Debug.Log("[PreAction] Raise blocked by skill, falling back to Call.");
            Call(character);
            return;
        }

        // 应用金额乘数（如 DesperationRaise ×1.2）
        var multiplier   = ctx?.BettingAmountMultiplier ?? 1f;
        var raiseAmount  = Mathf.Clamp(Mathf.RoundToInt(desiredRaise * multiplier), minRaise, maxRaiseByStack);
        var totalToBet   = toCall + raiseAmount;

        if (totalToBet > 0)
        {
            var actualBet = Math.Min(totalToBet, character.Chips);
            LogAction(character, ActionType.Raise,
                      $"attempt totalToBet={totalToBet}, actualBet={actualBet}, beforeChips={character.Chips}");

            character.LastBetAmount = actualBet; // 记录本次下注，供错位时空回溯
            var contributed = character.Attribute.CommitBet(actualBet);
            if (contributed > 0)
                DataStream.I.CurGameSaveData.AddToPot(contributed);

            // 更新本轮最高下注（按德州扑克最小加注规则）
            var prevRoundBet      = DataStream.I.CurGameSaveData.CurrentBet;
            var newRoundBet       = character.CurrentBet;
            var increasedRoundBet = newRoundBet > prevRoundBet;
            if (newRoundBet > prevRoundBet)
            {
                var raiseSize   = newRoundBet - prevRoundBet;
                var isFullRaise = raiseSize >= minRaise;
                DataStream.I.CurGameSaveData.UpdateCurrentBet(newRoundBet, isFullRaise);
            }

            LogAction(character, ActionType.Raise,
                      $"result chips={character.Chips}, currentBet={character.CurrentBet}, contributed={contributed}");
            character.ActionType = character.Chips == 0 ? ActionType.AllIn : ActionType.Raise;
            character.HasActed   = true;
            if (increasedRoundBet)
            {
                ctx?.TryGainMomentum(1, "Raise");
                ctx?.AddLinkageTag(LinkageTagType.Pressure);
                switch (character.Attribute.LinkageArchetype)
                {
                    case LinkageArchetypeType.Burst:
                        ctx?.TryGainMomentum(1, "BurstRaise", ignoreRoundCap: true);
                        break;
                    case LinkageArchetypeType.Control:
                        ctx?.AddLinkageTag(LinkageTagType.Insight);
                        break;
                    case LinkageArchetypeType.Comeback when character.Attribute.IsBehindByRatio():
                        ctx?.AddLinkageTag(LinkageTagType.Guard);
                        break;
                }
            }

            // 仅在本轮最高下注被抬高时，才要求对手重新行动
            if (increasedRoundBet)
                enemy.HasActed = false;

            if (character.ActionType == ActionType.AllIn)
            {
                GlobalEventCenter.AllIn.Invoke();
                character.Event.AllIn.Invoke();
            }
        }
        else
        {
            Call(character);
            return;
        }

        LogAction(character, character.ActionType, $"finalBet={character.CurrentBet}");
        CompleteBettingAction(character, ctx);
    }

    private void AllIn(Character character)
    {
        if (!TryGetBettingContext(character, ActionType.AllIn, out _, out var toCall))
            return;

        // [RuleModifier] Proc_NoRaise: 禁加注轮 (禁止主动加注性质的 All-in)
        // 允许跟注性质的 All-in (当筹码不足以 Call 时)
        if (RuleModifierManager.I != null && RuleModifierManager.I.HasRule("Proc_NoRaise"))
            if (character.Chips > toCall)
            {
                Debug.Log("[RuleModifier] Proc_NoRaise: Aggressive All-in blocked, falling back to Call.");
                Call(character);
                return;
            }

        if (character.Attribute.OnlyCall && character.Chips > toCall)
        {
            LogReject(character, ActionType.AllIn, BettingRejectReason.OnlyCallRestricted, $"toCall={toCall}");
            Call(character);
            return;
        }

        var ctx = EmitBettingSkillTiming(character, TriggerTiming.BeforeBettingAction, ActionType.AllIn);

        // Pre-Action：技能改判
        if (ctx?.OverrideAction != null)
        {
            character.WantToBet = ctx.OverrideAmount ?? character.Chips;
            DispatchByAction(character, ctx.OverrideAction.Value);
            return;
        }
        if (ctx is { BlockAction: true })
        {
            Debug.Log("[PreAction] AllIn blocked by skill.");
            return;
        }

        // All-in 表示把当前所有筹码都投入赌注
        var allinAmount = character.Chips;
        if (allinAmount <= 0)
        {
            character.HasActed   = true;
            character.ActionType = ActionType.AllIn;
            LogReject(character, ActionType.AllIn, BettingRejectReason.NoAllInChips);
            CompleteBettingAction(character, ctx);
            return;
        }

        if (allinAmount > 0)
        {
            character.LastBetAmount = allinAmount; // 记录本次下注
            var contributed = character.Attribute.CommitBet(allinAmount);
            if (contributed > 0)
                DataStream.I.CurGameSaveData.AddToPot(contributed);

            // 可能是 All-in 加注，更新本轮最高下注
            var prevRoundBet = DataStream.I.CurGameSaveData.CurrentBet;
            var newRoundBet  = character.CurrentBet;
            if (newRoundBet > prevRoundBet)
            {
                var minRaise    = DataStream.I.CurGameSaveData.MinRaise;
                var raiseSize   = newRoundBet - prevRoundBet;
                var isFullRaise = raiseSize >= minRaise;
                DataStream.I.CurGameSaveData.UpdateCurrentBet(newRoundBet, isFullRaise);

                // 加注后对手需要再次行动
                character.Enemy.HasActed = false;

                ctx?.TryGainMomentum(1, "AllInPressure", ignoreRoundCap: true);
                ctx?.AddLinkageTag(LinkageTagType.Pressure);
                if (character.Attribute.LinkageArchetype == LinkageArchetypeType.Control)
                    ctx?.AddLinkageTag(LinkageTagType.Insight);
            }
            else
            {
                ctx?.TryGainMomentum(1, "AllInCall");
                ctx?.AddLinkageTag(LinkageTagType.Guard);
            }

            character.HasActed   = true;
            character.ActionType = ActionType.AllIn;
            GlobalEventCenter.AllIn.Invoke();
            character.Event.AllIn.Invoke();
            LogAction(character, ActionType.AllIn, $"contributed={contributed}, finalBet={character.CurrentBet}");
            CompleteBettingAction(character, ctx);
        }
    }

    private void NewGameInit()
    {
        GlobalEventCenter.CharacterNewTurnReset.Invoke();
        GlobalEventCenter.RefreshCharacter.Invoke();
    }

    private void SetDealer(bool isPlayer)
    {
        PlayerAtt.SelfSaveData.IsDealer = isPlayer;
        NpcAtt.SelfSaveData.IsDealer    = !isPlayer;
        if (SaveSystemSever.I != null)
            SaveSystemSever.I.MarkDirty();
    }

    private void SetBlinds(int bb, int sb)
    {
        DataStream.I.CurGameSaveData.SetBlinds(bb, sb);
    }

    /// 本轮下注流程
    private void StartBettingRound(CharacterAttribute characterAttribute)
    {
        BettingTurn(characterAttribute);
    }

    /// 单人决策流程
    private void BettingTurn(CharacterAttribute characterAttribute)
    {
        if (PlayerAtt == null || NpcAtt == null) return;
        GetActionFor(characterAttribute);
    }

    private void GetActionFor(CharacterAttribute curCharacter)
    {
        curCharacter.Event.CharacterBet.Invoke();
    }

    private void ChoseDealer()
    {
        // 校验玩家对象是否有效
        if (PlayerAtt == null || NpcAtt == null)
        {
            Debug.LogError("ChoseDealer failed: _player or _npc not initialized.");
            return;
        }

        Dealer();
        SetBlinds();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    private void Dealer()
    {
        // 使用 Unity 的随机系统在 [0, 1] 中随机选择一个庄家
        if (!PlayerAtt.SelfSaveData.IsDealer && !NpcAtt.SelfSaveData.IsDealer)
        {
            var isPlayerDealer = Random.Range(0, 1.0f) < 0.5f;
            SetDealer(isPlayerDealer);
            Debug.Log($"Dealer selected. This round dealer: {(isPlayerDealer ? "Player" : "NPC")}");
        }
        else
        {
            SetDealer(!PlayerAtt.SelfSaveData.IsDealer);
        }
    }

    private void SetBlinds()
    {
        // 校验必需的依赖
        if (PlayerAtt == null || NpcAtt == null)
        {
            Debug.LogError("SetBlinds failed: _bettingSystem, _player, or _npc not initialized.");
            return;
        }


        // 小盲和大盲注分配
        CharacterAttribute smallBlindPlayer, bigBlindPlayer;
        if (PlayerAtt.SelfSaveData.IsDealer)
        {
            // 庄家给小盲
            smallBlindPlayer = PlayerAtt;
            bigBlindPlayer   = NpcAtt;
        }
        else
        {
            smallBlindPlayer = NpcAtt;
            bigBlindPlayer   = PlayerAtt;
        }

        var bigBlind   = 0; // 默认大盲注
        var smallBlind = 0; // 默认小盲注
        if (_thisGameFirst)
        {
            bigBlind   = 20; // 设定一个合理的基础大盲
            smallBlind = bigBlind / 2;
            SetBlinds(bigBlind, smallBlind);
            _thisGameFirst = false;
        }
        else
        {
            bigBlind   = BigBlind;
            smallBlind = SmallBlind;
        }

        var finalSmallBlind = smallBlindPlayer.IsLuckyMoment ? 0 : smallBlind;
        var finalBigBlind   = bigBlindPlayer.IsLuckyMoment ? 0 : bigBlind;
        smallBlindPlayer.IsLuckyMoment = false;
        bigBlindPlayer.IsLuckyMoment   = false;

        smallBlindPlayer.LastBetAmount = finalSmallBlind;
        bigBlindPlayer.LastBetAmount   = finalBigBlind;
        var smallContrib = smallBlindPlayer.CommitBet(finalSmallBlind);
        var bigContrib   = bigBlindPlayer.CommitBet(finalBigBlind);
        if (smallContrib > 0) DataStream.I.CurGameSaveData.AddToPot(smallContrib);
        if (bigContrib   > 0) DataStream.I.CurGameSaveData.AddToPot(bigContrib);

        // 盲注阶段结束后，需要重置 HasActed，因为 PreFlop 还要正常行动
        // 在德州扑克中，PreFlop 小盲先行动，大盲最后行动（如果是两人局）
        smallBlindPlayer.HasActed = false;
        bigBlindPlayer.HasActed   = false;

        Debug.Log($"SetBlinds: {smallBlindPlayer.CharacterName} pays small blind {finalSmallBlind}, {bigBlindPlayer.CharacterName} pays big blind {finalBigBlind}.");
    }

    private void RefreshCharacterPackage()
    {
        _thisGameFirst = true;
    }

    protected sealed override void EventListener()
    {
        GlobalEventCenter.ChoseDealer.RemoveListener(ChoseDealer);
        GlobalEventCenter.ChoseDealer.AddListener(ChoseDealer);
        GlobalEventCenter.RefreshCharacter.RemoveListener(RefreshCharacterPackage);
        GlobalEventCenter.RefreshCharacter.AddListener(RefreshCharacterPackage);
        GlobalEventCenter.PlaceBet.RemoveListener(StartBettingRound);
        GlobalEventCenter.PlaceBet.AddListener(StartBettingRound);
        GlobalEventCenter.BettingSystemNewGameInit.RemoveListener(NewGameInit);
        GlobalEventCenter.BettingSystemNewGameInit.AddListener(NewGameInit);
        GlobalEventCenter.BettingSystemCheck.RemoveListener(Check);
        GlobalEventCenter.BettingSystemCheck.AddListener(Check);
        GlobalEventCenter.BettingSystemFold.RemoveListener(Fold);
        GlobalEventCenter.BettingSystemFold.AddListener(Fold);
        GlobalEventCenter.BettingSystemCall.RemoveListener(Call);
        GlobalEventCenter.BettingSystemCall.AddListener(Call);
        GlobalEventCenter.BettingSystemRaise.RemoveListener(Raise);
        GlobalEventCenter.BettingSystemRaise.AddListener(Raise);
        GlobalEventCenter.BettingSystemAllIn.RemoveListener(AllIn);
        GlobalEventCenter.BettingSystemAllIn.AddListener(AllIn);
    }

    /// <summary>
    /// 根据技能改判的动作类型，转发到对应的下注方法。
    /// </summary>
    private void DispatchByAction(Character character, ActionType action)
    {
        switch (action)
        {
            case ActionType.Check:  Check(character);  break;
            case ActionType.Call:   Call(character);   break;
            case ActionType.Raise:  Raise(character);  break;
            case ActionType.Fold:   Fold(character);   break;
            case ActionType.AllIn:  AllIn(character);  break;
            default:
                Debug.LogWarning($"[PreAction] Unhandled override action {action}, ignoring.");
                break;
        }
    }

    private SkillTriggerContext EmitBettingSkillTiming(Character character, TriggerTiming timing, ActionType actionType)
    {
        if (character == null) return null;
        return SkillFlow.EmitSkillTiming(timing, SkillSourceType.Betting, character, character.Enemy,
                                         bettingAction: actionType);
    }
}
