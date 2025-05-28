using UnityEngine;
using System;

public class BettingSystem : BaseSystem
{
    private          CharacterPackage _player;
    private          CharacterPackage _npc;
    private readonly BettingRule      _bettingRule;
    private          EventCenter      _eventCenter;
    private readonly AISystem         _aiSystem;

    private int _pot;                      // 底池总额
    private int _smallBlind;               // 小盲注金额
    private int _bigBlind;                 // 大盲注金额
    public  int CurrentBet => _currentBet; // 当前本轮最高下注
    private int _currentBet;               // 当前本轮最高下注

    public BettingSystem(BettingRule bettingRule, EventCenter eventCenter, AISystem aiSystem)
    {
        _bettingRule = bettingRule;
        _eventCenter = eventCenter;
        _aiSystem    = aiSystem;
        _bettingRule.Init(this, _player, _npc, _eventCenter);
        _eventCenter.ChoseDealer.AddListener(_bettingRule.ChoseDealer);
        _eventCenter.RefreshCharacter.AddListener(RefreshCharacter);
        _eventCenter.PlaceBet.AddListener(StartBettingRound);
        _aiSystem.Init(this);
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
        _npc.IsDealer    = !isPlayer;
    }

    public void SetBlinds(int bb, int sb)
    {
        _bigBlind   = bb;
        _smallBlind = sb;
    }

    public void Check(CharacterPackage character)
    {
    }

    public void Fold(CharacterPackage character)
    {
    }

    public void Call(CharacterPackage character, int value)
    {
    }

    public void Raise(CharacterPackage character, int value)
    {
    }

    public void AllIn(CharacterPackage character)
    {
    }

    private void RefreshCharacter()
    {
        _bettingRule.RefreshCharacterPackage(_player, _npc);
    }

    /// 本轮下注流程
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

        // 正常下注
        BettingTurn();
    }

    /// 发大/小盲注
    private void PostBlinds()
    {
        if (_player == null || _npc == null) return;

        CharacterPackage smallBlindPlayer, bigBlindPlayer;
        int              smallBlindAmount = _smallBlind;
        int              bigBlindAmount   = _bigBlind;

        // 判断庄家是谁，小盲在庄家，大盲在另一人（经典德州规则）
        if (_player.IsDealer)
        {
            smallBlindPlayer = _player;
            bigBlindPlayer   = _npc;
        }
        else
        {
            smallBlindPlayer = _npc;
            bigBlindPlayer   = _player;
        }

        // 实际盲注金额不得超过玩家筹码
        int actualSmallBlind = Mathf.Min(smallBlindAmount, smallBlindPlayer.Chips);
        int actualBigBlind   = Mathf.Min(bigBlindAmount,   bigBlindPlayer.Chips);

        // 扣除筹码并设置当前下注额
        DeductBlind(smallBlindPlayer, actualSmallBlind);
        DeductBlind(bigBlindPlayer,   actualBigBlind);

        // 更新当前最大下注和底池
        _currentBet = actualBigBlind;
        _pot        = actualSmallBlind + actualBigBlind;
    }

    private void DeductBlind(CharacterPackage player, int amount)
    {
        int actualAmount = Mathf.Min(player.Chips, amount);

        player.ModifyChips(-actualAmount);
        player.CurrentBet = actualAmount;

        // 如果筹码不足，可能还需要标记“全下”状态，可扩展处理
        if (actualAmount < amount)
        {
            player.IsAllIn = true; // 假设有这个字段
            Debug.Log($"{player.CharacterName} 筹码不足，仅强制盲注 {actualAmount}，已全下");
        }
    }

    /// 单人决策流程
    private void BettingTurn()
    {
        if (_player == null || _npc == null) return;
        //获得当前下注的人
        var curCharacter = _bettingRule.GetCurBetCharacter();
        if (curCharacter == null)
        {
            Debug.LogException(new Exception("当前获得下注的人物为空,请检查下注逻辑"));
            return;
        }

        GetActionFor();
        // 换人下注
        // _eventCenter.ChangeGameState.Invoke();
    }

    private void GetActionFor()
    {
        if (_player.IsDealer)
        {
            //玩家下注逻辑
        }
        else
        {
            _aiSystem.AIBet(_npc, _player);
        }
    }
}