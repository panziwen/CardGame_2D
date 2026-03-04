using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class DiceCell : OBJ, IPoolable
{
    public                   SpriteRenderer   spriteRenderer;
    public                   Image            valueBg;
    public                   TMP_Text         value;
    [SerializeField] private Color            settleFlashColor      = new(1f, 0.93f, 0.62f, 1f);
    [SerializeField] private float            settleFlashDuration   = 0.16f;
    [SerializeField] private float            settlePunch           = 0.22f;
    [SerializeField] private float            settlePunchDuration   = 0.2f;
    [SerializeField] private Vector3          settleVfxLocalOffset  = new(0f, -0.06f, 0f);
    [SerializeField] private float            settleVfxRecycleDelay = 0.24f;
    public                   Draggable2D      draggable2D;
    public                   BelongTo         owner;
    private                  DiceFace         _curFace = new();
    private                  Action<DiceCell> _onRollResolved;
    private                  Tween            _previewTween;
    private                  float            _rollTime = 1f;
    private                  Tween            _rollTween;
    private                  bool             _valueBgMissingLogged;
    private                  Tween            _valueColorTween;
    private                  Tween            _valuePunchTween;
    private                  AllGameUseDataSet _allGameUseDataSet;
    public                   DiceAttribute    DiceAttribute { get; private set; }

    public void OnSpawnedFromPool()
    {
    }

    public void OnRecycledToPool()
    {
        ResetForPool();
    }

    public void Init(DiceAttribute attribute, Action<DiceCell> onRollResolved = null,
                     GameOperation gameOperation = null, AllGameUseDataSet allGameUseDataSet = null)
    {
        StopRollTweens();
        DiceAttribute       = attribute;
        _onRollResolved     = onRollResolved;
        if (allGameUseDataSet != null)
            _allGameUseDataSet = allGameUseDataSet;
        _rollTime           = Mathf.Max(0.35f, gameOperation != null ? gameOperation.DiceRollTime : 1f);
        EnsureValueBgReference();
        ApplyDiceTypeVisual();
        owner = DiceAttribute?.Owner == null
                    ? BelongTo.Public
                    : DiceAttribute.Owner.IsPlayer
                        ? BelongTo.Player
                        : BelongTo.Npc;
        gameObject.SetActive(true);
        transform.rotation = Quaternion.identity;
        Roll();
    }

    private void Roll()
    {
        StopRollTweens();

        var rollTime      = _rollTime;
        var previewSides  = Mathf.Max(2, DiceAttribute?.Sides ?? 6);
        var previewWindow = Mathf.Clamp(rollTime / 18f, 0.035f, 0.09f);
        var nextPreviewAt = 0f;
        var baseScale     = transform.localScale;

        var spinTarget = new Vector3(
                                     Random.Range(720f, 1260f),
                                     Random.Range(540f, 1080f),
                                     Random.Range(900f, 1800f));

        var rollSequence = DOTween.Sequence();
        rollSequence.Append(transform.DORotate(spinTarget, rollTime * 0.78f, RotateMode.FastBeyond360)
                                     .SetEase(Ease.OutQuad));
        rollSequence.Append(transform.DORotate(Vector3.zero, rollTime * 0.22f)
                                     .SetEase(Ease.OutBack));
        rollSequence.Join(transform.DOScale(baseScale * 1.07f, rollTime * 0.2f)
                                   .SetLoops(4, LoopType.Yoyo)
                                   .SetEase(Ease.InOutSine));
        rollSequence.OnComplete(() =>
        {
            transform.localScale = baseScale;
            SetDiceVale();
        });
        rollSequence.OnKill(() => { transform.localScale = baseScale; });
        _rollTween = rollSequence;

        _previewTween = DOVirtual.Float(0f, rollTime, rollTime, t =>
                                 {
                                     if (t < nextPreviewAt) return;
                                     nextPreviewAt = t + previewWindow * Mathf.Lerp(0.7f, 1.25f, Random.value);
                                     value.text    = Random.Range(1, previewSides + 1).ToString();
                                 })
                                 .SetEase(Ease.Linear);
    }

    private void SetDiceVale()
    {
        _previewTween?.Kill();
        _previewTween = null;

        DiceSkill skill = null;
        if (DiceAttribute != null)
        {
            _curFace = DiceAttribute.GetValue();
            Refresh();
            PlaySettleTextFx();
            TryPlaySettleVfx();
            skill = _curFace?.DiceRollEnd();
        }
        else
        {
            _curFace = null;
            Refresh();
        }

        GlobalEventCenter.DiceSkillEffect.Invoke(skill);
        NotifyRollResolved();
    }

    public void ResetForPool()
    {
        StopRollTweens();
        _curFace             = null;
        DiceAttribute        = null;
        _onRollResolved      = null;
        _rollTime            = 1f;
        owner                = BelongTo.No;
        transform.rotation   = Quaternion.identity;
        transform.localScale = Vector3.one;
        if (value != null)
            value.text = "0";
        gameObject.SetActive(false);
    }

    protected override void FirstInit()
    {
        if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
        EnsureValueBgReference();
        ApplyDiceTypeVisual();
    }

    private void Refresh()
    {
        if (_curFace != null)
            value.text = _curFace.FaceValue.ToString();
        else
            value.text = 0.ToString();
    }

    private void EnsureValueBgReference()
    {
        if (valueBg != null) return;

        if (value != null)
        {
            var parent = value.transform.parent;
            if (parent != null && parent.TryGetComponent<Image>(out var parentImage))
                valueBg = parentImage;
        }

        if (valueBg == null && !_valueBgMissingLogged)
        {
            _valueBgMissingLogged = true;
            Debug.LogWarning($"[DiceCell] Missing valueBg binding on {name}. Please bind DiceCell.valueBg in prefab.");
        }
    }

    private void ApplyDiceTypeVisual()
    {
        if (valueBg == null || DiceAttribute == null) return;

        var diceType = DiceAttribute.DiceType;
        var sprite   = ToolBag.GetDiceTypeSprite(_allGameUseDataSet, diceType);
        if (sprite == null) return;

        valueBg.sprite         = sprite;
        valueBg.type           = Image.Type.Simple;
        valueBg.preserveAspect = true;
    }

    private void StopRollTweens()
    {
        _rollTween?.Kill();
        _previewTween?.Kill();
        _valuePunchTween?.Kill();
        _valueColorTween?.Kill();
        _rollTween       = null;
        _previewTween    = null;
        _valuePunchTween = null;
        _valueColorTween = null;
    }

    private void NotifyRollResolved()
    {
        var callback = _onRollResolved;
        _onRollResolved = null;
        callback?.Invoke(this);
    }

    private void PlaySettleTextFx()
    {
        if (!FxSwitch.AllowTextFx()) return;
        if (value == null) return;

        var rect = value.rectTransform;
        rect.DOKill();
        _valuePunchTween?.Kill();
        _valueColorTween?.Kill();

        rect.localScale = Vector3.one;
        _valuePunchTween = rect.DOPunchScale(new Vector3(settlePunch, settlePunch, 0f),
                                             Mathf.Max(0.01f, settlePunchDuration), 1, 0.2f);

        var baseColor = value.color;
        var duration  = Mathf.Max(0.01f, settleFlashDuration);
        var seq       = DOTween.Sequence();
        seq.Append(value.DOColor(settleFlashColor, duration * 0.5f));
        seq.Append(value.DOColor(baseColor,        duration * 0.5f));
        _valueColorTween = seq;
    }

    private void TryPlaySettleVfx()
    {
        if (!FxSwitch.AllowVfx()) return;
        var dataSet = ResolveFxDataSet();
        if (dataSet == null || dataSet.FxDiceSettle == null) return;
        EffectPool.PlayAttached(dataSet.FxDiceSettle, transform, settleVfxLocalOffset, Quaternion.identity,
                                Mathf.Max(0.08f, settleVfxRecycleDelay));
    }

    private AllGameUseDataSet ResolveFxDataSet()
    {
        if (_allGameUseDataSet != null)
            return _allGameUseDataSet;

        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.allGameUseDataSet != null)
            return manager.allGameUseDataSet;
        return null;
    }
}
