public class GameSceneInterface : BaseUI
{
    public BaseBtn DrawCard;
    public BaseBtn RollDice;
    private int _totalOperation;

    protected override void FirstInit()
    {
        DrawCard.self.onClick.RemoveListener(DrawCardEvent);
        RollDice.self.onClick.RemoveListener(RollDiceEvent);
        DrawCard.self.onClick.AddListener(DrawCardEvent);
        RollDice.self.onClick.AddListener(RollDiceEvent);
    }

    private void DrawCardEvent()
    {
        // if (_totalOperation >= GM.GameOperation.Operations)
        // {
        //     "操作数达到上限".Log();
        //     return;
        // }
        //
        // GM.CardSystem.GetCard(BelongTo.Player, false);
        // _totalOperation += 1;
    }

    private void RollDiceEvent()
    {
        // if (_totalOperation >= GM.GameOperation.Operations)
        // {
        //     "操作数达到上限".Log();
        //     return;
        // }
        //
        // GM.DiceSystem.GetDice();
        // _totalOperation += 1;
    }

    public void OnSceneEnter()
    {
        throw new System.NotImplementedException();
    }

    public void OnSceneExit()
    {
        throw new System.NotImplementedException();
    }
}