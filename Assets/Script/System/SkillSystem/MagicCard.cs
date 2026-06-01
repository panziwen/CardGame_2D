using UnityEngine;

public class MagicCard : Skill
{
    protected override void OnInit()
    {
        // Magic/Joker card effects are triggered by CardCell with explicit context.
        // Do not subscribe here to avoid duplicate execution.
    }

    protected override void OnEffect()
    {
        if (Owner != null && Owner.Attribute != null && Owner.Attribute.IsSilenced)
        {
            RuntimeLog.Debug($"{Owner.CharacterName} is silenced and cannot use magic cards.");
            Unload();
            return;
        }

        Unload();
    }

    protected override void OnUnload()
    {
        // No global listener to unregister.
    }
}
