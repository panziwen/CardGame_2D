# AI System

## 概述

`AISystem.cs` 处理 NPC 的下注和骰子决策。基于评分管道的多层决策系统。

---

## 决策流程

```
AIBet(character)
  │
  ├─ 1. EnsureLongTermMemoryBootstrapped()
  ├─ 2. TryBuildBettingContext() → BettingDecisionContext
  ├─ 3. BuildAdaptiveProfile()
  │     ├─ GetProfile(AILevel)                              ← 基础配置
  │     ├─ ApplyWorldBehaviorModifiers()                     ← 世界行为修正
  │     ├─ ApplyPhaseAndOpponentModifiers()                  ← 阶段/对手修正
  │     └─ ApplyBossStageScript()                            ← Boss 阶段脚本
  ├─ 4. ScoreActions(context, profile)                       ← 5 维度评分
  │     ├─ BaseScoreEquity()                                 ← 手牌 equity
  │     ├─ ExploitLineScore()                                ← 对手画像剥削
  │     ├─ PhaseReadScore()                                  ← 阶段偏差
  │     ├─ BossStageScore()                                  ← Boss 行为
  │     └─ IntroduceRandomness()                             ← 随机抖动
  ├─ 5. SelectBestAction()
  └─ 6. Execute → SetAction() → GlobalEventCenter
```

---

## BettingDecisionContext

AI 决策的输入数据容器：

```csharp
private bool TryBuildBettingContext(Character self, out BettingDecisionContext context)
{
    context = new BettingDecisionContext();

    // 手牌评估
    var handEval = EvaluateHandEvaluation(self);
    context.HandStrength      = handEval.Strength;       // 0~1
    context.DrawPotential     = handEval.DrawPotential;   // 听牌潜力
    context.ShowdownEquity    = handEval.ShowdownEquity;  // 摊牌 equity
    context.EquityUncertainty = handEval.EquityUncertainty;
    context.DecisionConfidence= handEval.Confidence;

    // 桌况
    context.ToCall   = Mathf.Max(0, enemy.CurrentBet - self.CurrentBet);
    context.MinRaise = DataStream.I.CurGameSaveData.MinRaise;
    context.Pot      = DataStream.I.CurGameSaveData.MainPot;

    // 对手
    context.OpponentAggression = OpponentAggression(self);
    context.OpponentFoldRate   = OpponentFoldRate(self);
    // ...
}
```

---

## AI Profile 分层

定义在 `GameOperation.cs`，每层独立配置：

| 参数 | Junior | Intermediate | Senior | Boss |
| --- | --- | --- | --- | --- |
| Aggression | 0.35 | 0.45 | 0.52 | 0.62 |
| BluffRate | 0.05 | 0.08 | 0.14 | 0.20 |
| RandomJitter | 0.22 | 0.17 | 0.10 | 0.06 |
| DiceUseBase | 0.38 | 0.48 | 0.55 | 0.60 |
| AllInThreshold | 0.88 | 0.82 | 0.74 | 0.68 |
| RaisePotFactorMin | 0.35 | 0.50 | 0.65 | 0.80 |
| RaisePotFactorMax | 0.75 | 1.00 | 1.25 | 1.50 |
| MagicUseBaseChance | 0.22 | 0.28 | 0.32 | 0.38 |
| JokerUseBaseChance | 0.16 | 0.22 | 0.26 | 0.32 |

动态配置通过 `BuildAdaptiveProfile()` 应用世界行为修正、对手修正和 Boss 阶段脚本。

---

## Difficulty Layer 难度层

`AIDifficultyLayerTuning.DecisionLayer` 在每个评分维度上叠加偏移：

```csharp
[Serializable]
public class DecisionLayer
{
    public float BaseScoreScale;       // 基础分缩放
    public float ExploitLineBiasScale; // 剥削线偏置
    public float RandomnessScale;      // 随机抖动缩放
    public float CheckOffset;          // Check 偏好偏移
    public float CallOffset;           // Call 偏好偏移
    public float FoldOffset;           // Fold 偏好偏移
    public float RaiseOffset;          // Raise 偏好偏移
    public float AllInOffset;          // AllIn 偏好偏移
    public float PressureFoldBonus;    // 压力弃牌奖励
}
```

| Scale | Junior | Intermediate | Senior | Boss |
| --- | --- | --- | --- | --- |
| BaseScoreScale | 0.96x | 1.00x | 1.04x | 1.08x |
| RandomnessScale | 1.32x | 1.00x | 0.82x | 0.66x |
| CheckOffset | +0.04 | 0 | -0.02 | -0.04 |
| FoldOffset | +0.06 | 0 | -0.04 | -0.06 |
| RaiseOffset | -0.05 | 0 | +0.03 | +0.05 |

高阶 AI（Senior/Boss）更激进、更少随机性、更不容易弃牌。

---

## 手牌强度评估 (Equity Sampling)

AI 使用蒙特卡洛模拟评估手牌强度：

1. 从对手估计范围中随机抽取手牌组合
2. 模拟随机公共牌（board runout）
3. 用 `GameRule.EvaluateHand()` 比较结果
4. 返回胜率作为 equity

配置参数：
- `EquitySampleMultiplier` — 采样数乘数（难度越高采样越多）
- `EquityEarlyStopError` — 方差足够低时提前终止

---

## 对手画像系统

### 在线分类

AI 将玩家分为 4 种类型：

| 类型 | 特征 |
| --- | --- |
| **Nit** | 低侵略性，高弃牌阈值 (>0.58) |
| **LAG** | 高侵略性 (>0.64)，高加注率 (>0.28) |
| **Calling Station** | 高跟注率 (>0.4)，低弃牌率 (<0.26) |
| **Maniac** | 极高侵略性 (>0.78)，高波动性 (>0.62) |

跟踪指标：
- 侵略率 (raise+allin / total actions)
- 弃牌率 / 跟注率 / 加注率
- 波动性（动作方差）
- 底池投入程度
- 压力响应

### OpponentReadState

```csharp
class OpponentReadState {
    List<RecordedAction> actions;
    OpponentType classifiedType;
    float confidence;         // 分类置信度
    float[] aggressionHistory;
    float tiltEstimate;       // 倾斜程度估计
    float pressureResponse;   // 压力响应
}
```

### 长期记忆

跨对局的记忆存储于 `OpponentLongTermMemoryByKey`（静态字典，按 CID 索引）：

```
content: {
    opponent type history,
    tendency deltas,
    bluff patterns,
    tilt indicators
}
```

记忆权重根据当前对局的 destiny 标签调整：

| 权重 | Madness | Cheat | Debt | Fate |
| --- | --- | --- | --- | --- |
| BlendScale | 1.10x | 0.95x | 0.92x | 1.04x |
| AggressionWeight | 1.18x | 0.88x | 0.82x | 1.00x |
| FoldWeight | 0.80x | 1.10x | 1.22x | 1.00x |
| RaiseWeight | 1.22x | 0.92x | 0.82x | 1.00x |

---

## Boss 阶段脚本

Boss 在单局内有 3 个阶段：

| 阶段 | 条件 | 行为 |
| --- | --- | --- |
| Phase 1 | 开局 | 正常侵略性升级 |
| Phase 2 | 筹码落后 | 提高赌注频率、增加诈唬率 |
| Phase 3 | 筹码极低 | 绝望模式，all-in 倾向大增 |

配置在 `BossLinePackageTuning` 中，可在 `GameOperation` 资产中调整。
