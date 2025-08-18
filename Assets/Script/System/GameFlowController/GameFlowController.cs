using System;
using UnityEngine;
using Object = UnityEngine.Object;

public class GameFlowController : BaseSystem
{
    private AISystem          _aiSystem;
    private AllGameUseDataSet _allGameUseDataSet;
    private BettingRule       _bettingRule;
    private BettingSystem     _bettingSystem;
    private CardRule          _cardRule;
    private CardSystem        _cardSystem;
    private GameState         _currentState = GameState.NotStarted;
    private DiceSystem        _diceSystem;
    private EventCenter       _eventCenter;
    private GameOperation     _gameOperation;

    private Character   _npc;
    private Character   _player;
    private TableSystem _tableSystem;

    private CustomEvent ChangeGameState    => _eventCenter.ChangeGameState;
    private CustomEvent ChoseDealer        => _eventCenter.ChoseDealer;
    private CustomEvent UseDice            => _eventCenter.UseDice;
    private CustomEvent GetDiceToCharacter => _eventCenter.GetDiceToCharacter;
    private CustomEvent AllIn              => _eventCenter.AllIn;
    private CustomEvent Fold               => _eventCenter.Fold;


    public void Init(AISystem          aISystem, CardRule cardRule, BettingRule bettingRule, DiceSystem diceSystem,
                     CardSystem        cardSystem,
                     TableSystem       tableSystem,       BettingSystem bettingSystem, EventCenter eventCenter,
                     AllGameUseDataSet allGameUseDataSet, GameOperation gameOperation)
    {
        _aiSystem          = aISystem;
        _cardRule          = cardRule;
        _bettingRule       = bettingRule;
        _diceSystem        = diceSystem;
        _cardSystem        = cardSystem;
        _tableSystem       = tableSystem;
        _bettingSystem     = bettingSystem;
        _eventCenter       = eventCenter;
        _allGameUseDataSet = allGameUseDataSet;
        _gameOperation     = gameOperation;
        EventListener();
        Connect();
    }

    public Character CreateCharacter(CharacterData data)
    {
        if (data != null)
        {
            var       character       = _allGameUseDataSet.Character.Find(d => d.Name == data.f_CID);
            Character characterPrefab = null;
            if (character != null && character.Prefab != null)
            {
                characterPrefab = Object.Instantiate(character.Prefab);
                characterPrefab.CharacterInit(data, _aiSystem, _tableSystem, _eventCenter);
            }

            if (data.IsPlayer())
            {
                _player = characterPrefab;
                Object.DontDestroyOnLoad(_player);
            }

            if (data.IsNpc() || data.IsBoss())
            {
                _npc = characterPrefab;
            }

            return characterPrefab;
        }

        Debug.LogException(new Exception("当前传入数据为空,请检查表格数据"));
        return null;
    }

    protected sealed override void EventListener()
    {
        ChangeGameState.AddListener(ChangeNextSteep);
        AllIn.AddListener(AllInEvent);
        Fold.AddListener(FoldEvent);
    }

    private void AllInEvent()
    {
        // 玩家或NPC选择All-In，将自己的所有筹码推入底池
        // 确认当前为可下注阶段
        if (_currentState != GameState.PreFlopBetting &&
            _currentState != GameState.FlopBetting    &&
            _currentState != GameState.TurnBetting    &&
            _currentState != GameState.RiverBetting)
            return;

        _currentState = GameState.SomeOneAllIn;
    }

    private void FoldEvent()
    {
        // 玩家弃牌后，直接进入本轮结算
        _currentState = GameState.SomeOneAllIn;
    }

    private void Connect()
    {
        _tableSystem.Connect(_bettingSystem, _cardSystem, _diceSystem);
    }

    #region GameState

    public void ConnectCharacter()
    {
        if (_player == null || _npc == null)
        {
            Debug.LogException(new Exception("当前玩家或者敌人的数据为空,请检查具体数据"));
            return;
        }

        _player.ConnectEnemy(_npc);
        _npc.ConnectEnemy(_player);
        _tableSystem.SetCharacter(_player, _npc);
    }

    #endregion

    #region GameFlow

    public void StartGame()
    {
        _currentState = GameState.NotStarted;
        OnPhaseStart();
    }

    private void ChangeNextSteep()
    {
        switch (_currentState)
        {
            case GameState.NotStarted:     _currentState = GameState.StartRound; break;
            case GameState.StartRound:     _currentState = GameState.DealHoleCards; break;
            case GameState.DealHoleCards:  _currentState = GameState.PreFlopBetting; break;
            case GameState.PreFlopBetting: _currentState = GameState.DealFlop; break;
            case GameState.DealFlop:       _currentState = GameState.FlopBetting; break;
            case GameState.FlopBetting:    _currentState = GameState.DealTurn; break;
            case GameState.DealTurn:       _currentState = GameState.TurnBetting; break;
            case GameState.TurnBetting:    _currentState = GameState.DealRiver; break;
            case GameState.DealRiver:      _currentState = GameState.RiverBetting; break;
            case GameState.RiverBetting:   _currentState = GameState.Showdown; break;
            case GameState.Showdown:       _currentState = GameState.EndRound; break;
            case GameState.EndRound:       _currentState = GameState.StartRound; break;
            case GameState.SomeOneAllIn:   _currentState = GameState.Showdown; break;
        }

        OnPhaseStart();
    }

