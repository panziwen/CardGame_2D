using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class BettingRule : BaseSystem
{
    private BettingSystem      _bettingSystem;
    private EventCenter        _eventCenter;
    private bool               _thisGameFirst = true;
    private CharacterAttribute PlayerAtt => DataStream.I.PlayerAtt;
    private CharacterAttribute NpcAtt    => DataStream.I.NpcAtt;

    public void Init()
    {
    }

    public void Connect(BettingSystem bettingSystem, EventCenter eventCenter)
    {
        _bettingSystem = bettingSystem;
        _eventCenter   = eventCenter;
    }

    /// <summary>
    ///     随机选择庄家。每局游戏开始前调用一次。
    ///     在两个玩家之间随机决定谁为庄家，并更新其 IsDealer 状态。
    /// </summary>
    public void ChoseDealer()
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
            _bettingSystem.SetDealer(isPlayerDealer);
            Debug.Log($"庄家选择完成，本局庄家是：{(isPlayerDealer ? "玩家" : "NPC")}");
        }
        else
        {
            _bettingSystem.SetDealer(!PlayerAtt.SelfSaveData.IsDealer);
        }
    }

    private void SetBlinds()
    {
        // 校验必需的依赖
        if (_bettingSystem == null || PlayerAtt == null || NpcAtt == null)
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
            _bettingSystem.SetBlinds(bigBlind, smallBlind);
            _thisGameFirst = false;
        }
        else
        {
            bigBlind   = _bettingSystem.BigBlind;
            smallBlind = _bettingSystem.SmallBlind;
        }

        // 记录当前盲注下注——CurrentBet用于后续下注阶段比较
        smallBlindPlayer.SetBlind(smallBlind);
        DataStream.I.CurGameSaveData.SetCurrentBet(smallBlind);
        bigBlindPlayer.SetBlind(bigBlind);
        DataStream.I.CurGameSaveData.SetCurrentBet(bigBlind);
        Debug.Log($"SetBlinds: {smallBlindPlayer.CharacterName} 支付小盲注 {_bettingSystem.SmallBlind}，{bigBlindPlayer.CharacterName} 支付大盲注 {_bettingSystem.BigBlind}。");
    }

    public void RefreshCharacterPackage()
    {
        _thisGameFirst = true;
    }

    public CharacterAttribute GetCurBetCharacter()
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

    protected override void EventListener()
    {
        throw new NotImplementedException();
    }
}