# Migration Note

- Source: root `SESSION_SUMMARY_2026-05-28.md`
- Moved: 2026-05-28
- Reason: Root directory should keep only `AGENTS.md`; all other Markdown belongs in `Assets/docs`.

# Session Summary - 2026-05-28

## 本次目标

- 创建并优化项目级 `AGENTS.md` 协作规则。
- 根据用户补充要求，加入代码改动前置计划、Markdown 同步、会话备份与总结规则。

## 关键上下文

- 当前项目根目录：`D:\Project\CardGame_2D`。
- 用户希望每个会话都能读取稳定规则，并方便后续检查和接手。
- 当前环境的 PowerShell/Node 读取命令遇到 Windows 沙盒初始化失败，因此主要通过 `apply_patch` 完成文件写入。

## 修改文件

- `AGENTS.md`：新增强制代码改动前置流程、Markdown 同步要求、会话备份与总结要求。
- `AGENTS.md.backup-2026-05-28.md`：保存补充规则前的 `AGENTS.md` 版本。
- `SESSION_SUMMARY_2026-05-28.md`：记录本次会话总结。

## 验证结果

- `apply_patch` 成功新增备份文件、更新 `AGENTS.md`、新增本总结文件。
- 尚未通过 shell 命令回读验证，原因是当前 shell/Node 工具受 Windows 沙盒初始化失败影响。

## 后续建议

- 后续凡涉及代码修改，应先基于 Markdown 索引和代码分析生成计划 Markdown，等待用户确认后再实施。
- 可以进一步建立固定目录，例如 `Docs/AI/Plans`、`Docs/AI/Summaries`、`Docs/AI/Backups`，用于集中管理计划、总结和备份。
