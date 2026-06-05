# PreFlop 骰子阶段实现计划

## 目标

在 `DealHoleCards` 和 `PreFlopBetting` 之间插入一个独立的 **PreFlopDice** 阶段，使发完手牌后多一个掷骰时机，与 Flop/Turn/River 骰子行为一致（玩家可选择掷或不掷），对齐设计文档的 4 骰子点规划。

## 设计对比

| 时序 | 设计规划 | 当前代码 | 改后 |
|------|---------|---------|------|
| 骰子① | 发完手牌后、PreFlopBetting 前 | ❌ 缺失 | ✅ 新增 `PreFlopDice` 阶段 |
| 骰子② | 翻牌后 | ✅ FlopBetting 含 Dice | ✅ 不变 |
| 骰子③ | 转牌后 | ✅ TurnBetting 含 Dice | ✅ 不变 |
| 骰子④ | 河牌后 | ✅ RiverBetting 含 Dice | ✅ 不变 |

## 实现方案

新增 `GameState.PreFlopDice` 作为**非回合驱动状态**，在其 `OnPhaseStart` handler 中直接触发 `TurnPhaseExternal.Dice`，复用现有的 TurnFlow Dice 子阶段逻辑（玩家可跳过/使用骰子，跟 Flop/Turn/River 骰子行为完全一致）。骰子完成后 `TurnEnd(Dice)` 因 `NeedsDiceSubPhase(PreFlopDice)=false` 走 `CompleteCurrentPhase`，推进到 `PreFlopBetting`。

**新增状态流转：**
```
DealHoleCards → PreFlopDice → PreFlopBetting
```

**PreFlopDice 不纳入 `IsTurnDrivenState` / `NeedsDiceSubPhase`**，不改变现有 Betting 阶段的骰子子阶段行为。

## 涉及文件

| 文件 | 改动量 | 改动内容 |
|------|--------|---------|
| `Assets/Script/System/Enum/PublicType.cs` | +1 行 | `GameState` 枚举新增 `PreFlopDice` |
| `Assets/Script/System/GameFlowController/GameFlow.cs` | ~15 行 | `ChangeNextStep`、`OnPhaseStart`、`IsExpectedTransition`、新增 `PreFlopDice()` 方法 |
| `Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceInGame.cs` | +2 行 | `BuildStreetLabel` 和 `BuildStateLabel` 添加 PreFlopDice 映射 |
| `Assets/Script/System/CardSystem/CardSystem.cs` | +1 行 | `CanRollJokerNow` 包含 `PreFlopDice` |
| `Assets/Script/System/SaveSystem/SaveSystemSever.cs` | +1 行 | `NormalizeSavedGameState` 将 `PreFlopDice` → `PreFlopBetting` |
| `Assets/Script/Editor/ManualAcceptanceBatchRunner.cs` | +1 行 | `_sawDeal` 包含 `PreFlopDice` |

**不改的文件：**
- `TurnFlow.cs` — 不改。`GetFirstBetActorForStreet` 在 `PreFlopBetting` 时判断，不受新增状态影响。Dice 子阶段逻辑复用已有流程。
- `CharacterAttribute.cs` — 不改。`IsInBettingState` 不含 PreFlopDice（正确）。
- `CharacterSkillLibrary.cs` — 不改。`OnTableCallCard` 仅对发牌状态触发，PreFlopDice 不发牌。

## 执行步骤

### Step 1: PublicType.cs — 新增 GameState 枚举值 ✅

在 `PreFlopBetting` 前插入 `PreFlopDice`：

```csharp
DealHoleCards,
PreFlopDice,      // ← 新增
PreFlopBetting,
```

### Step 2: GameFlow.cs — ChangeNextStep 状态链 ✅

`DealHoleCards → PreFlopDice → PreFlopBetting`：

```csharp
case GameState.DealHoleCards:  DataStream.I.CurrentState = GameState.PreFlopDice; break;
case GameState.PreFlopDice:    DataStream.I.CurrentState = GameState.PreFlopBetting; break;
```

### Step 3: GameFlow.cs — IsExpectedTransition 验证表 ✅

```csharp
GameState.DealHoleCards  => to == GameState.PreFlopDice,
GameState.PreFlopDice    => to == GameState.PreFlopBetting,
```

