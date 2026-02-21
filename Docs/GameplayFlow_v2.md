# Dice Poker Saga 规则文档 v2（代码对齐版）

更新时间：2026-02-18

## 1. 当前标准流程
1. `StartRound`：选庄、发骰子到角色手中。
2. `DealHoleCards`：双方各2张暗牌。
3. `PreFlopBetting`：先进行下注阶段（无骰子子阶段）。
4. `DealFlop`：烧1张，发3张公共牌。
5. `FlopBetting`：先骰子阶段，再下注阶段。
6. `DealTurn`：烧1张，发1张公共牌。
7. `TurnBetting`：先骰子阶段，再下注阶段。
8. `DealRiver`：烧1张，发1张公共牌。
9. `RiverBetting`：先骰子阶段，再下注阶段。
10. `Showdown`：摊牌比大小。
11. `EndRound`：结算并重置回合数据。

说明：目前实现为“翻牌圈/转牌圈/河牌圈先骰子后下注”，与旧版企划存在差异，以此文档为准。

## 2. 技能统一触发入口
所有关键流程统一走 `SkillFlow.EmitSkillTiming(...)`，并通过 `SkillTriggerContext` 传递上下文。

已统一接入的触发点：
- 回合：`OnRoundStart`、`OnTurnStart`、`OnTurnEnd`
- 下注：`BeforeBettingAction`、`OnBettingAction`、`AfterBettingAction`
- 出牌：`OnCardPlayed`、`OnMagicCardPlayed`、`OnMagicCardPlayedEnd`、`OnJokerCardPlayed`、`OnJokerCardPlayedEnd`
- 烧牌：`BeforeBurnCard`、`OnBurnCard`、`AfterBurnCard`
- 骰子：`BeforeDiceSkill`、`OnDiceSkill`、`AfterDiceSkill`

## 3. 魔法卡与鬼牌规则（当前实现）
1. 魔法卡
- 默认持有上限：`MaxMagicCardCount`（来自 `GameOperation`，默认3）。
- 每个下注行动回合可使用次数：`MagicCardUsePerBettingTurn`（来自 `GameOperation`，默认1）。
- 仅在下注阶段且当前行动者可用。

2. 鬼牌
- 分为`Small`与`Big`两种，按类型独立计次。
- 每轮每种鬼牌最多使用1次。
- 抽牌命中鬼牌事件时，会补发一张普通牌，保证实际牌数不减少。
- 公共牌抽到鬼牌时，玩家与NPC双方都会获得该类鬼牌触发机会（并带每种类型的轮内限制）。

## 4. 参数配置化（第一阶段已完成）
`GameOperation` 新增：
- `MaxMagicCardCount`
- `MagicCardUsePerBettingTurn`
- `SmallJokerUsePerRoundLimit` / `BigJokerUsePerRoundLimit`
- `SmallJokerEffectTriggerCount` / `BigJokerEffectTriggerCount`
- `PublicSmallJokerPerRoundLimit` / `PublicBigJokerPerRoundLimit`
- `UseSeparatePublicJokerChance` + `PublicJokerDrawChance`
- `UseSeparatePublicJokerPity` + `PublicJokerPityDraws`
- `EnableAIDecisionLog`
- `JuniorAI / IntermediateAI / SeniorAI / BossAI`（可调参数：侵略度、诈唬率、随机扰动、骰子使用倾向、风险偏好、AllIn阈值、加注尺度、魔法卡/鬼牌使用倾向）

说明：数值改动可在配置里调整，不需要改代码。

## 5. 下一阶段建议
1. 先用自动对战跑 100 局做第一轮平衡，再扩展到 300/1000 局观察方差。
2. 根据统计结果调节魔法卡、鬼牌、骰子技能触发概率与收益曲线。
3. 在UI上补齐更直观的图标/颜色区分（当前已接入文本态显示）。

已完成：
- `CharacterSkillLibrary` 原 `todo 未制作` 占位技能已补齐可执行效果（含触发时机与卸载监听）。
- `ExtraJokerCount` 已接入鬼牌消耗流程，不再出现“技能加了次数但无法使用鬼牌”的问题。
- `BattleAnalyticsSystem` 已支持回合与会话统计增强：胜率、平均行动数、平均技能触发数、平均主池、触发频次Top。
- `BattleAnalyticsSystem` 已新增NPC行为统计：下注动作Top（按AI等级）与骰子使用率（按AI等级）。
- 角色信息UI已接入魔法卡数量、鬼牌计数（小/大/额外）与关键被动状态文本显示。

