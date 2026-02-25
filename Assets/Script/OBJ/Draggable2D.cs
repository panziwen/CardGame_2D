using System.Collections;
using DG.Tweening;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Draggable2D : MonoBehaviour, IClickable, IDraggable
{
    public bool  useRigidbody;
    public bool  preciseFollow    = true; // true=严格跟随鼠标，false=使用插值平滑
    public float followLerp       = 20f;  // preciseFollow=false 时生效
    public int   dragSortingBoost = 100;  // 拖拽时临时提高层级

    // 新增：松开时恢复初始状态的配置
    public  bool     restoreOnRelease = true; // 松开时是否恢复初始状态（位置/旋转/缩放/父级/层级）
    public  bool     smoothRestore    = true; // 是否平滑恢复
    public  float    restoreLerp      = 20f;  // 平滑恢复的速度（越大越快）
    public  CardCell parentCard;
    public  DiceCell parentDice;
    private Tween    _cardTween;
    private Tween    _diceTween;
    private Vector2  _dragOffset;
    private int      _originOrder;

    private Rigidbody2D    _rb;
    private SpriteRenderer _sr;

    // 新增：记录初始状态
    private Transform _startParent;
    private Vector3   _startPosition;
    private int       _startSiblingIndex;
    private Vector2   _targetPos;
    public  bool      IsDragging { get; private set; }

    public void OnClick()
    {
        // 点击行为（示例：打印日志或高亮）
        // Debug.Log($"{name} Clicked");
    }

    public void OnDragStart(Vector2 worldPos)
    {
        IsDragging = true;

        // 记录初始状态（位置/旋转/缩放/父级/层级）
        _startParent       = transform.parent;
        _startSiblingIndex = transform.GetSiblingIndex();
        _startPosition     = transform.position;
        if (parentCard != null) _cardTween?.Kill();
        // _cardTween = OBJAnimationUtil.RotateZ(parentCard, -parentCard.box.transform.rotation.eulerAngles.z);
        if (parentDice != null) _diceTween?.Kill();
        // _diceTween = OBJAnimationUtil.RotateZ(parentCard, -parentCard.box.transform.rotation.eulerAngles.z);

        _dragOffset = (Vector2)transform.position - worldPos;
        _targetPos  = worldPos                    + _dragOffset;

        if (_sr != null) _sr.sortingOrder = _originOrder + dragSortingBoost;

        if (_rb != null)
        {
            // 拖拽期间，不希望被外力影响
            _rb.velocity        = Vector2.zero;
            _rb.angularVelocity = 0f;
        }
    }

    public void OnDrag(Vector2 worldPos)
    {
        _targetPos = worldPos + _dragOffset;

        if (useRigidbody && _rb != null)
        {
            _rb.MovePosition(_targetPos);
        }
        else
        {
            if (preciseFollow || followLerp <= 0f)
            {
                transform.position = _targetPos;
            }
            else
            {
                var t = Mathf.Clamp01(Time.deltaTime * followLerp);
                transform.position = Vector3.Lerp(transform.position, _targetPos, t);
            }
        }
    }

    public void OnDragEnd(Vector2 worldPos, bool cancelled)
    {
        IsDragging = false;

        if (_sr != null) _sr.sortingOrder = _originOrder;

        if (_rb != null)
        {
            _rb.velocity        = Vector2.zero;
            _rb.angularVelocity = 0f;
        }

        if (restoreOnRelease)
        {
            // 恢复父级与层级
            if (_startParent != null && transform.parent != _startParent)
                transform.SetParent(_startParent, true);
            if (transform.GetSiblingIndex() != _startSiblingIndex)
                transform.SetSiblingIndex(_startSiblingIndex);

            // 恢复位姿与缩放
            if (smoothRestore)
                StartCoroutine(RestoreRoutine());
        }
    }

    public void Init()
    {
        _rb = GetComponent<Rigidbody2D>();
        _sr = GetComponent<SpriteRenderer>();
        if (_sr != null) _originOrder = _sr.sortingOrder;
    }

    private IEnumerator RestoreRoutine()
    {
        if (parentCard != null)
        {
            // OBJAnimationUtil.MoveCard(parentCard, parentCard.transform.position, _startPosition);
            // OBJAnimationUtil.RotateZ(parentCard, 0);
        }

        if (parentDice != null)
        {
            // OBJAnimationUtil.MoveCard(parentCard, parentCard.transform.position, _startPosition);
            // OBJAnimationUtil.RotateZ(parentCard, 0);
        }

        yield return null;
    }
}
