# Bug: 停止 Editor 运行时报 DestroyImmediate assertion

**状态**: ✅ 已修复

---

## 问题描述

启动游戏进入正常流程（发牌、下注等），然后停止 Unity Editor 的 Play Mode，控制台报以下错误：

```
[Assert] Assertion failed on expression: '!IsDestroying()'
[Error] DestroyImmediate should not be called on the same game object when destroying a MonoBehaviour
```

**触发条件**：
- 必须进入过正常游戏流程（发牌、下注等环节走过）
- 在流程进行中或结束后停止 Play Mode 都会触发
- 进入标题/菜单场景后直接停止，不一定触发

---

## 影响范围

| 范围 | 说明 |
| --- | --- |
| 运行时正确性 | ❌ **无影响** — Editor 停止时的 assertion，不影响游戏逻辑和构建版本 |
| 开发效率 | ⚠️ 每次停止 Editor 都报错，干扰其他错误信息的识别 |
| 构建版本 | ✅ 构建版本无此错误（仅在 Unity Editor 中出现） |

---

## 根因调查

### 错误含义

这是 Unity C++ 内部的 assertion。当 `MonoBehaviour.OnDestroy()` 正在执行时，同一 GameObject 上又被调用了 `DestroyImmediate`，Unity 就会触发此断言。调用栈上是：

```
OnDestroy (正在执行某个 MonoBehaviour 的销毁)
  → 某处调用 DestroyImmediate
  → 目标 GameObject 的 IsDestroying() 已经是 true
  → 断言失败
```

### 项目代码中 DestroyImmediate 的使用情况

**项目运行时代码（`Assets/Script/`）中只有一个地方调用了 `DestroyImmediate`：**

| 位置 | 方法 | 安全性 |
|---|---|---|
| `Tool/CSharpExpand.cs:786` | `DestroyAllChildrenImmediate()` | ⚠️ 有 Editor 守卫 `EditorApplication.isPlayingOrWillChangePlaymode`，在 Play Mode 中使用 `Object.Destroy()`（延迟销毁）而非 Immediate |

**所有 MonoBehaviour 的 OnDestroy 方法（共 8 个）均没有直接调用 `Destroy` 或 `DestroyImmediate`，只做：**
- 事件解绑定（`UnbindListeners` / `UnbindButtons`）
- 动画协程取消（`CancelCustomAnimation`）
- 静态引用清理（`s_FlippingCards.Remove` / `characterCards` 清理）
- 状态标记（`_isTearingDown = true`）

### 主要怀疑方向

#### 方向一：PoolManager DontDestroyOnLoad + 场景销毁时序 ⭐⭐⭐⭐⭐

**`PoolManager`** 的根对象 `[PoolManager]` 标记了 `DontDestroyOnLoad`。场景中的卡牌、骰子、特效对象由 `PoolManager.Spawn()` 生成，但**活跃对象在场景层级下**，仅回收后的对象才位于 `[PoolManager]` 的 bucket 层级下。

当 Editor 停止时：

```
1. Unity 开始销毁场景对象（卡牌、骰子、桌面 UI 等）
2. 每个 CardCell.OnDestroy 触发 — 清理事件绑定和动画引用（安全）
3. PoolRuntime.Update() 在 [PoolManager] 上仍可能触发一次
   → 处理 ScheduleRecycle 的延迟回收入口
   → 若实例的 gameObject 已被销毁（场景对象），可能尝试二次操作
4. Unity 随后销毁 DontDestroyOnLoad 对象
   → 销毁 [PoolManager] → 销毁 pool bucket → 销毁回收池中的对象
```

**关键风险点**：`PoolRuntime.Update()` 中 `ScheduleRecycle` 的检查：

```csharp
if (entry.Instance?.gameObject != null && entry.Instance.gameObject.activeInHierarchy)
    Recycle(entry.Instance);
```

在 Editor 停止的过程中，场景对象可能已经被标记为销毁但 `activeInHierarchy` 仍为 true。随后 `Recycle()` 尝试 `Object.Destroy(instance.gameObject)`，而此时该对象可能正处于 Unity 的内部销毁流程中。

#### 方向二：`DestroyAllChildrenImmediate` 过渡期误判 ⭐⭐⭐

`DestroyAllChildrenImmediate` 使用 `EditorApplication.isPlayingOrWillChangePlaymode` 判断是否延迟销毁。在 `ExitingPlayMode → EnteredEditMode` 的过渡阶段，该值可能已变为 `false`，导致切换到 `DestroyImmediate`。

但搜索显示 **运行时代码中未调用 `DestroyAllChildrenImmediate`**。仅有 `DicePanel.SetDice()` 调用 `DestroyAllChildren()`（始终使用 `Object.Destroy` 延迟销毁），是安全的。

#### 方向三：Unity UI 系统内部清理 ⭐⭐

