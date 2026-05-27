# Game Flow & State Machine

> 本文档从 `GameFlow.cs` 的代码实现中提取，描述德州扑克核心回合的状态机与阶段流转。

**与 `turn-flow.md` 的关系**：GameFlow 是**宏观状态机**，管理整局扑克的阶段流转（发牌→下注→发牌→…）。每个下注街内的玩家轮流执行、超时、跳过回合等微观逻辑交由 TurnFlow 处理。两者是"导演 vs 场务"的关系。详见 `docs/core/turn-flow.md`。

---

## GameState 枚举

定义在 `PublicType.cs:76`：

```
NotStarted
  │
  ▼
StartRound         — 初始化规则、重置连携状态、应用奖杯/天命/Boss开场
  │
  ▼
DealHoleCards      — 发2张底牌
  │
  ▼
PreFlopBetting     — 翻牌前下注（turn-driven）
  │
  ▼
DealFlop           — 发3张公共牌
  │
  ▼
FlopBetting        — 翻牌下注（turn-driven, 可触发骰子子阶段）
  │
  ▼
DealTurn           — 发转牌
  │
  ▼
TurnBetting        — 转牌下注（turn-driven, 可触发骰子子阶段）
  │
  ▼
DealRiver          — 发河牌
  │
  ▼
RiverBetting       — 河牌下注（turn-driven, 可触发骰子子阶段）
  │
  ▼
Showdown           — 亮牌结算
  │
  ▼
EndRound           — 记录结果、推进世界进度
  │
  └──→ StartRound（继续下一局）
     或 → 返回世界场景
```

**中断状态**：`SomeOneAllIn` — 当有玩家 All-In 时进入，根据触发时的原始阶段跳过剩余下注，直接发完剩余公共牌后进 Showdown。

**保留状态**：`BornCard` — 枚举中定义但不在主流转中使用。

---

## 状态机核心实现（GameFlow.cs）

### 入口

```csharp
// 新游戏
GlobalEventCenter.GameStart.Invoke()
  → GameFlow.StartGame()                     // line 154
     → 重置所有内部状态（回合序号、BossPhase等）
     → ConnectCharacter()                    // 绑定玩家与NPC的事件连接
     → CurrentState = NotStarted
     → ChangeGameState.Invoke()              // 触发 ChangeNextStep

// 继续游戏（读档恢复）
GlobalEventCenter.GameResume.Invoke()
  → GameFlow.ResumeGame()                    // line 176
     → 类似 StartGame，但清空手牌/底池/下注状态
     → PrepareResumeAsNewRound()

// 存档恢复（局内中断后恢复）
GlobalEventCenter.RestoreGameFromSave.Invoke()
  → GameFlow.OnRestoreGameFromSave()         // line 232
     → 启动协程 ResumeAfterRestoreRoutine
```

### 状态推进

`GameFlow.ChangeNextStep()` (line 253) — 主状态机，每个 `CompleteCurrentPhase` 触发一次：

```csharp
switch (CurrentState)
{
    NotStarted     → StartRound
    StartRound     → DealHoleCards
    DealHoleCards  → PreFlopBetting
    PreFlopBetting → DealFlop
    DealFlop       → FlopBetting
    FlopBetting    → DealTurn
    DealTurn       → TurnBetting
    TurnBetting    → DealRiver
    DealRiver      → RiverBetting
    RiverBetting   → Showdown
    Showdown       → EndRound
    EndRound       → StartRound
    SomeOneAllIn   → 根据 _allInOriginState 决定发牌阶段
}
```

### 阶段执行

`GameFlow.OnPhaseStart()` (line ~326) — 每个阶段进入时调用，按当前 state 派发具体方法：

