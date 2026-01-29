using TMPro;
using UnityEngine.Serialization;

public class DiceBtn : TitleBtn
{
    private DiceAttribute _dice;
    private DicePanel     _dicePanel;
    public  TMP_Text      diceType;

    public void Init(DiceAttribute dice, DicePanel dicePanel)
    {
        _dice         = dice;
        _dicePanel    = dicePanel;
        diceType.text = dice.DiceType.ToString();
        self.onClick.RemoveAllListeners();
        self.onClick.AddListener(EventoClick);
    }

    private void EventoClick()
    {
        _dicePanel.SetChooseDice(_dice);
    }
}