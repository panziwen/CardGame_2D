using UnityEngine;

public class EventEffect
{
    public class BaseEffect
    {
        public virtual void Init()
        {
        }

        public virtual void Effect()
        {
        }

        public virtual void EndEffect()
        {
        }
    }
}

public class SkillVfxSystem : BaseSystem
{
    private AllGameUseDataSet _allGameUseDataSet;

    public void Init(AllGameUseDataSet allGameUseDataSet)
    {
        _allGameUseDataSet = allGameUseDataSet;
        EventListener();
    }

    protected override void EventListener()
    {
        GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        GlobalEventCenter.OnPublicJokerTriggered.RemoveListener(OnPublicJokerTriggered);
        GlobalEventCenter.OnPublicJokerTriggered.AddListener(OnPublicJokerTriggered);
    }

    private void OnSkillTrigger(SkillTriggerContext context)
    {
        if (context == null || _allGameUseDataSet == null) return;

        var prefab = ResolveEffectPrefab(context);
        if (prefab == null) return;

        if (TryResolveEmitTransform(context, out var position, out var parent) == false) return;
        EffectPool.Play(prefab, position, Quaternion.identity, parent);
    }

    private GameObject ResolveEffectPrefab(SkillTriggerContext context)
    {
        switch (context.Timing)
        {
            case TriggerTiming.OnCardPlayed:
                if (context.SourceCard == null || context.SourceCard.CardType != CardType.Poker) return null;
                return _allGameUseDataSet.FxCardPlayed;

            case TriggerTiming.OnMagicCardPlayed:
                return _allGameUseDataSet.FxMagicCardPlayed;

            case TriggerTiming.OnJokerCardPlayed:
                return _allGameUseDataSet.FxJokerCardPlayed;

            case TriggerTiming.OnDiceSkill:
                return _allGameUseDataSet.FxDiceSkill;

            case TriggerTiming.OnBettingAction:
                return _allGameUseDataSet.FxBettingAction;

            case TriggerTiming.OnBurnCard:
                return _allGameUseDataSet.FxBurnCard;

            default:
                return null;
        }
    }

    private static bool TryResolveEmitTransform(SkillTriggerContext context, out Vector3 position, out Transform parent)
    {
        position = Vector3.zero;
        parent   = null;

        if (context.SourceCard != null)
        {
            position = context.SourceCard.transform.position;
            parent   = context.SourceCard.transform.parent;
            return true;
        }

        if (context.SourceCharacter != null)
        {
            position = context.SourceCharacter.transform.position;
            parent   = context.SourceCharacter.transform.parent;
            return true;
        }

        if (context.TargetCharacter != null)
        {
            position = context.TargetCharacter.transform.position;
            parent   = context.TargetCharacter.transform.parent;
            return true;
        }

        if (Camera.main != null)
        {
            var camera = Camera.main;
            var dist   = camera.orthographic ? 0f : Mathf.Abs(camera.transform.position.z);
            position = camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, dist));
            position.z = 0f;
            return true;
        }

        return false;
    }

    private void OnPublicJokerTriggered(JokerKind kind)
    {
        if (_allGameUseDataSet == null) return;
        var prefab = _allGameUseDataSet.FxJokerCardPlayed;
        if (prefab == null) return;

        if (!TryResolvePublicJokerEmitTransform(out var position, out var parent))
            return;

        EffectPool.Play(prefab, position, Quaternion.identity, parent);
    }

    private static bool TryResolvePublicJokerEmitTransform(out Vector3 position, out Transform parent)
    {
        position = Vector3.zero;
        parent   = null;

        var table = Object.FindFirstObjectByType<TableView>(FindObjectsInactive.Exclude);
        if (table != null && table.publicCardBoxParent != null)
        {
            position = table.publicCardBoxParent.transform.position;
            parent   = table.publicCardBoxParent.transform;
            return true;
        }

        if (Camera.main != null)
        {
            var camera = Camera.main;
            var dist   = camera.orthographic ? 0f : Mathf.Abs(camera.transform.position.z);
            position = camera.ViewportToWorldPoint(new Vector3(0.5f, 0.55f, dist));
            position.z = 0f;
            return true;
        }

        return false;
    }
}
