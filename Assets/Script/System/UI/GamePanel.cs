public class GamePanel : BaseUI
{
    public BaseBtn DrawCard;
    public BaseBtn RollDice;

    protected override void FirstInit()
    {
        DrawCard.self.onClick.RemoveListener(DrawCardEvent);
        RollDice.self.onClick.RemoveListener(RollDiceEvent);
        DrawCard.self.onClick.AddListener(DrawCardEvent);
        RollDice.self.onClick.AddListener(RollDiceEvent);
    }

    private void DrawCardEvent()
    {
        GM.CardSystem.GetCard();
    }

    private void RollDiceEvent()
    {
        GM.DiceSystem.GetDice();
    }
}