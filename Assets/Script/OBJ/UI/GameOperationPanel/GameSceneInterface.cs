public class GameSceneInterface : BaseUI
{
    public BaseBtn DrawCard;
    public BaseBtn RollDice;

    private int _totalOperation;

    // [SerializeField] private TMP_Text           txtPhase;
    // [SerializeField] private GameObject         resultPanel;
    // [SerializeField] private TMP_Text           txtResult;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        var playerBoard = GameFlow.CreateCharacter();
        DrawCard.self.onClick.AddListener(DrawCardEvent);
        RollDice.self.onClick.AddListener(RollDiceEvent);
        GameFlow.StartGame();
        GlobalUIManager.I.SetCharacter(playerBoard);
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

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        DrawCard.self.onClick.RemoveListener(DrawCardEvent);
        RollDice.self.onClick.RemoveListener(RollDiceEvent);
        // 解绑事件
        // _gameFlow.OnPhaseChanged -= HandlePhaseChanged;
        // _gameFlow.OnGameEnd      -= HandleGameEnd;
    }
}