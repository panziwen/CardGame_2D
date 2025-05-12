using UnityEngine;
using UnityEngine.UI;

public class StartSceneInterface : BaseUI
{
    [Header("按钮引用")] [SerializeField] private Button btnContinue; // 继续游戏
    [SerializeField]                  private Button btnNewGame;  // 开始新游戏
    [SerializeField]                  private Button btnSettings; // 设置
    [SerializeField]                  private Button btnQuit;     // 退出

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);


        // 绑定按钮事件
        btnContinue.onClick.AddListener(OnContinueClicked);
        btnNewGame.onClick.AddListener(OnNewGameClicked);
        btnSettings.onClick.AddListener(OnSettingsClicked);
        btnQuit.onClick.AddListener(OnQuitClicked);
    }

    #region 按钮回调

    private void OnContinueClicked()
    {
        // TODO: 检查是否有存档
        // bool hasSave = SaveSystem.HasSave();
        var hasSave = false;
        if (hasSave)
        {
            // // 读档并设置当前状态
            // var data = SaveSystem.Load();
            // GameManager.I.AllGameUseDataSet.RestoreFromSave(data);
            // // 切到游戏场景
            // _flow.LoadScene(AppScene.Game);
        }
        else
        {
            // 没存档则新游戏
            OnNewGameClicked();
        }
    }

    private void OnNewGameClicked()
    {
        // 重置游戏数据
        // GameManager.I.AllGameUseDataSet.ResetToDefault();
        // 进入选角流程
        _flow.LoadScene(AppScene.CharacterSelect);
    }

    private void OnSettingsClicked()
    {
        // 显示设置面板
        // SettingsPanel.I.Open();
    }

    private void OnQuitClicked()
    {
        // 退出应用
        Application.Quit();
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        // 解绑事件
        btnContinue.onClick.RemoveListener(OnContinueClicked);
        btnNewGame.onClick.RemoveListener(OnNewGameClicked);
        btnSettings.onClick.RemoveListener(OnSettingsClicked);
        btnQuit.onClick.RemoveListener(OnQuitClicked);
    }

    #endregion
}