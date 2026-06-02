# Game Flow & State Machine

## Game States

Defined in `GameState` enum (`PublicType.cs`):

```
NotStarted → StartRound → DealHoleCards → PreFlopBetting → DealFlop
  → FlopBetting → DealTurn → TurnBetting → DealRiver → RiverBetting
  → Showdown → EndRound
```

Interrupt states: `SomeOneAllIn`

---

## 核心状态机 (GameFlow.cs)

`ChangeNextStep()` 是一个纯 switch 推进，每次 `OnPhaseCompleted` 触发时调用：

```csharp
private void ChangeNextStep()
{
    switch (DataStream.I.CurrentState)
    {
        case GameState.NotStarted:     DataStream.I.CurrentState = GameState.StartRound;      break;
        case GameState.StartRound:     DataStream.I.CurrentState = GameState.DealHoleCards;    break;
        case GameState.DealHoleCards:  DataStream.I.CurrentState = GameState.PreFlopBetting;   break;
        case GameState.PreFlopBetting: DataStream.I.CurrentState = GameState.DealFlop;         break;
        case GameState.DealFlop:       DataStream.I.CurrentState = GameState.FlopBetting;      break;
        case GameState.FlopBetting:    DataStream.I.CurrentState = GameState.DealTurn;         break;
        case GameState.DealTurn:       DataStream.I.CurrentState = GameState.TurnBetting;      break;
        case GameState.TurnBetting:    DataStream.I.CurrentState = GameState.DealRiver;        break;
        case GameState.DealRiver:      DataStream.I.CurrentState = GameState.RiverBetting;     break;
        case GameState.RiverBetting:   DataStream.I.CurrentState = GameState.Showdown;         break;
        case GameState.Showdown:       DataStream.I.CurrentState = GameState.EndRound;         break;
        case GameState.EndRound:       DataStream.I.CurrentState = GameState.StartRound;       break;
        case GameState.SomeOneAllIn:   /* 根据 _allInOriginState 跳过已完成的阶段 */           break;
    }
    ValidateTransition(previous, DataStream.I.CurrentState);
    OnPhaseStart();
}
```

### 过渡验证

`ValidateTransition()` 确保不会出现非法跳转，例如 `PreFlopBetting → DealTurn` 会被警告：

```csharp
case GameState.PreFlopBetting => to == GameState.DealFlop || to == GameState.EndRound,
case GameState.RiverBetting  => to == GameState.Showdown || to == GameState.EndRound,
```

注意：任何下注阶段（PreFlop/Flop/Turn/River Betting）在有一方弃牌时可以直接跳到 `EndRound`。

### 阶段分派

`OnPhaseStart()` 根据当前状态执行对应的方法：

```csharp
private void OnPhaseStart()
{
    _phaseStamp++;
    // 非回合驱动状态 → 清除 turn actor/phase
    if (!IsTurnDrivenState(DataStream.I.CurrentState))
    {
        DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
        DataStream.I.SetCurrentTurnActor(null);
    }

    switch (DataStream.I.CurrentState)
    {
        case GameState.StartRound:     StartRound();     break;
        case GameState.DealHoleCards:  DealHoleCards();  break;
        case GameState.PreFlopBetting: PreFlopBetting(); break;
        // ... 每个状态一个分支
    }
}
```

---

## 回合驱动 vs 状态驱动

**回合驱动（等待玩家/NPC 输入）：**
- `PreFlopBetting`, `FlopBetting`, `TurnBetting`, `RiverBetting`

**状态驱动（自动推进）：**
- `StartRound`, `DealHoleCards`, `DealFlop`, `DealTurn`, `DealRiver`, `Showdown`, `EndRound`

区分通过 `IsTurnDrivenState()` 判断，用于在 `HandlePhaseCompleted()` 中防重入。

---

## Round Lifecycle

