using UnityEngine;

public class CharacterSkill : Skill
{
    protected override void OnInit()
    {
        if (GlobalEventCenter != null) GlobalEventCenter.OnCharacterSkillEffect.AddListener(Execute);
    }

    protected override void OnEffect()
    {
        if (Owner != null && Owner.Attribute != null && Owner.Attribute.IsSilenced)
            RuntimeLog.Debug($"{Owner.CharacterName} passive skill cannot be used.");
    }

    /// <summary>
    ///     Explicitly unloads this skill.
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