| State | 方法 | 行为 |
|---|---|---|
| `NotStarted` | `InitThisGame()` | 触发 `StartTableInit` 事件 |
| `StartRound` | `StartRound()` | 生成规则修改器、重置连携、应用开场状态、捕获快照 |
| `DealHoleCards` | `DealHoleCards()` | 触发 `TableCallCard` 事件 → 发牌系统发2张底牌 |
| `PreFlopBetting` | `PreFlopBetting()` | 调用 `StartTurnDrivenPhase()` 进入回合驱动 |
| `DealFlop` | `DealFlop()` | 触发 `TableCallCard` 发3张公共牌 |
| `FlopBetting` | `FlopBetting()` | `StartTurnDrivenPhase()` → 骰子→下注 |
| `DealTurn` | `DealTurn()` | 触发 `TableCallCard` 发1张转牌 |
| `TurnBetting` | `TurnBetting()` | `StartTurnDrivenPhase()` → 骰子→下注 |
| `DealRiver` | `DealRiver()` | 触发 `TableCallCard` 发1张河牌 |
| `RiverBetting` | `RiverBetting()` | `StartTurnDrivenPhase()` → 骰子→下注 |
| `Showdown` | `Showdown()` | 触发 `TableCallCard` + `TableFlipAllCard` |
| `EndRound` | `EndRound()` | 捕获快照、推进世界进度、决定继续或回世界 |
| `SomeOneAllIn` | `SomeOneAllIn()` | 跳过下注，推进到剩余发牌阶段 |

---

## 回合驱动（Turn-Driven）子阶段

### 流程

```
StartTurnDrivenPhase(state)               // GameFlow.cs:479
  │
  ├─ PrepareStreetLinkageState()          // 准备这一街的连携状态
  │
  ├─ 判断是否需要骰子子阶段
  │     NeedsDiceSubPhase(state)           // GameFlow.cs:100
  │     → true 仅对 FlopBetting / TurnBetting / RiverBetting
  │     → PreFlopBetting 没有骰子阶段
  │
  ├─ 骰子子阶段（如果需要）
  │     TurnStart(Dice)
  │     → 当前玩家使用骰子（DiceSystem）
  │     → 技能效果触发
  │     → TurnEnd(Dice)
  │     → 如果骰子阶段完成，进入下注阶段
  │
  └─ 下注阶段
        TurnStart(Betting)
        → 确定当前行动者（小盲先行动）
        → 展示 BettingPanel
        → 玩家操作：Check / Call / Raise / Fold / AllIn
        → NPC 操作：AISystem.AIBet()
        → TurnEnd(Betting)
```

### 回合完成

```csharp
// 外部通知阶段完成
GlobalEventCenter.OnPhaseCompleted.Invoke()
  → GameFlow.HandlePhaseCompleted()        // line 71
     → 如果是 turn-driven 状态，检查是否有玩家 Fold
     → 调用 CompleteCurrentPhase(source)

// 下注回合结束
GlobalEventCenter.TurnEnd.Invoke(Betting)
  → GameFlow.TurnEnd()                     // line ~65
     → 如果有玩家 Fold → ForceEndRoundByFold()
     → 否则 → CompleteCurrentPhase("TurnEnd.Betting")

// 骰子回合结束
GlobalEventCenter.TurnEnd.Invoke(Dice)
  → GameFlow.TurnEnd()
     → 如果还需要骰子子阶段 → 重新 TurnStart(Dice)
     → 否则 → TurnStart(Betting)
```

### 防重复锁

```csharp
_phaseStamp++;            // 每次 OnPhaseStart 递增
_phaseCompletedStamp;     // 每次 CompleteCurrentPhase 记录
// 如果 stamp 相等，说明同一阶段被重复完成，跳过
```

---

## All-In 处理

```
BettingSystem.AllIn()
  │
  ├─ GlobalEventCenter.AllIn.Invoke()
  │    → GameFlow.SomeOneAllIn()           // line 486
  │
  ├─ 记录 _allInOriginState = 触发时的 CurrentState
  │
  ├─ 设置 CurrentState = SomeOneAllIn
  │
  └─ 下一次 ChangeNextStep() 时：
       switch (_allInOriginState)
       {
           PreFlopBetting → DealFlop
           FlopBetting    → DealTurn
           TurnBetting    → DealRiver
           RiverBetting   → Showdown
       }
       // 跳过剩余下注阶段，直接发牌或摊牌
```

---

## 每轮开场状态（StartRound）

`GameFlow.StartRound()` 在每一局开始时依次执行：

