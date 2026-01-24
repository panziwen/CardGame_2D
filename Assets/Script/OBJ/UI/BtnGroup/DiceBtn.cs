public class DiceBtn : TitleBtn
{
    private DiceAttribute _dice;
    private DicePanel     _dicePanel;

    public void Init(DiceAttribute dice, DicePanel dicePanel)
    {
        _dice      = dice;
        _dicePanel = dicePanel;
        self.onClick.RemoveAllListeners();
        self.onClick.AddListener(EventoClick);
    }

    private void EventoClick()
    {
        //todo
        // _dicePanel.取消Btn
    }
}