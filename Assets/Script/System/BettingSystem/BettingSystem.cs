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
        //设置对手也完成操作
        character.Enemy.HasActed = true;
        character.Event.CharacterFold.Invoke();
        Debug.Log($"{character.CharacterName}Fold");
    }

    private void Call(Character character)
    {
        // Call 表示跟注，把当前下注补齐
        var betToCall = character.CurrentBet + character.WantToBet;
        var check     = character.Chips      - character.WantToBet;
        if (check > 0)
        {
            var actualBet = Math.Min(betToCall, character.Chips);
            DataStream.I.CurGameSaveData.SetCurrentBet(actualBet);
            character.Event.CharacterModifyChips.Invoke(-actualBet);
            // character.Attribute.ModifyChips(-actualBet);
            character.HasActed   = true;
            character.ActionType = ActionType.Call;
            if (actualBet == character.Chips)
            {
                character.ActionType = ActionType.AllIn;
            }
        }
        else if (character.Chips > 0)
        {
            AllIn(character);
        }

        Debug.Log($"{character.CharacterName}Call");
    }

    private void Raise(Character character)
    {
        // Raise 表示加注
        var raiseAmount = character.WantToBet + character.CurrentBet;
        if (raiseAmount > 0)
        {
            var actualBet = Math.Min(raiseAmount, character.Chips);
            DataStream.I.CurGameSaveData.SetCurrentBet(actualBet);
            character.Event.CharacterModifyChips.Invoke(-actualBet);
            // character.Attribute.ModifyChips(-actualBet);
            character.ActionType = ActionType.Raise;
            character.HasActed   = true;
            if (actualBet == character.Chips)
            {
                character.ActionType = ActionType.AllIn;
            }
        }
        else if (character.Chips > 0)
        {
            AllIn(character);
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

        // 正常下注
        BettingTurn();
    }

    /// 单人决策流程
    private void BettingTurn()
    {
        if (PlayerAtt == null || NpcAtt == null) return;
        //获得当前下注的人
        var curCharacter = GetCurBetCharacter();
        if (curCharacter == null)
        {
            GlobalEventCenter.OnPhaseCompleted.Invoke();
            Debug.Log(new Exception("当前获得下注的人物为空,回合结束"));
            return;
        }

        GetActionFor(curCharacter);
        // 换人下注
        // _eventCenter.ChangeGameState.Invoke();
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
            // 庄家给小盲（德州扑克反之，可以按规则调整）
            smallBlindPlayer = NpcAtt;
            bigBlindPlayer   = PlayerAtt;
        }
        else
        {
            smallBlindPlayer = PlayerAtt;
            bigBlindPlayer   = NpcAtt;
        }

        var bigBlind   = 0; // 默认大盲注
        var smallBlind = 0; // 默认小盲注
        if (_thisGameFirst)
        {
            // 获取小盲和大盲的数值，防止直接硬编码，可以从BettingSystem获取
            // 若有需要也可自行设置默认值
            bigBlind   = bigBlindPlayer.Chips / 10; // 默认大盲注
            smallBlind = bigBlind             / 2;  // 默认小盲注
            SetBlinds(bigBlind, smallBlind);
            _thisGameFirst = false;
        }
        else
        {
            bigBlind   = BigBlind;
            smallBlind = SmallBlind;
        }

        // 记录当前盲注下注——CurrentBet用于后续下注阶段比较
        smallBlindPlayer.Event.CharacterModifyChips.Invoke(-smallBlind);
        // smallBlindPlayer.ModifyChips(-smallBlind);
        DataStream.I.CurGameSaveData.SetCurrentBet(smallBlind);
        bigBlindPlayer.Event.CharacterModifyChips.Invoke(-bigBlind);
        // bigBlindPlayer.ModifyChips(-bigBlind);
        DataStream.I.CurGameSaveData.SetCurrentBet(bigBlind);
        Debug.Log($"SetBlinds: {smallBlindPlayer.CharacterName} 支付小盲注 {SmallBlind}，{bigBlindPlayer.CharacterName} 支付大盲注 {BigBlind}。");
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

        //bug 这里逻辑不完全
        CharacterAttribute curAction;
        if (PlayerAtt.SelfSaveData.IsDealer)
        {
            curAction = NpcAtt;
            if (NpcAtt.HasActed && PlayerAtt.HasActed == false) curAction = PlayerAtt;
        }
        else
        {
            curAction = PlayerAtt;
            if (NpcAtt.HasActed == false && PlayerAtt.HasActed) curAction = NpcAtt;
        }

        return curAction;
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