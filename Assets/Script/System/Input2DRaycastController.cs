using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

public class Input2DRaycastController : CustomSingleton<Input2DRaycastController>
{
    [Header("基础")] public Camera MainCamera;

    [Header("拾取设置")] public LayerMask    pickMask           = ~0;                       // 参与拾取的Layer
    public                  List<string> draggableTags      = new() { "Card", "Dice" }; // 允许拖拽的Tag（父链任意节点匹配即通过）
    public                  int          overlapBuffer      = 16;                       // 命中缓存大小
    public                  float        clickDragThreshold = 8f;                       // 从点击到拖拽的像素阈值
    public                  float        pickRadius         = 0.1f;                     // 容错半径（OverlapCircle），避免点在边缘选不中
    public                  float        planeZ;                                        // 2D物体所在的Z平面

    [Header("UI 冲突处理")] public bool ignoreWhenPointerOverUI = true;

    [Header("悬停检测性能")] public float hoverPickInterval = 0.03f;

    public float hoverMoveThreshold = 1f;

    public           bool            useCameraTransparencySort = true; // 优先遵循相机的 Transparency Sort Mode / Axis
    public           bool            yAsTopMask;                       // 以Y为遮罩（Y越小越“在上面”）
    public           Vector3         customAxis       = new(0, 1, 0);  // 自定义轴
    public           bool            invertAxisOrder  = true;          // 是否反转轴向排序
    private readonly HashSet<string> _draggableTagSet = new();
    private readonly List<Component> _pickComponents  = new(32);

    private readonly List<PickHit> _pickHits = new(32);
    private          float         _activeDragPlaneZ;
    private          CardCell      _cardCell;
    private          IClickable    _clickTarget;
    private          Vector2       _downScreenPos;
    private          IDraggable    _dragTarget;

    private Collider2D[] _hits;
    private bool         _isDragging;

    private bool    _isPointerDown;
    private Vector2 _lastHoverScreenPos;
    private float   _nextHoverPickTime;

    private Vector2 pointerPos => Input.mousePosition;

    private void Awake()
    {
        if (MainCamera == null) MainCamera = Camera.main;
        EnsureHitBuffer();
        RebuildTagCache();
        _activeDragPlaneZ = planeZ;
    }

    private void Update()
    {
        HandleMouse();
        if (!_isDragging && !_isPointerDown)
            HandleTouch();
    }

    private void OnValidate()
    {
        RebuildTagCache();
        EnsureHitBuffer();
    }

    public void Init()
    {
        if (MainCamera == null) MainCamera = Camera.main;
        EnsureHitBuffer();
        RebuildTagCache();
        _activeDragPlaneZ = planeZ;
    }

    private void HandleMouse()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (ignoreWhenPointerOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                ClearHoverCard();
                return;
            }

            _isPointerDown    = true;
            _isDragging       = false;
            _downScreenPos    = pointerPos;
            _activeDragPlaneZ = planeZ;

