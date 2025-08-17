using System.Collections;
using Sirenix.OdinInspector;
using UnityEngine;

public class TestMono : BaseUI
{
    private bool inited;

    private void Awake()
    {
        inited = false;
        DontDestroyOnLoad(gameObject);
    }

    [Button]
    [BoxGroup("测试携程")]
    public void CoroutineTest()
    {
        CoroutineHost.I.Run(TestLoadTime());
    }

    public IEnumerator TestLoadTime()
    {
        yield return new WaitForSeconds(1);
        Debug.Log("协程测试");
    }

    // [Button, BoxGroup("GameFlow")]
    // public void InitGame()
    // {
    //     GM.GameController.Init();
    // }
    //
    // [Button, BoxGroup("GameFlow")]
    // public void StartGame()
    // {
    //     if (!inited)
    //     {
    //         InitGame();
    //     }
    //
    //     GM.GameController.StartGame();
    // }
    //
    // [Button, BoxGroup("GameFlow")]
    // public void NextTurn()
    // {
    // }
    //
    // [Button, FoldoutGroup("Other")]
    // public void PublicCard()
    // {
    //     GM.GameController.DealCommunityCards(1);
    // }
    //
    // [Button, FoldoutGroup("Other")]
    // public void EndRound()
    // {
    //     GM.Rule.EndRound();
    // }
    //
    // [Button, FoldoutGroup("Other")]
    // public void TestPlayCard()
    // {
    //     GM.CardSystem.GetCard(BelongTo.Player, true);
    //     GM.CardSystem.GetCard(BelongTo.Npc, true);
    //     GM.CardSystem.GetCard(BelongTo.Public, true);
    //     GM.CardSystem.GetCard(BelongTo.Player, true);
    //     GM.CardSystem.GetCard(BelongTo.Npc, true);
    //     for (var i = 0; i < 4; i++)
    //     {
    //         GM.CardSystem.GetCard(BelongTo.Public, true);
    //     }
    // }
    //
    // [Button, FoldoutGroup("Other")]
    // public void NewTurn()
    // {
    //     // GM.tableSystem.DestroyAllCard();
    //     // GM.tableSystem.HideAll();
    // }
}