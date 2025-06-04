using UnityEngine;
using System;

public class BettingSystem : BaseSystem
{
    private          CharacterPackage _player;
    private          CharacterPackage _npc;
    private readonly BettingRule      _bettingRule;
    private          EventCenter      _eventCenter;
    private readonly AISystem         _aiSystem;
    private readonly TableSystem      _tableSystem;

    private int _pot;                      // 底池总额
    private int _smallBlind;               // 小盲注金额
    private int _bigBlind;                 // 大盲注金额

    private int pot;               // 底池
    private int _lastBet;              
    private int _currentBet;               // 当前本轮最高下注
    
    public int MinBet{
        get{
return            _lastBet;
        }
    }
    public int MinRaise//最小加注
    {
        get{
            return _currentBet-_lastBet;
        }
    }

    public  int CurrentBet => _currentBet; // 当前本轮最高下注


    public BettingSystem(BettingRule bettingRule, EventCenter eventCenter, AISystem aiSystem, TableSystem tableSystem)
    {
        _bettingRule = bettingRule;
        _eventCenter = eventCenter;
        _aiSystem    = aiSystem;
        _tableSystem = tableSystem;
        _bettingRule.Init(this, _player, _npc, _eventCenter, _tableSystem);
        _eventCenter.ChoseDealer.AddListener(_bettingRule.ChoseDealer);
        _eventCenter.RefreshCharacter.AddListener(RefreshCharacter);
        _eventCenter.PlaceBet.AddListener(StartBettingRound);
        _aiSystem.Init(this);
        EventListener();
    }

    public void Init(CharacterPackage player, CharacterPackage npc)
    {
        _player = player;
        _npc    = npc;
        _pot    = 0;
        _player.ResetForNewGame();
        _npc.ResetForNewGame();
        _eventCenter.RefreshCharacter.Invoke();
    }

    public void SetDealer(bool isPlayer)
    {
        _player.IsDealer = isPlayer;
        _npc.IsDealer    = !isPlayer;
    }

    public void SetBlinds(int bb, int sb)
    {
        _bigBlind               = bb;
        _smallBlind             = sb;
        _tableSystem.bigBlind   = _bigBlind;
        _tableSystem.smallBlind = _smallBlind;
    }

    public void Check(CharacterPackage character)
    {
        // Check 表示玩家不加注也不弃牌，仅在当前下注额等于自己已下注额时可用
        // 这里简单实现为标记该玩家已操作
        character.HasActed = true;
        Debug.Log($"{character.CharacterName}Check");
    }

    public void Fold(CharacterPackage character)
    {
        // Fold 表示弃牌，玩家不参与本轮
        character.HasFolded = true;
        character.HasActed  = true;
        _eventCenter.Fold.Invoke();
        character.EventCenter.Fold.Invoke();
        Debug.Log($"{character.CharacterName}Fold");
    }

    public void Call(CharacterPackage character, int value)
    {
        // Call 表示跟注，把当前下注补齐
        int betToCall = value - character.CurrentBet;
        if (betToCall > 0)
        {
            int actualBet = Math.Min(betToCall, character.Chips);
            character.ModifyChips(-actualBet);
        }

        character.HasActed = true;
        Debug.Log($"{character.CharacterName}Call");
    }

    public void Raise(CharacterPackage character, int value)
    {
        // Raise 表示加注
        int raiseAmount = value - character.CurrentBet;
        if (raiseAmount > 0)
        {
            int actualBet = Math.Min(raiseAmount, character.Chips);
            character.ModifyChips(-actualBet);
        }

        character.HasActed = true;
        Debug.Log($"{character.CharacterName}Raise");
    }

    public void AllIn(CharacterPackage character)
    {
        // All-in 表示把当前所有筹码都投入赌注
        int allinAmount = character.Chips;
        if (allinAmount > 0)
        {
            character.ModifyChips(-allinAmount);
        }

        character.HasActed = true;
        character.IsAllIn  = true;
        _eventCenter.AllIn.Invoke();
        character.EventCenter.AllIn.Invoke();
        Debug.Log($"{character.CharacterName}AllIn");
    }

    private void RefreshCharacter()
    {
        _bettingRule.RefreshCharacterPackage(_player, _npc);
    }

    /// 本轮下注流程
    private void StartBettingRound(bool isPreFlop)
    {
        // 重置当前下注
        _player.ResetForNewRound();
        _npc.ResetForNewRound();
        // _player.CurrentBet = 0;
        // _npc.CurrentBet    = 0;
        _currentBet = 0;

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
            _eventCenter.ChangeGameState.Invoke();
            Debug.Log(new Exception("当前获得下注的人物为空,回合结束"));
            return;
        }

        GetActionFor(curCharacter);
        // 换人下注
        // _eventCenter.ChangeGameState.Invoke();
    }

    private void GetActionFor(CharacterPackage curCharacter)
    {
        _aiSystem.AIBet(curCharacter);
    }

    protected sealed override void EventListener()
    {
        _eventCenter.RotateAction.AddListener(BettingTurn);
    }
}