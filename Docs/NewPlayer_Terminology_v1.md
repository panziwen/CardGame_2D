# 新手引导与术语统一 v1（代码对齐）

更新时间：2026-02-18

## 1. 标准术语（对外统一）

- `Check`：过牌，不加注，且不弃牌（仅 `toCall=0` 时可用）
- `Call`：跟注，补齐到当前最高下注
- `Raise`：加注，先补齐 `toCall`，再额外加注 `raiseAmount`
- `Fold`：弃牌，放弃本手牌后续争夺
- `All-In`：全下，把当前剩余筹码全部投入

说明：项目内统一使用 `All-In`（带连字符），避免 `AllIn / allin / ALLIN` 混写。

## 2. 关键规则（新手最容易错的点）

1. `Check` 不等于 `Call`  
`Check` 只在不需要补注时可用；需要补注时必须 `Call / Raise / Fold / All-In`。

2. `Raise` 最小加注限制  
若筹码无法满足完整最小加注，系统会自动转成 `All-In`。

3. `OnlyCall` 限制状态  
在该状态下不能主动 `Raise` 或主动 `All-In`，只能 `Call`（或在无补注时 `Check`）。

4. `Fold` 优先结束当街  
一方弃牌后，本街直接结束，不再继续当前下注交互。

## 3. 拒绝原因码（供日志/UI共用）

来源：`Assets/Script/System/BettingSystem/BettingSystem.cs`

- `invalid_actor`
- `outside_betting_phase`
- `not_current_actor`
- `already_acted`
- `inactive_actor_state`
- `enemy_already_folded`
- `check_requires_call`
- `only_call_restricted`
- `no_raise_capacity`
- `no_allin_chips`

## 4. 当前已落地位置

- 术语与拒绝原因统一工具：`Assets/Script/System/BettingSystem/BettingSystem.cs`
- 下注日志统一接入：`Assets/Script/System/BettingSystem/BettingSystem.cs`
