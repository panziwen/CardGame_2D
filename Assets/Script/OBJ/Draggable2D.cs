using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider2D))]
public class Draggable2D : MonoBehaviour, IClickable, IDraggable
{
    public bool  useRigidbody     = false;
    public float followLerp       = 20f; // 0=瞬移，值越大越“跟手”
    public int   dragSortingBoost = 100; // 拖拽时临时提高层级

    // 新增：松开时恢复初始状态的配置
    public bool  restoreOnRelease = true; // 松开时是否恢复初始状态（位置/旋转/缩放/父级/层级）
    public bool  smoothRestore    = true; // 是否平滑恢复
    public float restoreLerp      = 20f;  // 平滑恢复的速度（越大越快）

    private Rigidbody2D    _rb;
    private SpriteRenderer _sr;
    private int            _originOrder;
    private bool           _dragging;
    private Vector2        _dragOffset;
    private Vector2        _targetPos;

    // 新增：记录初始状态
    private Transform  _startParent;
    private int        _startSiblingIndex;
    private Vector3    _startPosition;
    private Quaternion _startRotation;
    private Vector3    _startScale;
    public  CardCell   parentCard;
    public  DiceCell   parentDice;

    public void Init()
    {
        _rb = GetComponent<Rigidbody2D>();
        _sr = GetComponent<SpriteRenderer>();
        if (_sr != null) _originOrder = _sr.sortingOrder;
    }

    public void OnClick()
    {
        // 点击行为（示例：打印日志或高亮）
        // Debug.Log($"{name} Clicked");
    }

    public void OnDragStart(Vector2 worldPos)
    {
        _dragging = true;

        // 记录初始状态（位置/旋转/缩放/父级/层级）
        _startParent       = transform.parent;
        _startSiblingIndex = transform.GetSiblingIndex();
        _startPosition     = transform.position;
        _startRotation     = transform.rotation;
        _startScale        = transform.localScale;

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
            // 平滑跟随
            transform.position = Vector3.Lerp(transform.position, _targetPos, Time.deltaTime * followLerp);
        }
    }

    public void OnDragEnd(Vector2 worldPos, bool cancelled)
    {
        _dragging = false;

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
                transform.SetParent(_startParent, worldPositionStays: true);
            if (transform.GetSiblingIndex() != _startSiblingIndex)
                transform.SetSiblingIndex(_startSiblingIndex);

            // 恢复位姿与缩放
            if (smoothRestore)
                StartCoroutine(RestoreRoutine());
            else
                RestoreImmediate();
        }
        // 若不需要恢复，可在此处做“吸附/落点校验/放置”逻辑
    }

    private IEnumerator RestoreRoutine()
    {
        // 平滑恢复到记录的初始状态
        while (true)
        {
            transform.position   = Vector3.Lerp(transform.position, _startPosition, Time.deltaTime     * restoreLerp);
            transform.rotation   = Quaternion.Slerp(transform.rotation, _startRotation, Time.deltaTime * restoreLerp);
            transform.localScale = Vector3.Lerp(transform.localScale, _startScale, Time.deltaTime      * restoreLerp);

            // 达到阈值则结束
            if ((transform.position - _startPosition).sqrMagnitude   < 0.0001f &&
                Quaternion.Angle(transform.rotation, _startRotation) < 0.1f    &&
                (transform.localScale - _startScale).sqrMagnitude    < 0.0001f)
            {
                RestoreImmediate(); // 最终归位，消除微小误差
                yield break;
            }

            yield return null;
        }
    }

    private void RestoreImmediate()
    {
        transform.position   = _startPosition;
        transform.rotation   = _startRotation;
        transform.localScale = _startScale;
    }
}