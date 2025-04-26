using System;
using Sirenix.OdinInspector;

public class TestMono : BaseUI
{
    private bool inited = false;

    private void Awake()
    {
        inited = false;
        DontDestroyOnLoad(gameObject);
    }

    [Button]
    public void InitGame()
    {
        GM.GameController.Init();
    }

    [Button]
    public void StartGame()
    {
        if (!inited)
        {
            InitGame();
        }

        GM.GameController.StartGame();
    }

    [Button]
    public void PublicCard()
    {
        GM.GameController.DealCommunityCards(1);
    }

    [Button]
    public void EndRound()
    {
        GM.Rule.EndRound();
    }

    [Button]
    public void TestPlayCard()
    {
        GM.CardSystem.GetCard(BelongTo.Player, true);
        GM.CardSystem.GetCard(BelongTo.Npc, true);
        GM.CardSystem.GetCard(BelongTo.Public, true);
        GM.CardSystem.GetCard(BelongTo.Player, true);
        GM.CardSystem.GetCard(BelongTo.Npc, true);
        for (var i = 0; i < 4; i++)
        {
            GM.CardSystem.GetCard(BelongTo.Public, true);
        }
    }

    [Button]
    public void NewTurn()
    {
        GM.Table.DestroyAllCard();
        GM.Table.HideAll();
    }
}