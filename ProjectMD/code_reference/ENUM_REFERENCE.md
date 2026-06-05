# Enum 系统参考

> 外部可访问枚举定义在 `Assets/Script/System/Enum/`（5 文件），部分领域内枚举定义在对应子系统文件中。

## 1. 游戏阶段 — `GameState`

**文件：** `PublicType.cs` (L76–93)

| 值 | 说明 |
|---|---|
| `NotStarted` | 游戏未开始 |
| `StartRound` | 回合开始 |
| `DealHoleCards` | 发底牌 |
| `PreFlopDice` | 翻牌前掷骰（可选） |
| `PreFlopBetting` | 翻牌前下注 |
| `DealFlop` | 发翻牌 |
| `FlopBetting` | 翻牌后下注 |
| `DealTurn` | 发转牌 |
| `TurnBetting` | 转牌后下注 |
| `DealRiver` | 发河牌 |
| `RiverBetting` | 河牌后下注 |
| `Showdown` | 摊牌 |
| `EndRound` | 回合结束 |
| `SomeOneAllIn` | 有人 All-In |
| `BornCard` | 生成牌 |

## 2. 卡牌相关

| 枚举 | 值 | 说明 |
|---|---|---|
| `CardType` | Poker / Magic / Joker / None | 卡牌类型 |
| `JokerKind` | None / Small / Big | 王牌类型 |
| `Suits` | Spade / Heart / Diamond / Club / None | 花色 |
| `CardPoints` | 10 级（RoyalFlush → HighCard） | 牌型等级 |

## 3. 骰子相关

| 枚举 | 说明 |
|---|---|
| `DiceType` | D4 / D6 / D8 / D10 / D12 / D20 / D100 |
| `DiceRarity` | Common / Advanced / Rare |
| `DiceValueType` | Number / Event / Mix |

## 4. 下注 — `ActionType`

**值：** None / Check / Call / Raise / Fold / AllIn

## 5. 回合阶段 — `TurnPhaseExternal`

**值：** None / Betting / Dice

## 6. 执念 — `ObsessionType`

**值：** Madness / Deceit / Paranoia / Rationality / Unyielding / Persistence / Broken / Luck / Arrogance

## 7. 技能系统

| 枚举 | 说明 |
|---|---|
| `SkillSourceType` | None / Passive / Card / MagicCard / Joker / Dice / Betting / System |
| `TriggerTiming` | OnRoundStart / OnTurnStart/End / Before/On/AfterBettingAction / OnCardPlayed / OnMagicCardPlayed(End) / OnJokerCardPlayed(End) / Before/On/AfterBurnCard / Before/On/AfterDiceSkill |
| `BuffType` | Positive / Negative / Neutral |
| `BuffDurationType` | None / ByRound / ByGameState / ByMatch / ByTurn（Flags） |
| `BuffEnum`（22 种） | LuckyDraw / IncreaseChips / DoubleDiceLuck / 等 |

## 8. 联动系统

| 枚举 | 说明 |
|---|---|
| `LinkageArchetypeType` | None / Control / Burst / Comeback |
| `LinkageTagType` | None / Insight / Pressure / Chaos / Guard |

## 9. 角色与结算

| 枚举 | 说明 |
|---|---|
| `CharacterType` | None / Player / Npc / Boss |
| `HeadsUpSettlementWinner` | Draw / Player / Npc |
| `BettingRejectReason` | 11 种拒绝原因（BettingSystem.cs 定义） |
