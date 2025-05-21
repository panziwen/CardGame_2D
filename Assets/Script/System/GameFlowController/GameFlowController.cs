using System;
using UnityEngine;

public class GameFlowController : BaseSystem
{
    private readonly AISystem          _aiSystem;
    private readonly GameRule          _gameRule;
    private readonly DiceSystem        _diceSystem;
    private readonly CardSystem        _cardSystem;
    private readonly TableSystem       _tableSystem;
    private readonly BettingSystem     _bettingSystem;
    private readonly EventCenter       _eventCenter;
    private readonly AllGameUseDataSet _allGameUseDataSet;
    private readonly GameOperation     _gameOperation;

    public GameState currentState = GameState.NotStarted;

    private bool playerActed = false;

    public GameFlowController(AISystem aISystem, GameRule gameRule, DiceSystem diceSystem, CardSystem cardSystem,
                              TableSystem tableSystem, BettingSystem bettingSystem, EventCenter eventCenter,
                              AllGameUseDataSet allGameUseDataSet, GameOperation gameOperation)
    {
        _aiSystem          = aISystem;
        _gameRule          = gameRule;
        _diceSystem        = diceSystem;
        _cardSystem        = cardSystem;
        _tableSystem       = tableSystem;
        _bettingSystem     = bettingSystem;
        _eventCenter       = eventCenter;
        _allGameUseDataSet = allGameUseDataSet;
        _gameOperation     = gameOperation;
    }

    public void StartGame()
    {
        currentState = GameState.NotStarted;
        OnPhaseStart(currentState);
        Debug.Log("游戏开始，已发玩家与NPC手牌，进入 PreFlop 阶段");
    }

    private void ChangeNextSteep()
    {
        switch (currentState)
        {
            // case GameState.PreFlop:
            //     if (HaveAllActorsActed())
            //     {
            //         DealCommunityCards(3);
            //         currentState = GameState.Flop;
            //         OnPhaseStart(currentState);
            //     }
            //
            //     break;
            //
            // case GameState.Flop:
            //     if (HaveAllActorsActed())
            //     {
            //         DealCommunityCards(1);
            //         currentState = GameState.Turn;
            //         OnPhaseStart(currentState);
            //     }
            //
            //     break;
            //
            // case GameState.Turn:
            //     if (HaveAllActorsActed())
            //     {
            //         DealCommunityCards(1);
            //         currentState = GameState.River;
            //         OnPhaseStart(currentState);
            //     }
            //
            //     break;
            //
            // case GameState.River:
            //     if (HaveAllActorsActed())
            //     {
            //         currentState = GameState.Showdown;
            //         Debug.Log("进入摊牌阶段 Showdown");
            //         Showdown();
            //     }
            //
            //     break;
            //
            // case GameState.Showdown:
            //     currentState = GameState.GameEnd;
            //     Debug.Log("此局结束，可准备下一局");
            //     break;
            //
            // case GameState.GameEnd:
            //     break;
            case GameState.NotStarted:
                currentState = GameState.StartRound;
                break;
            case GameState.StartRound:
            case GameState.DealHoleCards:
            case GameState.PreFlopBetting:
            case GameState.DealFlop:
            case GameState.FlopBetting:
            case GameState.DealTurn:
            case GameState.TurnBetting:
            case GameState.DealRiver:
            case GameState.RiverBetting:
            case GameState.Showdown:
            case GameState.EndRound:
            default: break;
        }

        OnPhaseStart(currentState);
    }

    private void OnPhaseStart(GameState state)
    {
        switch (currentState)
        {
            //node
            // case GameState.PreFlop:
            //     if (HaveAllActorsActed())
            //     {
            //         DealCommunityCards(3);
            //         currentState = GameState.Flop;
            //         OnPhaseStart(currentState);
            //     }
            //
            //     break;
            //
            // case GameState.Flop:
            //     if (HaveAllActorsActed())
            //     {
            //         DealCommunityCards(1);
            //         currentState = GameState.Turn;
            //         OnPhaseStart(currentState);
            //     }
            //
            //     break;
            //
            // case GameState.Turn:
            //     if (HaveAllActorsActed())
            //     {
            //         DealCommunityCards(1);
            //         currentState = GameState.River;
            //         OnPhaseStart(currentState);
            //     }
            //
            //     break;
            //
            // case GameState.River:
            //     if (HaveAllActorsActed())
            //     {
            //         currentState = GameState.Showdown;
            //         Debug.Log("进入摊牌阶段 Showdown");
            //         Showdown();
            //     }
            //
            //     break;
            //
            // case GameState.Showdown:
            //     currentState = GameState.GameEnd;
            //     Debug.Log("此局结束，可准备下一局");
            //     break;
            //
            // case GameState.GameEnd:
            //     break;
            case GameState.NotStarted:
                InitThisGame();
                break;
            case GameState.StartRound:
                DealHoleCards();
                break;
            case GameState.DealHoleCards:
            case GameState.PreFlopBetting:
            case GameState.DealFlop:
            case GameState.FlopBetting:
            case GameState.DealTurn:
            case GameState.TurnBetting:
            case GameState.DealRiver:
            case GameState.RiverBetting:
            case GameState.Showdown:
            case GameState.EndRound:
            default: break;
        }

        ResetActors();
        // aiSystem.DoAction(state); // AI 立即行动（测试用）
        Debug.Log($"进入阶段：{state}");
    }

    private void InitThisGame()
    {
        _tableSystem.CreateTable();
        _eventCenter.TableInit.AddListener(() =>
        {
            CardAndDiceInit();
            ChangeNextSteep();
        });
    }

    private void DealHoleCards()
    {
        //bug 这里有问题 不应该显示 但是现在是测试中 所以需要显示
        //bug 这里有问题 不应该显示 但是现在是测试中 所以需要显示
        //bug 这里有问题 不应该显示 但是现在是测试中 所以需要显示
        _cardSystem.GetCard(BelongTo.Player, true);
        _cardSystem.GetCard(BelongTo.Npc,    true);
        _cardSystem.GetCard(BelongTo.Player, true);
        _cardSystem.GetCard(BelongTo.Npc,    true);
    }

    public void DealCommunityCards(int count)
    {
        for (int i = 0; i < count; i++)
        {
            _cardSystem.GetCard(BelongTo.Public, true);
        }
    }

    private bool HaveAllActorsActed()
    {
        // return playerActed && aiSystem.HasActed;
        return false;
    }

    private void ResetActors()
    {
        playerActed = false;
        // aiSystem.Reset();
    }

    // 手动调用此方法表示玩家完成了行动
    public void PlayerAct()
    {
        playerActed = true;
    }

    private void Showdown()
    {
        _gameRule.EndRound();
    }


    private void CardAndDiceInit()
    {
        _cardSystem.SetDeck();
        _cardSystem.Init();
        _diceSystem.Init();
    }
}