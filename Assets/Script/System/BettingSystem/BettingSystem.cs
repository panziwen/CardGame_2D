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

    private void Check(Character character)
    {
        // Check 表示玩家不加注也不弃牌，仅在当前下注额等于自己已下注额时可用
        // 这里简单实现为标记该玩家已操作
        var enemy = character.Enemy;
        if ((enemy.HasActed && enemy.ActionType == ActionType.Check) || enemy.HasActed == false)
        {
            character.HasActed = true;
            Debug.Log($"{character.CharacterName}Check");
            character.ActionType = ActionType.Check;
        }
    }

    private void Fold(Character character)
    {
        // Fold 表示弃牌，玩家不参与本轮
        character.HasActed   = true;
        character.ActionType = ActionType.Fold;
        
        // 触发弃牌事件（不要在这里直接触发 OnPhaseCompleted，
        // 否则可能导致 GameFlow 被推进多次或跳过阶段）
        character.Event.CharacterFold.Invoke();
        Debug.Log($"{character.CharacterName}Fold");
    }

    private void Call(Character character)
    {
        // Call 表示跟注，把当前下注补齐
        var enemy = character.Enemy;
        var diff = Mathf.Max(0, enemy.CurrentBet - character.CurrentBet);

        // 如果没有需要跟注的数额，视为 Check
        if (diff == 0)
        {
            Check(character);
            return;
        }

        // 期望跟注数优先使用 character.WantToBet（UI 已设置为 toCall），否则使用 diff
        var intended = Math.Max(diff, character.WantToBet);
        var actualBet = Math.Min(intended, character.Chips);

        // 调试日志：记录下注前后状态
        Debug.Log($"{character.CharacterName} attempting to Call: intended={intended}, actualBet={actualBet}, beforeChips={character.Chips}");

        // 扣除筹码并记录到池中
        character.Event.CharacterModifyChips.Invoke(-actualBet);
        DataStream.I.CurGameSaveData.SetCurrentBet(actualBet);
        Debug.Log($"{character.CharacterName} after Call: chips={character.Chips}, CurrentBet={character.CurrentBet}");

        character.HasActed   = true;
        character.ActionType = actualBet == character.Chips ? ActionType.AllIn : ActionType.Call;
        if (character.ActionType == ActionType.AllIn)
        {
            GlobalEventCenter.AllIn.Invoke();
            character.Event.AllIn.Invoke();
        }

        Debug.Log($"{character.CharacterName}Call");
    }

    private void Raise(Character character)
    {
        // Raise 表示加注
        // character.WantToBet 是玩家输入的总下注额，应该包含要跟的数额和额外加的数额
        var enemy             = character.Enemy;
        var totalAmountNeeded = character.WantToBet; // 假设 WantToBet 已经是要下注的总额（相对于本轮开始时）

        // 实际上在 UI 中，Raise 可能是“加注到多少”或者“额外加多少”
        // 根据现有代码：var raiseAmount = character.WantToBet + character.CurrentBet;
        // 看来 WantToBet 是额外增加的数额

        var totalToBet = character.WantToBet + (enemy.CurrentBet - character.CurrentBet);

            if (totalToBet > 0)
            {
                var actualBet = Math.Min(totalToBet, character.Chips);
                Debug.Log($"{character.CharacterName} attempting to Raise: totalToBet={totalToBet}, actualBet={actualBet}, beforeChips={character.Chips}");
                character.Event.CharacterModifyChips.Invoke(-actualBet);
                DataStream.I.CurGameSaveData.SetCurrentBet(actualBet);
                Debug.Log($"{character.CharacterName} after Raise: chips={character.Chips}, CurrentBet={character.CurrentBet}");
                character.ActionType = actualBet == character.Chips ? ActionType.AllIn : ActionType.Raise;
                character.HasActed   = true;

                // 加注后，对手需要再次行动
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
    }

    private void AllIn(Character character)
    {
        // All-in 表示把当前所有筹码都投入赌注
        var allinAmount = character.Chips;
        if (allinAmount > 0)
        {
            DataStream.I.CurGameSaveData.SetCurrentBet(allinAmount);
            character.Event.CharacterModifyChips.Invoke(-allinAmount);
            // character.Attribute.ModifyChips(-allinAmount);
            character.HasActed   = true;
            character.ActionType = ActionType.AllIn;
            GlobalEventCenter.AllIn.Invoke();
            character.Event.AllIn.Invoke();
            Debug.Log($"{character.CharacterName}AllIn");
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
    }

    private void SetBlinds(int bb, int sb)
    {
        DataStream.I.CurGameSaveData.SetBlinds(bb, sb);
    }

    /// 本轮下注流程
    private void StartBettingRound(bool isPreFlop)
    {
        // 重置当前下注
        PlayerAtt.Event.CharacterResetForNewRound.Invoke();
        NpcAtt.Event.CharacterResetForNewRound.Invoke();

        // 在 PreFlop 之后，支付过盲注的人需要重置 HasActed，除非是在支付盲注的方法里已经处理了
        // 如果是 PreFlop，盲注已经在 StartRound 之后由 ChoseDealer 触发的 SetBlinds 支付过了
        // 但是 StartBettingRound 会由 GameFlow 调用

        // 正常下注
        BettingTurn();
    }

    /// 单人决策流程
    private void BettingTurn()
    {
        if (PlayerAtt == null || NpcAtt == null) return;
        // 获得当前下注的人
        var curCharacter = GetCurBetCharacter();

        if (curCharacter == null)
        {
            // 如果已经没有人可以下注（本轮结束）
            Debug.Log("本轮下注结束");
            GlobalEventCenter.OnPhaseCompleted.Invoke();
            return;
        }

        GetActionFor(curCharacter);
    }

    private void GetActionFor(CharacterAttribute curCharacter)
    {
        curCharacter.Event.CharacterBet.Invoke();
    }

    /// <summary>
    ///     随机选择庄家。每局游戏开始前调用一次。
    ///     在两个玩家之间随机决定谁为庄家，并更新其 IsDealer 状态。
    /// </summary>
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
        // TODO: 可在此触发事件通知 UI，如：
        // EventManager.TriggerEvent("OnDealerChosen", isPlayerDealer ? _player : _npc);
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

        // 记录当前盲注下注
        smallBlindPlayer.Event.CharacterModifyChips.Invoke(-smallBlind);
        bigBlindPlayer.Event.CharacterModifyChips.Invoke(-bigBlind);

        // 盲注阶段结束后，需要重置 HasActed，因为 PreFlop 还要正常行动
        // 在德州扑克中，PreFlop 小盲先行动，大盲最后行动（如果是两人局）
        smallBlindPlayer.HasActed = false;
        bigBlindPlayer.HasActed   = false;

        Debug.Log($"SetBlinds: {smallBlindPlayer.CharacterName} 支付小盲注 {smallBlind}，{bigBlindPlayer.CharacterName} 支付大盲注 {bigBlind}。");
    }

    private void RefreshCharacterPackage()
    {
        _thisGameFirst = true;
    }

    private CharacterAttribute GetCurBetCharacter()
    {
        if (PlayerAtt == null || NpcAtt == null)
        {
            Debug.LogError("GetCurBetCharacter 失败：玩家对象未初始化");
            return null;
        }

        if (PlayerAtt.ActionType == ActionType.Fold || NpcAtt.ActionType == ActionType.Fold)
        {
            Debug.Log("GetCurBetCharacter 有人弃牌,直接开牌");
            return null;
        }

        // 德州扑克规则：
        // 1. 如果有人还没操作，优先轮到还没操作的人。
        // 2. 如果都操作过了，但下注不平，则下注少的人继续操作（直到跟平或弃牌）。
        // 3. 如果都操作过了且下注相等，则本轮结束。

        // 找到当前下注更高的人
        var maxBet = Math.Max(PlayerAtt.CurrentBet, NpcAtt.CurrentBet);

        // 如果两人都已行动且下注相等，本轮结束
        if (PlayerAtt.HasActed && NpcAtt.HasActed && PlayerAtt.CurrentBet == NpcAtt.CurrentBet)
        {
            Debug.Log($"下注结束: PlayerActed={PlayerAtt.HasActed}, NpcActed={NpcAtt.HasActed}, PlayerBet={PlayerAtt.CurrentBet}, NpcBet={NpcAtt.CurrentBet}");
            return null;
        }

        // 如果有玩家的下注低于最高下注，则该玩家需要补上（跟注或全下）
        if (PlayerAtt.CurrentBet < maxBet) return PlayerAtt;
        if (NpcAtt.CurrentBet    < maxBet) return NpcAtt;

        // 到这里说明两者 CurrentBet 相等，考虑 check 的情况与行动顺序
        // 如果有人还没行动，优先让未行动的人行动；并且如果对手已 Check，当前未行动者可直接 Check
        if (!PlayerAtt.HasActed || !NpcAtt.HasActed)
        {
            // 对手已经做出 Check，当前未行动者可以直接 Check
            if (!PlayerAtt.HasActed && NpcAtt.HasActed && NpcAtt.ActionType == ActionType.Check)
                return PlayerAtt;

            if (!NpcAtt.HasActed && PlayerAtt.HasActed && PlayerAtt.ActionType == ActionType.Check)
                return NpcAtt;

            // 如果都未行动，按照庄家规则决定先手（非 PreFlop: 非庄家先；此处统一使用 PlayerAtt.SelfSaveData.IsDealer 规则）
            if (!PlayerAtt.HasActed && !NpcAtt.HasActed)
                return PlayerAtt.SelfSaveData.IsDealer ? NpcAtt : PlayerAtt;

            // 只有一人未行动，则该人行动
            if (!PlayerAtt.HasActed) return PlayerAtt;
            if (!NpcAtt.HasActed) return NpcAtt;
        }

        // 兜底：如果下注不等但之前未被捕获，让下注较少者行动
        if (PlayerAtt.CurrentBet != NpcAtt.CurrentBet)
            return PlayerAtt.CurrentBet < NpcAtt.CurrentBet ? PlayerAtt : NpcAtt;

        return null;
    }

    protected sealed override void EventListener()
    {
        GlobalEventCenter.RotateAction.AddListener(BettingTurn);
        GlobalEventCenter.ChoseDealer.AddListener(ChoseDealer);
        GlobalEventCenter.RefreshCharacter.AddListener(RefreshCharacterPackage);
        GlobalEventCenter.PlaceBet.AddListener(StartBettingRound);
        GlobalEventCenter.BettingSystemNewGameInit.AddListener(NewGameInit);

        GlobalEventCenter.BettingSystemCheck.AddListener(Check);
        GlobalEventCenter.BettingSystemFold.AddListener(Fold);
        GlobalEventCenter.BettingSystemCall.AddListener(Call);
        GlobalEventCenter.BettingSystemRaise.AddListener(Raise);
        GlobalEventCenter.BettingSystemAllIn.AddListener(AllIn);
    }
}