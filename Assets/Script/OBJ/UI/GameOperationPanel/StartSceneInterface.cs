using UnityEngine;

public class StartSceneInterface : BaseUI
{
    [Header("按钮引用")] [SerializeField] private BaseBtn btnContinue; // 继续游戏
    [SerializeField]                  private BaseBtn btnNewGame;  // 开始新游戏
    [SerializeField]                  private BaseBtn btnSettings; // 设置
    [SerializeField]                  private BaseBtn btnQuit;     // 退出

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        CheckContinueGame();
        // 绑定按钮事件
        btnContinue.self.onClick.AddListener(OnContinueClicked);
        btnNewGame.self.onClick.AddListener(OnNewGameClicked);
        btnSettings.self.onClick.AddListener(OnSettingsClicked);
        btnQuit.self.onClick.AddListener(OnQuitClicked);

        //node 测试用
        // btnContinue.self.onClick.Invoke();
    }

    private void CheckContinueGame()
    {
        //node 这里临时
        btnContinue.Hide();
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
        btnContinue.self.onClick.RemoveListener(OnContinueClicked);
        btnNewGame.self.onClick.RemoveListener(OnNewGameClicked);
        btnSettings.self.onClick.RemoveListener(OnSettingsClicked);
        btnQuit.self.onClick.RemoveListener(OnQuitClicked);
    }

    #endregion
}