using UnityEngine;

public class GameFlowController : BaseSystem
{
    public GameState currentState = GameState.NotStarted;

    private bool playerActed = false;
    public AISystem aiSystem => GM.AI;


    public void StartGame()
    {
        SelectContent();
        DealHoleCards();
        currentState = GameState.PreFlop;
        OnPhaseStart(currentState);
        Debug.Log("游戏开始，已发玩家与NPC手牌，进入 PreFlop 阶段");
    }

    private void SelectContent()
    {
        CardSystemInit(1);
        DiceSystemInit();
    }

    private void ChangeNextSteep()
    {
        switch (currentState)
        {
            case GameState.PreFlop:
                if (HaveAllActorsActed())
                {
                    DealCommunityCards(3);
                    currentState = GameState.Flop;
                    OnPhaseStart(currentState);
                }

                break;

            case GameState.Flop:
                if (HaveAllActorsActed())
                {
                    DealCommunityCards(1);
                    currentState = GameState.Turn;
                    OnPhaseStart(currentState);
                }

                break;

            case GameState.Turn:
                if (HaveAllActorsActed())
                {
                    DealCommunityCards(1);
                    currentState = GameState.River;
                    OnPhaseStart(currentState);
                }

                break;

            case GameState.River:
                if (HaveAllActorsActed())
                {
                    currentState = GameState.Showdown;
                    Debug.Log("进入摊牌阶段 Showdown");
                    Showdown();
                }

                break;

            case GameState.Showdown:
                currentState = GameState.GameEnd;
                Debug.Log("此局结束，可准备下一局");
                break;

            case GameState.GameEnd:
                break;
        }
    }

    private void OnPhaseStart(GameState state)
    {
        ResetActors();
        // aiSystem.DoAction(state); // AI 立即行动（测试用）
        Debug.Log($"进入阶段：{state}");
    }

    private void DealHoleCards()
    {
        //bug 这里有问题 不应该显示 但是现在是测试中 所以需要显示
        //bug 这里有问题 不应该显示 但是现在是测试中 所以需要显示
        //bug 这里有问题 不应该显示 但是现在是测试中 所以需要显示
        GM.CardSystem.GetCard(BelongTo.Player, true);
        GM.CardSystem.GetCard(BelongTo.Npc, true);
        GM.CardSystem.GetCard(BelongTo.Player, true);
        GM.CardSystem.GetCard(BelongTo.Npc, true);
    }

    private void DealCommunityCards(int count)
    {
        for (int i = 0; i < count; i++)
        {
            GM.CardSystem.GetCard(BelongTo.Public, true);
        }

        GM.Table.ShowAll();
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
        GM.Rule.EndRound();
    }

    private void CardSystemInit(int __deck)
    {
        GM.CardSystem.SetDeck(__deck);
        GM.CardSystem.Init();
    }

    private void DiceSystemInit()
    {
        GM.DiceSystem.Init();
    }
}