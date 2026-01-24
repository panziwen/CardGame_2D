using System.Collections.Generic;
using UnityEngine;

public class DicePanel : BaseUI
{
    public Transform content;
    public DiceBtn   diceBtn;
    public TitleBtn  关闭面板Btn;
    public TitleBtn  取消Btn;

    public void SetDice(List<DiceAttribute> diceList)
    {
        content.DestroyAllChildren();
        foreach (var o in diceList)
        {
            var dice = Instantiate(diceBtn, content, true);
            dice.Init(o, this);
        }
    }

    protected override void Init()
    {
        base.Init();
        关闭面板Btn.self.onClick.RemoveAllListeners();
        取消Btn.self.onClick.RemoveAllListeners();
        关闭面板Btn.self.onClick.AddListener(Hide);
        取消Btn.self.onClick.AddListener(() => { GlobalEventCenter.CharacterUseDice.Invoke(); });
    }
}