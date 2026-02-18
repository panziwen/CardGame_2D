using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class DicePanel : BaseUI
{
    public Transform content;
    public DiceBtn   diceBtn;

    [FormerlySerializedAs("\u4F7F\u7528Btn")]
    public TitleBtn UseBtn;

    [FormerlySerializedAs("\u53D6\u6D88Btn")]
    public TitleBtn CancelBtn;

    private DiceAttribute curDice;

    public void SetDice(List<DiceAttribute> diceList)
    {
        content.DestroyAllChildren();
        curDice = null;
        if (diceList == null || diceList.Count == 0) return;

        foreach (var o in diceList)
        {
            var dice = Instantiate(diceBtn, content, true);
            dice.Init(o, this);
        }

        // Default to first option to avoid stale selection from previous open.
        curDice = diceList[0];
    }

    public void SetChooseDice(DiceAttribute dice)
    {
        curDice = dice;
    }

    protected override void Init()
    {
        base.Init();
        CancelBtn.self.onClick.RemoveAllListeners();
        UseBtn.self.onClick.RemoveAllListeners();
        UseBtn.self.onClick.AddListener(UseDice);
        CancelBtn.self.onClick.AddListener(() =>
        {
            var player = DataStream.I.PlayerAtt;
            if (player != null)
            {
                player.HasUsedDice = true;
                GlobalEventCenter.TurnActionCompleted.Invoke(player);
            }

            GlobalUIManager.I.gamePanel_InGame?.DisableDiceBtn();
            Hide();
        });
    }

    private void UseDice()
    {
        var player = DataStream.I.PlayerAtt;
        if (player == null || player.HasUsedDice) return;
        if (curDice == null) return;

        player.ExecuteUseDice(curDice);
        player.HasUsedDice = true;

        GlobalUIManager.I.gamePanel_InGame?.DisableDiceBtn();
        Hide();
    }
}
