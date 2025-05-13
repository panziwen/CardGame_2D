using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameSceneInterface : BaseUI
{
    public                   BaseBtn            DrawCard;
    public                   BaseBtn            RollDice;
    private                  int                _totalOperation;
    // [SerializeField] private TMP_Text           txtPhase;
    // [SerializeField] private GameObject         resultPanel;
    // [SerializeField] private TMP_Text           txtResult;
    private                  GameFlowController _gameFlow;

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        DrawCard.self.onClick.AddListener(DrawCardEvent);
        RollDice.self.onClick.AddListener(RollDiceEvent);
        _gameFlow = GameManager.I.GameController;
        // 隐藏结果面板
        // resultPanel.SetActive(false);
        // 游戏初始化
        _gameFlow.GameInit();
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