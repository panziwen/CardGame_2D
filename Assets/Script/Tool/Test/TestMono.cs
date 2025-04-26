using System;
using Sirenix.OdinInspector;

public class TestMono : BaseUI
{
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    [Button]
    public void StartGame()
    {
        GM.GameController.StartGame();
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

        GM.Rule.EndRound();
    }

    [Button]
    public void NewTurn()
    {
        GM.Table.DestroyAllCard();
        GM.Table.HideAll();
    }
}