# Session Summary - 2026-05-28 Docs Structure

## 本次目标

- 响应用户要求：除根目录 `AGENTS.md` 外，不在 `Assets/docs` 外保留 Markdown 文档。
- 设计并建立 `Assets/docs` 下的固定文档分类结构。

## 关键上下文

- 用户明确要求：所有 Markdown 内容放入 `D:\Project\CardGame_2D\Assets\docs`，外部不要留任何 Markdown，根目录 `AGENTS.md` 除外。
- 文档结构需要支持蒸馏知识、正式项目文档、代码改动计划、会话总结、备份和后续检查。
- 因为 `Assets` 目录下的 `.cs` 文件可能被 Unity 编译，代码备份不应以可编译脚本扩展名保存。

## 修改文件

- `AGENTS.md`：收紧 Markdown 文档目录规则，并写入 `Assets/docs` 固定分类结构。
- `Assets/docs/README.md`：新增文档入口。
- `Assets/docs/STRUCTURE.md`：新增目录结构、用途和命名规范。
- `Assets/docs/00_index/README.md`
- `Assets/docs/10_distilled/README.md`
- `Assets/docs/20_project/README.md`
- `Assets/docs/30_plans/README.md`
- `Assets/docs/40_sessions/README.md`
- `Assets/docs/50_backups/README.md`
- `Assets/docs/60_decisions/README.md`
- `Assets/docs/90_archive/README.md`
- `Assets/docs/50_backups/AGENTS.md.backup-2026-05-28-docs-structure.md`

## 验证结果

- `apply_patch` 成功更新 `AGENTS.md`、新增文档结构文件。
- `apply_patch` 成功将旧 Markdown 文件整理到 `Assets/docs/40_sessions` 和 `Assets/docs/50_backups`。
- 已尝试用 PowerShell 扫描 `.md` 文件分布，但普通执行仍遇到 Windows 沙盒初始化失败。
- 已按权限流程请求只读扫描升级权限，但自动审核超时；因此尚未完成 shell 层面的全仓库 Markdown 分布复查。

## 后续建议

- 下一步可补 `Assets/docs/00_index/PROJECT_INDEX.md`、`CODE_INDEX.md` 和 `DOCS_MAP.md`。
- 等 shell 可用后，建议扫描确认除根目录 `AGENTS.md` 外没有其他 `Assets/docs` 外的 `.md` 文件。