`CardCell`、`DiceCell` 及其 UI 面板包含 `TMP_Text`、`Image`、`RectTransform` 等 Unity UI 组件。Unity 在 Editor 停止时，Canvas/Graphic 子系统的清理过程可能内部触发 `DestroyImmediate`。如果此时某个 `MonoBehaviour.OnDestroy` 正在访问这些 UI 组件，可能触发 Unity 内部的 assertion。

#### 方向四：Effects（特效）作为子对象被连带销毁 ⭐⭐

`EffectPool.PlayAttached()` 将特效 GameObject 作为卡牌/骰子的子对象。场景对象销毁时：
1. 卡牌被销毁 → 子对象特效也被销毁
2. 特效上的 `PooledObject` 组件持有 `PrefabId`
3. PoolManager 中该 Prefab 的 bucket 仍存在（DontDestroyOnLoad）
4. 回收与销毁可能在时序上冲突

---

## 尝试过的排查

- ✅ 检查所有 8 个 `OnDestroy` 方法 — 均无 `Destroy`/`DestroyImmediate` 调用
- ✅ 搜索 `IsDestroying` — 项目代码中无引用
- ✅ 检查 `PoolManager.Recycle()` — 使用 `Object.Destroy`（延迟），非 Immediate
- ✅ 搜索 `DestroyImmediate` — 仅在 `CSharpExpand.cs`、`Editor/` 目录和 Proxima/Pixel Crushers 运行时插件中有
- ✅ 搜索 `DestroyAllChildrenImmediate` — 仅在定义处，运行时代码未调用
- ❌ 第一次修复（`!Application.isPlaying` 守卫）**无效** — 原因见下方修复记录

---

## 修复记录

### ❌ 第一次尝试（无效）

**错误前提**：认为 `Application.isPlaying` 在 Editor 停止时会变为 false。

**实际行为**：Editor 停止 Play Mode 时，`Application.isPlaying` **全程为 true**，直到所有场景对象销毁完毕后才变 false。所以 `if (!Application.isPlaying) return;` 守卫完全没拦住任何代码。

### 🔬 逐步排查过程

通过逐一注释代码路径确认根因：

```
CardCell.OnDestroy()
  → CleanupCardRuntimeState(this)          ← ✅ 注释掉后 bug 消失
    → RemoveCard(card)                      ← ✅ 注释掉后 bug 消失
      → ArrangeCards(owner)                 ← ✅ 注释掉后 bug 消失
        → rt.SetSiblingIndex(i) × 3 处      ← ✅ 注释掉后 bug 消失 ← 最终根因
```

### ✅ 根因确认

**触发链路**：

```
Editor 停止 Play Mode
  → Unity 销毁场景对象
    → CardCell.OnDestroy()
      → CleanupCardRuntimeState()
        → RemoveCard()
          → ArrangeCards()
            → rt.SetSiblingIndex(i)       ← 对 RectTransform 设置层级
              → Canvas 脏标记重建
                → Unity UI 内部在销毁过程中调用 DestroyImmediate
                  → 目标 GameObject 的 IsDestroying() 已为 true
                    → Assertion!
```

**机制**：`RectTransform.SetSiblingIndex()` 会标记 Canvas 为脏（dirty），触发 Canvas 重建。在 Editor 停止 Play Mode 期间，Canvas 本身也在销毁流程中。Canvas 重建过程中，Unity 内部可能尝试 `DestroyImmediate` 旧的渲染数据，但此时 GameObject 已被标记为正在销毁（`IsDestroying = true`），触发 C++ 层的 assertion。

### ✅ 最终修复

只改一行：`ArrangeCards()` 方法开头加退出守卫。

```diff
 private static void ArrangeCards(BelongTo owner)
 {
+    if (CardCell.IsApplicationQuitting) return;
     if (!characterCards.TryGetValue(owner, out var cards) || cards.Count == 0) return;
```

**为什么只改这一行就够了**：`ArrangeCards` 是所有手牌布局的唯一入口，调用链 `OnDestroy → CleanupCardRuntimeState → RemoveCard → ArrangeCards` 和 `OnDisable → ReSetCardInHand → ArrangeCards` 都在这里汇聚。在此守卫可以阻断所有路径的 `SetSiblingIndex` 调用。

其他文件（PoolManager、CardCell）**不需要改动**。

---

## 参考

- Unity 2022.3 URP 2D
- 修复文件：`Assets/Script/Mono/OBJAnimationUtil.cs` — `ArrangeCards()` 方法
- 排查涉及文件：
  - `Assets/Script/OBJ/Card/CardCell.cs` — `OnDestroy` / `OnDisable`
  - `Assets/Script/Mono/OBJAnimationUtil.cs` — `CleanupCardRuntimeState` / `RemoveCard` / `ArrangeCards`
  - `Assets/Script/System/PoolManager/PoolManager.cs` — `PoolRuntime.Update` / `Recycle`
- 配套文档：`docs/core/obj-animation-util.md` / `docs/core/card-cell.md` / `docs/infra/pool-manager.md`
