using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GlobalUIManager : CustomSingleton<GlobalUIManager>
{
    [SerializeField] private Image                    BG;
    [SerializeField] public  TitleSceneInterface      titlePanel;
    [SerializeField] public  StartSceneInterface      startPanel;
    [SerializeField] public  CharacterSelectInterface characterSelectPanel;
    [SerializeField] public  GameSceneInterface       gamePanel;
    [SerializeField] public  UITransition             transition; // 对应 UITransitionPanel
    public                   SceneFlowController      SceneFlow;

    public void Init(SceneFlowController sceneFlow)
    {
        SceneFlow = sceneFlow;
    }

    /// <summary>
    ///     直接隐藏所有 UI（可在切出后用）
    /// </summary>
    public void HideAllPanel()
    {
        titlePanel.Hide();
        startPanel.Hide();
        characterSelectPanel.Hide();
        gamePanel.Hide();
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
        }

        // 隐藏过渡面板
        // transition.HideInstant();
    }

    public IEnumerator TransitionTo(AppScene scene)
    {
        // 播放渐隐
        // yield return transition.FadeOut();
        // // 切场景面板 
        // ShowOnly(scene);
        // // 播放渐显
        // yield return transition.FadeIn();
        yield return null;
    }
}