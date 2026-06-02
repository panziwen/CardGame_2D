# Docs Map

本文档记录当前 `Assets/docs` Markdown 文档的分类位置与用途。后续新增、移动或归档文档时，应同步更新本文件。

## 分类状态

- 根目录仅保留 `README.md`、`STRUCTURE.md` 两个入口/结构文档。
- 历史旧目录 `ai`、`architecture`、`bugs`、`core`、`Design`、`gameplay`、`infra` 下的 Markdown 已迁移到 `20_project`。
- 迁移时同步移动 `.meta` 文件，以保留 Unity 资源 GUID。
- 旧目录内不再保留 Markdown 文件；旧目录对应 `.meta` 已清理。

## 入口文档

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/README.md` | 文档入口 | 说明 docs 阅读顺序、目录分类和基本规则 |
| `Assets/docs/STRUCTURE.md` | 结构规范 | 定义 docs 目录结构、用途和命名规范 |

## 00_index

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/00_index/README.md` | 索引目录说明 | 说明本目录用于项目总索引、代码索引、文档地图和快速入口 |
| `Assets/docs/00_index/PROJECT_INDEX.md` | 项目索引 | 提供项目文档快速入口和待补充索引项 |
| `Assets/docs/00_index/DOCS_MAP.md` | 文档地图 | 记录当前 docs 文档分类和阅读入口 |

## 10_distilled

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/10_distilled/README.md` | 蒸馏目录说明 | 说明本目录用于稳定知识、关系、约束和模型 |

## 20_project

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/20_project/README.md` | 项目文档目录说明 | 说明本目录用于正式项目文档 |
| `Assets/docs/20_project/AI_SYSTEM.md` | AI | AI 系统说明 |
| `Assets/docs/20_project/ARCHITECTURE_OVERVIEW.md` | 架构 | 项目架构说明 |
| `Assets/docs/20_project/BUG_EDITOR_STOP_DESTROYIMMEDIATE_ASSERT.md` | 问题记录 | Editor Stop / DestroyImmediate assert 问题记录 |
| `Assets/docs/20_project/BUG_INFO.md` | 问题记录 | 通用 Bug 信息记录 |
| `Assets/docs/20_project/BUG_LOADOUT_MAGIC_SELECTION_DESIGN_MISMATCH.md` | 问题记录 | Loadout magic selection 设计不一致记录 |
| `Assets/docs/20_project/CORE_CARD_CELL.md` | 核心系统 | Card Cell 说明 |
| `Assets/docs/20_project/CORE_GAME_FLOW.md` | 核心系统 | Game Flow 说明 |
| `Assets/docs/20_project/CORE_OBJ_ANIMATION_UTIL.md` | 核心系统 | Obj Animation Util 说明 |
| `Assets/docs/20_project/CORE_SYSTEMS.md` | 核心系统 | 核心系统总览 |
| `Assets/docs/20_project/CORE_TURNFLOW_TUTORIAL.md` | 核心系统 | Turn Flow Tutorial 说明 |
| `Assets/docs/20_project/CORE_TURN_FLOW.md` | 核心系统 | Turn Flow 说明 |
| `Assets/docs/20_project/DESIGN_CHARACTER_PLANNING.md` | 设计 | 角色策划 |
| `Assets/docs/20_project/DESIGN_CHIP_ECONOMY_SYSTEM.md` | 设计 | 筹码经济系统 |
| `Assets/docs/20_project/DESIGN_CHIP_ECONOMY_SYSTEM_DESIGN.md` | 设计 | 筹码经济系统设计 |
| `Assets/docs/20_project/DESIGN_DICE_POKER_SAGA_FULL_GDD.md` | 设计 | Dice Poker Saga 完整游戏设计文档 |
| `Assets/docs/20_project/DESIGN_DICE_POKER_SAGA_TIMELINE.md` | 设计 | Dice Poker Saga 开发时间表 |
| `Assets/docs/20_project/DESIGN_DICE_TEXAS_GDD_V1_INTEGRATED.md` | 设计 | 《骰动德州》玩法设计案 v1.0 整合版 |
| `Assets/docs/20_project/DESIGN_MISC.md` | 设计 | 杂项设计记录 |
| `Assets/docs/20_project/DESIGN_RULE_MODIFIER_TABLE_GDD.md` | 设计 | Rule Modifier Table GDD |
| `Assets/docs/20_project/GAMEPLAY_CHIP_ECONOMY.md` | 玩法 | Chip Economy 说明 |
| `Assets/docs/20_project/GAMEPLAY_DATA_MODEL.md` | 玩法 | Data Model 说明 |
| `Assets/docs/20_project/GAMEPLAY_EVENT_POOL.md` | 玩法 | Event Pool 说明 |
| `Assets/docs/20_project/GAMEPLAY_GAME_MODES.md` | 玩法 | Game Modes 说明 |
| `Assets/docs/20_project/GAMEPLAY_RULE_MODIFIER.md` | 玩法 | Rule Modifier 说明 |
| `Assets/docs/20_project/GAMEPLAY_SKILL_SYSTEM.md` | 玩法 | Skill System 说明 |
| `Assets/docs/20_project/INFRA_EDITOR_TOOLS.md` | 基础设施 | Editor Tools 说明 |
| `Assets/docs/20_project/INFRA_POOL_MANAGER.md` | 基础设施 | Pool Manager 说明 |
| `Assets/docs/20_project/INFRA_SAVE_SYSTEM.md` | 基础设施 | Save System 说明 |
| `Assets/docs/20_project/INFRA_TESTING.md` | 基础设施 | Testing 说明 |
| `Assets/docs/20_project/INFRA_UI_SCENES.md` | 基础设施 | UI Scenes 说明 |
| `Assets/docs/20_project/PROCESS_RELEASE_PLAN.md` | 流程 | Release Plan |
| `Assets/docs/20_project/PROJECT_SALES_ESTIMATE.md` | 项目 | Sales Estimate |

