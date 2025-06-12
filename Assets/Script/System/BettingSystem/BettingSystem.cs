using UnityEngine;
using System;

public class BettingSystem : BaseSystem
{
    private          CharacterPackage _player => _curGameData.Player;
    private          CharacterPackage _npc    => _curGameData.Npc;
    private readonly BettingRule      _bettingRule;
    private          EventCenter      _eventCenter;
    private readonly AISystem         _aiSystem;
    private readonly TableSystem      _tableSystem;
    private          CurGameData      _curGameData => _tableSystem.CurGameData;
    public           CurGameData      CurGameData  => _curGameData;
    public           int              BigBlind     => _curGameData.BigBlind;
    public           int              SmallBlind   => _curGameData.SmallBlind;
    public           int              MinBet       => _curGameData.LastBet;
    public           int              MinRaise     => _curGameData.CurrentBet - _curGameData.LastBet; //最小加注
    public           int              CurrentBet   => _curGameData.CurrentBet;                        // 当前本轮最高下注

    public BettingSystem(BettingRule bettingRule, EventCenter eventCenter, AISystem aiSystem, TableSystem tableSystem)
    {
        _bettingRule = bettingRule;
        _eventCenter = eventCenter;
        _aiSystem    = aiSystem;
        _tableSystem = tableSystem;
        _bettingRule.Init(this, _eventCenter);
        _aiSystem.Init(this);
        EventListener();
    }

    public void Init()
    {
        _curGameData.Player.ResetForNewGame();
        _curGameData.Npc.ResetForNewGame();
        _eventCenter.RefreshCharacter.Invoke();
    }

    public void SetDealer(bool isPlayer)
    {
        _player.IsDealer = isPlayer;
        _npc.IsDealer    = !isPlayer;
    }

    public void SetBlinds(int bb, int sb)
    {
        _curGameData.SetBlinds(bb, sb);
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
        int betToCall = character.CurrentBet + value;
        int check     = character.Chips      - value;
        if (check > 0)
        {
            int actualBet = Math.Min(betToCall, character.Chips);
            character.ModifyChips(-actualBet);
            _curGameData.SetCurrentBet(actualBet);
        }

        character.HasActed = true;
        Debug.Log($"{character.CharacterName}Call");
    }

    public void Raise(CharacterPackage character, int value)
    {
        // Raise 表示加注
        int raiseAmount = value + character.CurrentBet;
        if (raiseAmount > 0)
        {
            int actualBet = Math.Min(raiseAmount, character.Chips);
            character.ModifyChips(-actualBet);
            _curGameData.SetCurrentBet(actualBet);
            if (actualBet == character.Chips)
            {
                character.IsAllIn = true;
            }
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
            _curGameData.SetCurrentBet(allinAmount);
        }

        character.HasActed = true;
        character.IsAllIn  = true;
        _eventCenter.AllIn.Invoke();
        character.EventCenter.AllIn.Invoke();
        Debug.Log($"{character.CharacterName}AllIn");
    }

    private void RefreshCharacter()
    {
        _bettingRule.RefreshCharacterPackage();
    }

    /// 本轮下注流程
    private void StartBettingRound(bool isPreFlop)
    {
        // 重置当前下注
        _player.ResetForNewRound();
        _npc.ResetForNewRound();

        // 正常下注
        BettingTurn();
    }

    /// 单人决策流程
    private void BettingTurn()
    {
        if (_player == null || _npc == null) return;
        //获得当前下注的人
        var curCharacter = GetCurBetCharacter();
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

    private void ChoseDealer()
    {
        _bettingRule.ChoseDealer();
    }

    private CharacterPackage GetCurBetCharacter()
    {
        return _bettingRule.GetCurBetCharacter();
    }

    protected sealed override void EventListener()
    {
        _eventCenter.RotateAction.AddListener(BettingTurn);
        _eventCenter.ChoseDealer.AddListener(ChoseDealer);
        _eventCenter.RefreshCharacter.AddListener(RefreshCharacter);
        _eventCenter.PlaceBet.AddListener(StartBettingRound);
    }
}