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
        GlobalEventCenter.OnTurnStart.RemoveListener(OnTurnStart);
        GlobalEventCenter.OnTurnStart.AddListener(OnTurnStart);
        GlobalEventCenter.GameFlowEndRound.RemoveListener(OnGameFlowEndRound);
        GlobalEventCenter.GameFlowEndRound.AddListener(OnGameFlowEndRound);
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
                if (context.BettingAction == ActionType.AllIn && _allGameUseDataSet.FxBettingAllIn != null)
                    return _allGameUseDataSet.FxBettingAllIn;
                if (context.BettingAction == ActionType.Fold && _allGameUseDataSet.FxBettingFold != null)
                    return _allGameUseDataSet.FxBettingFold;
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

    private void OnTurnStart()
    {
        if (_allGameUseDataSet == null) return;
        var prefab = _allGameUseDataSet.FxTurnPhaseChange;
        if (prefab == null) return;
        if (!TryResolveTurnStartEmitTransform(out var position, out var parent))
            return;
        EffectPool.Play(prefab, position, Quaternion.identity, parent);
    }

    private void OnGameFlowEndRound()
    {
        if (_allGameUseDataSet == null || DataStream.I == null) return;
        var wp = DataStream.I.WorldProgress;
        if (wp == null) return;

        GameObject prefab;
        if (wp.LastBattleDraw)
            prefab = _allGameUseDataSet.FxRoundDraw;
        else if (wp.LastBattlePlayerWin)
            prefab = _allGameUseDataSet.FxRoundVictory;
        else
            prefab = _allGameUseDataSet.FxRoundDefeat;

        if (prefab == null) return;
        if (!TryResolveRoundResultEmitTransform(out var position, out var parent))
            return;
        EffectPool.Play(prefab, position, Quaternion.identity, parent);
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

    private static bool TryResolveTurnStartEmitTransform(out Vector3 position, out Transform parent)
    {
        position = Vector3.zero;
        parent   = null;

        var actor = DataStream.I?.CurrentTurnActor;
        if (actor?.Self != null)
        {
            position = actor.Self.transform.position;
            parent   = actor.Self.transform.parent;
            return true;
        }

        if (GlobalUIManager.TryGetExisting(out var ui) && ui?.gamePanel_InGame != null)
        {
            position = ui.gamePanel_InGame.transform.position;
            parent   = ui.gamePanel_InGame.transform;
            return true;
        }

        if (Camera.main != null)
        {
            var camera = Camera.main;
            var dist   = camera.orthographic ? 0f : Mathf.Abs(camera.transform.position.z);
            position = camera.ViewportToWorldPoint(new Vector3(0.5f, 0.86f, dist));
            position.z = 0f;
            return true;
        }

        return false;
    }

    private static bool TryResolveRoundResultEmitTransform(out Vector3 position, out Transform parent)
    {
        position = Vector3.zero;
        parent   = null;

        if (GlobalUIManager.TryGetExisting(out var ui) && ui != null)
        {
            if (ui.continuePanel != null)
            {
                position = ui.continuePanel.transform.position;
                parent   = ui.continuePanel.transform;
                return true;
            }

            if (ui.gamePanel_InGame != null)
            {
                position = ui.gamePanel_InGame.transform.position;
                parent   = ui.gamePanel_InGame.transform;
                return true;
            }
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
}
