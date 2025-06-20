using ExcleTool;

public abstract class Skill
{
    private string        _skillName;
    private SkillData     _skillData;
    private TriggerTiming _triggerTiming;
    private TriggerTiming _unloadTiming;
    public  EventCenter   EventCenter => _eventCenter;
    private EventCenter   _eventCenter;
    public  string        SkillName     => _skillName;
    public  SkillData     SkillData     => _skillData;
    public  TriggerTiming TriggerTiming => _triggerTiming;
    public  TriggerTiming UnloadTiming  => _unloadTiming;

    public void SkillInit()
    {
        Init();
    }

    public void SetEventCenter(EventCenter eventCenter)
    {
        _eventCenter = eventCenter;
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