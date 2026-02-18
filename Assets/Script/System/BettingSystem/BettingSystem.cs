using System;
using UnityEngine;
using Random = UnityEngine.Random;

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

    private static bool IsValidActor(Character character)
    {
        return character != null &&
               character.Attribute != null &&
               character.Enemy != null &&
               character.Enemy.Attribute != null;
    }

    private bool TryGetBettingContext(Character character, ActionType actionType, out Character enemy, out int toCall)
    {
        enemy  = null;
        toCall = 0;
        if (!IsValidActor(character))
        {
            Debug.LogWarning($"[Betting] Invalid actor for action {actionType}.");
            return false;
        }

        if (DataStream.I == null || DataStream.I.CurrentTurnPhase != TurnPhaseExternal.Betting)
        {
            Debug.LogWarning($"[Betting] Action rejected(outside betting phase): {character.CharacterName}/{actionType}");
            return false;
        }

        if (!DataStream.I.IsCurrentTurnActor(character.Attribute))
        {
            Debug.LogWarning($"[Betting] Action rejected(not current actor): {character.CharacterName}/{actionType}");
            return false;
        }

        if (character.HasActed)
        {
            Debug.LogWarning($"[Betting] Action rejected(already acted): {character.CharacterName}/{actionType}");
            return false;
        }

        if (character.ActionType is ActionType.Fold or ActionType.AllIn)
        {
            Debug.LogWarning($"[Betting] Action rejected(inactive actor state): {character.CharacterName}/{character.ActionType}");
            return false;
        }

        enemy = character.Enemy;
        if (enemy.ActionType == ActionType.Fold)
        {
            Debug.LogWarning($"[Betting] Action ignored because enemy already folded: {character.CharacterName}/{actionType}");
            return false;
        }

        toCall = Mathf.Max(0, enemy.CurrentBet - character.CurrentBet);
        return true;
    }

    private void CompleteBettingAction(Character character)
    {
        if (character?.Attribute == null) return;
        character.WantToBet = 0;
        EmitBettingSkillTiming(character, TriggerTiming.OnBettingAction, character.ActionType);
        EmitBettingSkillTiming(character, TriggerTiming.AfterBettingAction, character.ActionType);
        GlobalEventCenter.TurnActionCompleted.Invoke(character.Attribute);
    }

    private void Check(Character character)
    {
        if (!TryGetBettingContext(character, ActionType.Check, out _, out var toCall))
            return;

        // Check 表示玩家不加注也不弃牌，仅在当前下注额等于自己已下注额时可用
        if (toCall > 0)
        {
            if (!character.IsPlayer)
            {
                Debug.LogWarning($"[Betting] AI Check invalid(toCall={toCall}), fallback to Call.");
                Call(character);
            }
            else
            {
                Debug.LogWarning($"[Betting] Check invalid(toCall={toCall}): {character.CharacterName}");
            }
            return;
        }

        EmitBettingSkillTiming(character, TriggerTiming.BeforeBettingAction, ActionType.Check);
        character.HasActed = true;
        Debug.Log($"{character.CharacterName}Check");
        character.ActionType = ActionType.Check;
        CompleteBettingAction(character);
    }

    private void Fold(Character character)
    {
        if (!TryGetBettingContext(character, ActionType.Fold, out _, out _))
            return;

        EmitBettingSkillTiming(character, TriggerTiming.BeforeBettingAction, ActionType.Fold);
        // Fold 表示弃牌，玩家不参与本轮
        character.HasActed   = true;
        character.ActionType = ActionType.Fold;

        // 触发弃牌事件（不要在这里直接触发 OnPhaseCompleted，
        // 否则可能导致 GameFlow 被推进多次或跳过阶段）
        character.Event.CharacterFold.Invoke();
        Debug.Log($"{character.CharacterName}Fold");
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

        EmitBettingSkillTiming(character, TriggerTiming.BeforeBettingAction, ActionType.Call);
        var intended  = diff;
        var actualBet = Math.Min(intended, character.Chips);

        Debug.Log($"{character.CharacterName} attempting to Call: intended={intended}, actualBet={actualBet}, beforeChips={character.Chips}");

        character.LastBetAmount = actualBet; // 记录本次下注，供错位时空回溯
        var contributed = character.Attribute.CommitBet(actualBet); // 实际贡献（考虑 all-in 或受限筹码）
        if (contributed > 0)
            DataStream.I.CurGameSaveData.AddToPot(contributed);

        Debug.Log($"{character.CharacterName} after Call: chips={character.Chips}, CurrentBet={character.CurrentBet}, contributed={contributed}");

        character.HasActed   = true;
        character.ActionType = character.Chips == 0 ? ActionType.AllIn : ActionType.Call;
        if (character.ActionType == ActionType.AllIn)
        {
            GlobalEventCenter.AllIn.Invoke();
            character.Event.AllIn.Invoke();
        }

        Debug.Log($"{character.CharacterName}Call");
        CompleteBettingAction(character);
    }

    private void Raise(Character character)
    {
        if (!TryGetBettingContext(character, ActionType.Raise, out var enemy, out var toCall))
            return;

        if (character.Attribute.OnlyCall)
        {
            Debug.Log($"{character.CharacterName} is restricted to Call only.");
            Call(character);
            return;
        }

        var minRaise     = Math.Max(1, DataStream.I.CurGameSaveData.MinRaise);
        var desiredRaise = Math.Max(0, character.WantToBet);
        var maxRaiseByStack = Mathf.Max(0, character.Chips - toCall);
        if (maxRaiseByStack <= 0)
        {
            Call(character);
            return;
        }
        if (maxRaiseByStack < minRaise)
        {
            Debug.Log($"{character.CharacterName} cannot make full raise(minRaise={minRaise}), fallback to AllIn.");
            AllIn(character);
            return;
        }

        // DesperationRaise: 筹码量低于初始值50%时，单回合最大下注额提升20%
        // 注意：这里需要知道“初始值”，通常是 Data.f_Chips
        if (character.Attribute.RaiseLimitMultiplier > 1.0f)
        {
             // 逻辑：如果已经达到了原本的上限（这里并没有明确的单回合下注上限逻辑，通常德州扑克中上限是自身筹码）
             // 假设这里指的是加注额度的调整。
        }

        var raiseAmount = Mathf.Clamp(Math.Max(desiredRaise, minRaise), minRaise, maxRaiseByStack);
        var totalToBet  = toCall + raiseAmount;

        if (totalToBet > 0)
        {
            EmitBettingSkillTiming(character, TriggerTiming.BeforeBettingAction, ActionType.Raise);
            var actualBet = Math.Min(totalToBet, character.Chips);
            Debug.Log($"{character.CharacterName} attempting to Raise: totalToBet={totalToBet}, actualBet={actualBet}, beforeChips={character.Chips}");

            character.LastBetAmount = actualBet; // 记录本次下注，供错位时空回溯
            var contributed = character.Attribute.CommitBet(actualBet);
            if (contributed > 0)
                DataStream.I.CurGameSaveData.AddToPot(contributed);

            // 更新本轮最高下注（按德州扑克最小加注规则）
            var prevRoundBet = DataStream.I.CurGameSaveData.CurrentBet;
            var newRoundBet  = character.CurrentBet;
            var increasedRoundBet = newRoundBet > prevRoundBet;
            if (newRoundBet > prevRoundBet)
            {
                var raiseSize   = newRoundBet - prevRoundBet;
                var isFullRaise = raiseSize >= minRaise;
                DataStream.I.CurGameSaveData.UpdateCurrentBet(newRoundBet, isFullRaise);
            }

            Debug.Log($"{character.CharacterName} after Raise: chips={character.Chips}, CurrentBet={character.CurrentBet}, contributed={contributed}");
            character.ActionType = character.Chips == 0 ? ActionType.AllIn : ActionType.Raise;
            character.HasActed   = true;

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

        Debug.Log($"{character.CharacterName}Raise");
        CompleteBettingAction(character);
    }

    private void AllIn(Character character)
    {
        if (!TryGetBettingContext(character, ActionType.AllIn, out _, out var toCall))
            return;

        if (character.Attribute.OnlyCall && character.Chips > toCall)
        {
            Debug.Log($"{character.CharacterName} is restricted to Call only. AllIn downgraded to Call.");
            Call(character);
            return;
        }

        EmitBettingSkillTiming(character, TriggerTiming.BeforeBettingAction, ActionType.AllIn);
        // All-in 表示把当前所有筹码都投入赌注
        var allinAmount = character.Chips;
        if (allinAmount <= 0)
        {
            character.HasActed   = true;
            character.ActionType = ActionType.AllIn;
            CompleteBettingAction(character);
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
                var minRaise   = DataStream.I.CurGameSaveData.MinRaise;
                var raiseSize  = newRoundBet - prevRoundBet;
                var isFullRaise = raiseSize >= minRaise;
                DataStream.I.CurGameSaveData.UpdateCurrentBet(newRoundBet, isFullRaise);

                // 加注后对手需要再次行动
                character.Enemy.HasActed = false;
            }

            character.HasActed   = true;
            character.ActionType = ActionType.AllIn;
            GlobalEventCenter.AllIn.Invoke();
            character.Event.AllIn.Invoke();
            Debug.Log($"{character.CharacterName}AllIn contributed={contributed}");
            CompleteBettingAction(character);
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
            Debug.LogError("ChoseDealer 失败：_player 或 _npc 未初始化。");
            return;
        }

        Dealer();
        SetBlinds();
        GlobalUIManager.I.gamePanel_InGame?.RequestRefresh();
    }

    private void Dealer()
    {
        // 使用 Unity 的随机系统在 [0, 1] 中随机选择一个庄家
        if (PlayerAtt.SelfSaveData.IsDealer == false && NpcAtt.SelfSaveData.IsDealer == false)
        {
            var isPlayerDealer = Random.Range(0, 1.0f) < 0.5f;
            SetDealer(isPlayerDealer);
            Debug.Log($"庄家选择完成，本局庄家是：{(isPlayerDealer ? "玩家" : "NPC")}");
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
            Debug.LogError("SetBlinds 失败：_bettingSystem、_player 或 _npc 未初始化。");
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

        int finalSmallBlind = smallBlindPlayer.IsLuckyMoment ? 0 : smallBlind;
        int finalBigBlind = bigBlindPlayer.IsLuckyMoment ? 0 : bigBlind;
        smallBlindPlayer.IsLuckyMoment = false;
        bigBlindPlayer.IsLuckyMoment = false;

        smallBlindPlayer.LastBetAmount = finalSmallBlind;
        bigBlindPlayer.LastBetAmount = finalBigBlind;
        var smallContrib = smallBlindPlayer.CommitBet(finalSmallBlind);
        var bigContrib   = bigBlindPlayer.CommitBet(finalBigBlind);
        if (smallContrib > 0) DataStream.I.CurGameSaveData.AddToPot(smallContrib);
        if (bigContrib   > 0) DataStream.I.CurGameSaveData.AddToPot(bigContrib);

        // 盲注阶段结束后，需要重置 HasActed，因为 PreFlop 还要正常行动
        // 在德州扑克中，PreFlop 小盲先行动，大盲最后行动（如果是两人局）
        smallBlindPlayer.HasActed = false;
        bigBlindPlayer.HasActed   = false;

        Debug.Log($"SetBlinds: {smallBlindPlayer.CharacterName} 支付小盲注 {finalSmallBlind}，{bigBlindPlayer.CharacterName} 支付大盲注 {finalBigBlind}。");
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

    private void EmitBettingSkillTiming(Character character, TriggerTiming timing, ActionType actionType)
    {
        if (character == null) return;
        SkillFlow.EmitSkillTiming(timing, SkillSourceType.Betting, character, character.Enemy, bettingAction: actionType);
    }
}