    private void OnPhaseStart()
    {
        switch (_currentState)
        {
            case GameState.NotStarted:     InitThisGame(); break;
            case GameState.StartRound:     StartRound(); break;
            case GameState.DealHoleCards:  DealHoleCards(); break;
            case GameState.PreFlopBetting: PreFlopBetting(); break;
            case GameState.DealFlop:       DealFlop(); break;
            case GameState.FlopBetting:    FlopBetting(); break;
            case GameState.DealTurn:       DealTurn(); break;
            case GameState.TurnBetting:    TurnBetting(); break;
            case GameState.DealRiver:      DealRiver(); break;
            case GameState.RiverBetting:   RiverBetting(); break;
            case GameState.Showdown:       Showdown(); break;
            case GameState.EndRound:       EndRound(); break;
        }
    }

    private void InitThisGame()
    {
        _tableSystem.CreateTable();
        _eventCenter.TableInit.AddListener(() =>
        {
            CardAndDiceInit();
            ChangeGameState.Invoke();
        });
    }

    private void StartRound()
    {
        ChoseDealer.Invoke();
        GetDiceToCharacter.Invoke();
        ChangeGameState.Invoke();
    }

    private void DealHoleCards()
    {
        if (_player != null && _npc != null)
        {
            if (_player.Attribute.IsDealer)
            {
                _npc.DrawCard();
            }
            else
            {
                _player.DrawCard();
            }
        }

        //bug 
        while (true)
        {
            var canBreak = SetCard();
            if (!canBreak) continue;
            UseDice.Invoke(); //node 初步设计非强制
            ChangeGameState.Invoke();
            break;
        }
    }

    private bool SetCard()
    {
        //bug 这个代码要重新整理删除
        var next = _tableSystem.SetBelongTo(_currentState);
        if (next == BelongTo.No) return true;
        if (next == BelongTo.Player)
        {
            _player.DrawCard();
            return false;
        }

        if (next == BelongTo.Npc)
        {
            _npc.DrawCard();
            return false;
        }

        if (next == BelongTo.Public)
        {
            var card = _cardSystem.DrawCards();
            _tableSystem.SetCards(card, BelongTo.Public);
        }

        return false;
    }

    private void PreFlopBetting()
    {
        _eventCenter.PlaceBet.Invoke(false);
    }

    private void DealFlop()
    {
        //bug 
        while (true)
        {
            var canBreak = SetCard();
            if (!canBreak) continue;
            UseDice.Invoke(); //node 初步设计强制 骰子效果影响翻牌区
            ChangeGameState.Invoke();
            break;
        }
    }

    private void FlopBetting()
    {
        _eventCenter.PlaceBet.Invoke(false);
    }

    private void DealTurn()
    {
        //bug 
        while (true)
        {
            var canBreak = SetCard();
            if (!canBreak) continue;
            UseDice.Invoke(); //node 初步设计强制 骰子效果影响转牌
            ChangeGameState.Invoke();
            break;
        }
    }

    private void TurnBetting()
    {
        _eventCenter.PlaceBet.Invoke(false);
    }

    private void DealRiver()
    {
        //bug 
        while (true)
        {
            var canBreak = SetCard();
            if (!canBreak) continue;
            UseDice.Invoke(); //node 初步设计强制 骰子效果影响河牌
            ChangeGameState.Invoke();
            break;
        }
    }

    private void RiverBetting()
    {
        _eventCenter.PlaceBet.Invoke(false);
    }

    private void Showdown()
    {
        UseDice.Invoke(); //node 初步设计非强制
        _currentState = GameState.Showdown;
        CheckCard();
        _tableSystem.FlipCard();
        _cardSystem.EndRound();
        CoroutineHost.I.Run(ChangeGameState.Invoke, 5);
    }

    private void EndRound()
    {
        if (_tableSystem.CanContinueThisGame == false)
        {
            Debug.Log("Chips is not enough,GameEnd");
            Debug.Log($"Final Winner is {(_player.Attribute.Chips > _npc.Attribute.Chips ? _player.Attribute.CharacterName : _npc.Attribute.CharacterName)}");
            return;
        }

        ClearCardsInHand();
        _tableSystem.ReTurn();
        _cardSystem.ReTurn();
        ChangeGameState.Invoke();

        void ClearCardsInHand()
        {
            _player.Attribute.HandCards.Clear();
            _npc.Attribute.HandCards.Clear();
        }
    }

    private void CardAndDiceInit()
    {
        _cardSystem.SetDeck();
        _cardSystem.NewGameInit();
        _diceSystem.NewGameInit();
    }

    private void CheckCard()
    {
        FillHand(_player, BelongTo.Player, 2);
        FillHand(_npc,    BelongTo.Npc,    2);
        FillPublicCards(5);

        // 补手牌
        void FillHand(Character character, BelongTo belongTo, int targetCount)
        {
            var need = targetCount - character.Attribute.HandCards.Count;
            for (var i = 0; i < need; i++)
            {
                character.DrawCard();
                _tableSystem.SetBelongToNext(belongTo);
            }
        }

        // 补公共牌
        void FillPublicCards(int targetCount)
        {
            var need = targetCount - _tableSystem.PublicCardCells.Count;
            for (var i = 0; i < need; i++)
            {
                var card = _cardSystem.DrawCards();
                _tableSystem.SetBelongToNext(BelongTo.Public);
                _tableSystem.SetCards(card, BelongTo.Public);
            }
        }
    }

    #endregion
}