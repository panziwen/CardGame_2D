# UI制作清单 v2（按当前代码与已实现功能对齐）

更新时间：2026-02-18
目标：你先做UI，我这边后续按该清单接脚本绑定与事件。

> 记录（2026-02-20）：
> 当前 UI 功能已可用，但存在部分尺寸/位置遮挡问题（会挡按钮）。
> 先继续完成功能联动，布局细调留到后续统一做一轮 `UI Layout Pass`。

## 1. 已有UI（可直接复用）
- 场景基础切换：`Assets/Script/System/UISystem/GlobalUIManager.cs`
- 标题/开始：`Assets/Script/OBJ/UI/GameOperationPanel/TitleSceneInterface.cs`、`Assets/Script/OBJ/UI/GameOperationPanel/StartSceneInterface.cs`
- 选角：`Assets/Script/OBJ/UI/GameOperationPanel/CharacterSelectInterface.cs`
- 世界场景入口：`Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceNotInGame.cs`
- 对局主界面：`Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceInGame.cs`
- 下注面板：`Assets/Script/OBJ/UI/GamePanel/BettingPanel.cs`
- 加注面板：`Assets/Script/OBJ/UI/GamePanel/BettingRaise.cs`
- 骰子面板：`Assets/Script/OBJ/UI/GamePanel/DicePanel.cs`
- 角色头像信息：`Assets/Script/OBJ/UI/GamePanel/CharacterIcon.cs`
- 下注与技能流水（开发态）：`Assets/Script/OBJ/UI/GamePanel/BetDis.cs`
- 回合结束继续/退出：`Assets/Script/OBJ/UI/GamePanel/ContinuePanel.cs`
- 赌桌卡片：`Assets/Script/OBJ/CharacterTable/CharacterTable.cs`

## 2. P0（已实现逻辑但缺少UI，优先制作）

### P0-1 世界大厅顶部进度HUD（必须）
- 目标：把章节推进、Boss进度、低保惩罚从日志变成可视化。
- 建议UI元素：
- `Chapter` 文本
- `Chips` 文本
- `BossPoint` 文本（`当前/阈值`）和进度条
- `Boss解锁状态` 文本（`Unlocked`、`Paused N`）
- `LowSecurity惩罚剩余` 文本（`N matches`）
- 数据源：
- `DataStream.I.WorldProgress.Chapter`
- `DataStream.I.WorldProgress.BossPoint`
- `DataStream.I.WorldProgress.BossPointThreshold`
- `DataStream.I.WorldProgress.BossUnlockPauseMatches`
- `DataStream.I.WorldProgress.LowSecurityPenaltyMatches`
- `DataStream.I.PlayerAtt.Chips`

### P0-2 破产处理弹窗（必须）
- 目标：低保/重开章节当前只打log，玩家无感知。
- 触发：
- 进入世界场景后，`LastBankruptResolution` 非空时展示一次。
- 展示内容：
- `LowSecurity`：提示奖励减半与Boss暂停场次。
- `RestartChapter`：提示章节内Boss进度重置与筹码重置。
- 数据源：
- `DataStream.I.WorldProgress.LastBankruptResolution`
- `DataStream.I.WorldProgress.LowSecurityPenaltyMatches`
- `DataStream.I.WorldProgress.BossUnlockPauseMatches`

### P0-3 赌桌卡片信息补齐（必须）
- 目标：当前逻辑已包含门槛/强度/收益/Boss桌，但视觉上经常不完整。
- 每张桌至少显示：
- NPC头像、名称
- 入场门槛（Stake）
- 强度（Power）
- 收益倍率（Reward）
- 锁定原因（Need chips / Need BossPoint）
- Boss桌专属角标（BOSS）
- 可选补充：
- AI级别标签（Junior/Intermediate/Senior/Boss）
- 数据源：
- `TableChallengeInfo`（`StakeRequirement`、`PowerLevel`、`RewardMultiplier`、`IsBossTable`、`AiLevel`）

### P0-4 对局结算摘要面板（必须）
- 目标：ContinuePanel只有“继续/退出”，缺少结果解释。
- 建议显示：
- 本局结果（Win/Lose/Draw）
- 筹码变化（玩家/NPC）
- BossPoint变化（`+/-N`）
- 是否Boss局
- 本局桌强度与门槛
- 数据源：
- `DataStream.I.WorldProgress.LastBattlePlayerWin`
- `DataStream.I.WorldProgress.LastBattleDraw`
- `DataStream.I.WorldProgress.LastBossPointDelta`
- `DataStream.I.WorldProgress.LastBattleWasBoss`
- `DataStream.I.WorldProgress.LastBattlePower`
- `DataStream.I.WorldProgress.LastBattleStake`

