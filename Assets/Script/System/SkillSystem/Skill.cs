public abstract class Skill
{
    protected EventCenter GlobalEventCenter;
    protected Character   Owner;
    private   SkillData   SkillData;
    public    EventCenter EventCenter { get; } = new();

    protected string        SkillName     => SkillData.f_SkillName;
    public    TriggerTiming TriggerTiming { get; protected set; }
    public    TriggerTiming UnloadTiming  { get; protected set; }

    private bool IsInitialized { get; set; }

    /// 初始化技能并设置上下文
    public void Setup(SkillData data, Character owner, EventCenter globalEventCenter)
    {
        SkillData         = data;
        Owner             = owner;
        GlobalEventCenter = globalEventCenter;

        if (!IsInitialized)
        {
            OnInit();
            IsInitialized = true;
        }

        EventListener();
    }

    /// 执行技能效果
    protected void Execute()
    {
        OnEffect();
    }

    /// 卸载技能
    protected void Unload()
    {
        OnUnload();
        IsInitialized = false;
        UnloadEffect();
    }

    protected virtual void OnInit()
    {
    }

    protected abstract void OnEffect();

    protected virtual void OnUnload()
    {
    }

    protected virtual void UnloadEffect()
    {
        EventCenter.SkillEff.RemoveListener(Execute);
        EventCenter.SkillEffEnd.RemoveListener(Unload);
    }

    private void EventListener()
    {
        EventCenter.SkillEff.AddListener(Execute);
        EventCenter.SkillEffEnd.AddListener(Unload);
    }
}