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
                    if (card != null && card.owner == BelongTo.Player && !card.draggable2D.IsDragging)
                    {
                        SetDrag(card.draggable2D, worldPos);
                    }
                }

                if (target is DiceCell dice)
                {
                    if (dice != null && dice.owner == BelongTo.Player && !dice.draggable2D.IsDragging)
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

    //node 原版
    // private Component PickTopAllowed(Vector2 worldPoint)
    // {
    //     if (draggableTags == null || draggableTags.Count == 0) return null;
    //     var n = Physics2D.OverlapPointNonAlloc(worldPoint, GetBuffer(), pickMask);
    //     if (n == 0)
    //         n = Physics2D.OverlapCircleNonAlloc(worldPoint, pickRadius, GetBuffer(), pickMask);
    //     if (n <= 0) return null;
    //     Collider2D best = null;
    //     for (var i = 0; i < n; i++)
    //     {
    //         var c = _hits[i];
    //         if (c == null) continue;
    //         if (!IsAllowedTag(c.transform)) continue;
    //         {
    //             best = c;
    //             break;
    //         }
    //     }
    //     var card = best != null ? best.GetComponentInParent<CardCell>() : null;
    //     if (card != null)
    //     {
    //         return card;
    //     }
    //     var dice = best != null ? best.GetComponentInParent<DiceCell>() : null;
    //     if (dice != null)
    //     {
    //         return dice;
    //     }
    //     return null;
    // }

    //node 原版2
    // 示例：获取顶部对象（原有 PickTopAllowed 的替代）
    // private Component PickTopAllowed(Vector2 worldPoint)
    // {
    //     var list = PickAllSorted(worldPoint);
    //     return list.Count > 0 ? list[0] : null;
    // }
    // private List<Component> PickAllSorted(Vector2 worldPoint)
    // {
    //     var results = new List<(Component comp, int layerVal, int order, float z, int sib)>();
    //     // 命中收集：点选不中则用小圆容错
    //     int n         = Physics2D.OverlapPointNonAlloc(worldPoint, GetBuffer(), pickMask);
    //     if (n == 0) n = Physics2D.OverlapCircleNonAlloc(worldPoint, pickRadius, GetBuffer(), pickMask);
    //     if (n <= 0) return new List<Component>();
    //     for (int i = 0; i < n; i++)
    //     {
    //         var col = _hits[i];
    //         if (col == null) continue;
    //         // 仅保留白名单Tag（父链任意节点匹配）
    //         if (!IsAllowedTag(col.transform)) continue;
    //         // 提取渲染排序信息：优先 SortingGroup，其次 SpriteRenderer，最后 Renderer 兜底
    //         int layerVal = 0;
    //         int order    = 0;
    //         var t        = col.transform;
    //         var z        = t.position.z;
    //         int sib      = t.GetSiblingIndex();
    //         var sg = col.GetComponentInParent<UnityEngine.Rendering.SortingGroup>();
    //         if (sg != null && sg.isActiveAndEnabled)
    //         {
    //             layerVal = SortingLayer.GetLayerValueFromID(sg.sortingLayerID);
    //             order    = sg.sortingOrder;
    //             t        = sg.transform;
    //             z        = t.position.z;
    //             sib      = t.GetSiblingIndex();
    //         }
    //         else
    //         {
    //             var sr = col.GetComponentInParent<SpriteRenderer>();
    //             if (sr != null && sr.enabled)
    //             {
    //                 layerVal = SortingLayer.GetLayerValueFromID(sr.sortingLayerID);
    //                 order    = sr.sortingOrder;
    //                 t        = sr.transform;
    //                 z        = t.position.z;
    //                 sib      = t.GetSiblingIndex();
    //             }
    //             else
    //             {
    //                 var r = col.GetComponentInParent<Renderer>();
    //                 if (r != null && r.enabled)
    //                 {
    //                     layerVal = SortingLayer.GetLayerValueFromID(r.sortingLayerID);
    //                     order    = r.sortingOrder;
    //                     t        = r.transform;
    //                     z        = t.position.z;
    //                     sib      = t.GetSiblingIndex();
    //                 }
    //             }
    //         }
    //         // 业务对象优先返回 CardCell / DiceCell，否则返回其所在的 MonoBehaviour
    //         Component comp         = col.GetComponentInParent<CardCell>();
    //         if (comp == null) comp = col.GetComponentInParent<DiceCell>();
    //         if (comp == null) comp = col.GetComponentInParent<MonoBehaviour>();
    //         if (comp != null)
    //             results.Add((comp, layerVal, order, z, sib));
    //     }
    //     // 排序：层值大（越靠上）优先；同层按 sortingOrder 大优先；Z 越小越靠近相机；最后同父下 siblingIndex 大者在上
    //     results.Sort((a, b) =>
    //     {
    //         int c = b.layerVal.CompareTo(a.layerVal);
    //         if (c != 0) return c;
    //         c = b.order.CompareTo(a.order);
    //         if (c != 0) return c;
    //         c = a.z.CompareTo(b.z); // z小更靠前
    //         if (c != 0) return c;
    //         return b.sib.CompareTo(a.sib);
    //     });
    //     // 输出排序后的组件列表
    //     var list = new List<Component>(results.Count);
    //     for (int i = 0; i < results.Count; i++) list.Add(results[i].comp);
    //     return list;
    // }

    // 顶部对象（使用新排序）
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


    // ... existing code ...

    // 可配置：拾取排序策略
    public bool    useCameraTransparencySort = true;                 // 优先遵循相机的 Transparency Sort Mode / Axis
    public bool    yAsTopMask                = false;                // 以Y为遮罩（Y越小越“在上面”，常见俯视2D）
    public Vector3 customAxis                = new Vector3(0, 1, 0); // 自定义轴（当相机设为 CustomAxis 或你希望强制用此轴时）
    public bool    invertAxisOrder           = true;                 // 是否反转轴向排序（例如Y小在上面 => 反转）

    // 根据“显示在上面”的关系返回命中对象列表（顶部优先）
    // 规则：SortingLayer -> sortingOrder -> 透明度排序轴(相机/自定义)投影 -> Z(小靠近相机) -> 同父SiblingIndex
    private List<Component> PickAllSorted(Vector2 worldPoint)
    {
        var results = new List<(Component comp, int layerVal, int order, float axisProj, float z, int sib)>();

        int n         = Physics2D.OverlapPointNonAlloc(worldPoint, GetBuffer(), pickMask);
        if (n == 0) n = Physics2D.OverlapCircleNonAlloc(worldPoint, pickRadius, GetBuffer(), pickMask);
        if (n <= 0) return new List<Component>();

        // 计算用于与渲染一致的“轴向投影”
        var     cam    = MainCamera != null ? MainCamera : Camera.main;
        Vector3 axis   = GetTransparencyAxis(cam); // 归一化轴
        bool    invert = ShouldInvertAxisOrder(cam);

        for (int i = 0; i < n; i++)
        {
            var col = _hits[i];
            if (col == null) continue;
            if (!IsAllowedTag(col.transform)) continue;

            int       layerVal  = 0;
            int       order     = 0;
            Transform tForOrder = col.transform;

            // 优先 SortingGroup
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
            int c = b.layerVal.CompareTo(a.layerVal); // Layer值大的更靠上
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
        for (int i = 0; i < results.Count; i++) list.Add(results[i].comp);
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