using ExcleTool;

public abstract class Skill
{
    private string    _skillName;
    public  string    SkillName => _skillName;
    private SkillData _skillData;
    public  SkillData SkillData => _skillData;

    public void Init()
    {
    }

    public void Effect()
    {
    }

    public void EndEffect()
    {
    }
}