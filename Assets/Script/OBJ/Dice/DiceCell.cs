using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using DG.Tweening;

public class DiceCell : OBJ, IPoolable
{
    public  SpriteRenderer spriteRenderer;
    public  Image          valueBg;
    public  TMP_Text       value;
    private DiceFace       _curFace = new();
    private DiceAttribute  _diceAttribute;
    private Tween          _rollTween;
    private Tween          _previewTween;
    private float          _rollTime = 1f;
    private Action<DiceCell> _onRollResolved;
    public  Draggable2D    draggable2D;
    public  BelongTo       owner;
    public  DiceAttribute  DiceAttribute => _diceAttribute;

    public void Init(DiceAttribute attribute, Action<DiceCell> onRollResolved = null, GameOperation gameOperation = null)
    {
        StopRollTweens();
        _diceAttribute = attribute;
        _onRollResolved = onRollResolved;
        _rollTime = Mathf.Max(0.35f, gameOperation != null ? gameOperation.DiceRollTime : 1f);
        owner = _diceAttribute?.Owner == null
                    ? BelongTo.Public
                    : (_diceAttribute.Owner.IsPlayer ? BelongTo.Player : BelongTo.Npc);
        gameObject.SetActive(true);
        transform.rotation = Quaternion.identity;
        Roll();
    }

    private void Roll()
    {
        StopRollTweens();

        var rollTime      = _rollTime;
        var previewSides  = Mathf.Max(2, _diceAttribute?.Sides ?? 6);
        var previewWindow = Mathf.Clamp(rollTime / 18f, 0.035f, 0.09f);
        var nextPreviewAt = 0f;
        var baseScale     = transform.localScale;

        var spinTarget = new Vector3(
            UnityEngine.Random.Range(720f, 1260f),
            UnityEngine.Random.Range(540f, 1080f),
            UnityEngine.Random.Range(900f, 1800f));

        var rollSequence = DOTween.Sequence();
        rollSequence.Append(transform.DORotate(spinTarget, rollTime * 0.78f, RotateMode.FastBeyond360)
                                     .SetEase(Ease.OutQuad));
        rollSequence.Append(transform.DORotate(Vector3.zero, rollTime * 0.22f, RotateMode.Fast)
                                     .SetEase(Ease.OutBack));
        rollSequence.Join(transform.DOScale(baseScale * 1.07f, rollTime * 0.2f)
                                   .SetLoops(4, LoopType.Yoyo)
                                   .SetEase(Ease.InOutSine));
        rollSequence.OnComplete(() =>
        {
            transform.localScale = baseScale;
            SetDiceVale();
        });
        rollSequence.OnKill(() =>
        {
            transform.localScale = baseScale;
        });
        _rollTween = rollSequence;

        _previewTween = DOVirtual.Float(0f, rollTime, rollTime, t =>
                                 {
                                     if (t < nextPreviewAt) return;
                                     nextPreviewAt = t + previewWindow * Mathf.Lerp(0.7f, 1.25f, UnityEngine.Random.value);
                                     value.text = UnityEngine.Random.Range(1, previewSides + 1).ToString();
                                 })
                                 .SetEase(Ease.Linear);
    }

    private void SetDiceVale()
    {
        _previewTween?.Kill();
        _previewTween = null;

        DiceSkill skill = null;
        if (_diceAttribute != null)
        {
            _curFace = _diceAttribute.GetValue();
            Refresh();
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
        _curFace = null;
        _diceAttribute = null;
        _onRollResolved = null;
        _rollTime = 1f;
        owner = BelongTo.No;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;
        if (value != null)
            value.text = "0";
        gameObject.SetActive(false);
    }

    public void OnSpawnedFromPool()
    {
    }

    public void OnRecycledToPool()
    {
        ResetForPool();
    }

    protected override void FirstInit()
    {
        if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Refresh()
    {
        if (_curFace != null)
            value.text = _curFace.FaceValue.ToString();
        else
            value.text = 0.ToString();
    }

    private void StopRollTweens()
    {
        _rollTween?.Kill();
        _previewTween?.Kill();
        _rollTween    = null;
        _previewTween = null;
    }

    private void NotifyRollResolved()
    {
        var callback = _onRollResolved;
        _onRollResolved = null;
        callback?.Invoke(this);
    }
}
