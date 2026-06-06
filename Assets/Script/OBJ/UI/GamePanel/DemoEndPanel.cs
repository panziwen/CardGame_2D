using UnityEngine;

/// <summary>
/// Demo 结束面板：击败第 1 章 Boss 后弹出，引导用户加入 Steam 愿望单。
/// </summary>
public class DemoEndPanel : BaseUI
{
    private const string SteamWishlistUrl = "https://store.steampowered.com/app/xxxxx"; // TODO: 替换为实际 Steam App ID

    private bool _pendingShow;

    /// <summary>
    /// 标记需要弹窗（从 GameFlow 静态方法中调用）。
    /// </summary>
    public void RequestShow()
    {
        _pendingShow = true;
    }

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        if (_pendingShow)
        {
            Show();
            _pendingShow = false;
        }
    }

    /// <summary>
    /// 打开 Steam 愿望单页面（由 UI Button 绑定）。
    /// </summary>
    public void OnAddToWishlistClicked()
    {
        Application.OpenURL(SteamWishlistUrl);
    }

    /// <summary>
    /// 关闭弹窗，继续游玩（由 UI Button 绑定）。
    /// </summary>
    public void OnContinuePlayingClicked()
    {
        Hide();
    }
}