            var pickWorldPos = GetWorldPoint(MainCamera, _downScreenPos, planeZ);
            var target       = PickTopAllowed(pickWorldPos);
            if (target != null)
            {
                _activeDragPlaneZ = target.transform.position.z;
                var dragStartWorldPos = GetWorldPoint(MainCamera, _downScreenPos, _activeDragPlaneZ);

                if (target is CardCell card)
                    if (card != null && card.owner == BelongTo.Player && !card.draggable2D.IsDragging)
                        SetDrag(card.draggable2D, dragStartWorldPos);

                if (target is DiceCell dice)
                    if (dice != null && dice.owner == BelongTo.Player && !dice.draggable2D.IsDragging)
                        SetDrag(dice.draggable2D, dragStartWorldPos);
            }
        }

        if (_isPointerDown && Input.GetMouseButton(0))
        {
            var cur = (Vector2)Input.mousePosition;
            if (!_isDragging && Vector2.Distance(cur, _downScreenPos) >= clickDragThreshold)
                _isDragging = true;

            if (_dragTarget != null)
            {
                var worldPos = GetWorldPoint(MainCamera, cur, _activeDragPlaneZ);
                _dragTarget.OnDrag(worldPos);
            }
        }

        if (_isPointerDown && Input.GetMouseButtonUp(0))
        {
            var up = (Vector2)Input.mousePosition;

            if (_dragTarget != null)
            {
                _dragTarget.OnDragEnd(GetWorldPoint(MainCamera, up, _activeDragPlaneZ), false);
                _dragTarget = null;
            }

            if (!_isDragging && _clickTarget != null)
                _clickTarget.OnClick();

            _clickTarget       = null;
            _isPointerDown     = false;
            _isDragging        = false;
            _activeDragPlaneZ  = planeZ;
            _nextHoverPickTime = 0f;
        }

        return;

        void SetDrag(Draggable2D target, Vector2 worldPos)
        {
            _clickTarget = target;
            _dragTarget  = target;
            _dragTarget.OnDragStart(worldPos);
        }
    }

    private void HandleTouch()
    {
        if (ignoreWhenPointerOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            ClearHoverCard();
            return;
        }

        var now       = Time.unscaledTime;
        var threshold = Mathf.Max(0f, hoverMoveThreshold);
        var moved     = (_lastHoverScreenPos - pointerPos).sqrMagnitude >= threshold * threshold;
        if (!moved && now < _nextHoverPickTime) return;

        _lastHoverScreenPos = pointerPos;
        _nextHoverPickTime  = now + Mathf.Max(0.01f, hoverPickInterval);

        var world  = GetWorldPoint(MainCamera, pointerPos, planeZ);
        var target = PickTopAllowed(world);
        if (target is CardCell card             &&
            card.owner       == BelongTo.Player &&
            card.draggable2D != null            &&
            !card.draggable2D.IsDragging)
        {
            if (_cardCell != card)
            {
                _cardCell?.OnPointerExit(null);
                _cardCell = card;
                _cardCell.OnPointerEnter(null);
            }

            return;
        }

        ClearHoverCard();
    }

    private void ClearHoverCard()
    {
        if (_cardCell == null) return;
        _cardCell.OnPointerExit(null);
        _cardCell = null;
    }

    private Component PickTopAllowed(Vector2 worldPoint)
    {
        var list = PickAllSorted(worldPoint);
        return list.Count > 0 ? list[0] : null;
    }

    private bool IsAllowedTag(Transform transformToCheck)
    {
        var cur = transformToCheck;
        while (cur != null)
        {
            if (_draggableTagSet.Contains(cur.tag)) return true;
            cur = cur.parent;
        }

        return false;
    }

    private Collider2D[] EnsureHitBuffer()
    {
        var size = Mathf.Max(1, overlapBuffer);
        if (_hits == null || _hits.Length != size)
            _hits = new Collider2D[size];

        return _hits;
    }

    private static Vector2 GetWorldPoint(Camera cam, Vector2 screenPos, float planeZ)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return screenPos;

        var depth = cam.orthographic ? 0f : planeZ - cam.transform.position.z;
        var wp3   = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
        return new Vector2(wp3.x, wp3.y);
    }

    // 根据“显示在上面”的关系返回命中对象列表（顶部优先）
    // 规则：SortingLayer -> sortingOrder -> 透明度排序轴投影 -> Z(小靠近相机) -> 同父SiblingIndex
    private List<Component> PickAllSorted(Vector2 worldPoint)
    {
        _pickHits.Clear();
        _pickComponents.Clear();

        var buffer    = EnsureHitBuffer();
        var n         = Physics2D.OverlapPointNonAlloc(worldPoint, buffer, pickMask);
        if (n == 0) n = Physics2D.OverlapCircleNonAlloc(worldPoint, pickRadius, buffer, pickMask);
        if (n <= 0) return _pickComponents;

        var cam    = MainCamera != null ? MainCamera : Camera.main;
        var axis   = GetTransparencyAxis(cam);
        var invert = ShouldInvertAxisOrder(cam);

        for (var i = 0; i < n; i++)
        {
            var col = buffer[i];
            if (col == null) continue;
            if (!IsAllowedTag(col.transform)) continue;

            var layerVal  = 0;
            var order     = 0;
            var tForOrder = col.transform;

            var sg = col.GetComponentInParent<SortingGroup>();
            if (sg != null && sg.isActiveAndEnabled)
            {
                layerVal  = SortingLayer.GetLayerValueFromID(sg.sortingLayerID);
                order     = sg.sortingOrder;
                tForOrder = sg.transform;
            }
            else
            {
                var sr = col.GetComponentInParent<SpriteRenderer>();
                if (sr != null && sr.enabled)
                {
                    layerVal  = SortingLayer.GetLayerValueFromID(sr.sortingLayerID);
                    order     = sr.sortingOrder;
                    tForOrder = sr.transform;
                }
                else
                {
                    var renderer = col.GetComponentInParent<Renderer>();
                    if (renderer != null && renderer.enabled)
                    {
                        layerVal  = SortingLayer.GetLayerValueFromID(renderer.sortingLayerID);
                        order     = renderer.sortingOrder;
                        tForOrder = renderer.transform;
                    }
                }
            }

            var proj         = Vector3.Dot(tForOrder.position, axis);
            if (invert) proj = -proj;

            var z       = tForOrder.position.z;
            var sibling = tForOrder.GetSiblingIndex();

            Component comp         = col.GetComponentInParent<CardCell>();
            if (comp == null) comp = col.GetComponentInParent<DiceCell>();
            if (comp == null) comp = col.GetComponentInParent<MonoBehaviour>();
            if (comp == null) continue;

            _pickHits.Add(new PickHit
            {
                Comp     = comp,
                LayerVal = layerVal,
                Order    = order,
                AxisProj = proj,
                Z        = z,
                Sibling  = sibling
            });
        }

        _pickHits.Sort((a, b) =>
        {
            var c = b.LayerVal.CompareTo(a.LayerVal);
            if (c != 0) return c;
            c = b.Order.CompareTo(a.Order);
            if (c != 0) return c;
            c = b.AxisProj.CompareTo(a.AxisProj);
            if (c != 0) return c;
            c = a.Z.CompareTo(b.Z);
            if (c != 0) return c;
            return b.Sibling.CompareTo(a.Sibling);
        });

        for (var i = 0; i < _pickHits.Count; i++)
            _pickComponents.Add(_pickHits[i].Comp);

        return _pickComponents;
    }

    private Vector3 GetTransparencyAxis(Camera cam)
    {
        if (useCameraTransparencySort && cam != null)
            switch (cam.transparencySortMode)
            {
                case TransparencySortMode.CustomAxis:
                    return cam.transparencySortAxis.normalized;
                case TransparencySortMode.Orthographic:
                    return yAsTopMask ? Vector3.up : Vector3.forward;
                case TransparencySortMode.Default:
                case TransparencySortMode.Perspective:
                default:
                    return Vector3.forward;
            }

        return yAsTopMask
                   ? Vector3.up
                   : customAxis.sqrMagnitude > 0.0001f
                       ? customAxis.normalized
                       : Vector3.forward;
    }

    private bool ShouldInvertAxisOrder(Camera cam)
    {
        if (useCameraTransparencySort        &&
            cam                      != null &&
            cam.transparencySortMode == TransparencySortMode.CustomAxis)
            return invertAxisOrder;

        if (yAsTopMask) return true;
        return invertAxisOrder;
    }

    private void RebuildTagCache()
    {
        _draggableTagSet.Clear();
        if (draggableTags == null) return;

        foreach (var tag in draggableTags)
        {
            if (string.IsNullOrEmpty(tag)) continue;
            _draggableTagSet.Add(tag);
        }
    }

    private struct PickHit
    {
        public Component Comp;
        public int       LayerVal;
        public int       Order;
        public float     AxisProj;
        public float     Z;
        public int       Sibling;
    }
}
