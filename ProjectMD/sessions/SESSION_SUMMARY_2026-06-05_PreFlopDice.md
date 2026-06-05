# 会话总结 — 2026-06-05_PreFlopDice

## 目标

实现 PreFlop 骰子阶段（骰子①），对齐设计文档的 4 骰子点规划。

## 上下文

- `ProjectMD/project/design/DEMO_PLAN.md`（P0-6-1）
- `ProjectMD/project/design/GAME_FLOW.md`
- `ProjectMD/project/design/DICE_SYSTEM.md`
- `ProjectMD/plans/PLAN_2026-06-05_PreFlopDice.md`

## 结论

新增 `GameState.PreFlopDice` 作为独立非回合驱动状态，在 `DealHoleCards` 和 `PreFlopBetting` 之间插入可选掷骰阶段，复用已有 Dice 子阶段逻辑，与 Flop/Turn/River 行为一致。

## 代码改动

| 文件 | 改动 |
|------|------|
| `PublicType.cs` | `GameState` 枚举新增 `PreFlopDice` |
| `GameFlow.cs` | 状态链 `DealHoleCards → PreFlopDice → PreFlopBetting` + `IsExpectedTransition` + `OnPhaseStart` case + 新增 `PreFlopDice()` 方法 |
| `GameSceneInterfaceInGame.cs` | `BuildStreetLabel` + `BuildStateLabel` 添加映射 |
| `CardSystem.cs` | `CanRollJokerNow` 包含 `PreFlopDice` |
| `SaveSystemSever.cs` | `NormalizeSavedGameState` 将 `PreFlopDice` → `PreFlopBetting` |
| `ManualAcceptanceBatchRunner.cs` | `_sawDeal` 包含 `PreFlopDice` |

## 文档同步

| 文档 | 改动 |
|------|------|
| `ProjectMD/project/design/GAME_FLOW.md` | 实际实现流程图加入 PreFlopDice；更新注释为 4 骰子点已对齐 |
| `ProjectMD/code_reference/GAME_FLOW.md` | 状态机图更新为 PreFlopDice 分支 |
| `ProjectMD/code_reference/ENUM_REFERENCE.md` | GameState 表新增 `PreFlopDice` |
| `ProjectMD/project/design/DEMO_PLAN.md` | P0-6-1 标记 ✅；7.8 节 ② 更新为已实现；工时表更新 |
| `ProjectMD/plans/PLAN_2026-06-05_PreFlopDice.md` | Step 1-9 标记 ✅ |

## 待办

- ✅ 用户在 Unity Play 中验证全流程时顺带验证 PreFlopDice 阶段 — 已通过验证

## 后续建议

1. 规则 SO 资源生成（23 个 RuleModifierSO，核心差异化卖点）
2. Demo 内容裁剪（DEMO_BUILD 宏、角色解锁、章节限制）
3. 场景背景装饰