### P0-5 下注面板规则提示（必须）
- 目标：按钮隐藏了，但玩家不知道为什么不能点。
- 建议显示：
- `ToCall` 当前需补注金额
- `MinRaise` 最小加注金额
- `Raise` 不可用原因（OnlyCall/筹码不足/非当前行动者）
- `AllIn` 不可用原因（OnlyCall且可Call）
- 代码入口：
- `Assets/Script/OBJ/UI/GamePanel/BettingPanel.cs`
- `Assets/Script/OBJ/UI/GamePanel/BettingRaise.cs`
- `Assets/Script/System/BettingSystem/BettingSystem.cs`

### P0-6 骰子与魔法/鬼牌操作反馈（必须）
- 目标：现在按钮可点可灰，但“为什么可用/不可用”不明确。
- 骰子UI建议：
- 当前阶段提示（Dice阶段/非Dice阶段）
- 选中骰子的效果描述（简版）
- 不可用原因（已用骰、无骰子、非行动者）
- 魔法/鬼牌UI建议：
- 魔法卡列表选择（至少支持点选1张再使用）
- 小鬼/大鬼分开按钮（或下拉选择）
- 每回合可用次数提示（尤其鬼牌按类型计次）

## 3. P1（体验增强，逻辑已在但UI表现弱）

### P1-1 回合阶段与当前行动者提示
- 建议在对局顶栏显示：
- 当前街：PreFlop / Flop / Turn / River
- 当前子阶段：Dice 或 Betting
- 当前行动者：Player 或 NPC
- 数据源：
- `DataStream.I.CurrentState`
- `DataStream.I.CurrentTurnPhase`
- `DataStream.I.CurrentTurnActor`

### P1-2 技能触发可视化
- 现状：`BetDis.skillTrace` 是调试文本流。
- 建议：
- 轻量toast（技能名 + 来源 + 效果）
- 保留trace作为可折叠debug面板
- 数据源：
- `GlobalEventCenter.OnSkillTrigger/BeforeSkillEffect/OnSkillEffect/AfterSkillEffect`

### P1-3 状态图标化
- 现状：状态用字符串拼接，可读性一般。
- 建议把以下状态做成图标+层数：
- Silence / OnlyCall / Locked / SkipTurn
- ForcedBadDice / BadToGood / LoseVision
- Luck / Dice+ / Immune
- 代码入口：
- `CharacterIcon.BuildStatusText(...)`
- `BetDis.BuildStatusText(...)`

## 4. P2（后续系统预留UI坑位）
> 执行记录（2026-02-20）：
> 已从第4步开始，先完成资源/解锁的第一阶段联动：
> - 世界大厅已接入 `MetaUnlockPanel`（RP/BossToken、解锁按钮、自动解锁、刷新）
> - 已打通 `DataStream` 解锁接口（角色/魔法/骰子/自动解锁）
> - 已显示最近 Boss 解锁奖励、章节奖励摘要
> - 已补 `ChapterRewardPopup`（章节升级/解锁奖励弹窗）
> - 已补开始菜单 `DebugEntry`（AutoPlay、AutoRound、Log Stats）
> 备注：尺寸和位置先不细调，统一留到后续 `UI Layout Pass`。

- 场外解锁系统UI：
- 角色解锁
- 骰子解锁与入池管理
- 魔法卡解锁与构筑
- 资源与成长：
- RP、BossToken显示与消耗
- 章节奖励结算页
- 开始菜单设置页：
- 自动存档开关
- 调试项入口（自动对战、日志）

## 5. 你现在可先做的UI预制体清单（按开工顺序）
1. `WorldTopProgressHUD`（世界大厅顶部）
2. `BankruptcyResultPopup`（世界大厅弹窗）
3. `TableCard_BossAndLockStyle`（赌桌卡样式升级）
4. `RoundResultPanel`（对局结算摘要）
5. `BettingHintPanel`（ToCall/MinRaise/不可用原因）
6. `DiceMagicDetailPanel`（骰子与魔法/鬼牌详情）
7. `SkillToastPanel`（技能触发浮窗）
8. `TurnPhaseIndicator`（街道/阶段/当前行动者）

## 6. 对齐说明
- 目前我不能直接产出美术与布局，但可以在你完成预制体后，按上述名称和字段快速接入脚本。
- 你做完任意一个UI模块后，告诉我“模块名 + 预制体路径 + 绑定字段名”，我会直接补代码联动。
