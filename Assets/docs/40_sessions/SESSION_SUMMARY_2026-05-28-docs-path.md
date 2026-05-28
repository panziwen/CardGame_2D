# Migration Note

- Source: `Assets/docs/SESSION_SUMMARY_2026-05-28-docs-path.md`
- Moved: 2026-05-28
- Reason: Session summaries now live in `Assets/docs/40_sessions`.

# Session Summary - 2026-05-28 Docs Path

## 本次目标

- 将用户指定的 Markdown 文档统一目录 `D:\Project\CardGame_2D\Assets\docs` 写入项目协作规则。
- 从本次开始，将会话备份与总结放入 `Assets/docs`。

## 关键上下文

- 根目录 `AGENTS.md` 仍作为每个会话优先读取的入口规则文件保留。
- 除 `AGENTS.md` 外，计划、索引、设计说明、会话总结、备份、变更记录等 Markdown 项目文档应统一放入 `Assets/docs`。

## 修改文件

- `AGENTS.md`：新增“项目文档目录”规则，并把代码计划、Markdown 同步、会话备份与总结的输出位置指向 `Assets/docs`。
- `Assets/docs/AGENTS.md.backup-2026-05-28-docs-path.md`：保存本次修改前的 `AGENTS.md` 内容。
- `Assets/docs/SESSION_SUMMARY_2026-05-28-docs-path.md`：记录本次修改总结。

## 验证结果

- `apply_patch` 成功写入本次修改。
- 尚未通过 shell 回读验证，原因是当前 PowerShell/Node 工具此前受 Windows 沙盒初始化失败影响。

## 后续建议

- 后续代码改动计划文件建议命名为 `Assets/docs/PLAN_YYYY-MM-DD_<topic>.md`。
- 后续会话总结建议命名为 `Assets/docs/SESSION_SUMMARY_YYYY-MM-DD_<topic>.md`。
- 如需整理已有根目录 Markdown，可在用户确认后迁移到 `Assets/docs`。
