# OBJAnimationUtil — 卡牌动画与手牌布局

> 文件：`Assets/Script/Mono/OBJAnimationUtil.cs`

---

## 概述

静态工具类，管理卡牌的视觉动画（发牌、翻牌、拖拽抬起）和**手牌扇形布局**（ArrangeCards）。维护了 `characterCards` 静态字典来追踪每方（Player/Npc）的当前手牌列表。

---

## 核心数据结构

### characterCards

```csharp
private static readonly Dictionary<BelongTo, List<CardCell>> characterCards = new();
```

以 `BelongTo`（Player / Npc / Public）为 key，记录各方当前的活跃手牌列表。这是 `ArrangeCards` 布局计算的数据源。

操作这个字典的方法：

| 方法 | 操作 |
|---|---|
| `AddCard(CardCell)` | 加入列表 → `ArrangeCards(owner)` |
| `RemoveCard(CardCell)` | 从所有方移除 → `ArrangeCards(owner)` |
| `ClearHand()` | 清空字典 |
| `CleanupCardRuntimeState(CardCell)` | 取消动画 + `RemoveCard(card)` |
| `CleanupInvalidCards(BelongTo)` | 移除列表中 null/无效的 CardCell |

### s_FlippingCards

```csharp
private static readonly HashSet<CardCell> s_FlippingCards = new();
```

追踪正在翻牌动画中的卡牌，防止重复触发翻牌。

### s_CustomAnimTokens

```csharp
private static readonly Dictionary<Object, int> s_CustomAnimTokens = new();
```

自定义协程动画的令牌系统，通过 `BeginCustomAnimation` / `CancelCustomAnimation` / `CompleteCustomAnimation` / `IsCustomAnimationActive` 管理协程生命周期。

---

## 关键方法

### 手牌布局（ArrangeCards）

```csharp
private static void ArrangeCards(BelongTo owner)
```

扇形排列玩家手牌。逻辑：

1. 从 `characterCards` 按 owner 取出卡牌列表
2. 调用 `CleanupInvalidCards(owner)` 过滤无效卡牌
3. 计算扇形角度（根据卡牌数量，最大角度由 `_gameOperation.maxAngle` 控制）
4. 遍历每张卡牌：
   - 计算目标位置（`card.box.posOrigin` + 扇形偏移）
   - 计算目标旋转角度
   - 如果距离当前位置接近（`PosEpsilon` 阈值），直接设置
   - 否则播放位移动画（自定义协程或直接设置）
   - **调用 `rt.SetSiblingIndex(i)`** — 设置 UI 层级顺序
5. 公共牌（`BelongTo.Public`）跳过扇形排列

**⚠️ 风险：`SetSiblingIndex` 会触发 Canvas 脏标记重建**。如果在 Editor 停止期间执行此方法，Canvas 也在被销毁，可能导致 Unity 内部 `DestroyImmediate` assertion。

### RemoveCard

```csharp
public static void RemoveCard(CardCell card)
```

1. 从 `characterCards[card.owner]` 列表中移除
2. 如果移除成功，调用 `ArrangeCards(card.owner)` 重新布局
3. 额外遍历所有 owner 的列表（处理 owner 变更的情况）

### AddCard

```csharp
public static void AddCard(CardCell card, BelongTo owner)
```

1. 从所有列表中先移除该卡（防重复）
2. 将 card.owner 设为指定 owner
3. 加入对应列表
4. 调用 `ArrangeCards(owner)`

### CleanupCardRuntimeState

```csharp
public static void CleanupCardRuntimeState(CardCell card)
```

1. `CancelCustomAnimation(card.transform)` — 取消卡牌的协程动画
2. `CancelCustomAnimation(card.box.transform)` — 取消卡槽的协程动画
3. `s_FlippingCards.Remove(card)` — 从翻牌追踪中移除
4. `RemoveCard(card)` — 从手牌布局中移除并重排

在 `CardCell.ResetForPool()` 和 `CardCell.OnDestroy()` 中调用。

### ReSetCardInHand

```csharp
public static void ReSetCardInHand(CardCell card)
```

1. 校验 `IsValidLayoutCard(card)`
2. 无效则 `RemoveCard(card)` 并从字典清除
3. 有效则 `ArrangeCards(card.owner)` 刷新布局

在 `CardCell.OnDisable()`、`OnEndDrag()`、`OnPointerExit()` 中调用。

### 发牌动画（SendCardUIRuntime）

从发牌起始位置 `DealStartPos` 移动到目标槽位 `posOrigin`。到达后回调：
- Player/Public 卡牌：翻牌 + 触发发牌确认
- NPC 卡牌：直接触发发牌确认

### 翻牌动画（FlipAni）

通过协程控制卡牌 3D 旋转翻转，翻转完成后触发回调。

---

## 自定义动画系统

弃用了 DOTween，使用 Unity 协程实现自定义补间：

```csharp
BeginCustomAnimation(key) → 返回 token
IsCustomAnimationActive(key, token) → 协程中检查是否被取消
CompleteCustomAnimation(key, token) → 完成时清理
CancelCustomAnimation(key) → 强制取消（从字典移除 token）
```

支持的方法：

| 方法 | 用途 |
|---|---|
| `PlayUiRectMoveScale` | UI RectTransform 位移动画 |
| `PlayGraphicColor` | Graphic 颜色渐变 |
| `PlayIntTween` | 数值插值（带回调） |
| `PlayUiScaleTo` | UI 缩放动画 |
| `PlayUiClickBounce` | 点击弹跳效果 |
| `PlayPunchScale` | 冲击缩放效果 |

---

## Bug 相关

### 与 Editor 停止的交互

`ArrangeCards` 中调用 `rt.SetSiblingIndex(i)` 会触发 Canvas 重建。在 Editor 停止 Play Mode 时：

```
Unity 销毁场景对象
  → CardCell.OnDisable()
    → ReSetCardInHand()
      → ArrangeCards()
        → SetSiblingIndex() → Canvas 脏标记
          → Canvas 重建
            → Unity 内部可能调用 DestroyImmediate
              → 但 GameObject 正在被销毁 → assertion!
```

所有入口方法（`ReSetCardInHand`、`RemoveCard`、`CleanupCardRuntimeState`、`ClearHand`）如果能在退出时提前 return，可以阻断这个调用链。

---

## 关联系统

| 系统 | 文件 | 关系 |
|---|---|---|
| 卡牌对象 | `CardCell.cs` | 所有方法的操作对象 |
| 卡槽 | `CardBox` | 布局位置的数据来源 |
| 游戏配置 | `GameOperation` | 扇形角度、动画时长等参数 |
