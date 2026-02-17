public class CharacterSkill : Skill
{
    protected override void OnInit()
    {
        if (GlobalEventCenter != null)
        {
            GlobalEventCenter.OnCharacterSkillEffect.AddListener(Execute);
        }
    }

    protected override void OnEffect()
    {
        // 检查沉默状态
        if (Owner != null && Owner.Attribute != null && Owner.Attribute.IsSilenced)
        {
            UnityEngine.Debug.Log($"{Owner.CharacterName}被动技能无法使用");
            return;
        }

        // 子类重写此方法实现具体效果
        // 效果执行完后通常会自动卸载（如果是单次效果）
    }

    /// <summary>
    /// 显式卸载技能
    /// </summary>
    public void UnloadSkill()
    {
        Unload();
    }

    protected override void OnUnload()
    {
        if (GlobalEventCenter != null)
        {
            GlobalEventCenter.OnCharacterSkillEffect.RemoveListener(Execute);
            GlobalEventCenter.OnCharacterSkillEffectAfter.RemoveListener(Execute);
        }
    }
}