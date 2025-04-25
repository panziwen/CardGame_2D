using UnityEngine;

public class GameFlowController : BaseSystem
{
    [SerializeField] private GameState currentState = GameState.NotStarted;

    // 你可以在 Inspector 里将GameManager拖入此脚本，也可以通过单例等方式获取
    [SerializeField] private GameManager gameManager;

    private void Start()
    {
        // 如果需要，游戏加载启动后可自动开始
        StartGame();
    }

    public void StartGame()
    {
        // 重置牌堆等

        // 进入发牌环节
        DealHoleCards();

        // 更新状态
        currentState = GameState.PreFlop;
        Debug.Log("游戏开始，已发玩家与NPC手牌，进入 PreFlop 阶段");
        // 在此阶段，玩家或NPC可以做下注、跟注、弃牌等操作
    }

    private void sssss()
    {
        CardSystemInit(1);
        DiceSystemInit();
    }

    private void Update()
    {
        // 这里仅演示思路，每次在 Update 中根据当前状态判断是否进行下一步
        // 实际项目中可使用更优雅的方式（协程、事件驱动等）切换状态
        switch (currentState)
        {
            case GameState.PreFlop:
                // 检测玩家和AI操作是否都已完成
                if (HaveAllActorsActed())
                {
                    // 翻三张公共牌
                    DealCommunityCards(3);
                    currentState = GameState.Flop;
                    Debug.Log("进入 Flop 阶段");
                }

                break;

            case GameState.Flop:
                if (HaveAllActorsActed())
                {
                    // 翻第四张公共牌
                    DealCommunityCards(1);
                    currentState = GameState.Turn;
                    Debug.Log("进入 Turn 阶段");
                }

                break;

            case GameState.Turn:
                if (HaveAllActorsActed())
                {
                    // 翻第五张公共牌
                    DealCommunityCards(1);
                    currentState = GameState.River;
                    Debug.Log("进入 River 阶段");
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
                // 已摊牌可做结算、分发奖励等处理
                // 处理完成后可进入下一局
                currentState = GameState.GameEnd;
                Debug.Log("此局结束，可准备下一局");
                break;

            case GameState.GameEnd:
                // 在这里可做下一局的初始化，或等待玩家点击“开始下一局”按钮等
                break;
        }
    }

    // 用于演示：发玩家与对家手牌
    private void DealHoleCards()
    {
        // 示例：从 CardSystem 发两张给玩家，两张给NPC
        gameManager.CardSystem.GetCard(BelongTo.Player, true);
        gameManager.CardSystem.GetCard(BelongTo.Enemy, true);
        gameManager.CardSystem.GetCard(BelongTo.Player, true);
        gameManager.CardSystem.GetCard(BelongTo.Enemy, true);
    }

    // 翻若干张公共牌（Flop翻3, Turn翻1, River翻1）
    private void DealCommunityCards(int count)
    {
        for (int i = 0; i < count; i++)
        {
            gameManager.CardSystem.GetCard(BelongTo.Public, true);
        }

        // 如果需要，翻完后让 Table 显示新发的牌
        gameManager.Table.ShowAll();
    }

    // 检测玩家和 AI 是否都已完成了当前回合需要的行动，返回 true 表示可进入下一阶段
    private bool HaveAllActorsActed()
    {
        // 这里只是示例。实际中，你可能通过检测：
        // - 玩家是否完成操作
        // - AI 是否完成操作
        // - 如果有多个玩家，全部玩家是否已做过行动
        // Demo 可先固定返回 true，测试流程
        return true;
    }

    // 摊牌与结算
    private void Showdown()
    {
        // 调用 GameRule 进行牌型计算与比较
        gameManager.Rule.EndRound();

        // 结束后在下一个状态阶段可以做回收或等待下一局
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