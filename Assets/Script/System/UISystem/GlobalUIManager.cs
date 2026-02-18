using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class GlobalUIManager : CustomSingleton<GlobalUIManager>
{
    [SerializeField]  private Image                       BG;
    [SerializeField]  public  TitleSceneInterface         titlePanel;
    [SerializeField]  public  StartSceneInterface         startPanel;
    [SerializeField]  public  CharacterSelectInterface    characterSelectPanel;
    [SerializeField]  public  TableSceneInterface         npcTablePanel;
    [SerializeField]  public  GameSceneInterfaceInGame    gamePanel_InGame;
    [SerializeField]  public  GameSceneInterfaceNotInGame gamePanel_NotInGame;
    [SerializeField]  public  ContinuePanel               continuePanel;
    [SerializeField]  public  BettingPanel                bettingPanel;
    [SerializeField]  public  BettingRaise                bettingRaise;
    [SerializeField]  public  UITransition                transition;
    [SerializeField]  public  DicePanel                   dicePanel;
    [HideInInspector] public  AllGameUseDataSet           allGameUseDataSet;
    public                    SceneFlowController         SceneFlow;

    public void Init(SceneFlowController _sceneFlow, AllGameUseDataSet _allGameUseDataSet)
    {
        SceneFlow         = _sceneFlow;
        allGameUseDataSet = _allGameUseDataSet;
    }

    /// <summary>
    ///     直接隐藏所有 UI（可在切出后用）
    /// </summary>
    public void HideAllPanel()
    {
        titlePanel.Hide();
        startPanel.Hide();
        characterSelectPanel.Hide();
        npcTablePanel.Hide();
        gamePanel_InGame.Hide();
        gamePanel_NotInGame.Hide();
        bettingPanel.Hide();
        bettingRaise.Hide();
    }

    public void HideBG()
    {
        BG.gameObject.SetActive(false);
    }

    public void ShowBG()
    {
        BG.gameObject.SetActive(true);
    }

    public void ShowOnly(AppScene scene)
    {
        // 隐藏所有场景Panel
        HideAllPanel();

        // 显示对应场景Panel
        switch (scene)
        {
            case AppScene.Title:           titlePanel.Show(); break;
            case AppScene.Start:           startPanel.Show(); break;
            case AppScene.CharacterSelect: characterSelectPanel.Show(); break;
            case AppScene.Game:            gamePanel_InGame.Show(); break;
            case AppScene.World:           break;
        }

        // 隐藏过渡面板
        // transition.HideInstant();
    }

    public void ShowPanel(SceneInterfacePanel panel)
    {
        switch (panel)
        {
            case SceneInterfacePanel.BettingPanel:
                bettingPanel.Show();
                break;
            case SceneInterfacePanel.BettingRaise:
                bettingRaise.Show();
                bettingRaise.SetBet();
                break;
            case SceneInterfacePanel.DicePanel:
                Close(SceneInterfacePanel.BettingPanel);
                var player = DataStream.I?.PlayerAtt;
                dicePanel.SetDice(player?.dicePackger);
                dicePanel.Show();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(panel), panel, null);
        }
    }

    public void Close(SceneInterfacePanel panel)
    {
        switch (panel)
        {
            case SceneInterfacePanel.BettingPanel:
                bettingPanel.Hide();
                break;
            case SceneInterfacePanel.BettingRaise:
                bettingRaise.Hide();
                break;
            case SceneInterfacePanel.DicePanel:
                dicePanel.Hide();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(panel), panel, null);
        }
    }
}
