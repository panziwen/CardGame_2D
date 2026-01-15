public class MagicCard : Skill
{
    protected override void OnInit()
    {
        if (GlobalEventCenter != null)
        {
            GlobalEventCenter.OnMagicCardPlayed.AddListener(Execute);
        }
    }

    protected override void OnEffect()
    {
        // 子类重写此方法实现具体效果
        // 效果执行完后通常会自动卸载（如果是单次效果）
        Unload();
    }

    protected override void OnUnload()
    {
        if (GlobalEventCenter != null)
        {
            GlobalEventCenter.OnMagicCardPlayed.RemoveListener(Execute);
        }
    }
}