# Turn Flow — 回合驱动子阶段

> 本文档从 `TurnFlow.cs` 的代码实现中提取，描述每一街（Street）内 Betting/Dice 子阶段的轮流执行逻辑。

**与 `game-flow.md` 的关系**：TurnFlow 是**微观回合驱动**，只负责下注街（PreFlopBetting/FlopBetting/TurnBetting/RiverBetting）内的玩家/NPC 轮流执行。宏观阶段流转（谁该发牌、什么时候摊牌）由 GameFlow 管理。TurnFlow 完成一街后通过 `TurnEnd` 事件交还控制权给 GameFlow。详见 `docs/core/game-flow.md`。

---

## 概述

`GameFlow` 管理宏观状态机（发牌→下注→发牌→…），而 **`TurnFlow` 管理每个下注阶段内的微观轮流**——决定谁先行动、处理超时、处理跳过回合等。

```
GameFlow 层面：
  PreFlopBetting → [TurnFlow] → DealFlop → FlopBetting → [TurnFlow] → ...

TurnFlow 层面：
  TurnStart(Dice?) → 玩家行动 → NPC行动 → TurnEnd → 完成该街
```

---

## TurnPhaseExternal 枚举

定义在 `PublicType.cs:157`：

| 值 | 含义 |
|---|---|
| `None` | 无活跃回合 |
| `Betting` | 下注阶段（Check/Call/Raise/Fold/AllIn） |
| `Dice` | 骰子阶段（掷骰改变局势） |

---

## 回合生命周期

```
GlobalEventCenter.TurnStart.Invoke(phase)
  │
  └─ TurnFlow.SetCurTurn(phase)              // line ~76
       │
       ├─ 设置 _turnPhaseExternal
       ├─ DataStream.SetCurrentTurnPhase()
       ├─ 停止旧超时协程
       │
       ├─ 解析当前行动者
       │    ├─ ResolveResumeTurnActor()      // 优先：存档恢复的角色
       │    └─ GetCurCharacter()             // 正常：下注/骰子规则决定
       │
       └─ StartTurn()                        // line ~118
            │
            ├─ DataStream.SetCurrentTurnActor()
            ├─ GlobalEventCenter.OnTurnStart.Invoke()
            ├─ curCharacterAtt.OnTurnStart()
            ├─ EmitSkillTiming(OnTurnStart)
            │
            ├─ [LockedGame] → 强制弃牌
            ├─ [IsSkipNextTurn] → 跳过本回合
            ├─ [TryAutoCompleteUnavailableDiceTurn] → 无可用骰子时自动完成
            │
            ├─ StartTurnTimeoutIfNeeded()    // 玩家超时倒计时
            │
            └─ TryDoAction()
                 ├─ Betting → PlaceBet 事件 → UI 显示 BettingPanel
                 └─ Dice    → DiceTurn 事件 → UI 显示 DicePanel
```

### 行动完成 → 下一个角色

```
玩家/NPC 完成操作
  │
  └─ GlobalEventCenter.TurnActionCompleted.Invoke(actor)
       │
       └─ TurnFlow.OnActionCompleted(actor)  // line ~225
            │
            ├─ StopTurnTimeout()
            ├─ EmitSkillTiming(OnTurnEnd)
            │
            ├─ 判断下一个行动者
            │    └─ GetCurCharacter(phase)
            │         ├─ 有下一个 → StartTurn()  // 轮到对方
            │         └─ 无下一个 → EndTurn()     // 该街完成
            │
            └─ EndTurn()                       // line ~154
                 ├─ 清理超时
                 ├─ DataStream 清除 turn actor/phase
                 ├─ GlobalEventCenter.OnTurnEnd.Invoke()
                 └─ GlobalEventCenter.TurnEnd.Invoke(phase)
                      └─ 通知 GameFlow 推进状态机
```

---

## 行动者仲裁（GetCurCharacter）

`GetCurCharacter(phase)` (line ~310) — 核心仲裁逻辑，决定当前轮到谁。

### Betting 阶段规则

```
1. 如果有人 Fold → 返回 null（结束下注阶段）
2. 如果都 All-In → 返回 null
3. 如果一方 All-In → 另一方未行动，返回未行动方；已行动则返回 null
4. 双方都 acted 且下注相等 → 返回 null（下注完成）
5. 未匹配最高下注 → 返回下注较少的一方
6. 一方未 acted：
   - 如果都未 acted → GetFirstBetActorForStreet()
   - 否则返回未 acted 方
7. 下注不等 → 返回较少方
```

### 骰子阶段规则

```
1. 有人 Fold → 返回 null（跳过骰子阶段）
2. 双方都已使用骰子 → 返回 null
3. 都未使用 → 庄家对方先掷
4. 一方已使用 → 返回未使用方
```

### 第一行动者仲裁（GetFirstBetActorForStreet）

针对 Heads-Up（1v1）德州：

