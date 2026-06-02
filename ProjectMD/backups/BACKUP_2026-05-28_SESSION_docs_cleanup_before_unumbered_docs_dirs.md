# Session Summary: docs cleanup

## 本次目标

- 整理 `Assets/docs` 中未位于固定分类目录内的 Markdown。
- 保留 `Assets/docs/README.md` 与 `Assets/docs/STRUCTURE.md` 作为允许存在于根部的入口文档。
- 用户后续确认旧目录可以删除后，继续清理旧目录资源。

## 读取的关键上下文

- `AGENTS.md`：确认 docs 固定分类目录与 Markdown 管理规则。
- `Assets/docs/README.md`：确认阅读入口和目录分类说明。
- `Assets/docs/STRUCTURE.md`：确认顶层结构允许 `README.md`、`STRUCTURE.md` 与固定分类目录。
- `Assets/docs/00_index/DOCS_MAP.md`、`Assets/docs/00_index/PROJECT_INDEX.md`：确认旧目录尚未完成全量迁移。

## 修改过的文件

- 将 `Assets/docs/release-plan.md` 移动为 `Assets/docs/20_project/PROCESS_RELEASE_PLAN.md`。
- 将 `Assets/docs/sales-estimate.md` 移动为 `Assets/docs/20_project/PROJECT_SALES_ESTIMATE.md`。
- 将旧目录 `ai`、`architecture`、`bugs`、`core`、`Design`、`gameplay`、`infra` 下的 Markdown 统一移动到 `Assets/docs/20_project`，并按主题增加 `AI_`、`ARCHITECTURE_`、`BUG_`、`CORE_`、`DESIGN_`、`GAMEPLAY_`、`INFRA_` 前缀。
- 同步移动所有对应 `.md.meta` 文件，保留 Unity 资源 GUID。
- 用户确认后，删除旧目录对应 `.meta` 文件：`ai.meta`、`architecture.meta`、`bugs.meta`、`core.meta`、`Design.meta`、`gameplay.meta`、`infra.meta`、`infra/pool.meta`。
- 更新 `Assets/docs/00_index/DOCS_MAP.md`，登记迁移后的真实文档位置和旧目录清理状态。
- 更新 `Assets/docs/00_index/PROJECT_INDEX.md`，补充 `20_project` 快速入口。
- 新增备份：
  - `Assets/docs/50_backups/BACKUP_2026-05-28_DOCS_MAP_before_docs_cleanup.md`
  - `Assets/docs/50_backups/BACKUP_2026-05-28_PROJECT_INDEX_before_docs_cleanup.md`

## 验证结果

- 使用 `rg --files -g "*.md" Assets/docs` 扫描确认：除允许的 `Assets/docs/README.md` 和 `Assets/docs/STRUCTURE.md` 外，所有 Markdown 均位于固定分类目录内。
- 已确认 `Assets/docs/20_project` 下包含迁移后的 32 个业务文档和目录说明文档。
- 已确认旧目录内无 Markdown 文件。

## 未完成事项

- 物理空目录 `ai`、`architecture`、`bugs`、`core`、`Design`、`gameplay`、`infra` 仍可能留在本地文件系统中；`Remove-Item` / `rmdir` 删除命令被审批层超时阻止，未能由本会话完成目录本体删除。
- 未运行 Unity Editor 编译；本次仅涉及 Markdown 和 `.meta` 文件移动/删除。

## 后续建议

- 后续可逐步将 `20_project` 中的历史设计/实现文档蒸馏到 `10_distilled`。
- 如工具权限恢复，可删除上述本地空目录本体。
