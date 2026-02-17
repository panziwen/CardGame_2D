using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

public class Input2DRaycastController : CustomSingleton<Input2DRaycastController>
{
    [Header("基础")] public Camera MainCamera;

    [Header("拾取设置")] public LayerMask    pickMask           = ~0;                       // 参与拾取的Layer
    public                  List<string> draggableTags      = new() { "Card", "Dice" }; // 允许拖拽的Tag（父链任意节点匹配即通过）
    public                  int          overlapBuffer      = 16;                       // 命中缓存大小
    public                  float        clickDragThreshold = 8f;                       // 从点击到拖拽的像素阈值
    public                  float        pickRadius         = 0.1f;                     // 容错半径（OverlapCircle），避免点在边缘选不中
    public                  float        planeZ             = 0f;                       // 你的2D物体所在的Z平面（默认0）
    [Header("UI 冲突处理")] public bool  ignoreWhenPointerOverUI = true;               // 避免与UI EventSystem拖拽重复处理

    private Collider2D[] _hits;
    private IDraggable   _dragTarget;
    private IClickable   _clickTarget;

    private bool     _isPointerDown;
    private Vector2  _downScreenPos;
    private bool     _isDragging;
    private float    _activeDragPlaneZ;
    private CardCell _cardCell;
    private DiceCell _diceCell;
    private Vector2  pointerPos => Input.mousePosition;

    public void Init()
    {
        if (MainCamera == null) MainCamera = Camera.main;
        _hits = new Collider2D[Mathf.Max(1, overlapBuffer)];
        _activeDragPlaneZ = planeZ;
    }

    private void Awake()
    {
        if (MainCamera == null) MainCamera = Camera.main;
        _hits ??= new Collider2D[Mathf.Max(1, overlapBuffer)];
        _activeDragPlaneZ = planeZ;
    }

    private void Update()
    {
        HandleMouse();
        if (!_isDragging)
        {
            HandleTouch();
        }
    }

