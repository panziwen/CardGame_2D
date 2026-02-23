# 《骰动德州》联动重构 TODO（细化执行版）v0.2

更新时间：2026-02-23  
对应设计：`Docs/Gameplay_Linkage_Design_v0.1.md`  
质量门槛参考：`Docs/Engineering_Quality_Gates.md`

## 0. 执行约束（先统一）
1. UI 改动只改预制体，不做运行时代码生成 UI。
2. 涉及存档字段的改动必须同步版本号和迁移逻辑。
3. 每完成一个优先级（P0/P1/P2）都跑一次静态回归。
4. 未通过 `dotnet build CardGame_2D.sln -nologo` 不进入下一优先级。

## 1. 优先级总览
| ID | 优先级 | 目标 | 交付定义 |
|---|---|---|---|
| P0 | 最高 | 打通“势能-标签-连携”闭环 | 一局内稳定触发至少 1 次跨系统连携，继续游戏不坏档 |
| P1 | 中 | 做出可感知流派差异 | 3 套流派可区分，核心内容接入联动 |
| P2 | 后续 | 提升可读性与留存 | 结算复盘、引导、统计闭环完整 |

## 2. P0（最高优先级，先打通闭环）

### P0-01 数据模型（运行时）
- [x] 在角色运行时数据中新增：
  - [x] `Momentum`（势能，范围 0~5）
  - [x] `LinkageTags`（洞察/压制/混沌/守势）
  - [x] `RoundMomentumGain`（单回合势能获取计数，用于 +2 上限）
- [x] 街切换时清理标签，回合切换时重置 `RoundMomentumGain`
- [x] 势能读写统一经过同一入口（Clamp 到 0~5）

涉及脚本：  
`Assets/Script/OBJ/Character/CharacterAttribute.cs`  
`Assets/Script/System/GameFlowController/GameFlow.cs`

验收：  
- [x] 势能不会出现负数或 >5  
- [x] 标签不会跨街遗留

---

### P0-02 存档字段与迁移
- [x] 在存档快照增加联动字段：
  - [x] 当前玩家势能
  - [x] 敌方势能
  - [x] 可选：当前街标签快照（若继续游戏允许街内恢复）
- [x] 版本号递增（当前基础上 +1）
- [x] 迁移策略：
  - [x] 旧档缺失字段默认补 0/空标签
  - [x] 脏值修正（负数势能、非法标签）

涉及脚本：  
`Assets/Script/System/SaveSystem/SaveSystemClass.cs`  
`Assets/Script/System/SaveSystem/SaveSystemSever.cs`

验收：  
- [x] 旧档可读  
- [x] 新档可读且字段完整  
- [x] Continue 不因缺字段报错

---

### P0-03 势能获取规则（MVP）
- [x] `Check/Call`：+1（每回合最多 +2）
- [x] `成功 Raise`：+1
- [x] `吃到负面骰面`：+1
- [x] 规则触发时机统一在行动结算后，不在按钮点击时预扣

涉及脚本：  
`Assets/Script/System/BettingSystem/BettingSystem.cs`  
`Assets/Script/System/DiceSystem/DiceSystem.cs`  
`Assets/Script/System/GameFlowController/GameFlow.cs`

验收：  
- [x] 同回合内累计获取不超 +2（除特殊规则外）  
- [x] 行动取消/非法操作不会误加势能

---

### P0-04 势能消耗规则（MVP）
- [x] 骰子重掷：消耗 1 势能
- [x] 势能不足时给出明确拒绝原因（已有提示通道）
- [x] 失败分支不吞输入（拒绝后仍可继续正常操作）

涉及脚本：  
`Assets/Script/OBJ/UI/GamePanel/DicePanel.cs`  
`Assets/Script/System/DiceSystem/DiceSystem.cs`  
`Assets/Script/System/GameFlowController/GameFlow.cs`

验收：  
- [x] 势能足够时必定可重掷  
- [x] 势能不足只拒绝该动作，不阻塞回合流程

---

### P0-05 连携上下文（标签产出/消费）
- [x] 增加统一的连携上下文接口（产标签、查标签、消费标签）
- [x] 同一行动窗口内允许 A 产 B 消
- [x] 标签默认只在当前街有效，街结算统一清理

