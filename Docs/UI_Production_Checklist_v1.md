# UI制作清单 v1（按当前代码功能对齐）

更新时间：2026-02-18

## 1. 已有UI（可复用）
- 标题/开始/选角/世界/对局场景切换：`Assets/Script/System/UISystem/GlobalUIManager.cs`
- 对局操作按钮（`Dice/Magic/Betting`）：`Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceInGame.cs`
- 对局下注面板（`Check/Call/Raise/Fold/AllIn`）：`Assets/Script/OBJ/UI/GamePanel/BettingPanel.cs`
- 加注面板：`Assets/Script/OBJ/UI/GamePanel/BettingRaise.cs`
- 骰子面板：`Assets/Script/OBJ/UI/GamePanel/DicePanel.cs`
- 角色头像信息：`Assets/Script/OBJ/UI/GamePanel/CharacterIcon.cs`
- 下注/技能trace显示：`Assets/Script/OBJ/UI/GamePanel/BetDis.cs`
- 回合结束继续/退出：`Assets/Script/OBJ/UI/GamePanel/ContinuePanel.cs`
- 赌桌卡片单元（角色图、门槛、强度、收益、锁定）：`Assets/Script/OBJ/CharacterTable/CharacterTable.cs`

## 2. 已实现功能但缺少UI（你现在优先要做）

### P0-1 世界大厅顶部进度条（必须）
- 目的：把“进度状态”从日志变成可视化。
- 建议UI元素：
  - `Chapter` 文本
  - `BossPoint` 数值 + 进度条（`BossPoint / BossPointThreshold`）
  - `Boss暂停` 标记（当 `BossUnlockPauseMatches > 0`）
  - `低保惩罚剩余场次` 标记（`LowSecurityPenaltyMatches`）
  - 玩家资产（chips）
- 数据来源：
  - `DataStream.I.WorldProgress.Chapter`
  - `DataStream.I.WorldProgress.BossPoint`
  - `DataStream.I.WorldProgress.BossPointThreshold`
  - `DataStream.I.WorldProgress.BossUnlockPauseMatches`
  - `DataStream.I.WorldProgress.LowSecurityPenaltyMatches`
  - `DataStream.I.PlayerAtt.Chips`

### P0-2 破产处理提示弹窗（必须）
- 目的：当前破产逻辑已执行，但玩家只在log里看到结果。
- 触发时机：世界场景进入后，若本次发生低保或重开章节。
- 建议弹窗内容：
  - 低保：`本章低保已触发，后续2场奖励减半，Boss进度暂停`
  - 重开章节：`本章已重开，Boss进度清空，筹码重置`
- 数据来源：
  - `DataStream.I.WorldProgress.LastBankruptResolution` (`LowSecurity` / `RestartChapter`)
  - `DataStream.I.WorldProgress.LowSecurityPenaltyMatches`
  - `DataStream.I.WorldProgress.BossUnlockPauseMatches`

### P0-3 赌桌状态强化显示（必须）
- 当前已有字段，但UI通常没全配齐。
- 你要确保 `CharacterTable` 预制体绑定并可见：
  - `CharacterNameText`
  - `StakeText`
  - `PowerText`
  - `RewardText`
  - `LockText`
  - `LockMask`
- Boss桌额外视觉：
  - `BOSS` 角标（可直接从 `PowerText`/单独icon）
  - 锁定时显示 `Need BossPoint N`
- 代码入口：
  - `Assets/Script/OBJ/CharacterTable/CharacterTable.cs`
  - `Assets/Script/OBJ/CharacterTable/CharacterTableParent.cs`

### P0-4 对局结算摘要面板（强烈建议）
- 目的：当前只显示继续/退出，没有“这局发生了什么”。
- 显示项建议：
  - 胜负：`Win/Lose/Draw`
  - 本局筹码变化
  - `BossPoint` 变化（`LastBossPointDelta`）
  - 是否Boss局（`LastBattleWasBoss`）
  - 本局桌子强度与门槛（`LastBattlePower`、`LastBattleStake`）
- 数据来源：
  - `DataStream.I.WorldProgress.LastBossPointDelta`
  - `DataStream.I.WorldProgress.LastBattlePlayerWin`
  - `DataStream.I.WorldProgress.LastBattleDraw`
  - `DataStream.I.WorldProgress.LastBattleWasBoss`
  - `DataStream.I.WorldProgress.LastBattlePower`
  - `DataStream.I.WorldProgress.LastBattleStake`

## 3. 对局内可玩性UI（已实现逻辑，建议补强）

### P1-1 下注按钮规则提示
- 现状：按钮会自动隐藏，但玩家不知道原因。
- 建议：
  - `Raise` 灰态时显示原因（`OnlyCall` / 筹码不足）
  - `Check/Call` 切换时显示 `toCall`
- 代码参考：
  - `Assets/Script/OBJ/UI/GamePanel/BettingPanel.cs`
  - `Assets/Script/OBJ/UI/GamePanel/BettingRaise.cs`

### P1-2 骰子面板增强
- 现状：可选可用，但缺少“技能描述/预期影响”展示。
- 建议：
  - 选中骰子时显示技能说明
  - 若不可用显示原因（已用骰/非当前阶段）
- 代码参考：
  - `Assets/Script/OBJ/UI/GamePanel/DicePanel.cs`
  - `Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceInGame.cs`

### P1-3 技能触发可视化
- 现状：`BetDis.skillTrace` 是文本流水，偏开发态。
- 建议：
  - 做战斗浮窗toast（技能名、来源、效果）
  - 保留trace作为debug折叠面板
- 代码参考：
  - `Assets/Script/OBJ/UI/GamePanel/BetDis.cs`

## 4. 你做UI时需要的“绑定检查表”

### 世界大厅（World）
- 父面板：`GameSceneInterfaceNotInGame`
- 已有字段：
  - `PlayerIcon`（玩家头像面板）
- 你新增字段建议：
  - `TMP_Text chapterText`
  - `TMP_Text bossPointText`
  - `Image bossPointFill`
  - `TMP_Text lowSecurityText`
  - `TMP_Text bossPauseText`
  - `GameObject bankruptPopupRoot`
  - `TMP_Text bankruptPopupText`

### 赌桌预制体（CharacterTableBase）
- 脚本：`CharacterTable`
- 必绑（不绑会看不到关键信息）：
  - `CharacterImage`
  - `CharacterNameText`
  - `StakeText`
  - `PowerText`
  - `RewardText`
  - `LockMask`
  - `LockText`

### 对局结算面板（可放在ContinuePanel旁）
- 脚本可新建（建议）：`RoundResultPanel`
- 数据源：`DataStream.I.WorldProgress` + `DataStream.I.PlayerAtt/NpcAtt`

## 5. 开工顺序建议（按收益）
1. 世界大厅顶部进度条（P0-1）
2. 破产处理提示弹窗（P0-2）
3. 赌桌状态强化显示与Boss角标（P0-3）
4. 对局结算摘要面板（P0-4）
5. 对局内按钮规则提示与骰子说明（P1）

