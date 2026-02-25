using TMPro;

public class DiceBtn : TitleBtn
{
    public  TMP_Text      diceType;
    private DiceAttribute _dice;
    private DicePanel     _dicePanel;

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
