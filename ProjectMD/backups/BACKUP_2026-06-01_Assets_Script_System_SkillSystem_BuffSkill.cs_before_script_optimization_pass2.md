# Backup 2026-06-01

Source: Assets/Script/System/SkillSystem/BuffSkill.cs
Reason: before script optimization pass 2

```csharp
using System;
using SkillSystem;
using UnityEngine;

/// <summary>
///     杩愯鏃舵妸涓€涓?BuffDefinition 浣滀负 Skill 浣跨敤鐨勫皝瑁呯被銆?
///     璇存槑锛氭绫讳笉鍦ㄥ懡鍚嶇┖闂翠腑锛堜笌椤圭洰涓幇鏈夌殑 Skill 淇濇寔鐩稿悓鏌ユ壘鏂瑰紡锛夛紝缁ф壙鑷」鐩殑 `Skill` 鍩虹被銆?
///     鍦ㄦ墽琛屾椂浼氭妸瀹氫箟鐨?Buff 搴旂敤鍒?Owner锛堝鏋?Owner 鍙В鏋愪负 GameObject锛夋垨浠绘剰鎸囧畾鐨?GameObject 涓娿€?
/// </summary>
public class BuffSkill : Skill
{
    // 璁板綍琚簲鐢ㄧ殑瀹炰緥鍜岀洰鏍?manager锛屾柟渚垮湪 Unload 鏃舵竻鐞?
    private BuffInstance _instance;
    private BuffManager  _targetManager;

    [Tooltip("Buff definition to apply (ScriptableObject).")]
    public BuffDefinition BuffDefinition;

    [Tooltip("Initial stacks.")] public int InitialStacks = 1;

    protected override void OnInit()
    {
        // 鍙€夌殑鍒濆鍖栭€昏緫
    }

    protected override void OnEffect()
    {
        // 鍦ㄦ妧鑳芥墽琛屾椂鎶?buff 搴旂敤鍒?Owner锛堝鏋?Owner 鍙В鏋愪负 Component/MonoBehaviour锛?
        var go = ResolveOwnerGameObject();
        if (go == null)
        {
            Debug.LogException(new
                                   Exception("BuffSkill: failed to resolve Owner GameObject. Skipping apply. Use ApplyTo(GameObject) to apply manually."));
            return;
        }

        ApplyTo(go, InitialStacks);
    }

    protected override void OnUnload()
    {
        // 鍦ㄥ嵏杞芥椂绉婚櫎宸插簲鐢ㄧ殑 buff锛堝鏋滀粛瀛樺湪锛?
        if (_targetManager != null && _instance != null && _instance.definition != null)
        {
            _targetManager.RemoveBuff(_instance.definition.buffId);
            _instance      = null;
            _targetManager = null;
        }
    }

    /// <summary>
    ///     灏嗗綋鍓?BuffDefinition 搴旂敤鍒版寚瀹氱洰鏍?GameObject锛屽苟杩斿洖鍒涘缓鐨?BuffInstance銆?
    ///     浼氳嚜鍔ㄦ坊鍔犳垨浣跨敤鐩爣涓婄殑 BuffManager銆?
    /// </summary>
    public BuffInstance ApplyTo(GameObject target, int stacks = -1)
    {
        if (BuffDefinition == null) throw new InvalidOperationException("BuffDefinition is not assigned.");
        if (stacks         <= 0) stacks = InitialStacks;

        var mgr              = target.GetComponent<BuffManager>();
        if (mgr == null) mgr = target.AddComponent<BuffManager>();

        _instance      = mgr.AddBuff(BuffDefinition, stacks);
        _targetManager = mgr;
        return _instance;
    }

    /// <summary>
    ///     浠庢寚瀹氱洰鏍囩Щ闄ゆ Skill 鎵€搴旂敤鐨?Buff锛堝熀浜?definition.buffId锛夈€?
    /// </summary>
    public bool RemoveFrom(GameObject target)
    {
        if (BuffDefinition == null) return false;
        var mgr = target.GetComponent<BuffManager>();
        if (mgr == null) return false;
        var removed = mgr.RemoveBuff(BuffDefinition.buffId);
        if (removed && _targetManager == mgr)
        {
            _instance      = null;
            _targetManager = null;
        }

        return removed;
    }

    /// <summary>
    ///     灏濊瘯瑙ｆ瀽 Owner 鍒?GameObject锛圤wner 鍙兘鏄?MonoBehaviour 鐨勫瓙绫绘垨鍖呭惈 gameObject 灞炴€э級銆?
    /// </summary>
    private GameObject ResolveOwnerGameObject()
    {
        if (Owner == null) return null;

        // 濡傛灉 Owner 鏄?Component锛圡onoBehaviour 鐨勫熀绫伙級锛屽彲浠ョ洿鎺ヨ幏鍙?gameObject
        if (Owner is Component comp) return comp.gameObject;

        // 鍙嶅皠灏濊瘯鑾峰彇鍚嶄负 "gameObject" 鐨勫睘鎬?
        var t    = Owner.GetType();
        var prop = t.GetProperty("gameObject");
        if (prop != null)
        {
            var val = prop.GetValue(Owner) as GameObject;
            if (val != null) return val;
        }

        return null;
    }
}

```