涉及脚本：  
`Assets/Script/System/GameFlowController/GameFlow.cs`  
`Assets/Script/System/SkillSystem/MagicCard.cs`  
`Assets/Script/System/SkillSystem/DiceSkill.cs`

验收：  
- [x] 至少 1 条“骰子产标签 -> 魔法消费标签”的链路跑通  
- [x] 重复消费同一标签会失败并提示

---

### P0-06 最小 UI 可视反馈（预制体）
- [x] `GameSceneInterface` 预制体增加势能显示（头像旁）
- [x] 顶部回合区增加标签显示（最多 2 个）
- [x] 提示文案可显示“本次消耗/触发连携”
- [ ] 层级检查：不遮挡手牌与关键操作按钮

涉及预制体：  
`Assets/Resources/Prefab/UI/GameSceneInterface.prefab`  
`Assets/Resources/Prefab/UI/DicePanel.prefab`  
`Assets/Resources/Prefab/UI/BettingPanel.prefab`

验收：  
- [ ] 1080p 下不遮挡关键交互区  
- [ ] 标签显示与实际规则同步（无幽灵标签）

---

### P0-07 P0 回归与关卡
- [x] 编译检查：`dotnet build CardGame_2D.sln -nologo`
- [ ] 静态回归：`Tools/CardGame/Regression/Run Static Suite (1-Click)`
- [x] 备注：当前项目被 Unity 编辑器占用时，批处理静态回归会被锁项目中断（需关闭占用实例后执行）
- [ ] 手工流程回归（至少 5 条）：
  - [ ] 新开局触发 1 次连携
  - [ ] 返回 Title 后 Continue 仍可正常发牌和推进
  - [ ] 势能不足重掷被拒绝但流程不锁死
  - [ ] 街切换标签清空
  - [ ] 旧档加载无异常

P0 完成定义：  
- [ ] 一局内至少 1 次跨系统连携稳定触发  
- [ ] Continue 与发牌流程正常  
- [x] 无新增 build error

## 3. P1（中优先级，做出流派差异）

### P1-01 魔法卡接入联动
- [x] 选 6~8 张核心魔法卡做首批改造
- [x] 每张卡明确：
  - [x] 产标签或消费标签
  - [x] 势能消耗
  - [x] 命中后的强化效果
- [x] 至少覆盖 2 条跨系统链（骰子->魔法、角色->魔法）

涉及脚本：  
`Assets/Script/System/SkillSystem/MagicCard.cs`  
`Assets/Script/System/SkillSystem/MagicCardLibrary.cs`  
`Assets/Script/OBJ/Character/CharacterAttribute.cs`

首批改造卡（8）：`LuckyBlessing`、`DivineProtection`、`Clairvoyance`、`MindLock`、`CursedTouch`、`MisfortuneStrikes`、`ComebackMoment`、`SpatialDisplacement`

---

### P1-02 骰面与鬼牌接入联动
- [x] 骰面改造 4~6 个（产标签/势能交互）
- [x] 小鬼接入势能消耗（建议 2）
- [x] 大鬼接入高成本强化（建议 4 或清空）
- [x] 大鬼每局最多 1 次强化

涉及脚本：  
`Assets/Script/System/DiceSystem/DiceAttribute.cs`  
`Assets/Script/System/SkillSystem/DiceSkill.cs`  
`Assets/Script/OBJ/UI/GamePanel/MagicJokerPanel.cs`

---

### P1-03 三套流派落地
- [x] 控场流（洞察主导）：信息差与节奏控制
- [x] 爆发流（压制主导）：高风险高回报
- [x] 逆转流（守势/混沌主导）：止损与反打
- [x] 每套流派至少 1 角色 + 1 骰面 + 1 魔法卡 + 1 鬼牌配合

涉及脚本：  
`Assets/Script/OBJ/Character/CharacterAttribute.cs`  
`Assets/Script/System/SkillSystem/MagicCardLibrary.cs`  
`Assets/Script/System/SkillSystem/DiceSkillLibrary.cs`

---