## 6. 自动验证开关（已接入）
- `EnableAutoPlayForPlayer`：玩家位改由AI控制（用于自测）。
- `AutoContinueNextRound`：回合结算后自动进入下一局。
- `AutoContinueMaxRounds`：自动连局上限（0=不限制）。
- `AutoContinueDelay`：自动连局间隔秒数。
- `EnableRoundMetricsLog`：输出回合/会话统计日志。

## 7. 下注与结算规则（2026-02-18修订）
1. 行动合法性
- 仅在 `TurnPhaseExternal.Betting` 阶段可下注动作。
- 仅当前行动者可执行动作；已行动/已 `Fold` / 已 `AllIn` 的角色不能再次操作。
- `Check` 仅在 `toCall == 0` 时合法。
- `Raise` 需要满足：`可加注额度 = Chips - toCall > 0`。
- `OnlyCall` 状态下仅允许 `Call`（可形成 `Call-AllIn`），禁止主动 `Raise` 与主动 `AllIn`。

2. Raise / AllIn 边界
- `Raise` 按 `toCall + raiseAmount` 结算，其中 `raiseAmount >= MinRaise`。
- 若剩余筹码无法满足最小完整加注，则 `Raise` 自动转为 `AllIn`。
- 对手是否需要再次行动由“本轮最高下注是否被抬高”决定。

3. Fold / EndRound
- 下注阶段若任意一方 `Fold`，当街立即结束并进入 `EndRound`。
- `Fold` 结算优先于牌型比较，不再继续后续公共牌流程。

4. 下注金额归集
- 下注扣筹码统一走 `CharacterAttribute.CommitBet(...)`。
- 技能导致的筹码增减走 `CharacterModifyChips`，不再污染 `CurrentBet`。
- 新增 `RoundContribution`：记录整手牌内真实下注贡献，用于 all-in 结算。

5. All-in 结算（双人局当前实现）
- 先计算总底池（`MainPot + SidePot`）。
- 若双方总贡献不等，先返还“未匹配筹码”给贡献更高方。
- 剩余可争夺底池再按胜负/平局分配。
- 平局奇数筹码给非庄家（heads-up约定）。

6. 调试可视化
- `BetDis.skillTrace` 已接入下注流水：
  - `BET:角色/动作 pay=... bet=... contrib=... toCall=... minR=... pot=...`
  - `END:玩家/NPC chips=.../... contrib=.../... pot=...`

## 8. NPC AI分级方案（Junior / Intermediate / Senior-Boss）
1. `Junior`
- 风格：保守、可预测、随机误差大。
- 下注：偏向 `Check/Call`，强牌才 `Raise`，`AllIn` 阈值最高。
- 骰子：弱牌才倾向使用，优先低面数（低波动）骰子。
- 技能卡：魔法卡/鬼牌触发概率低，更多留牌。

2. `Intermediate`
- 风格：均衡，具备基础诈唬和压力判断。
- 下注：会结合 `toCall`、底池、筹码压力决定 `Call/Raise/Fold`。
- 骰子：按牌力和筹码差决定是否用骰，开始选择更匹配局势的面数。
- 技能卡：中等触发概率，落后时更积极使用。

3. `Senior / Boss`
- 风格：高压、低随机误差、持续施压。
- 下注：采用动态加注尺度（按底池比例），弱牌有控制性诈唬，短码时更果断 `AllIn`。
- 骰子：按“追分/控方差”自动选骰，强牌控波动，弱牌追高波动。
- 技能卡：更高触发概率；高压力（被压注、对手全下、后期街）更倾向先打技能再下注。

实现说明：上述分层已落地到 `AISystem` 的配置参数（`Aggression / BluffRate / RandomJitter / DiceUseBase / DiceRiskTolerance / AllInThreshold` 等），可在不改流程的前提下继续调数值。

## 9. 工作清单（待办）
说明：本节用于跟踪后续开发进度，当前全部为未开始；后续完成后逐项改为 `[x]`。

