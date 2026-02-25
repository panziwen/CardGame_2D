using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public abstract class BaseBtn : BaseUI, ICusBtnHandler
{
    public Button   self;
    public TMP_Text Text;

    [Header("DOTween FX")] [SerializeField]
    private bool enablePointerTween = true;

    [SerializeField] private float   hoverScale    = 1.06f;
    [SerializeField] private float   hoverDuration = 0.12f;
    [SerializeField] private float   clickPunch    = 0.1f;
    [SerializeField] private float   clickDuration = 0.14f;
    private                  Vector3 _baseScale    = Vector3.one;
    private                  bool    _baseScaleCached;
    private                  Tween   _scaleTween;

    private void OnEnable()
    {
        CacheBaseScaleIfNeeded();
    }

    private void OnDisable()
    {
        _scaleTween?.Kill();
        _scaleTween = null;
        if (_baseScaleCached)
            transform.localScale = _baseScale;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!enablePointerTween || !FxSwitch.AllowTextFx()) return;
        CacheBaseScaleIfNeeded();
        _scaleTween?.Kill();
        transform.localScale = _baseScale;
        _scaleTween          = transform.DOPunchScale(new Vector3(clickPunch, clickPunch, 0f), clickDuration, 1, 0.2f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!enablePointerTween || !FxSwitch.AllowTextFx()) return;
        CacheBaseScaleIfNeeded();
        _scaleTween?.Kill();
        _scaleTween = transform.DOScale(_baseScale * hoverScale, hoverDuration).SetEase(Ease.OutQuad);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!enablePointerTween || !FxSwitch.AllowTextFx()) return;
        CacheBaseScaleIfNeeded();
        _scaleTween?.Kill();
        _scaleTween = transform.DOScale(_baseScale, hoverDuration).SetEase(Ease.OutQuad);
    }

    public abstract void Connect(GameFlow gameFlow);

    [Button]
    protected override void FirstInit()
    {
        if (self == null) self = GetComponent<Button>();
        if (Text == null) Text = GetComponentInChildren<TMP_Text>();
        CacheBaseScaleIfNeeded();
    }

    private void CacheBaseScaleIfNeeded()
    {
        if (_baseScaleCached) return;
        _baseScale       = transform.localScale;
        _baseScaleCached = true;
    }
}