### Step 4: GameFlow.cs — OnPhaseStart + PreFlopDice() 方法 ✅

`OnPhaseStart` switch 新增 case：

```csharp
case GameState.PreFlopDice: PreFlopDice(); break;
```

新增方法：

```csharp
private void PreFlopDice()
{
    // PreFlop 骰子阶段：发完手牌后的可选掷骰时机（与 Flop/Turn/River 行为一致）
    GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Dice);
}
```

### Step 5: GameFlow.cs — SomeOneAllIn 的 _allInOriginState ✅

> `default` 分支已兜底（`DealFlop`），PreFlopDice 阶段不发赌注不会触发 AllIn，无需额外处理。

`PreFlopDice` 本身不发赌注，不会在此阶段触发 AllIn。但若 `_allInOriginState` 保存了 `PreFlopDice`（理论上不会发生），加一个安全兜底分支，走 `DealFlop`（等价于 PreFlopBetting 后的行为）。

### Step 6: GameSceneInterfaceInGame.cs — UI 标签映射 ✅

`BuildStreetLabel`：`PreFlopDice` 归为 "PreFlop" 街：

```csharp
GameState.StartRound or GameState.DealHoleCards or GameState.PreFlopDice or GameState.PreFlopBetting => "PreFlop",
```

`BuildStateLabel`：

```csharp
GameState.PreFlopDice => "PreFlopDice",
```

### Step 7: CardSystem.cs — 鬼牌触发时机 ✅

PreFlopDice 阶段手牌已发，允许鬼牌触发：

```csharp
or GameState.PreFlopDice
```

### Step 8: SaveSystemSever.cs — 存档规范化 ✅

`NormalizeSavedGameState` 将 `PreFlopDice` 归约为 `PreFlopBetting`（避免恢复存档时重复掷骰）：

```csharp
GameState.PreFlopDice   => GameState.PreFlopBetting,
```

### Step 9: ManualAcceptanceBatchRunner.cs (Editor only) ✅

`_sawDeal` 标志包含 `PreFlopDice`：

```csharp
state is GameState.DealHoleCards or GameState.PreFlopDice or ...
```

### Step 10: 验证方案 ✅ — 已通过用户 Play 验证

| 检查项 | 方法 |
|--------|------|
| 状态流转 | Unity Play 中 Title→Start→Game，观察 `DealHoleCards→PreFlopDice→PreFlopBetting` 日志 |
| 骰子正常执行 | PreFlopDice 阶段两个角色依次掷骰（或选择跳过），DicePanel 正常交互 |
| 骰子阶段完成后自动进 PreFlopBetting | 掷骰/跳过结束后下注面板弹出，庄家规则正确（小盲先行动） |
| 鬼牌触发 | PreFlopDice 阶段鬼牌是否正常触发（如有配置） |
| UI 显示 | InGame UI 正确显示 "PreFlop" 街标签 |
| 存档恢复 | 保存后读档，跳过 PreFlopDice 直接回到 PreFlopBetting |

## 风险说明

| 风险 | 概率 | 影响 | 缓解 |
|------|------|------|------|
| PreFlopDice 阶段锁定/卡死 | 低 | 高 — 卡在骰子阶段无法下注 | TurnFlow 已有 `TryAutoCompleteUnavailableDiceTurn` 兜底，无骰子时自动跳过 |
| AllIn 触发时序 | 极低 | 中 — 如果骰子阶段误触发 AllIn | PreFlopDice 仅 Dice 无 Betting，不会触发下注事件 |
| 存档恢复时序错误 | 低 | 中 — 重复掷骰或跳过掷骰 | Step 8 将 PreFlopDice 归约为 PreFlopBetting，跳过多余骰子阶段 |
| 已有技能绑定 DealHoleCards 不受影响 | 低 | 低 | PreFlopDice 在 DealHoleCards 完成后才触发，不改变手牌事件 |

## 工时估计

~2 小时（纯代码改动，无资源变更）

---

> **计划状态**：✅ 已完成并验证（2026-06-05）
> 
> 所有代码改动已实施，用户 Play 验证通过。Trello 卡片 [FEAT_PreFlop骰子阶段](https://trello.com/c/FyMBIfki) 已移至 ReView 待用户最终确认。
