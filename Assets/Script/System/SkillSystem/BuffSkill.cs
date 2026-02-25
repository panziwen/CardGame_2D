using System;
using SkillSystem;
using UnityEngine;

/// <summary>
///     运行时把一个 BuffDefinition 作为 Skill 使用的封装类。
///     说明：此类不在命名空间中（与项目中现有的 Skill 保持相同查找方式），继承自项目的 `Skill` 基类。
///     在执行时会把定义的 Buff 应用到 Owner（如果 Owner 可解析为 GameObject）或任意指定的 GameObject 上。
/// </summary>
public class BuffSkill : Skill
{
    // 记录被应用的实例和目标 manager，方便在 Unload 时清理
    private BuffInstance _instance;
    private BuffManager  _targetManager;

    [Tooltip("要应用的 Buff 定义（ScriptableObject）")]
    public BuffDefinition BuffDefinition;

    [Tooltip("初始层数")] public int InitialStacks = 1;

    protected override void OnInit()
    {
        // 可选的初始化逻辑
    }

    protected override void OnEffect()
    {
        // 在技能执行时把 buff 应用到 Owner（如果 Owner 可解析为 Component/MonoBehaviour）
        var go = ResolveOwnerGameObject();
        if (go == null)
        {
            Debug.LogException(new
                                   Exception("BuffSkill: 无法解析 Owner 的 GameObject，跳过应用 Buff。请使用 ApplyTo(GameObject) 手动应用。"));
            return;
        }

        ApplyTo(go, InitialStacks);
    }

    protected override void OnUnload()
    {
        // 在卸载时移除已应用的 buff（如果仍存在）
        if (_targetManager != null && _instance != null && _instance.definition != null)
        {
            _targetManager.RemoveBuff(_instance.definition.buffId);
            _instance      = null;
            _targetManager = null;
        }
    }

    /// <summary>
    ///     将当前 BuffDefinition 应用到指定目标 GameObject，并返回创建的 BuffInstance。
    ///     会自动添加或使用目标上的 BuffManager。
    /// </summary>
    public BuffInstance ApplyTo(GameObject target, int stacks = -1)
    {
        if (BuffDefinition == null) throw new InvalidOperationException("BuffDefinition 未设置");
        if (stacks         <= 0) stacks = InitialStacks;

        var mgr              = target.GetComponent<BuffManager>();
        if (mgr == null) mgr = target.AddComponent<BuffManager>();

        _instance      = mgr.AddBuff(BuffDefinition, stacks);
        _targetManager = mgr;
        return _instance;
    }

    /// <summary>
    ///     从指定目标移除此 Skill 所应用的 Buff（基于 definition.buffId）。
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
    ///     尝试解析 Owner 到 GameObject（Owner 可能是 MonoBehaviour 的子类或包含 gameObject 属性）。
    /// </summary>
    private GameObject ResolveOwnerGameObject()
    {
        if (Owner == null) return null;

        // 如果 Owner 是 Component（MonoBehaviour 的基类），可以直接获取 gameObject
        if (Owner is Component comp) return comp.gameObject;

        // 反射尝试获取名为 "gameObject" 的属性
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
