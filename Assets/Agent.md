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
Assets/
├── Agent.md                          ← 全局记忆（本文件）
│
└── docs/
    ├── README.md                     ← 项目概述 + 完整索引
    ├── architecture/                 ← 系统架构与设计模式
    ├── core/                         ← 核心系统（流程/系统/回合）
    │   ├── game-flow.md              — 状态机 + 回合生命周期
    │   ├── core-systems.md           — Card/Dice/Betting/Event/Pool/VFX
    │   └── turnflow-tutorial.md      — 回合顺序、超时、新手指引
    ├── gameplay/                     ← 玩法机制（技能/规则/数据）
    │   ├── skill-system.md           — 技能/Buff/Momentum/Linkage
    │   ├── rule-modifier.md          — 规则动态生成
    │   └── data-model.md             — 数据模型
    ├── ai/                           ← AI 决策系统
    │   └── ai-system.md              — Equity 采样/对手画像/长期记忆
    ├── infra/                        ← 基础设施
    │   ├── save-system.md            — 分裂存档/原子写入
    │   ├── ui-scenes.md              — UI面板/场景流
    │   ├── editor-tools.md           — 编辑器工具
    │   └── testing.md                — 测试基础设施
    └── bugs/                         ← Bug 跟踪（空目录）
```

---

## 当前工作状态

<!-- 在此记录当前开发阶段与进行中的工作 -->

- **阶段**: 项目分析 + 文档建立完成
- **最新变更**: 
  - 重构 `MetaUnlockPanel.cs` — 删除 ~120行死代码，精简 Refresh 流程
  - 文档加入核心代码示例（状态机/动量连携/AI评分管道源码片段）
  - 文档按分类归档（architecture/core/gameplay/ai/infra/bugs）
- **待提交**: `Assets/docs/` + `Assets/docs.meta` + `Assets/Agent.md` + `MetaUnlockPanel.cs` 变更 — 未 commit
- **下一步**: 待定

---

## 进度日志

| 日期 | 内容 |
| --- | --- |
| 本次会话 | 重构 MetaUnlockPanel.cs（删死代码/精简方法）；文档加入源码级细化；Agent.md 同步状态 |
| 上次会话 | 分析项目架构，建立13份文档 → 按6个分类目录归档 → 生成 Assets/Agent.md |
| 此前 | 项目已开发成熟，拥有完整扑克逻辑、AI、规则引擎、进度系统 |

---

## 关键约定

- **全局单例**: `GameManager` / `DataStream` / `SaveSystemSever` / `RuleModifierManager`
- **通信方式**: `CustomEvent` + `EventCenter`（事件驱动解耦）
- **数据层**: Excel (BGDatabase) → Runtime (DataStream) ↔ Save (Easy Save 3)
- **配置**: ScriptableObject 存放在 `Resources/DataSet/`
