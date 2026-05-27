# CardCell — 卡牌游戏对象

> 文件：`Assets/Script/OBJ/Card/CardCell.cs`

---

## 概述

卡牌的运行时游戏对象，继承 `OBJ → MonoBase`。实现 `IPoolable`（池化复用）、`IPointerClick/Enter/Exit/...Handler`（UI 交互）。每张牌对应一个 CardCell 实例，挂载了 Face（牌面显示）子组件。

---

## 继承链

```
MonoBase : MonoBehaviour
  └─ OBJ : MonoBase
       └─ CardCell : OBJ, IPoolable, IPointerClickHandler, IPointerEnterHandler,
                     IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
```

---

## 核心字段

| 字段 | 类型 | 说明 |
|---|---|---|
| `box` | `CardBox` | 卡槽引用（卡牌放在哪个槽位） |
| `CardFont` | `Face` | 牌面子组件（显示花色、点数、正反面） |
| `owner` | `BelongTo` | 归属：Player / Npc / Public / No |
| `Attribute` | `CardAttribute` | 卡牌数据（点数、花色、扑克数据） |
| `Skill` | `Skill` | 魔法牌/王牌对应的技能 |
| `CardType` | `CardType` | Poker / Magic / Joker / None |
| `IsApplicationQuitting` | `static bool` | 退出标志（Editor停止 / 构建退出时 true） |

---

## 生命周期

### Pool 生命周期

```
PoolManager.Spawn()
  → OnSpawnedFromPool() → _suppressDealAck = false
  → 游戏逻辑使用卡牌...

PoolManager.Recycle() / ResetForPool()
  → ResetForPool():
      → CleanupCardRuntimeState()      // 取消动画、从手牌布局移除
      → UnbindListeners()              // 解绑事件
      → Event = new EventCenter()      // 重置事件中心
      → Attribute = new CardAttribute() // 重置数据
      → 重置 transform
```

### Unity 生命周期（销毁时）

```
OnDisable()
  → _isDealAnimating = false
  → 如果正在拖拽: 重置拖拽状态 + ReSetCardInHand()

OnDestroy()
  → CleanupCardRuntimeState()   // 取消动画、从手牌布局移除
  → UnbindListeners()           // 解绑事件
```

---

## 关键方法

### 卡牌初始化

| 方法 | 用途 |
|---|---|
| `CardInit(PokerData)` | 扑克牌初始化：设置花色、点数、是否王牌 |
| `CardInit(SkillData, bool, BelongTo)` | 魔法牌初始化 |
| `CardFontInit()` | 牌面显示初始化 |

### 翻牌

| 方法 | 触发时机 |
|---|---|
| `FlipCardUpOne()` | 发牌翻牌、公共牌翻牌 — 检查`ConsumeLoseVision`（失明效果） |
| `FlipCardDownOne()` | 盖牌 |
| `FlipCardOne()` | 通过 Event 触发（FlopCardOne 事件） |

### 出牌

```csharp
PushCard()
  → PrepareSkill()                     // 魔法/王牌的技能准备
  → SkillFlow.EmitCardPlayStart(...)   // 触发技能流开始
  → Event.OnXxxCardPlayed.Invoke()     // 事件分发
  → PushEnd()
```

### 拖拽交互

实现了 `IBeginDragHandler / IDragHandler / IEndDragHandler`，支持玩家拖拽手牌。拖拽过程中会通过 `OBJAnimationUtil.UpAndResetPos()` 抬起并放大选中牌。

### UnbindListeners

解绑 `Event` 和 `GlobalEventCenter` 上的所有监听器，在 `ResetForPool()` 和 `OnDestroy()` 中调用。防止池化复用后事件重复绑定。

---

## 退出标志系统

`CardCell` 维护了一个全局退出标志 `IsApplicationQuitting`，在两个地方设置：

```csharp
// 构建版本退出
Application.quitting → HandleApplicationQuitting() → IsApplicationQuitting = true

// Editor 停止 Play Mode
EditorApplication.playModeStateChanged(ExitingPlayMode) → HandlePlayModeStateChanged → IsApplicationQuitting = true
```

这个标志在 `EditorApplication.isPlaying` 仍为 true 时就已经设置（ExitingPlayMode 回调先于场景销毁），所以是判断"是否正在退出"的正确依据。

被以下方法消费：
- `OnDisable()`（当前已加守卫 `if (IsApplicationQuitting) return;`）
- `OnDestroy()`（当前已加守卫 `if (IsApplicationQuitting) return;`）
- `TryInvokeDealCheck()`（退出时不触发发牌确认）
- `SendCardUI()` 内部回调

---

## Bug 相关

### DestroyImmediate assertion

**症状**：停止 Editor 时报 `DestroyImmediate should not be called on the same game object when destroying a MonoBehaviour`

**嫌疑路径**：
1. `OnDisable()` → `ReSetCardInHand()` → `ArrangeCards()` → `rt.SetSiblingIndex(i)` → Canvas 重建 → Unity 内部 DestroyImmediate
2. `OnDestroy()` → `CleanupCardRuntimeState()` → `RemoveCard()` → `ArrangeCards()`（同上路径）

**当前 OnDestroy 已加 `IsApplicationQuitting` 守卫**，待验证是否修复。

---

## 关联系统

| 系统 | 文件 | 关系 |
|---|---|---|
| 对象池 | `PoolManager.cs` | CardCell 通过 PoolManager.Spawn/Recycle 管理 |
| 卡牌动画 | `OBJAnimationUtil.cs` | 发牌、翻牌、手牌扇形排列 |
| 卡牌数据 | `CardAttribute.cs` | 卡牌的点数、花色、扑克数据 |
| 牌面显示 | `Face.cs` | CardCell 的子组件，管理正面/背面显示 |
| 卡槽 | `CardBox` | 卡牌在桌面的位置槽位 |
| 技能系统 | `Skill.cs` | 魔法牌/王牌的技能触发 |
