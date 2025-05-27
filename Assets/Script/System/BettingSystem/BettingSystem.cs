using UnityEngine;
using System;

public class BettingSystem : BaseSystem
{
    private          CharacterPackage _player;
    private          CharacterPackage _npc;
    private readonly BettingRule      _bettingRule;
    private          EventCenter      _eventCenter;

    private int _pot;        // 底池总额
    private int _smallBlind; // 小盲注金额
    private int _bigBlind;   // 大盲注金额
    private int _currentBet; // 当前本轮最高下注

    public BettingSystem(BettingRule bettingRule, EventCenter eventCenter)
    {
        _bettingRule = bettingRule;
        _eventCenter = eventCenter;
        _bettingRule.Init(this, _player, _npc, _eventCenter);
        _eventCenter.ChoseDealer.AddListener(_bettingRule.ChoseDealer);
        _eventCenter.RefreshCharacter.AddListener(RefreshCharacter);
        _eventCenter.PlaceBet.AddListener(StartBettingRound);
    }

    public void Init(CharacterPackage player, CharacterPackage npc)
    {
        _player = player;
        _npc    = npc;
        _pot    = 0;
        _eventCenter.RefreshCharacter.Invoke();
    }

    public void SetDealer(bool isPlayer)
    {
        _player.IsDealer = isPlayer;
        _npc.IsDealer = !isPlayer;
    }

    public void SetBlinds(int bb, int sb)
    {
        _bigBlind   = bb;
        _smallBlind = sb;
    }


    private void RefreshCharacter()
    {
        _bettingRule.RefreshCharacterPackage(_player, _npc);
    }

    /// <summary>
    /// 本轮下注流程
    /// </summary>
    private void StartBettingRound(bool isPreFlop)
    {
        // 重置当前下注
        _player.CurrentBet = 0;
        _npc.CurrentBet    = 0;
        _currentBet        = 0;

        // 盲注阶段（翻牌前执行）
        if (isPreFlop)
        {
            PostBlinds();
            _eventCenter.ChangeGameState.Invoke();
            return;
        }

        // 第一轮下注
        BettingTurn(_player, _npc);

        // 如果两个人都未弃牌且下注不一致，再补一轮
        if (!_player.HasFolded && !_npc.HasFolded && _player.CurrentBet != _npc.CurrentBet)
        {
            BettingTurn(_npc, _player);
        }

        _eventCenter.ChangeGameState.Invoke();
    }

    /// <summary>
    /// 发大/小盲注
    /// </summary>
    private void PostBlinds()
    {
        // 假定_player为小盲，_npc为大盲
        int actualSmallBlind = Mathf.Min(_smallBlind, _player.Chips);
        int actualBigBlind   = Mathf.Min(_bigBlind,   _npc.Chips);

        _player.Chips      -= actualSmallBlind;
        _player.CurrentBet =  actualSmallBlind;
        _npc.Chips         -= actualBigBlind;
        _npc.CurrentBet    =  actualBigBlind;

        _currentBet = actualBigBlind;
        _pot        = actualSmallBlind + actualBigBlind;
    }

    /// <summary>
    /// 单人决策流程
    /// </summary>
    private void BettingTurn(CharacterPackage actor, CharacterPackage other)
    {
        if (actor.HasFolded) return;

        PlayerAction action = GetActionFor(actor, other);

        switch (action)
        {
            case PlayerAction.Fold:
                actor.HasFolded = true;
                break;

            case PlayerAction.Call:
                int callAmount = _currentBet - actor.CurrentBet;
                int toPay      = Mathf.Min(callAmount, actor.Chips);
                actor.Chips      -= toPay;
                actor.CurrentBet += toPay;
                _pot             += toPay;
                break;

            case PlayerAction.Raise:
                int raiseAmount = GetRaiseAmount(actor);
                int totalBet    = _currentBet - actor.CurrentBet + raiseAmount;
                int finalPay    = Mathf.Min(totalBet, actor.Chips);
                actor.Chips      -= finalPay;
                actor.CurrentBet += finalPay;
                _pot             += finalPay;
                _currentBet      =  actor.CurrentBet;
                break;

            case PlayerAction.Check:
                // 若没需要补钱则过牌
                break;
        }

        _eventCenter.ChangeGameState.Invoke();
    }

    /// <summary>
    /// 根据当前情境，让玩家（或AI）做出决策
    /// </summary>
    private PlayerAction GetActionFor(CharacterPackage actor, CharacterPackage other)
    {
        // 若未下注和当前最高注持平，可选择check，否则只能call/raise/fold
        if (actor.IsPlayer)
        {
            // 这里可以接UI，根据UI玩家点击选择动作
            // 但本示例自动化：补齐时优先call（可根据需求自定义）
            int diff = _currentBet - actor.CurrentBet;
            if (diff == 0) return PlayerAction.Check;
            if (actor.Chips > diff) return PlayerAction.Call;
            else return PlayerAction.Fold;
        }
        else
        {
            // 简易NPC逻辑：优先call，有20%概率raise，有小概率fold
            int diff = _currentBet - actor.CurrentBet;
            if (diff                     == 0) return PlayerAction.Check;
            if (UnityEngine.Random.value < 0.1f) return PlayerAction.Fold;
            if (UnityEngine.Random.value < 0.2f && actor.Chips > diff + _bigBlind) return PlayerAction.Raise;
            return PlayerAction.Call;
        }
    }

    /// <summary>
    /// 获取加注额度
    /// </summary>
    private int GetRaiseAmount(CharacterPackage actor)
    {
        // 加注最小为大盲，可以改为界面读数或AI决策
        int minRaise = _bigBlind;
        int maxRaise = actor.Chips;
        return Mathf.Min(minRaise, maxRaise);
    }

    /// <summary>
    /// 获取当前底池总额度
    /// </summary>
    public int GetPot() => _pot;

    /// <summary>
    /// 重置弃牌/当前下注(用于新手牌)
    /// </summary>
    public void ResetForNewHand()
    {
        _player.CurrentBet = 0;
        _npc.CurrentBet    = 0;
        _player.HasFolded  = false;
        _npc.HasFolded     = false;
        _pot               = 0;
        _currentBet        = 0;
    }
}