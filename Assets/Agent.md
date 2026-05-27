# Agent.md — 项目全局记忆与索引

> 新会话先读此文件，快速了解项目全貌与当前进度。

---

## 项目概要

**CardGame_2D** — Unity 2022 2D 德州扑克卡牌游戏，融合 RPG 角色技能、骰子系统、天命桌、动态规则修改器。

- 1v1 单挑德州扑克（Heads-Up Texas Hold'em）
- 角色被动技能 + Momentum/Linkage 战斗循环
- 骰子代替纯随机，提供战术决策
- 动态规则修改器（按章节+天命标签生成）
- 多层 AI（Equity 采样 + 对手画像 + 长期记忆）
- RPG 进度（章节/Boss/命运点/执念/解锁）

---

## 文档目录结构

```
Assets/docs/
├── README.md
├── architecture/       — 系统架构与设计模式
├── core/               — 核心系统（流程/系统/回合）
├── gameplay/           — 玩法机制（技能/规则/数据/经济/模式/事件）
├── design/             — 整合后的完整游戏设计文档（7 份原始文档合并为 1 份）
├── ai/                 — AI 决策系统
├── infra/              — 基础设施（存档/UI/工具/测试）
└── bugs/               — Bug 跟踪
```

### 快速定位

| 想查什么 | 去哪个文件 |
| --- | --- |
| 项目整体介绍 | `docs/README.md` |
| 系统怎么搭的、用了什么模式 | `docs/architecture/architecture.md` |
| 扑克回合怎么走的、状态机 | `docs/core/game-flow.md` |
| Card/Dice/Betting 怎么工作的 | `docs/core/core-systems.md` |
| 回合顺序/超时/新手指引 | `docs/core/turnflow-tutorial.md` |
| 技能/Buff/连携怎么运作 | `docs/gameplay/skill-system.md` |
| 规则修改器怎么生成 | `docs/gameplay/rule-modifier.md` |
| 数据模型/存档结构 | `docs/gameplay/data-model.md` |
| 筹码经济系统 | `docs/gameplay/chip-economy.md` |
| 游戏模式 | `docs/gameplay/game-modes.md` |
| 骰子事件池（60个） | `docs/gameplay/event-pool.md` |
| AI怎么决策的 | `docs/ai/ai-system.md` |
| 存档怎么存、怎么迁移 | `docs/infra/save-system.md` |
| UI面板和场景切换 | `docs/infra/ui-scenes.md` |
| 编辑器工具有哪些 | `docs/infra/editor-tools.md` |
| 测试怎么跑 | `docs/infra/testing.md` |
| Bug/问题跟踪 | `docs/bugs/` |
| 原始游戏设计文档（完整整合版） | `docs/design/Dice Poker Saga 完整游戏设计文档.md` |
| Demo 发布计划 | `docs/release-plan.md` |

---

## 当前工作状态

<!-- 在此记录当前开发阶段与进行中的工作 -->

- **阶段**: Demo 规划阶段 — 目标 2026 年 10 月 Steam 新品节
- **最新变更**: 创建 `docs/release-plan.md`（Demo 发布计划），包含项目状态评估、工作分解、时间线和风险分析
- **待提交**: 含 `docs/release-plan.md` 在内的全部变更
- **下一步**: 按 release-plan.md P0 项推进 — 全流程通关验证、音频整合、PlayerSettings、场景装饰、Demo 裁剪

---

## 进度日志

<!-- 按时间倒序记录关键节点 -->

| 日期 | 内容 |
| --- | --- |
| 本次会话 | 文档缺口全部闭合 + 创建销量预估 `sales-estimate.md` + 创建 Demo 发布计划 `release-plan.md`（目标 10 月 Steam 新品节）。 |
| 此前会话 | 分析项目架构，建立13份文档 → 按6个分类目录归档 |
| 此前 | 项目已开发成熟，拥有完整扑克逻辑、AI、规则引擎、进度系统 |

---

## 关键约定

- **全局单例**: `GameManager` / `DataStream` / `SaveSystemSever` / `RuleModifierManager`
- **通信方式**: `CustomEvent` + `EventCenter`（事件驱动解耦）
- **数据层**: Excel (BGDatabase) → Runtime (DataStream) ↔ Save (Easy Save 3)
- **配置**: ScriptableObject 存放在 `Resources/DataSet/`
