# Docs Structure

本文件定义 `Assets/docs` 的目录结构、用途和命名规范。

## 顶层目录

```text
Assets/docs/
  README.md
  STRUCTURE.md
  00_index/
  10_distilled/
  20_project/
  30_plans/
  40_sessions/
  50_backups/
  60_decisions/
  90_archive/
```

## 00_index

用途：给后续会话提供最快入口。

建议内容：

- `PROJECT_INDEX.md`：项目总索引。
- `CODE_INDEX.md`：核心代码位置、模块职责、入口脚本。
- `DOCS_MAP.md`：文档关系和阅读路线。

## 10_distilled

用途：放“蒸馏后的稳定知识”，不是原始流水账。

适合内容：

- 系统关系总结。
- 玩法规则抽象。
- 数据流和状态流总结。
- 从历史会话中提炼出的关键约束。

命名建议：

- `DISTILLED_<topic>.md`
- `DISTILLED_SYSTEM_OVERVIEW.md`

## 20_project

用途：正式项目文档。

建议二级分类可先按文件命名管理，文档多了再拆子目录：

- `GAMEPLAY_<topic>.md`
- `ARCHITECTURE_<topic>.md`
- `DATA_<topic>.md`
- `UI_<topic>.md`
- `RESOURCE_<topic>.md`
- `PROCESS_<topic>.md`

## 30_plans

用途：任何代码改动前必须写入的分析与计划。

计划文件必须包含：

- 目标。
- 已读取的 Markdown 上下文。
- 相关代码分析。
- 涉及文件。
- 改动步骤。
- 验证方案。
- 风险和回滚思路。
- 等待用户确认的状态。

命名建议：

- `PLAN_YYYY-MM-DD_<topic>.md`

## 40_sessions

用途：会话总结和交接。

总结文件必须包含：

- 本次目标。
- 读取的关键上下文。
- 修改过的文件。
- 验证结果。
- 未完成事项。
- 后续建议。

命名建议：

- `SESSION_SUMMARY_YYYY-MM-DD_<topic>.md`

## 50_backups

用途：保存修改前的重要文件内容，方便后续检查。

规则：

- Markdown 文件可直接备份为 `.md`。
- 代码文件备份应保存为 Markdown 代码块或 `.txt`，不要在 `Assets` 下创建 `.cs` 备份，避免 Unity 编译。
- 文件名包含日期、来源文件和用途。

命名建议：

- `BACKUP_YYYY-MM-DD_<source>_<topic>.md`

## 60_decisions

用途：记录重要决策，尤其是会影响后续实现方式的技术、玩法、架构选择。

命名建议：

- `ADR_YYYY-MM-DD_<topic>.md`

每条决策建议包含：

- 背景。
- 决策。
- 备选方案。
- 影响范围。
- 后续检查点。

## 90_archive

用途：归档过期、废弃、已合并或仅供追溯的旧文档。

规则：

- 不直接删除仍可能有历史价值的文档，优先移动到归档。
- 归档文件顶部注明归档原因和日期。