```
1. RuleModifierManager.GenerateRules()          // 生成规则修改器
2. EnsureRoundParticipantsReady()               // 检查玩家/NPC是否就绪
3. BattleAnalyticsSystem 开始记录
4. ResetRoundLinkageState()                     // 重置连携状态
5. ApplyTrophyOpeningState()                    // 奖杯开场加成
6. ApplyDestinyOpeningState()                   // 天命桌开场
7. ApplyBossOpeningState()                      // Boss战开场
8. ApplyRoundLinkagePrimer()                    // 连携开场初始化
9. CaptureRoundStartSnapshot()                  // 记录开局筹码快照
10. UpdateBossPhaseForRound()                   // 更新Boss阶段
11. ApplyDestinyRoundEvent()                    // 应用天命回合事件
12. EmitRoundSkillTiming(OnRoundStart)          // 触发技能时序
```

---

## 回合结束（EndRound）

```
EndRound()                                      // line 546
  │
  ├─ StopEndRoundFailSafe()                    // 停止安全协程
  ├─ CaptureRoundEndSnapshot()                 // 记录结束快照
  ├─ GlobalEventCenter.GameFlowEndRound.Invoke()
  │
  ├─ 判断是否需要返回世界场景
  │    → DataStream.I.CanContinueThisGame == false
  │    → HandleBattleFinishedAndProgress()     // 推进世界进度
  │    → GlobalEventCenter.DS_BackToWorld.Invoke()
  │    → 检查是否触发 ChapterTerminal（通关结算）
  │    → 加载 World 场景
  │
  └─ 继续下一局
       → CurrentState = StartRound
       → 循环开始
```

---

## 状态转换验证

```csharp
IsExpectedTransition(from, to)                 // line ~267
```
验证表：

| from → to | 允许 |
|---|---|
| `NotStarted → StartRound` | ✅ |
| `StartRound → DealHoleCards` | ✅ |
| `DealHoleCards → PreFlopBetting` | ✅ |
| `PreFlopBetting → DealFlop` / `EndRound` | ✅ |
| `DealFlop → FlopBetting` | ✅ |
| `FlopBetting → DealTurn` / `EndRound` | ✅ |
| `DealTurn → TurnBetting` | ✅ |
| `TurnBetting → DealRiver` / `EndRound` | ✅ |
| `DealRiver → RiverBetting` | ✅ |
| `RiverBetting → Showdown` / `EndRound` | ✅ |
| `Showdown → EndRound` | ✅ |
| `EndRound → StartRound` | ✅ |
| `SomeOneAllIn → DealFlop/Turn/River/Showdown` | ✅ |

---

## 关键文件

| 文件 | 作用 |
|---|---|
| `GameFlow.cs` | 主状态机，状态推进、阶段执行、All-In 处理 |
| `TurnFlow.cs` | 回合驱动的子阶段管理（骰子→下注→完成） |
| `PublicType.cs` | `GameState` 枚举定义 |
| `GameOperation.cs` | ScriptableObject 配置（如开牌数量、骰子限制等） |
| `Core.cs` | 事件中心提供者 |

---

## 事件通信

GameFlow 使用 `CustomEvent` + `EventCenter` 事件驱动架构：

| 事件 | 触发者 | 消费者 |
|---|---|---|
| `GameStart` | 外部（UI/系统） | GameFlow → StartGame |
| `GameResume` | 外部 | GameFlow → ResumeGame |
| `RestoreGameFromSave` | 存档系统 | GameFlow → OnRestoreGameFromSave |
| `OnPhaseCompleted` | 子阶段完成 | GameFlow → ChangeNextStep |
| `AllIn` | BettingSystem | GameFlow → SomeOneAllIn |
| `TurnEnd` | TurnFlow | GameFlow → 推进下注/骰子阶段 |
| `TableCallCard` | GameFlow | 发牌系统 |
| `TableFlipAllCard` | GameFlow → Showdown | UI 翻牌动画 |
| `GameFlowEndRound` | GameFlow → EndRound | 结算系统 |
| `DS_BackToWorld` | GameFlow | SceneFlowController → 加载世界场景 |