## 30_plans

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/30_plans/README.md` | 计划目录说明 | 说明代码改动前的分析计划必须放在本目录 |
| `Assets/docs/30_plans/PLAN_2026-05-28_docs-legacy-classification.md` | 计划 | 旧文档分类迁移计划 |

## 40_sessions

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/40_sessions/README.md` | 会话目录说明 | 说明本目录用于会话总结、交接记录、未完成事项和后续建议 |
| `Assets/docs/40_sessions/SESSION_SUMMARY_2026-05-28-initial.md` | 会话总结 | 记录初始创建并优化 `AGENTS.md` 的会话 |
| `Assets/docs/40_sessions/SESSION_SUMMARY_2026-05-28-docs-path.md` | 会话总结 | 记录将 Markdown 统一目录指定为 `Assets/docs` 的会话 |
| `Assets/docs/40_sessions/SESSION_SUMMARY_2026-05-28-docs-structure.md` | 会话总结 | 记录设计并建立 docs 分类结构的会话 |
| `Assets/docs/40_sessions/SESSION_SUMMARY_2026-05-28-docs-classification.md` | 会话总结 | 记录 docs 文档分类登记的会话 |
| `Assets/docs/40_sessions/SESSION_SUMMARY_2026-05-28-docs-scan-retry.md` | 会话总结 | 记录重新扫描 docs 的会话 |
| `Assets/docs/40_sessions/SESSION_SUMMARY_2026-05-28-docs-cleanup.md` | 会话总结 | 记录本次 docs 旧目录 Markdown 整理 |

## 50_backups

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/50_backups/README.md` | 备份目录说明 | 说明本目录用于修改前备份 |
| `Assets/docs/50_backups/AGENTS.md.backup-2026-05-28-root-initial.md` | 规则备份 | 保存最初 `AGENTS.md` 版本 |
| `Assets/docs/50_backups/AGENTS.md.backup-2026-05-28-docs-path.md` | 规则备份 | 保存加入 docs 路径规则前的 `AGENTS.md` 版本 |
| `Assets/docs/50_backups/AGENTS.md.backup-2026-05-28-docs-structure.md` | 规则备份 | 保存加入 docs 结构规则前的 `AGENTS.md` 版本 |
| `Assets/docs/50_backups/2026-05-28_agents_before_simplify.md` | 规则备份 | 保存简化前的 `AGENTS.md` 内容 |
| `Assets/docs/50_backups/BACKUP_2026-05-28_DOCS_MAP_before_docs_cleanup.md` | 索引备份 | 保存本次整理前的 `DOCS_MAP.md` |
| `Assets/docs/50_backups/BACKUP_2026-05-28_PROJECT_INDEX_before_docs_cleanup.md` | 索引备份 | 保存本次整理前的 `PROJECT_INDEX.md` |

## 60_decisions

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/60_decisions/README.md` | 决策目录说明 | 说明本目录用于重要技术、玩法和架构决策记录 |

## 90_archive

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/90_archive/README.md` | 归档目录说明 | 说明本目录用于过期、废弃、已合并或仅供追溯的旧文档 |
