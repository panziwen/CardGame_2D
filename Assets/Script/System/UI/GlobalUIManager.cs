using System.Collections;
using UnityEngine;

public class GlobalUIManager : CustomSingleton<GlobalUIManager>
{
    [SerializeField] public TitleSceneInterface      titlePanel;
    [SerializeField] public StartSceneInterface      startPanel;
    [SerializeField] public CharacterSelectInterface characterSelectPanel;
    [SerializeField] public GameSceneInterface       gamePanel;
    [SerializeField] public UITransition             transition; // 对应 UITransitionPanel

    /// <summary>
    /// 直接隐藏所有 UI（可在切出后用）
    /// </summary>
    public void HideAll()
    {
        titlePanel.gameObject.SetActive(false);
        startPanel.gameObject.SetActive(false);
        characterSelectPanel.gameObject.SetActive(false);
        gamePanel.gameObject.SetActive(false);
    }

    public void ShowOnly(AppScene scene)
    {
        // 隐藏所有场景Panel
        titlePanel.gameObject.SetActive(false);
        startPanel.gameObject.SetActive(false);
        characterSelectPanel.gameObject.SetActive(false);
        gamePanel.gameObject.SetActive(false);

        // 显示对应场景Panel
        switch (scene)
        {
            case AppScene.Title:           titlePanel.gameObject.SetActive(true); break;
            case AppScene.Start:           startPanel.gameObject.SetActive(true); break;
            case AppScene.CharacterSelect: characterSelectPanel.gameObject.SetActive(true); break;
            case AppScene.Game:            gamePanel.gameObject.SetActive(true); break;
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