### P0（可玩闭环）
- [x] 增加大厅模式（对局外入口与返回）
- [x] 每次刷新随机 `3-5` 张赌桌
- [x] 引入资产档位池（`100/300/600/1000/1500/2500/4000/5000/8000`）
- [x] 每张桌子生成双维度：`Stake(资产门槛)` + `Power(1-5强度)`
- [x] 保证至少 1 张可进入桌（防卡死）
- [x] 支持同资产不同强度桌（单档位最多 2 张）
- [x] NPC 选取规则接入（按强度 + 风格标签）
- [x] BossPoint 累积与 Boss 桌解锁条件
- [x] 对局结算接入大厅推进（胜/负/Boss分支）
- [x] 破产保护（资产 `<100`）：低保继续 / 重开本章
- [x] 低保限制与惩罚（每章1次、2场奖励减半、Boss进度暂停）
- [x] 存档字段接入（大厅状态/章节/资产/BossPoint）
- [x] 产出UI制作清单（`Docs/UI_Production_Checklist_v2.md`）

### P1（留存增强）
- [x] 场外货币：`RP` 与 `BossToken`（后端结算与存档）
- [x] 角色解锁系统（基于 `CharacterData.f_Unlocked` 持久化，自动解锁）
- [x] 骰子解锁系统（入池权重过滤，自动解锁）
- [x] 魔法卡解锁与战前魔法池构筑（后端解锁池过滤）
- [x] 章节推进奖励（普通桌 -> Boss -> 下一章，后端结算与参数化）

### P2（体验优化）
- [x] 对战统计扩展（选桌率、强度胜率、破产率、低保使用率）
- [x] 回合关键影响总结（提升可解释性）
- [x] 平衡参数表（Stake收益、Power系数、BossPoint阈值，见 `Docs/Balance_Parameter_Table_v1.md`）
- [x] 新手引导与术语统一（Check/Raise/AllIn/Fold，见 `Docs/NewPlayer_Terminology_v1.md` 与 `Assets/Script/System/BettingSystem/BettingSystem.cs`）

### UI专项（2026-02-20 复核）
说明：以下清单已按当前代码复核同步；`[x]` 为已接入，`[ ]` 为仍待制作或需继续强化。

#### P0（必须先做，影响可玩闭环）
- [x] `WorldTopProgressHUD`：大厅顶部进度条（章节、筹码、BossPoint、Boss解锁/暂停状态、低保惩罚剩余场次）
- [x] `BankruptcyResultPopup`：破产处理结果弹窗（低保触发 / 重开章节）
- [x] `TableCard_BossAndLockStyle`：赌桌卡面强化（Stake/Power/Reward、锁定原因、Boss角标）（已接入Boss角标、锁定原因强化与锁态/普通/Boss样式）
- [x] `RoundResultPanel`：对局结算摘要（Win/Lose/Draw、筹码变化、BossPoint变化、本局桌信息）
- [x] `BettingHintPanel`：下注规则提示（ToCall、MinRaise、按钮不可用原因）
- [x] `DiceMagicDetailPanel`：骰子/魔法卡/鬼牌可用性与效果描述（当前阶段、次数限制、不可用原因）
- [x] 大厅 UI 接入（桌子列表、门槛提示、Boss提示、破产弹窗）

#### P1（提升理解与反馈）
- [x] `TurnPhaseIndicator`：当前街与子阶段提示（PreFlop/Flop/Turn/River + Dice/Betting + 当前行动者）
- [x] `SkillToastPanel`：技能触发浮窗（来源、时机、效果），与 `BetDis.skillTrace` 共存
- [x] `StatusIconStrip`：角色状态图标化（Silence/OnlyCall/Locked/SkipTurn/LoseVision/Luck等）（已接入运行时图标条，保留文本兜底）

#### P2（场外成长与长期留存）
- [x] `MetaCurrencyHUD`：`RP` / `BossToken` 常驻显示（已接入独立常驻HUD，跨场景显示）
- [x] `UnlockPanel`：角色、骰子、魔法卡解锁界面（含价格、解锁条件、已拥有状态）（已在 `MetaUnlockPanel` 接入并补齐拥有状态/模式说明/解锁顺序与预览展示）
- [x] `PreBattleLoadoutPanel`：战前构筑（角色选择、骰子配置、魔法池配置）（已接入 `Game_CharacterSelect`：角色选择后进入构筑面板，支持骰子/魔法偏好并进入 `World`）

### 技术债（TODO清理后新增）
- [x] 骰子“面效果状态”已纳入存档：`DiceInHand` 增加 `DiceUid + Faces(FaceValue/SkillId)`，支持旧存档兼容回退。
- [x] `HistorySaveData` 已移除（未使用结构清理完成）。