| 阶段 | 庄家（Dealer） | 非庄家 |
|---|---|---|
| PreFlop | 小盲先行动 | — |
| PostFlop | — | 大盲先行动 |

```
PreFlop:  庄家（小盲）先行动
PostFlop: 非庄家（大盲）先行动
```

---

## 回合超时系统

### 启用条件

```csharp
GameOperation.EnableTurnTimeoutAutoAction == true
&& actor.IsPlayer                         == true
&& 非 AutoPlay 模式
```

### 流程

```
StartTurnTimeoutIfNeeded(actor, phase)     // line ~241
  │
  ├─ 创建协程 TurnTimeoutRoutine
  │    ├─ 逐帧倒计时（Time.unscaledDeltaTime）
  │    ├─ 检查有效性（IsTurnTimeoutStillValid）
  │    ├─ 检查锁定（TryFastForwardLockedTurn）
  │    ├─ 检查暂停（ShouldPauseTurnTimeout — 设置/结算界面打开时暂停）
  │    └─ 超时 → ExecuteTimeoutAction()
  │
  └─ ExecuteTimeoutAction(actor, phase)    // line ~280
       ├─ Betting 超时：
       │    ├─ 如果 TurnTimeoutControlPlayerByAI → AIBet
       │    ├─ 否则：有跟注额 → Fold，否则 Check
       │    └─ PlaceBet / TurnActionCompleted
       │
       └─ Dice 超时：
            ├─ 如果 TurnTimeoutControlPlayerByAI → AIUseDice
            └─ 否则：HasUsedDice = true → 跳过骰子
```

### 超时 UI 状态查询

```csharp
TurnFlow.TryGetTurnTimeoutUiState(
  out float remainingSeconds,
  out float totalSeconds,
  out bool paused
)
```

返回条件：
- 当前是玩家回合
- 正处于 Betting 或 Dice 阶段
- 玩家未完成操作（HasActed/HasUsedDice == false）
- 超时功能已启用

---

## 存档恢复（Resume）

### ResolveResumeTurnActor

当 `DataStream.IsResumingGame == true` 时，优先从存档读取 `SavedTurnActorRole` 恢复行动者：

```csharp
if (ds.CurGameSaveData.SavedTurnPhase == phase)
{
    var role = ds.CurGameSaveData.SavedTurnActorRole;
    // role = "Player" → PlayerAtt
    // role = "Npc"    → NpcAtt
    
    // 校验：未 acted、未 fold/allin、对方未 fold
    if (CanUseAsCurrentTurnActor(actor, phase))
        return actor;
}
```

---

## 特殊状态处理

| 状态 | 处理位置 | 行为 |
|---|---|---|
| `LockedGame` | `StartTurn()` line 140 | 强制 Fold（丢弃手牌） |
| `IsSkipNextTurn` | `StartTurn()` line 153 | HasActed = true，跳过本轮 |
| 无可用骰子 | `TryAutoCompleteUnavailableDiceTurn()` line 200 | 骰子包为空或全 null → HasUsedDice = true |
| Fold 后骰子阶段 | `GetCurCharacter(Dice)` line 370 | 跳过骰子阶段 |
| 双方都 Fold | `GetCurCharacter(Betting)` line 317 | 结束下注阶段 |

---

## 第一街标记（_firtBet）

```csharp
// PreFlopBetting 阶段第一次 SetCurTurn(Betting) 时触发
// 重置双方的 BettingRound 状态
// 后续不再触发
```

---

## 关键文件

| 文件 | 作用 |
|---|---|
| `TurnFlow.cs` | 回合驱动引擎：行动者仲裁、超时、跳过回合 |
| `GameFlow.cs` | 宏观状态机，调用 TurnStart/TurnEnd |
| `PublicType.cs` | `TurnPhaseExternal`、`ActionType` 枚举 |
| `GameOperation.cs` | ScriptableObject 配置（超时秒数、AI接管等） |
| `CharacterAttribute.cs` | `OnTurnStart()`、`HasActed`/`HasUsedDice`、技能触发 |

---

## 事件通信

| 事件 | 触发者 | 消费者 |
|---|---|---|
| `TurnStart` | GameFlow → 开始新街 | TurnFlow → SetCurTurn |
| `OnTurnStart` | TurnFlow → StartTurn | CharacterAttribute → OnTurnStart |
| `PlaceBet` | TurnFlow → TryDoAction | BettingSystem / UI |
| `DiceTurn` | TurnFlow → TryDoAction | DiceSystem / UI |
| `TurnActionCompleted` | 玩家/NPC 操作完成 | TurnFlow → OnActionCompleted |
| `OnTurnEnd` | TurnFlow → EndTurn | CharacterAttribute |
| `TurnEnd` | TurnFlow → EndTurn | GameFlow → 推进状态机 |
| `AIBet` | 超时 → ExecuteTimeoutAction | AISystem |
| `AIUseDice` | 超时 → ExecuteTimeoutAction | AISystem |
