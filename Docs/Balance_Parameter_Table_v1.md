# Dice Poker Saga 平衡参数表 v1（代码对齐）

更新时间：2026-02-18

## 1. 桌子生成参数（大厅）

来源：`Assets/Script/OBJ/UI/GameOperationPanel/TableSceneInterface.cs`

| 参数 | 当前值 | 说明 |
|---|---:|---|
| `MinTableCount` | 3 | 每次刷新最少桌数 |
| `MaxTableCount` | 5 | 每次刷新最多桌数 |
| `MaxSameStakeCount` | 2 | 同资产门槛最多出现次数 |
| `MaxPowerFiveCount` | 1 | 同轮最多 1 张 P5 高强度桌 |
| `StakeLadder` | `100/300/600/1000/1500/2500/4000/5000/8000` | 资产档位池 |

## 2. BossPoint 与章节推进

来源：`Assets/Script/System/DataStream/DataStream.cs`

### 2.1 普通桌结算

- `baseGain = max(6, round(CurrentStake / 150 + CurrentPower * 4 + CurrentRewardMult * 2))`
- 玩家胜利：`BossPoint += baseGain`
- 玩家失败（非平局）：`BossPoint -= max(5, round(baseGain * 0.6))`
- 平局：`BossPoint` 不变
- 低保惩罚生效时（`LowSecurityPenaltyMatches > 0`），若 `delta > 0` 则再乘 `0.5`

### 2.2 Boss桌结算

- 胜利：`BossPoint` 直接清空（减到 0），`Chapter +1`，并把 `BossPointThreshold += 20`
- 失败（非平局）：`BossPoint -= max(10, baseGain / 2)`
- 平局：`BossPoint` 不变

### 2.3 Boss解锁条件

- `IsBossUnlocked = BossPoint >= BossPointThreshold && BossUnlockPauseMatches <= 0`
- 当前阈值初始化：`100`

## 3. 破产保护参数

来源：`Assets/Script/System/DataStream/DataStream.cs`

- 判定：`PlayerChips < minPlayableStake(当前默认最低档=100)`
- 每章第一次破产：触发低保  
  - 筹码补到 `minPlayableStake`
  - `LowSecurityPenaltyMatches = max(当前, 2)`
  - `BossUnlockPauseMatches = max(当前, 2)`
- 同章再次破产：重开本章保护  
  - `BossPoint = 0`
  - `BossPointThreshold = max(100, 100 + (Chapter - 1) * 20)`
  - 筹码重置到 `max(minPlayableStake, 300)`

## 4. 场外货币（RP/BossToken）结算

来源：`Assets/Script/System/DataStream/DataStream.cs`、`Assets/Script/ScriptableObject/GameOperation.cs`

### 4.1 RP公式

- `baseAdd = round(CurrentStake * MetaRpStakeFactor + CurrentPower * MetaRpPowerFactor)`
- `reward = max(1, baseBase + baseAdd)`  
  - 胜：`baseBase = MetaRpWinBase (默认12)`  
  - 平：`baseBase = MetaRpDrawBase (默认7)`  
  - 负：`baseBase = MetaRpLoseBase (默认4)`  
- 失败时再乘 `0.5`
- 低保惩罚期内再乘 `0.5`

### 4.2 BossToken公式

- 仅 Boss 桌发放
- 胜/平/负分别读取：`MetaBossWinToken / MetaBossDrawToken / MetaBossLoseToken`

## 5. AI分级默认参数（用于压测与调优基线）

来源：`Assets/Script/ScriptableObject/GameOperation.cs`

| AI等级 | Aggression | BluffRate | DiceUseBase | AllInThreshold | RaisePotFactorMin~Max | MagicUseBaseChance | JokerUseBaseChance |
|---|---:|---:|---:|---:|---|---:|---:|
| Junior | 0.35 | 0.10 | 0.36 | 0.90 | 0.45 ~ 0.80 | 0.20 | 0.14 |
| Intermediate | 0.50 | 0.18 | 0.48 | 0.82 | 0.50 ~ 1.00 | 0.28 | 0.22 |
| Senior | 0.66 | 0.24 | 0.56 | 0.74 | 0.58 ~ 1.25 | 0.36 | 0.31 |
| Boss | 0.78 | 0.30 | 0.64 | 0.68 | 0.65 ~ 1.45 | 0.44 | 0.40 |

## 6. 调参建议顺序（先易后难）

1. 先调 `MetaRpStakeFactor / MetaRpPowerFactor`，让不同 Stake/Power 的奖励梯度可感知。
2. 再调普通桌 `baseGain` 公式里的 `CurrentPower * 4`（它对BossPoint节奏最敏感）。
3. 最后调 AI 的 `AllInThreshold` 与 `RaisePotFactor`，防止高压AI导致前期波动过大。
