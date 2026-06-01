using System;
using SkillSystem;
using UnityEngine;

/// <summary>
///     Wraps a BuffDefinition so it can be triggered through the existing Skill pipeline.
/// </summary>
public class BuffSkill : Skill
{
    private BuffInstance _instance;
    private BuffManager  _targetManager;

    [Tooltip("Buff definition to apply (ScriptableObject).")]
    public BuffDefinition BuffDefinition;

    [Tooltip("Initial stacks.")] public int InitialStacks = 1;

    protected override void OnInit()
    {
    }

    protected override void OnEffect()
    {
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
        if (_targetManager != null && _instance != null && _instance.definition != null)
        {
            _targetManager.RemoveBuff(_instance.definition.buffId);
            _instance      = null;
            _targetManager = null;
        }
    }

    /// <summary>
    ///     Applies this buff to a target, adding BuffManager when needed.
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
    ///     Removes this buff from a target.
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
    ///     Resolves the current Skill owner to a GameObject when possible.
    /// </summary>
    private GameObject ResolveOwnerGameObject()
    {
        if (Owner == null) return null;

        if (Owner is Component comp) return comp.gameObject;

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