    private void HandleMouse()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (ignoreWhenPointerOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            _isPointerDown = true;
            _isDragging    = false;
            _downScreenPos = pointerPos;
            _activeDragPlaneZ = planeZ;

            var pickWorldPos = GetWorldPoint(MainCamera, _downScreenPos, planeZ);
            var target       = PickTopAllowed(pickWorldPos);
            if (target != null)
            {
                _activeDragPlaneZ = target.transform.position.z;
                var dragStartWorldPos = GetWorldPoint(MainCamera, _downScreenPos, _activeDragPlaneZ);

                if (target is CardCell card)
                {
                    if (card != null && card.owner == BelongTo.Player && !card.draggable2D.IsDragging)
                    {
                        SetDrag(card.draggable2D, dragStartWorldPos);
                    }
                }

                if (target is DiceCell dice)
                {
                    if (dice != null && dice.owner == BelongTo.Player && !dice.draggable2D.IsDragging)
                    {
                        SetDrag(dice.draggable2D, dragStartWorldPos);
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
                var worldPos = GetWorldPoint(MainCamera, cur, _activeDragPlaneZ);
                _dragTarget.OnDrag(worldPos);
            }
        }

        if (_isPointerDown && Input.GetMouseButtonUp(0))
        {
            var up = (Vector2)Input.mousePosition;

            if (_dragTarget != null)
            {
                _dragTarget.OnDragEnd(GetWorldPoint(MainCamera, up, _activeDragPlaneZ), cancelled: false);
                _dragTarget = null;
            }

            if (!_isDragging && _clickTarget != null)
                _clickTarget.OnClick();

            _clickTarget   = null;
            _isPointerDown = false;
            _isDragging    = false;
            _activeDragPlaneZ = planeZ;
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
        if (ignoreWhenPointerOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        var world  = GetWorldPoint(MainCamera, pointerPos, planeZ);
        var target = PickTopAllowed(world);
        if (target != null)
        {
            if (target is CardCell card)
            {
                if (card != null && card.owner == BelongTo.Player && !card.draggable2D.IsDragging)
                {
                    if (_cardCell != card)
                    {
                        _cardCell?.OnPointerExit(null);
                    }

                    _cardCell = card;
                    _cardCell.OnPointerEnter(null);
                }
            }
        }
    }

    private Component PickTopAllowed(Vector2 worldPoint)
    {
        var list = PickAllSorted(worldPoint);
        return list.Count > 0 ? list[0] : null;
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

    public bool    useCameraTransparencySort = true;                 // 优先遵循相机的 Transparency Sort Mode / Axis
    public bool    yAsTopMask                = false;                // 以Y为遮罩（Y越小越“在上面”，常见俯视2D）
    public Vector3 customAxis                = new Vector3(0, 1, 0); // 自定义轴（当相机设为 CustomAxis 或你希望强制用此轴时）
    public bool    invertAxisOrder           = true;                 // 是否反转轴向排序（例如Y小在上面 => 反转）

    // 根据“显示在上面”的关系返回命中对象列表（顶部优先）
    // 规则：SortingLayer -> sortingOrder -> 透明度排序轴(相机/自定义)投影 -> Z(小靠近相机) -> 同父SiblingIndex
    private List<Component> PickAllSorted(Vector2 worldPoint)
    {
        var results = new List<(Component comp, int layerVal, int order, float axisProj, float z, int sib)>();

        var n         = Physics2D.OverlapPointNonAlloc(worldPoint, GetBuffer(), pickMask);
        if (n == 0) n = Physics2D.OverlapCircleNonAlloc(worldPoint, pickRadius, GetBuffer(), pickMask);
        if (n <= 0) return new List<Component>();

        // 计算用于与渲染一致的“轴向投影”
        var cam    = MainCamera != null ? MainCamera : Camera.main;
        var axis   = GetTransparencyAxis(cam); // 归一化轴
        var invert = ShouldInvertAxisOrder(cam);

        for (var i = 0; i < n; i++)
        {
            var col = _hits[i];
            if (col == null) continue;
            if (!IsAllowedTag(col.transform)) continue;

            var layerVal  = 0;
            var order     = 0;
            var tForOrder = col.transform;

            var sg = col.GetComponentInParent<UnityEngine.Rendering.SortingGroup>();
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
                    var r = col.GetComponentInParent<Renderer>();
                    if (r != null && r.enabled)
                    {
                        layerVal  = SortingLayer.GetLayerValueFromID(r.sortingLayerID);
                        order     = r.sortingOrder;
                        tForOrder = r.transform;
                    }
                }
            }

            // 轴向投影（用于模拟透明排序：CustomAxis/Y-排序等）
            float proj       = Vector3.Dot(tForOrder.position, axis);
            if (invert) proj = -proj;

            // Z与SiblingIndex兜底
            float z   = tForOrder.position.z;
            int   sib = tForOrder.GetSiblingIndex();

            // 业务对象优先返回
            Component comp         = col.GetComponentInParent<CardCell>();
            if (comp == null) comp = col.GetComponentInParent<DiceCell>();
            if (comp == null) comp = col.GetComponentInParent<MonoBehaviour>();

            if (comp != null)
                results.Add((comp, layerVal, order, proj, z, sib));
        }

        results.Sort((a, b) =>
        {
            var c = b.layerVal.CompareTo(a.layerVal); // Layer值大的更靠上
            if (c != 0) return c;
            c = b.order.CompareTo(a.order); // Order大的更靠上
            if (c != 0) return c;
            c = b.axisProj.CompareTo(a.axisProj); // 轴向更“靠上”的优先（已根据invert处理方向）
            if (c != 0) return c;
            c = a.z.CompareTo(b.z); // z小（更靠相机）优先
            if (c != 0) return c;
            return b.sib.CompareTo(a.sib); // 同父下 sibling 越大越靠上
        });

        var list = new List<Component>(results.Count);
        for (var i = 0; i < results.Count; i++) list.Add(results[i].comp);
        return list;
    }

    // 获取用于排序的透明度轴：优先相机设置，其次自定义配置
    private Vector3 GetTransparencyAxis(Camera cam)
    {
        if (useCameraTransparencySort && cam != null)
        {
            switch (cam.transparencySortMode)
            {
                case TransparencySortMode.CustomAxis:
                    return cam.transparencySortAxis.normalized;
                case TransparencySortMode.Orthographic:
                    // 正交缺省一般按Z/距离；2D常用Y排序可走自定义
                    return yAsTopMask ? Vector3.up : Vector3.forward;
                case TransparencySortMode.Default:
                case TransparencySortMode.Perspective:
                default:
                    return Vector3.forward; // 默认Z
            }
        }

        // 自定义：以Y为遮罩就用Y轴，否则用配置的customAxis
        return (yAsTopMask
                    ? Vector3.up
                    : (customAxis.sqrMagnitude > 0.0001f ? customAxis.normalized : Vector3.forward));
    }

    // 是否反转轴向排序方向（例如俯视2D里Y越小越靠上）
    private bool ShouldInvertAxisOrder(Camera cam)
    {
        if (useCameraTransparencySort && cam != null && cam.transparencySortMode == TransparencySortMode.CustomAxis)
        {
            // 用户可用 invertAxisOrder 强制反转；否则保持相机轴方向
            return invertAxisOrder;
        }

        // 当你启用“Y为遮罩”时，通常下方(Y更小)应该盖住上方 => 反转
        if (yAsTopMask) return true;
        return invertAxisOrder;
    }
}
