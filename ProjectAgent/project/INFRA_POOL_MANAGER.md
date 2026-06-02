# PoolManager — 对象池系统

> 文件：`Assets/Script/System/PoolManager/PoolManager.cs`

---

## 概述

全局静态对象池，管理 CardCell、DiceCell、VFX 等可复用对象的 Spawn/Recycle 生命周期。避免运行时频繁 Instantiate/Destroy 产生的 GC 压力。

---

## 架构

```
PoolManager (static)
├── _buckets: Dictionary<int, PoolBucket>   // key = prefab.GetInstanceID()
│   └── PoolBucket
│       ├── Items: Stack<Component>         // 回收对象栈
│       └── Root: Transform                 // 池容器（[PoolManager] 下的子物体）
│
├── _runtime: PoolRuntime (MonoBehaviour)   // 挂载在 [PoolManager] 上
│   └── Update()                            // 驱动延迟回收(ScheduleRecycle)
│
└── [PoolManager] GameObject
    ├── DontDestroyOnLoad                   // 跨场景存活
    ├── Pool<CardCell>                      // 卡牌池 bucket root
    ├── Pool<DiceCell>                      // 骰子池 bucket root
    └── Pool<FxCardDealTrail>               // 特效池 bucket root
```

---

## 生命周期

### 初始化

```csharp
// 延迟初始化：首次 Spawn / Recycle 时创建
EnsureRuntime() → new GameObject("[PoolManager]") + DontDestroyOnLoad + AddComponent<PoolRuntime>()
```

### Spawn（取出）

```csharp
PoolManager.Spawn<T>(T prefab, Transform parent, bool worldPositionStays)
```

1. 按 `prefab.GetInstanceID()` 找到对应 bucket
2. 从 `bucket.Items` Stack 中 Pop 一个已回收对象
3. 如果栈空，`Object.Instantiate(prefab)` 创建新实例
4. 为新实例添加 `PooledObject` 组件（记录 PrefabId）
5. `SetParent(parent)` 放入场景层级
6. `SetActive(true)` + 调用 `IPoolable.OnSpawnedFromPool()`

### Recycle（回收）

```csharp
PoolManager.Recycle(Component instance)
```

1. 通过 instance 上的 `PooledObject.PrefabId` 查找 bucket
2. 找不到 bucket → `Object.Destroy(instance.gameObject)`（不归此池管，直接销毁）
3. 找到 bucket：
   - 调用 `IPoolable.OnRecycledToPool()`
   - `SetParent(bucket.Root)` → 移回池层级（DontDestroyOnLoad 下）
   - 重置 localPosition/Rotation/Scale
   - `SetActive(false)`
   - Push 回 Stack

### RecycleAfter（延迟回收）

```csharp
PoolManager.RecycleAfter(Component instance, float delaySeconds)
```

用于 VFX 等自动消失的对象。通过 `PoolRuntime.ScheduleRecycle()` 记录到 `delayedRecycles` 列表，在 `PoolRuntime.Update()` 中按时间触发回收。

---

## 关键风险点（Bug 相关）

### DontDestroyOnLoad × 场景销毁时序

`[PoolManager]` 是 `DontDestroyOnLoad`，因此在 Editor 停止 Play Mode 时：

```
1. Unity 开始销毁场景对象
2. PoolRuntime.Update() 仍可能触发（DontDestroyOnLoad 存活）
   → 处理 delayedRecycles 中待回收的场景对象
   → 此时场景对象可能正在被销毁
3. Unity 销毁 DontDestroyOnLoad 对象
   → [PoolManager] 被销毁 → pool buckets 被销毁
   → 池中回收的 CardCell/DiceCell 被销毁
```

### 延迟回收（ScheduleRecycle）的 Teardown 风险

在 `PoolRuntime.Update()` 中：

```csharp
if (entry.Instance.gameObject.activeInHierarchy)
    Recycle(entry.Instance); // → SetParent + SetActive(false)
```

如果 `entry.Instance` 所属的场景父级正在被销毁，`SetParent` 操作可能触发 Canvas 重建，进而触发 Unity 内部的 `DestroyImmediate` assertion。

### fallback Destroy 路径

```csharp
// Recycle 中找不到 bucket 时
Object.Destroy(instance.gameObject);
```

使用 `Object.Destroy`（延迟销毁），不是 `DestroyImmediate`，相对安全。

---

## 外部依赖

| 接口 | 用途 |
|---|---|
| `IPoolable` | `OnSpawnedFromPool()` / `OnRecycledToPool()` 回调 |
| `PooledObject` | 标记组件，记录 `PrefabId`（对应 prefab 的 InstanceID） |

CardCell 和 DiceCell 都实现了 `IPoolable`。
