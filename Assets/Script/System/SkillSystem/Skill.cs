public abstract class Skill
{
    protected EventCenter GlobalEventCenter;
    protected Character   Owner;
    public    EventCenter EventCenter     { get; } = new();
    public    SkillData   SkillDataEntity { get; private set; }

    protected string              SkillName      => SkillDataEntity.f_SkillName;
    public    TriggerTiming       TriggerTiming  { get; protected set; }
    public    TriggerTiming       UnloadTiming   { get; protected set; }
    public    Character           SkillOwner     => Owner;
    protected SkillTriggerContext CurrentContext { get; private set; }

    private bool IsInitialized { get; set; }

    /// 初始化技能并设置上下文
    public void Setup(SkillData data, Character owner, EventCenter globalEventCenter)
    {
        SkillDataEntity   = data;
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
        EventCenter.SkillEffectFired.RemoveListener(Execute);
        EventCenter.SkillEffectEnd.RemoveListener(Unload);
    }

    public void ConfigureTiming(TriggerTiming triggerTiming, TriggerTiming unloadTiming = TriggerTiming.None)
    {
        TriggerTiming = triggerTiming;
        UnloadTiming  = unloadTiming;
    }

    public void Trigger(SkillTriggerContext context = null)
    {
        CurrentContext = context;
        try
        {
            if (context != null && GlobalEventCenter != null)
                GlobalEventCenter.SkillEffectBefore.Invoke(context);

            EventCenter.SkillEffectFired.Invoke();

            if (context != null && GlobalEventCenter != null)
            {
                context.EffectDispatchCount++;
                GlobalEventCenter.SkillEffect.Invoke(context);
                GlobalEventCenter.SkillEffectAfter.Invoke(context);
            }
        }
        finally
        {
            CurrentContext = null;
        }
    }

    public void TriggerEnd()
    {
        EventCenter.SkillEffectEnd.Invoke();
    }

    private void EventListener()
    {
        EventCenter.SkillEffectFired.AddListener(Execute);
        EventCenter.SkillEffectEnd.AddListener(Unload);
    }
}
