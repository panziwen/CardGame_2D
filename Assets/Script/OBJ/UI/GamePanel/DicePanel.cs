using System.Collections.Generic;
using UnityEngine;

public class DicePanel : BaseUI
{
    public Transform content;
    public DiceBtn   diceBtn;
    public TitleBtn  使用Btn;
    public TitleBtn  关闭面板Btn;
    public TitleBtn  取消Btn;

    private DiceAttribute curDice;

    public void SetDice(List<DiceAttribute> diceList)
    {
        content.DestroyAllChildren();
        foreach (var o in diceList)
        {
            var dice = Instantiate(diceBtn, content, true);
            dice.Init(o, this);
        }
    }

    public void SetChooseDice(DiceAttribute dice)
    {
        curDice = dice;
    }

    protected override void Init()
    {
        base.Init();
        关闭面板Btn.self.onClick.RemoveAllListeners();
        取消Btn.self.onClick.RemoveAllListeners();
        使用Btn.self.onClick.RemoveAllListeners();
        关闭面板Btn.self.onClick.AddListener(DisPlay);
        使用Btn.self.onClick.AddListener(UseDice);
        取消Btn.self.onClick.AddListener(() =>
        {
            DataStream.I.PlayerAtt.HasUsedDice = true;
            GlobalEventCenter.DiceTurn.Invoke();
            Hide();
        });
    }

    private void DisPlay()
    {
        if (IsOpen)
        {
            Hide();
        }
        else
        {
            Show();
        }
    }

    private void UseDice()
    {
        if (curDice == null) return;
        var player = DataStream.I.PlayerAtt;
        if (player != null)
        {
            player.ExecuteUseDice(curDice);
            player.HasUsedDice = true;
        }

        Hide();
        GlobalUIManager.gamePanel_InGame.EnableDiceBtn();
        GlobalEventCenter.DiceTurn.Invoke();
    }
}