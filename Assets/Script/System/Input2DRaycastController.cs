using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Input2DRaycastController : CustomSingleton<Input2DRaycastController>
{
    [Header("基础")] public Camera MainCamera;

    [Header("拾取设置")] public LayerMask    pickMask           = ~0;                       // 参与拾取的Layer
    public                  List<string> draggableTags      = new() { "Card", "Dice" }; // 允许拖拽的Tag（父链任意节点匹配即通过）
    public                  int          overlapBuffer      = 16;                       // 命中缓存大小
    public                  float        clickDragThreshold = 8f;                       // 从点击到拖拽的像素阈值
    public                  float        pickRadius         = 0.1f;                     // 容错半径（OverlapCircle），避免点在边缘选不中
    public                  float        planeZ             = 0f;                       // 你的2D物体所在的Z平面（默认0）

    private Collider2D[] _hits;
    private IDraggable   _dragTarget;
    private IClickable   _clickTarget;

    private bool     _isPointerDown;
    private Vector2  _downScreenPos;
    private bool     _isDragging;
    private CardCell _cardCell;
    private DiceCell _diceCell;

    public void Init()
    {
        if (MainCamera == null) MainCamera = Camera.main;
        _hits = new Collider2D[Mathf.Max(1, overlapBuffer)];
    }

    private void Awake()
    {
        if (MainCamera == null) MainCamera = Camera.main;
        _hits ??= new Collider2D[Mathf.Max(1, overlapBuffer)];
    }

    private void Update()
    {
        HandleMouse();
        HandleTouch();
    }

    private void HandleMouse()
    {
        if (Input.GetMouseButtonDown(0))
        {
            _isPointerDown = true;
            _isDragging    = false;
            _downScreenPos = Input.mousePosition;

            DebugPick(_downScreenPos);

            var worldPos = GetWorldPoint(MainCamera, _downScreenPos, planeZ);
            var target   = PickTopAllowed(worldPos);
            if (target != null)
            {
                if (target is CardCell card)
                {
                    if (card != null && card.owner == BelongTo.Player)
                    {
                        SetDrag(card.draggable2D, worldPos);
                    }
                }

                if (target is DiceCell dice)
                {
                    if (dice != null && dice.owner == BelongTo.Player)
                    {
                        SetDrag(dice.draggable2D, worldPos);
                    }
                }
            }
        }

        if (_isPointerDown && Input.GetMouseButton(0))
        {
            var cur = (Vector2)Input.mousePosition;
            if (!_isDragging && Vector2.Distance(cur, _downScreenPos) >= clickDragThreshold)
                _isDragging = true;

            if (_dragTarget != null)
            {
                var worldPos = GetWorldPoint(MainCamera, cur, planeZ);
                _dragTarget.OnDrag(worldPos);
            }
        }

        if (_isPointerDown && Input.GetMouseButtonUp(0))
        {
            var up = (Vector2)Input.mousePosition;

            if (_dragTarget != null)
            {
                _dragTarget.OnDragEnd(GetWorldPoint(MainCamera, up, planeZ), cancelled: false);
                _dragTarget = null;
            }

            if (!_isDragging && _clickTarget != null)
                _clickTarget.OnClick();

            _clickTarget   = null;
            _isPointerDown = false;
            _isDragging    = false;
        }

        return;

        void SetDrag(Draggable2D target, Vector2 worldPos)
        {
            _clickTarget = target;
            _dragTarget  = target;
            _dragTarget?.OnDragStart(worldPos);
        }
    }

    private void HandleTouch()
    {
        if (Input.touchCount <= 0) return;
        var t = Input.GetTouch(0);

        switch (t.phase)
        {
            case TouchPhase.Began:
                _isPointerDown = true;
                _isDragging    = false;
                _downScreenPos = t.position;

                var world  = GetWorldPoint(MainCamera, t.position, planeZ);
                var target = PickTopAllowed(world);

                _clickTarget = target as IClickable;
                _dragTarget  = target as IDraggable;
                _dragTarget?.OnDragStart(world);
                break;

            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                if (!_isPointerDown) break;
                if (!_isDragging && Vector2.Distance(t.position, _downScreenPos) >= clickDragThreshold)
                    _isDragging = true;

                if (_dragTarget != null)
                {
                    var w = GetWorldPoint(MainCamera, t.position, planeZ);
                    _dragTarget.OnDrag(w);
                }

                break;

            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                if (_isPointerDown)
                {
                    if (_dragTarget != null)
                    {
                        _dragTarget.OnDragEnd(GetWorldPoint(MainCamera, t.position, planeZ),
                                              cancelled: t.phase == TouchPhase.Canceled);
                        _dragTarget = null;
                    }

                    if (!_isDragging && _clickTarget != null)
                        _clickTarget.OnClick();
                }

                _clickTarget   = null;
                _isPointerDown = false;
                _isDragging    = false;
                break;
        }
    }

    private Component PickTopAllowed(Vector2 worldPoint)
    {
        if (draggableTags == null || draggableTags.Count == 0) return null;
        var n = Physics2D.OverlapPointNonAlloc(worldPoint, GetBuffer(), pickMask);
        if (n == 0)
            n = Physics2D.OverlapCircleNonAlloc(worldPoint, pickRadius, GetBuffer(), pickMask);
        if (n <= 0) return null;
        Collider2D best = null;
        for (var i = 0; i < n; i++)
        {
            var c = _hits[i];
            if (c == null) continue;
            if (!IsAllowedTag(c.transform)) continue;
            {
                best = c;
                break;
            }
        }

        var card = best != null ? best.GetComponentInParent<CardCell>() : null;
        if (card != null)
        {
            return card;
        }

        var dice = best != null ? best.GetComponentInParent<DiceCell>() : null;
        if (dice != null)
        {
            return dice;
        }

        return null;
    }

    private bool IsAllowedTag(Transform t)
    {
        var cur = t;
        while (cur != null)
        {
            if (draggableTags.Contains(cur.tag)) return true;
            cur = cur.parent;
        }

        return false;
    }

    private Collider2D[] GetBuffer()
    {
        _hits = new Collider2D[Mathf.Max(1, overlapBuffer)];
        return _hits;
    }

    private static Vector2 GetWorldPoint(Camera cam, Vector2 screenPos, float planeZ)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return screenPos;

        float   depth = cam.orthographic ? 0f : (planeZ - cam.transform.position.z);
        Vector3 wp3   = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
        return new Vector2(wp3.x, wp3.y);
    }

    private void DebugPick(Vector2 screenPos)
    {
        return;
        var cam = MainCamera != null ? MainCamera : Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("Camera is null");
            return;
        }

        float depth      = cam.orthographic ? 0f : (planeZ - cam.transform.position.z);
        var   wp3        = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
        var   worldPoint = new Vector2(wp3.x, wp3.y);

        Debug.Log($"[PickDebug] cam={cam.name}, ortho={cam.orthographic}, camZ={cam.transform.position.z}, planeZ={planeZ}, depth={depth}, worldPoint={worldPoint}, pickMask={pickMask.value}, queriesHitTriggers={Physics2D.queriesHitTriggers}");

        // 1) 全层点选（不带mask），看看有没有任何2D碰撞体
        var all1 = Physics2D.OverlapPointAll(worldPoint);
        Debug.Log($"[PickDebug] OverlapPointAll count={all1.Length}");
        foreach (var c in all1)
            Debug.Log($" - Point hit: {c.name}, layer={LayerMask.LayerToName(c.gameObject.layer)}, tag={c.tag}, enabled={c.enabled}");

        // 2) 全层小圆容错
        var all2 = Physics2D.OverlapCircleAll(worldPoint, 0.15f);
        Debug.Log($"[PickDebug] OverlapCircleAll(0.15) count={all2.Length}");
        foreach (var c in all2)
            Debug.Log($" - Circle hit: {c.name}, layer={LayerMask.LayerToName(c.gameObject.layer)}, tag={c.tag}");

        // 3) 使用你设置的mask再试
        var buf = new Collider2D[16];
        int n1  = Physics2D.OverlapPointNonAlloc(worldPoint, buf, pickMask);
        int n2  = Physics2D.OverlapCircleNonAlloc(worldPoint, 0.15f, buf, pickMask);
        Debug.Log($"[PickDebug] NonAlloc point={n1}, circle={n2} with pickMask");

        // 4) 用2D射线交点再试（确认射线能穿过Collider2D）
        var ray = cam.ScreenPointToRay(screenPos);
        Debug.DrawRay(ray.origin, ray.direction * 50f, Color.red, 1f);
        var hits2D = Physics2D.GetRayIntersectionAll(ray, Mathf.Infinity, pickMask);
        Debug.Log($"[PickDebug] GetRayIntersectionAll count={hits2D.Length}");
        foreach (var h in hits2D)
            Debug.Log($" - Ray hit: {h.collider.name}, point={h.point}, layer={LayerMask.LayerToName(h.collider.gameObject.layer)}");

        if (all1.Length == 0 && all2.Length == 0 && hits2D.Length == 0)
        {
            Debug.LogWarning("[PickDebug] 完全无命中：优先检查①是否有Collider2D ②planeZ是否为物体Z（通常0） ③相机是否指向当前场景 ④物体是否在相机前方");
        }
        else if (all2.Length > 0 && n2 == 0)
        {
            Debug.LogWarning("[PickDebug] 全层能命中，但带pickMask命中为0：请检查pickMask层是否包含这些物体的Layer，或Physics 2D Layer Collision Matrix设置。");
        }
    }
}