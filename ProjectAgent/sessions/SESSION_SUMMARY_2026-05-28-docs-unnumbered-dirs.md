# Session Summary: docs unnumbered dirs

## 本次目标

- 按用户要求去掉 docs 新分类目录名前面的编号。
- 同步更新项目规则、入口说明、结构说明、索引和会话记录中的当前路径引用。

## 读取的关键上下文

- `Assets/docs` 当前目录树。
- `Assets/docs/index/DOCS_MAP.md` 与 `Assets/docs/index/PROJECT_INDEX.md`。
- `AGENTS.md` 中关于 docs 固定目录的规则。

## 修改过的文件

- 目录改名并同步移动目录 `.meta`：
  - `00_index` -> `index`
  - `10_distilled` -> `distilled`
  - `20_project` -> `project`
  - `30_plans` -> `plans`
  - `40_sessions` -> `sessions`
  - `50_backups` -> `backups`
  - `60_decisions` -> `decisions`
  - `90_archive` -> `archive`
- 更新 `AGENTS.md`、`Assets/docs/README.md`、`Assets/docs/STRUCTURE.md`、`Assets/docs/index/DOCS_MAP.md`、`Assets/docs/index/PROJECT_INDEX.md` 及非备份类 Markdown 中的当前路径引用。
- 新增修改前备份到 `Assets/docs/backups`。

## 验证结果

- 已用 `rg` 检查非 `backups` 目录中的旧编号路径引用，并进行同步替换。
- 已保留 `backups` 下历史备份原文，不回写旧备份内容。

## 未完成事项

- 未运行 Unity Editor 编译；本次仅涉及 Markdown、目录和 `.meta` 移动。
- 旧空目录本体此前受权限审批超时影响，可能仍在本地文件系统中残留；本次 `50_backups` 空目录也因 `Remove-Item` 审批超时未能删除，但不再包含 Markdown 或 `.meta`。

## 后续建议

- 后续所有 docs 路径统一使用 `index`、`distilled`、`project`、`plans`、`sessions`、`backups`、`decisions`、`archive`。
