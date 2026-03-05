using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class DiceCell : OBJ, IPoolable
{
    public                   SpriteRenderer    spriteRenderer;
    public                   Image             valueBg;
    public                   TMP_Text          value;
    [SerializeField] private Color             settleFlashColor      = new(1f, 0.93f, 0.62f, 1f);
    [SerializeField] private float             settleFlashDuration   = 0.16f;
    [SerializeField] private float             settlePunch           = 0.22f;
    [SerializeField] private float             settlePunchDuration   = 0.2f;
    [SerializeField] private Vector3           settleVfxLocalOffset  = new(0f, -0.06f, 0f);
    [SerializeField] private float             settleVfxRecycleDelay = 0.24f;
    public                   Draggable2D       draggable2D;
    public                   BelongTo          owner;
    [SerializeField] private bool              useCustomRollAnimator = true;
    private                  AllGameUseDataSet _allGameUseDataSet;
    private                  DiceFace          _curFace = new();
    private                  Action<DiceCell>  _onRollResolved;
    private                  Tween             _previewTween;
    private                  Vector3           _restScale = Vector3.one;
    private                  int               _rollAnimToken;
    private                  Coroutine         _rollCoroutine;
    private                  float             _rollTime = 1f;
    private                  Tween             _rollTween;
    private                  Color             _settleFxBaseColor;
    private                  bool              _settleFxColorCaptured;
    private                  Coroutine         _settleFxCoroutine;
    private                  int               _settleFxToken;
    private                  bool              _valueBgMissingLogged;
    private                  Tween             _valueColorTween;
    private                  Tween             _valuePunchTween;
    public                   DiceAttribute     DiceAttribute { get; private set; }

    public void OnSpawnedFromPool()
    {
    }

    public void OnRecycledToPool()
    {
        ResetForPool();
    }

    public void Init(DiceAttribute attribute,            Action<DiceCell>  onRollResolved    = null,
                     GameOperation gameOperation = null, AllGameUseDataSet allGameUseDataSet = null)
    {
        StopRollTweens();
        DiceAttribute   = attribute;
        _onRollResolved = onRollResolved;
        if (allGameUseDataSet != null)
            _allGameUseDataSet = allGameUseDataSet;
        _rollTime = Mathf.Max(0.35f, gameOperation != null ? gameOperation.DiceRollTime : 1f);
        EnsureValueBgReference();
        ApplyDiceTypeVisual();
        owner = DiceAttribute?.Owner == null
                    ? BelongTo.Public
                    : DiceAttribute.Owner.IsPlayer
                        ? BelongTo.Player
                        : BelongTo.Npc;
        gameObject.SetActive(true);
        _restScale         = transform.localScale;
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
        var baseScale     = _restScale;
        transform.localScale = baseScale;

        var spinTarget = new Vector3(
                                     Random.Range(720f, 1260f),
                                     Random.Range(540f, 1080f),
                                     Random.Range(900f, 1800f));

        if (useCustomRollAnimator && isActiveAndEnabled)
        {
            var token = ++_rollAnimToken;
            _rollCoroutine =
                StartCoroutine(RollCustomRoutine(token, rollTime, previewSides, previewWindow, baseScale, spinTarget));
            return;
        }

        var rollSequence = DOTween.Sequence()
                                  .SetUpdate(UpdateType.Late)
                                  .SetRecyclable(true);
        rollSequence.Append(transform.DORotate(spinTarget, rollTime * 0.78f, RotateMode.FastBeyond360)
                                     .SetEase(Ease.OutQuart));
        rollSequence.Append(transform.DORotate(Vector3.zero, rollTime * 0.22f)
                                     .SetEase(Ease.OutCubic));
        rollSequence.Join(transform.DOScale(baseScale * 1.07f, rollTime * 0.2f)
                                   .SetLoops(3, LoopType.Yoyo)
                                   .SetEase(Ease.InOutSine));
        rollSequence.OnComplete(() =>
        {
            transform.rotation   = Quaternion.identity;
            transform.localScale = baseScale;
            SetDiceVale();
        });
        rollSequence.OnKill(() =>
        {
            transform.rotation   = Quaternion.identity;
            transform.localScale = baseScale;
        });
        if (gameObject != null)
            rollSequence.SetLink(gameObject, LinkBehaviour.KillOnDestroy);
        _rollTween = rollSequence;

        _previewTween = DOVirtual.Float(0f, rollTime, rollTime, t =>
                                 {
                                     if (t < nextPreviewAt) return;
                                     nextPreviewAt = t + previewWindow * Mathf.Lerp(0.82f, 1.18f, Random.value);
                                     value.text    = Random.Range(1, previewSides + 1).ToString();
                                 })
                                 .SetEase(Ease.Linear)
                                 .SetUpdate(UpdateType.Late)
                                 .SetRecyclable(true);
        if (gameObject != null)
            _previewTween.SetLink(gameObject, LinkBehaviour.KillOnDestroy);
    }

    private IEnumerator RollCustomRoutine(int     token,     float   rollTime, int previewSides, float previewWindow,
                                          Vector3 baseScale, Vector3 spinTarget)
    {
        var nextPreviewAt     = 0f;
        var slowPhaseStart    = rollTime * 0.78f;
        var spinPhaseLength   = Mathf.Max(0.001f, slowPhaseStart);
        var settlePhaseLength = Mathf.Max(0.001f, rollTime - slowPhaseStart);
        var pulseFadeStart    = rollTime * 0.62f;

        var elapsed = 0f;
        while (elapsed < rollTime)
        {
            if (!IsRollTokenActive(token))
                yield break;

            var t        = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, rollTime));
            var rotation = ResolveRollRotation(elapsed, spinTarget, spinPhaseLength, settlePhaseLength, slowPhaseStart);
            transform.rotation = Quaternion.Euler(rotation);

            var pulseWeight = t < pulseFadeStart / Mathf.Max(0.001f, rollTime)
                                  ? 1f
                                  : 1f - Mathf.Clamp01((elapsed - pulseFadeStart) /
                                                       Mathf.Max(0.001f, rollTime - pulseFadeStart));
            var pulse      = Mathf.Sin(t * Mathf.PI * 6f);
            var scaleBoost = 1f + 0.07f * Mathf.Max(0f, pulse) * pulseWeight;
            transform.localScale = baseScale * scaleBoost;

            if (value != null && elapsed >= nextPreviewAt)
            {
                nextPreviewAt = elapsed + previewWindow * Mathf.Lerp(0.82f, 1.18f, Random.value);
                value.text    = Random.Range(1, previewSides + 1).ToString();
            }

            elapsed += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsRollTokenActive(token))
            yield break;

        transform.rotation   = Quaternion.identity;
        transform.localScale = baseScale;
        _rollCoroutine       = null;
        SetDiceVale();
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
        transform.localScale = _restScale;
        if (value != null)
            value.text = "0";
        gameObject.SetActive(false);
    }

    protected override void FirstInit()
    {
        if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
        _restScale = transform.localScale;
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
        ++_rollAnimToken;
        if (_rollCoroutine != null)
        {
            StopCoroutine(_rollCoroutine);
            _rollCoroutine = null;
        }

        ++_settleFxToken;
        if (_settleFxCoroutine != null)
        {
            StopCoroutine(_settleFxCoroutine);
            _settleFxCoroutine = null;
        }

        _rollTween?.Kill();
        _previewTween?.Kill();
        _valuePunchTween?.Kill();
        _valueColorTween?.Kill();
        _rollTween           = null;
        _previewTween        = null;
        _valuePunchTween     = null;
        _valueColorTween     = null;
        transform.rotation   = Quaternion.identity;
        transform.localScale = _restScale;
        if (value != null)
        {
            value.rectTransform.localScale = Vector3.one;
            if (_settleFxColorCaptured)
                value.color = _settleFxBaseColor;
        }

        _settleFxColorCaptured = false;
    }

    private bool IsRollTokenActive(int token)
    {
        return token == _rollAnimToken && this != null && gameObject != null && gameObject.activeInHierarchy;
    }

    private static Vector3 ResolveRollRotation(float elapsed,           Vector3 spinTarget, float spinPhaseLength,
                                               float settlePhaseLength, float   slowPhaseStart)
    {
        if (elapsed < slowPhaseStart)
        {
            var spinT = Mathf.Clamp01(elapsed / spinPhaseLength);
            return Vector3.LerpUnclamped(Vector3.zero, spinTarget, EaseOutQuart(spinT));
        }

        var settleT = Mathf.Clamp01((elapsed - slowPhaseStart) / settlePhaseLength);
        return Vector3.LerpUnclamped(spinTarget, Vector3.zero, EaseOutCubic(settleT));
    }

    private static float EaseOutQuart(float t)
    {
        var c = Mathf.Clamp01(t);
        var k = 1f - c;
        return 1f - k * k * k * k;
    }

    private static float EaseOutCubic(float t)
    {
        var c = Mathf.Clamp01(t);
        var k = 1f - c;
        return 1f - k * k * k;
    }

    private static float EaseInOutSine(float t)
    {
        var c = Mathf.Clamp01(t);
        return 0.5f - 0.5f * Mathf.Cos(c * Mathf.PI);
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

        ++_settleFxToken;
        if (_settleFxCoroutine != null)
        {
            StopCoroutine(_settleFxCoroutine);
            _settleFxCoroutine = null;
        }

        _settleFxBaseColor     = value.color;
        _settleFxColorCaptured = true;

        if (useCustomRollAnimator && isActiveAndEnabled)
        {
            var token = _settleFxToken;
            _settleFxCoroutine = StartCoroutine(SettleTextFxCustomRoutine(token));
            return;
        }

        var rect = value.rectTransform;
        rect.DOKill();
        _valuePunchTween?.Kill();
        _valueColorTween?.Kill();

        rect.localScale = Vector3.one;
        _valuePunchTween = rect.DOPunchScale(new Vector3(settlePunch, settlePunch, 0f),
                                             Mathf.Max(0.01f, settlePunchDuration), 1, 0.2f)
                               .SetUpdate(UpdateType.Late)
                               .SetRecyclable(true);

        var baseColor = _settleFxBaseColor;
        var duration  = Mathf.Max(0.01f, settleFlashDuration);
        var seq = DOTween.Sequence()
                         .SetUpdate(UpdateType.Late)
                         .SetRecyclable(true);
        seq.Append(value.DOColor(settleFlashColor, duration * 0.5f));
        seq.Append(value.DOColor(baseColor,        duration * 0.5f));
        seq.OnComplete(() => { _settleFxColorCaptured = false; });
        seq.OnKill(() =>
        {
            if (value != null)
                value.color = baseColor;
            _settleFxColorCaptured = false;
        });
        if (gameObject != null)
            seq.SetLink(gameObject, LinkBehaviour.KillOnDestroy);
        _valueColorTween = seq;
    }

    private IEnumerator SettleTextFxCustomRoutine(int token)
    {
        if (value == null) yield break;
        var rect = value.rectTransform;
        if (rect == null) yield break;

        rect.localScale = Vector3.one;
        value.color     = _settleFxBaseColor;

        var duration      = Mathf.Max(0.01f, settleFlashDuration);
        var halfDuration  = duration * 0.5f;
        var punchDuration = Mathf.Max(0.01f,    settlePunchDuration);
        var totalDuration = Mathf.Max(duration, punchDuration);
        var elapsed       = 0f;

        while (elapsed < totalDuration)
        {
            if (!IsSettleFxTokenActive(token))
                yield break;
            if (value == null || rect == null)
                yield break;

            if (elapsed < halfDuration)
            {
                var t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, halfDuration));
                value.color = Color.LerpUnclamped(_settleFxBaseColor, settleFlashColor, EaseOutCubic(t));
            }
            else if (elapsed < duration)
            {
                var t = Mathf.Clamp01((elapsed - halfDuration) / Mathf.Max(0.001f, halfDuration));
                value.color = Color.LerpUnclamped(settleFlashColor, _settleFxBaseColor, EaseInOutSine(t));
            }
            else
            {
                value.color = _settleFxBaseColor;
            }

            if (elapsed < punchDuration)
            {
                var t       = Mathf.Clamp01(elapsed / punchDuration);
                var pulse   = Mathf.Sin(t           * Mathf.PI);
                var damping = 1f - t           * 0.35f;
                var scale   = 1f + settlePunch * Mathf.Max(0f, pulse) * damping;
                rect.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                rect.localScale = Vector3.one;
            }

            elapsed += Mathf.Max(0f, Time.deltaTime);
            yield return null;
        }

        if (!IsSettleFxTokenActive(token))
            yield break;

        if (value != null)
            value.color = _settleFxBaseColor;
        if (rect != null)
            rect.localScale = Vector3.one;
        _settleFxCoroutine     = null;
        _settleFxColorCaptured = false;
    }

    private bool IsSettleFxTokenActive(int token)
    {
        return token == _settleFxToken && this != null && gameObject != null && gameObject.activeInHierarchy;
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