### P1-04 反滚雪球规则
- [x] 筹码差 >30% 时，落后方每街首次获得 `守势`
- [x] 加护只触发一次/街，防止无限防御
- [x] 验证不会延长到“无脑拖回合”（100/300 回归 `long_round_rate=0%`）
- [x] 加入长回合风险监控（`turn_actions > 24` 记为 `long_round`，写入日志与 CSV）

涉及脚本：  
`Assets/Script/System/GameFlowController/GameFlow.cs`  
`Assets/Script/System/BettingSystem/BettingSystem.cs`

---

### P1-05 P1 验收
- [ ] 三流派可感知（人工对局验证）
- [x] 标签不跨街累积（日志验证：100/300 回归 `street_reset_violation=0`）
- [x] 大鬼强化每局最多一次（日志验证：100/300 回归 `big_joker_over_limit_rounds=0`）
- [x] 100 局快速回归不出现单套路统治（日志验证：100 回归 `dominant_linkage_rate=46.67%`，低于 70%）

## 4. P2（后续优先级，提升可读性与留存）

### P2-01 结算复盘
- [x] 结算面板新增“本局 3 次关键连携”（当前通过 BetDis 结算复盘输出）
- [x] 每条复盘包含：触发源、标签消耗、收益结果
- [x] 提供失败原因解释（如势能不足/标签不匹配）

涉及脚本：  
`Assets/Script/System/GameFlowController/GameFlow.cs`  
`Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceInGame.cs`

涉及预制体：  
`Assets/Resources/Prefab/UI/GameSceneInterface.prefab`

---

### P2-02 引导与可读性
- [x] 新手引导补 1 段“势能-标签-连携”
- [x] 行动按钮不可用提示补全具体原因
- [x] 倒计时阶段提示当前允许动作

涉及脚本：  
`Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceInGame.cs`  
`Assets/Script/OBJ/UI/GamePanel/BetDis.cs`

---

### P2-03 数据统计与平衡回归
- [x] 对局日志增加：每局连携次数、来源、胜率关联
- [x] 新增批量回归分析入口（最新 CSV 汇总 + Strict Gate）
- [x] 新增 Matrix 分析入口（100/300 最新回归对比 + `Docs/Regression` Markdown 报告输出）
- [x] 新增首轮调参入口（AI 参数 Dry-Run / Apply，基于最新 Matrix 指标）
- [x] 批量回归：100/300 局输出统计
- [x] 依据统计做首轮数值回调（已完成首轮：AI 决策权重 + 关键运营参数同步回调）

涉及脚本：  
`Assets/Script/System/GameFlowController/GameFlow.cs`  
`Assets/Script/Editor/RegressionSuiteRunner.cs`

---

### P2-04 P2 验收
- [ ] 平均每局连携次数 >= 3（当前 100/300 回归约 0.89/1.19，已记录为延期优化项）
- [ ] 新玩家 3 局内可理解主循环（人工可用性检查）
- [x] 关键提示文案覆盖主要失败分支（Betting/Magic/Joker/Linkage miss 已纳入）

## 5. 建议执行节奏（直接开工版）
1. 第 1 天：P0-01 ~ P0-03（模型、迁移、获取规则）
2. 第 2 天：P0-04 ~ P0-06（消耗、连携、最小 UI）
3. 第 3 天：P0-07 回归收口，修 bug 后再进入 P1
4. 第 4~5 天：P1 内容接入与反滚雪球
5. 第 6 天：P1 验收 + 小回归
6. 第 7 天：P2 复盘/引导/统计首轮接入

## 6. 统一测试清单（完成后一次性跑）
- [ ] 新开局 -> 战斗 -> 结算 -> 下一场流程完整
- [ ] 战斗中返回 Title -> Continue -> 发牌/行动/结算都正常
- [ ] 势能/标签在存档恢复后与规则一致
- [ ] 倒计时与可操作状态一致（不出现“倒计时走但无法操作”）
- [ ] 关键 UI 不遮挡手牌、对手信息、操作按钮
- [x] `dotnet build CardGame_2D.sln -nologo` 无新增 error

## 7. 已确认延期项（后续优化）
- [ ] 联动密度优化：`avg_linkage >= 3.0`（当前 100/300 回归未达标，暂不阻塞其他核心功能推进）

