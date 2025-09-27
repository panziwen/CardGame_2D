using System;
using UnityEngine;

public class BettingSystem : BaseSystem
{
    private BettingRule _bettingRule;
    private EventCenter _eventCenter;
    private TableSystem _tableSystem;

    private CharacterPackage PlayerAtt       => _curGameData.PlayerAtt;
    private CharacterPackage NpcAtt          => _curGameData.NpcAtt;
    private CurGameSaveData  _curGameData    => _tableSystem.CurGameSaveData;
    public  CurGameSaveData  CurGameSaveData => _curGameData;
    public  int              BigBlind        => _curGameData.BigBlind;
    public  int              SmallBlind      => _curGameData.SmallBlind;
    public  int              MinBet          => _curGameData.LastBet;
    public  int              MinRaise        => _curGameData.CurrentBet - _curGameData.LastBet; //最小加注
    public  int              CurrentBet      => _curGameData.CurrentBet;                        // 当前本轮最高下注

    public void Init(BettingRule bettingRule, EventCenter eventCenter, TableSystem tableSystem)
    {
        _bettingRule = bettingRule;
        _eventCenter = eventCenter;
        _tableSystem = tableSystem;
        _bettingRule.Connect(this, _eventCenter);
        EventListener();
    }

    public void NewGameInit()
    {
        _curGameData.PlayerAtt.ResetForNewGame();
        _curGameData.NpcAtt.ResetForNewGame();
        _eventCenter.RefreshCharacter.Invoke();
    }

    public void SetDealer(bool isPlayer)
    {
        PlayerAtt.IsDealer = isPlayer;
        NpcAtt.IsDealer    = !isPlayer;
    }

    public void SetBlinds(int bb, int sb)
    {
        _curGameData.SetBlinds(bb, sb);
    }

    public void Check(Character character)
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

    public void Fold(Character character)
    {
        // Fold 表示弃牌，玩家不参与本轮
        character.HasActed   = true;
        character.ActionType = ActionType.Fold;
        _eventCenter.Fold.Invoke();
        character.SelfEventCenter.Fold.Invoke();
        Debug.Log($"{character.CharacterName}Fold");
    }

    public void Call(Character character, int value)
    {
        // Call 表示跟注，把当前下注补齐
        var betToCall = character.CurrentBet + value;
        var check     = character.Chips      - value;
        if (check > 0)
        {
            var actualBet = Math.Min(betToCall, character.Chips);
            _curGameData.SetCurrentBet(actualBet);
            character.ModifyChips(-actualBet);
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

    public void Raise(Character character, int value)
    {
        // Raise 表示加注
        var raiseAmount = value + character.CurrentBet;
        if (raiseAmount > 0)
        {
            var actualBet = Math.Min(raiseAmount, character.Chips);
            _curGameData.SetCurrentBet(actualBet);
            character.ModifyChips(-actualBet);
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

    public void AllIn(Character character)
    {
        // All-in 表示把当前所有筹码都投入赌注
        var allinAmount = character.Chips;
        if (allinAmount > 0)
        {
            _curGameData.SetCurrentBet(allinAmount);
            character.ModifyChips(-allinAmount);
            character.HasActed   = true;
            character.ActionType = ActionType.AllIn;
            _eventCenter.AllIn.Invoke();
            character.SelfEventCenter.AllIn.Invoke();
            Debug.Log($"{character.CharacterName}AllIn");
        }
    }

    private void RefreshCharacter()
    {
        _bettingRule.RefreshCharacterPackage();
    }

    /// 本轮下注流程
    private void StartBettingRound(bool isPreFlop)
    {
        // 重置当前下注
        PlayerAtt.ResetForNewRound();
        NpcAtt.ResetForNewRound();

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
        curCharacter.Bet();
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