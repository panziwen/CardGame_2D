using TMPro;
using UnityEngine.UI;

public class DiceBtn : TitleBtn
{
    public  TMP_Text      diceType;
    public  Image         diceBG;
    private DiceAttribute _dice;
    private DicePanel     _dicePanel;

    public void Init(DiceAttribute dice, DicePanel dicePanel)
    {
        _dice         = dice;
        _dicePanel    = dicePanel;
        diceType.text = dice.DiceType.ToString();
        self.onClick.RemoveAllListeners();
        self.onClick.AddListener(EventoClick);
        var sprite = ToolBag.GetDiceTypeSprite(AllGameUseDataSet.I, _dice.DiceType);
        if (sprite != null)
        {
            diceBG.sprite = sprite;
        }
    }

    private void EventoClick()
    {
        _dicePanel.SetChooseDice(_dice);
    }
}
