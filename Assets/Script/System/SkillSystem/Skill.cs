public abstract class Skill
{
    public EventCenter GlobalEventCenter;
    public Character   Owner;
    public SkillData   SkillData;
    public EventCenter EventCenter { get; } = new();

    public string        SkillName     => SkillData.f_SkillName;
    public TriggerTiming TriggerTiming { get; }

    public TriggerTiming UnloadTiming { get; }

    public void SkillInit()
    {
        Init();
    }

    public void SetEventCenter(EventCenter eventCenter)
    {
        GlobalEventCenter = eventCenter;
    }

    protected virtual void Init()
    {
    }

    protected virtual void Effect()
    {
    }

    protected virtual void UnLoad()
    {
    }
}