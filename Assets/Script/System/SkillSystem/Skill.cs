public abstract class Skill
{
    private TriggerTiming _triggerTiming;
    private TriggerTiming _unloadTiming;
    public  EventCenter   EventCenter => _eventCenter;
    public  EventCenter   GlobalEventCenter;
    private EventCenter   _eventCenter = new EventCenter();
    public  string        SkillName     => SkillData.f_SkillName;
    public  TriggerTiming TriggerTiming => _triggerTiming;
    public  TriggerTiming UnloadTiming  => _unloadTiming;
    public  Character     Owner;
    public  SkillData     SkillData;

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