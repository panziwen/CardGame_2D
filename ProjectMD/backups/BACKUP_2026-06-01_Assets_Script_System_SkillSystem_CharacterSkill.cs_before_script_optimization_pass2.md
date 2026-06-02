# Backup 2026-06-01

Source: Assets/Script/System/SkillSystem/CharacterSkill.cs
Reason: before script optimization pass 2

```csharp
using UnityEngine;

public class CharacterSkill : Skill
{
    protected override void OnInit()
    {
        if (GlobalEventCenter != null) GlobalEventCenter.OnCharacterSkillEffect.AddListener(Execute);
    }

    protected override void OnEffect()
    {
        // 妫€鏌ユ矇榛樼姸鎬?
        if (Owner != null && Owner.Attribute != null && Owner.Attribute.IsSilenced)
            Debug.Log($"{Owner.CharacterName} passive skill cannot be used.");

        // 瀛愮被閲嶅啓姝ゆ柟娉曞疄鐜板叿浣撴晥鏋?
        // 鏁堟灉鎵ц瀹屽悗閫氬父浼氳嚜鍔ㄥ嵏杞斤紙濡傛灉鏄崟娆℃晥鏋滐級
    }

    /// <summary>
    ///     鏄惧紡鍗歌浇鎶€鑳?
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

```