```
GameFlow.StartGame()
  │
  ├── 1. CardAndDiceInit() — 洗牌、创建骰子池
  ├── 2. ChoseDealer() — 随机或交替庄家
  ├── 3. SetBlinds() — 小盲 + 大盲
  ├── 4. StartRound → DealHoleCards (发2张底牌)
  ├── 5. PreFlopBetting (小盲先行动)
  ├── 6. DealFlop (Burn 1 → 发3张公共牌)
  ├── 7. FlopBetting (庄家先行动)
  ├── 8. DealTurn (Burn 1 → 发1张)
  ├── 9. TurnBetting
  ├── 10. DealRiver (Burn 1 → 发1张)
  ├── 11. RiverBetting
  ├── 12. Showdown → GameRule.EvaluateHand() → 结算
  └── 13. EndRound → WorldProgress 更新
```

---

## All-In 处理

当 `BettingSystem.AllIn()` 触发：
1. `GlobalEventCenter.AllIn.Invoke()` 被调用
2. `GameFlow` 记录 `_allInOriginState`（当时的下注阶段）
3. 状态机跳转到 `SomeOneAllIn` 状态
4. 切换到**回合驱动**模式：不再有正常 bet，但骰子阶段依旧进行
5. `ChangeNextStep()` 根据 `_allInOriginState` 跳到对应发牌阶段：

```csharp
case GameState.SomeOneAllIn:
    switch (_allInOriginState)
    {
        case GameState.PreFlopBetting: CurrentState = GameState.DealFlop;  break;
        case GameState.FlopBetting:    CurrentState = GameState.DealTurn;  break;
        case GameState.TurnBetting:    CurrentState = GameState.DealRiver; break;
        case GameState.RiverBetting:   CurrentState = GameState.Showdown;  break;
        default:                       CurrentState = GameState.DealFlop;  break;
    }
    break;
```

---

## 弃牌快速结束

当一方弃牌时：`HasAnyFolded()` → `ForceEndRoundByFold()` → 跳过剩余阶段 → `EndRound`

```csharp
private void TurnEnd(TurnPhaseExternal turnPhaseExternal)
{
    if (HasAnyFolded())
    {
        ForceEndRoundByFold();  // 立即结束对局
        return;
    }
    // ... 正常推进
}
```

---

## Turn Flow（单次下注轮）

```
TurnFlow.Init()
  │
  ├─ TurnStart(Betting)
  │     ├─ 确定当前行动者（小盲优先 / 庄家优先）
  │     ├─ 设置 DataStream.CurrentTurnActor
  │     ├─ 启动超时计时器（玩家回合）
  │     ├─ GlobalEventCenter.PlaceBet(actor)
  │     └─ UI 显示 BettingPanel
  │
  ├─ 玩家操作 → BettingSystem.Check/Call/Raise/Fold/AllIn
  │     └─ 验证 → 执行 → TurnActionCompleted
  │
  ├─ NPC 操作 → AISystem.AIBet(character)
  │     └─ 评分 → 执行 → TurnActionCompleted
  │
  ├─ TurnEnd(Betting)
  │     ├─ 检查弃牌 → ForceEndRoundByFold
  │     ├─ 双方都完成 → 检查是否有骰子阶段
  │     └─ CompleteCurrentPhase → 推进 GameState
  │
  └─ TurnStart(Dice)
        ├─ DiceSystem.CharacterUseDice()
        ├─ DiceSkillEffect → 触发技能
        └─ TurnEnd(Dice) → 回到下注或完成阶段
```

---

## Turn Timeout

| Setting | Config Key | Default |
| --- | --- | --- |
| 超时时长 | `TurnTimeoutSeconds` | 15s |
| 超时自动操作 | `EnableTurnTimeoutAutoAction` | true |
| 设置暂停超时 | `PauseTurnTimeoutWhileSettingsOpen` | true |
| 超时由 AI 代打 | `TurnTimeoutControlPlayerByAI` | true |

超时后，玩家的操作委托给 `AISystem.AIBet()` 自动执行。
