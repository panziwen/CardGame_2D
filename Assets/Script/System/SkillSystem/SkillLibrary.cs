public partial class SkillLibrary
{
    public abstract class Skill
    {
        private string _skillName;
        public  string SkillName => _skillName;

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
}