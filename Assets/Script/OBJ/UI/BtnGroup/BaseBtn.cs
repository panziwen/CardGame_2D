using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public abstract class BaseBtn : BaseUI, ICusBtnHandler
{
    public Button   self;
    public TMP_Text Text;

    [Header("UI FX")] [SerializeField] private bool enablePointerTween = true;

    [SerializeField] protected   bool    enableTextClickFx = true;
    [SerializeField] protected float   hoverScale        = 1.06f;
    [SerializeField] private   float   hoverDuration     = 0.12f;
    [SerializeField] protected float   pressScale        = 0.94f;
    [SerializeField] protected float   pressDuration     = 0.08f;
    [SerializeField] protected float   releaseDuration   = 0.11f;
    [SerializeField] protected float   clickPunch        = 0.1f;
    [SerializeField] protected float   clickDuration     = 0.14f;
    [SerializeField] protected Color   clickFlashColor   = new(1f, 0.96f, 0.78f, 1f);
    protected                  Vector3 _baseScale        = Vector3.one;
    protected                  bool    _baseScaleCached;
    protected                  bool    _isHovering;
    protected                  bool    _isPressed;

    private void OnEnable()
    {
        CacheBaseScaleIfNeeded();
        _isHovering = false;
        _isPressed  = false;
    }

    private void OnDisable()
    {
        _isHovering = false;
        _isPressed  = false;
        if (_baseScaleCached) OBJAnimationUtil.StopUiScaleAnimation(transform, _baseScale);
        UITextTweenFx.Stop(Text);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!CanPlayPointerFx(eventData)) return;
        OnPClick();
    }

    protected virtual void OnPClick()
    {
        CacheBaseScaleIfNeeded();
        var clickBase = _isHovering ? _baseScale * hoverScale : _baseScale;
        OBJAnimationUtil.PlayUiClickBounce(transform, clickBase, clickPunch, clickDuration);

        if (!enableTextClickFx || Text == null) return;
        FlashText();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!enablePointerTween || !FxSwitch.AllowTextFx()) return;
        OnPEnter();
    }

    protected virtual void OnPEnter()
    {
        CacheBaseScaleIfNeeded();
        _isHovering = true;
        if (_isPressed) return;
        OBJAnimationUtil.PlayUiScale(transform, _baseScale * hoverScale, hoverDuration);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!enablePointerTween || !FxSwitch.AllowTextFx()) return;
        OnPExit();
    }

    protected virtual void OnPExit()
    {
        CacheBaseScaleIfNeeded();
        _isHovering = false;
        if (_isPressed) return;
        OBJAnimationUtil.PlayUiRelease(transform, _baseScale, hoverDuration);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanPlayPointerFx(eventData)) return;
        OnPDown();
    }

    protected virtual void OnPDown()
    {
        CacheBaseScaleIfNeeded();
        _isPressed = true;
        OBJAnimationUtil.PlayUiPress(transform, _baseScale, pressScale, pressDuration);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!enablePointerTween || !FxSwitch.AllowTextFx()) return;
        OnPUp();
    }

    protected virtual void OnPUp()
    {
        CacheBaseScaleIfNeeded();
        _isPressed = false;
        var target = _isHovering ? _baseScale * hoverScale : _baseScale;
        OBJAnimationUtil.PlayUiScale(transform, target, releaseDuration);
    }

    protected virtual void FlashText()
    {
        UITextTweenFx.Pulse(Text, 0.08f, Mathf.Max(0.1f,           clickDuration));
        UITextTweenFx.Flash(Text, clickFlashColor, Mathf.Max(0.1f, clickDuration * 0.95f));
    }

    public void SetText(string str)
    {
        if (!string.IsNullOrEmpty(str)) Text.text = str.Trans();
    }

    public abstract void Connect(GameFlow gameFlow);

    [Button]
    protected override void FirstInit()
    {
        if (self == null) self = GetComponent<Button>();
        if (Text == null) Text = GetComponentInChildren<TMP_Text>();
        CacheBaseScaleIfNeeded();
    }

    protected void CacheBaseScaleIfNeeded()
    {
        if (_baseScaleCached) return;
        _baseScale       = transform.localScale;
        _baseScaleCached = true;
    }

    private bool CanPlayPointerFx(PointerEventData eventData)
    {
        if (!enablePointerTween || !FxSwitch.AllowTextFx()) return false;
        if (eventData           == null) return true;
        return eventData.button == PointerEventData.InputButton.Left;
    }
}
