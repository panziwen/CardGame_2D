# Plan - Docs Legacy Classification

## 目标

- 将 `Assets/docs` 下已有旧 Markdown 文档和旧目录统一整理到固定分类结构中。
- 根目录除 `AGENTS.md` 外不保留 Markdown，`Assets/docs` 下不保留未分类旧目录。

## 当前问题

- 用户指出当前分类未完成，`Assets/docs` 下仍有旧目录和旧 Markdown，例如 `ai`、`architecture` 等。
- 当前 PowerShell、Node 和只读升级扫描均无法读取目录树，错误集中在 Windows 沙盒初始化或审批超时。
- 因缺少真实文件清单，不能安全批量迁移，避免把历史文档放错分类或覆盖同名文件。

## 需要读取的上下文

- `Assets/docs/README.md`
- `Assets/docs/STRUCTURE.md`
- `Assets/docs/00_index/DOCS_MAP.md`
- `Assets/docs` 的完整目录树和 Markdown 文件清单

## 拟定分类规则

- AI 协作、会话、提示词、代理规则相关：优先进入 `40_sessions`、`10_distilled` 或 `50_backups`，按内容判断。
- 架构相关：进入 `20_project`，文件名建议使用 `ARCHITECTURE_<topic>.md`。
- 玩法规则相关：进入 `20_project`，文件名建议使用 `GAMEPLAY_<topic>.md`。
- 数据结构、配置、资源路径相关：进入 `20_project`，文件名建议使用 `DATA_`、`RESOURCE_` 前缀。
- 从旧文档中提炼出的稳定结论：进入 `10_distilled`。
- 已过期、重复、被新文档吸收的内容：进入 `90_archive`，顶部注明归档原因。
- 修改前或历史备份：进入 `50_backups`。

## 执行步骤

1. 获取 `Assets/docs` 完整目录树。
2. 逐个读取旧目录中的 Markdown，按内容判断分类。
3. 移动文件到目标目录，必要时重命名为规范前缀。
4. 对重复或过期文档，移动到 `90_archive` 并注明原因。
5. 更新 `Assets/docs/00_index/DOCS_MAP.md`。
6. 更新本次会话总结。
7. 最后扫描确认 `Assets/docs` 下没有未分类旧目录，项目根目录除 `AGENTS.md` 外没有 Markdown。

## 等待项

- 需要可用的文件树扫描，或用户提供 `Assets/docs` 目录树。

## 可用命令

如果用户能在本机终端运行，可提供以下输出：

```powershell
Get-ChildItem -Path Assets\docs -Recurse -Filter *.md | Select-Object -ExpandProperty FullName
```

或：

```cmd
dir /s /b Assets\docs\*.md
```
