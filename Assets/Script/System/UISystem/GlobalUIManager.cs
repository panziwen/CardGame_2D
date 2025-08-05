using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class GlobalUIManager : CustomSingleton<GlobalUIManager>
{
    [SerializeField]  private Image                    BG;
    [SerializeField]  public  TitleSceneInterface      titlePanel;
    [SerializeField]  public  StartSceneInterface      startPanel;
    [SerializeField]  public  CharacterSelectInterface characterSelectPanel;
    [SerializeField]  public  TableSceneInterface      npcTablePanel;
    [SerializeField]  public  GameSceneInterface       gamePanel;
    [SerializeField]  public  BettingPanel             bettingPanel;
    [SerializeField]  public  BettingRaise             bettingRaise;
    [SerializeField]  public  UITransition             transition;
    [HideInInspector] public  AllGameUseDataSet        allGameUseDataSet;
    public                    GameFlowController       GameFlow;
    public                    SceneFlowController      SceneFlow;
    public                    EventCenter              EventCenter;

    public void Init(SceneFlowController _sceneFlow, AllGameUseDataSet _allGameUseDataSet)
    {
        SceneFlow         = _sceneFlow;
        allGameUseDataSet = _allGameUseDataSet;
    }

    public void Connect(BettingSystem _bettingSystem, EventCenter _eventCenter, GameFlowController _gameFlow)
    {
        bettingPanel.Connect(_bettingSystem);
        GameFlow    = _gameFlow;
        EventCenter = _eventCenter;
    }

    public void SetCharacter(Character character)
    {
        bettingPanel.SetCharacter(character);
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
        gamePanel.Hide();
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
            case AppScene.Game:            gamePanel.Show(); break;
            case AppScene.Table:           gamePanel.Show(); break;
        }

        // 隐藏过渡面板
        // transition.HideInstant();
    }

    public void ShowOnly(SceneInterfacePanel panel)
    {
        switch (panel)
        {
            case SceneInterfacePanel.BettingPanel:
                ShowAndHide(bettingPanel);
                break;
            case SceneInterfacePanel.BettingRaise:
                ShowAndHide(bettingRaise);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(panel), panel, null);
        }

        return;

        void ShowAndHide(BaseUI uiPanel)
        {
            if (uiPanel.gameObject.activeSelf)
                uiPanel.Hide();
            else
                uiPanel.Show();
        }
    }
}