# Docs Map

本文件记录当前 `Assets/docs` Markdown 文档的分类位置与用途。后续新增、移动或归档文档时，应同步更新本文件。

## 分类状态

- 当前文件尚未完成全量分类。
- 已登记内容主要是本次会话中新建或已知的文档。
- 用户已指出 `Assets/docs` 下仍存在旧目录和旧 Markdown，例如 `ai`、`architecture` 等，需要后续按真实文件树迁移到固定分类目录。
- 因当前终端工具无法完成目录扫描，本文件暂时不能作为全量 docs 清单。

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
| `Assets/docs/20_project/README.md` | 项目文档目录说明 | 说明本目录用于正式项目文档，例如玩法、架构、数据、UI、资源和流程 |

## 30_plans

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/30_plans/README.md` | 计划目录说明 | 说明代码改动前的分析计划必须放在本目录 |

## 40_sessions

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/40_sessions/README.md` | 会话目录说明 | 说明本目录用于会话总结、交接记录、未完成事项和后续建议 |
| `Assets/docs/40_sessions/SESSION_SUMMARY_2026-05-28-initial.md` | 会话总结 | 记录初始创建并优化 `AGENTS.md` 的会话 |
| `Assets/docs/40_sessions/SESSION_SUMMARY_2026-05-28-docs-path.md` | 会话总结 | 记录将 Markdown 统一目录指定为 `Assets/docs` 的会话 |
| `Assets/docs/40_sessions/SESSION_SUMMARY_2026-05-28-docs-structure.md` | 会话总结 | 记录设计并建立 docs 分类结构的会话 |
| `Assets/docs/40_sessions/SESSION_SUMMARY_2026-05-28-docs-classification.md` | 会话总结 | 记录当前 docs 文档分类登记的会话 |

## 50_backups

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/50_backups/README.md` | 备份目录说明 | 说明本目录用于修改前备份，并提醒避免在 `Assets` 下保存可编译脚本副本 |
| `Assets/docs/50_backups/AGENTS.md.backup-2026-05-28-root-initial.md` | 规则备份 | 保存最初 `AGENTS.md` 版本 |
| `Assets/docs/50_backups/AGENTS.md.backup-2026-05-28-docs-path.md` | 规则备份 | 保存加入 docs 路径规则前的 `AGENTS.md` 版本 |
| `Assets/docs/50_backups/AGENTS.md.backup-2026-05-28-docs-structure.md` | 规则备份 | 保存加入 docs 结构规则前的 `AGENTS.md` 版本 |

## 60_decisions

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/60_decisions/README.md` | 决策目录说明 | 说明本目录用于重要技术、玩法和架构决策记录 |

## 90_archive

| 文件 | 分类 | 用途 |
| --- | --- | --- |
| `Assets/docs/90_archive/README.md` | 归档目录说明 | 说明本目录用于过期、废弃、已合并或仅供追溯的旧文档 |

## 当前状态

- 本次会话新建或已知文档已按目录意图登记。
- 旧目录和历史 Markdown 尚未完成全量迁移与登记。
- 根目录除 `AGENTS.md` 外不应保留其他 Markdown。
- 因当前 PowerShell/Node 执行仍受 Windows 沙盒初始化失败影响，尚未完成 shell 层面的全仓库 `.md` 文件扫描；待工具恢复后需要复查并同步本文件。
