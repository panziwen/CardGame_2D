public abstract class Skill
{
    public EventCenter GlobalEventCenter;
    public Character   Owner;
    public SkillData   SkillData;
    public EventCenter EventCenter { get; } = new();

    public string        SkillName     => SkillData.f_SkillName;
    public TriggerTiming TriggerTiming { get; protected set; }
    public TriggerTiming UnloadTiming  { get; protected set; }

    public bool IsInitialized { get; private set; }

    /// <summary>
    /// 初始化技能并设置上下文
    /// </summary>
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

    /// <summary>
    /// 执行技能效果
    /// </summary>
    protected void Execute()
    {
        OnEffect();
    }

    /// <summary>
    /// 卸载技能
    /// </summary>
    protected void Unload()
    {
        OnUnload();
        IsInitialized = false;
    }

    protected virtual void OnInit()
    {
    }

    protected abstract void OnEffect();

    protected virtual void OnUnload()
    {
    }

    private void EventListener()
    {
        EventCenter.SkillEff.AddListener(Execute);
        EventCenter.SkillEffEnd.AddListener(Unload);
    }
}