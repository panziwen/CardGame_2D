# Backup 2026-06-01

Source: Assets/Script/System/SkillSystem/MagicCard.cs
Reason: before script optimization pass 2

```csharp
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
        // 检查沉默状态
        if (Owner != null && Owner.Attribute != null && Owner.Attribute.IsSilenced)
        {
            Debug.Log($"{Owner.CharacterName} is silenced and cannot use magic cards.");
            Unload();
            return;
        }

        // 子类重写此方法实现具体效果
        // 效果执行完后通常会自动卸载（如果是单次效果）
        Unload();
    }

    protected override void OnUnload()
    {
        // No global listener to unregister.
    }
}

```
