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
        var diff  = Mathf.Max(0, enemy.CurrentBet - character.CurrentBet);

        // 如果没有需要跟注的数额，视为 Check
        if (diff == 0)
        {
            Check(character);
            return;
        }

        // 期望跟注数优先使用 character.WantToBet（UI 已设置为 toCall），否则使用 diff
        var intended  = Math.Max(diff, character.WantToBet);
        var actualBet = Math.Min(intended, character.Chips);

        Debug.Log($"{character.CharacterName} attempting to Call: intended={intended}, actualBet={actualBet}, beforeChips={character.Chips}");

        // 记录旧的 CurrentBet，扣除筹码后再把实际贡献上报到池子
        var oldCurrentBet = character.CurrentBet;
        character.Event.CharacterModifyChips.Invoke(-actualBet);
        var contributed = character.CurrentBet - oldCurrentBet; // 实际贡献（考虑 all-in 或受限筹码）
        if (contributed > 0)
            DataStream.I.CurGameSaveData.SetCurrentBet(contributed);

        Debug.Log($"{character.CharacterName} after Call: chips={character.Chips}, CurrentBet={character.CurrentBet}, contributed={contributed}");

        character.HasActed   = true;
        character.ActionType = contributed == character.Chips ? ActionType.AllIn : ActionType.Call;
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

            var oldCurrentBet = character.CurrentBet;
            character.Event.CharacterModifyChips.Invoke(-actualBet);
            var contributed = character.CurrentBet - oldCurrentBet;
            if (contributed > 0)
                DataStream.I.CurGameSaveData.SetCurrentBet(contributed);

            Debug.Log($"{character.CharacterName} after Raise: chips={character.Chips}, CurrentBet={character.CurrentBet}, contributed={contributed}");
            character.ActionType = contributed == character.Chips ? ActionType.AllIn : ActionType.Raise;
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
            var oldCurrentBet = character.CurrentBet;
            character.Event.CharacterModifyChips.Invoke(-allinAmount);
            var contributed = character.CurrentBet - oldCurrentBet;
            if (contributed > 0)
                DataStream.I.CurGameSaveData.SetCurrentBet(contributed);

            character.HasActed   = true;
            character.ActionType = ActionType.AllIn;
            GlobalEventCenter.AllIn.Invoke();
            character.Event.AllIn.Invoke();
            Debug.Log($"{character.CharacterName}AllIn contributed={contributed}");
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

        // 记录当前盲注下注（先记录旧下注，扣筹码，再把实际贡献上报到池）
        var oldSmallBet = smallBlindPlayer.CurrentBet;
        var oldBigBet   = bigBlindPlayer.CurrentBet;

        smallBlindPlayer.Event.CharacterModifyChips.Invoke(-smallBlind);
        bigBlindPlayer.Event.CharacterModifyChips.Invoke(-bigBlind);

        var smallContrib = smallBlindPlayer.CurrentBet - oldSmallBet;
        var bigContrib   = bigBlindPlayer.CurrentBet - oldBigBet;
        if (smallContrib > 0) DataStream.I.CurGameSaveData.SetCurrentBet(smallContrib);
        if (bigContrib > 0)   DataStream.I.CurGameSaveData.SetCurrentBet(bigContrib);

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

    protected sealed override void EventListener()
    {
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