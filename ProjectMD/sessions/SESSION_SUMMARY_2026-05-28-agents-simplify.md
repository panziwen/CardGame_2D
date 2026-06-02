# SESSION SUMMARY 2026-05-28 AGENTS Simplify

## 本次目标

根据用户反馈“约束太繁杂，约束不应该存在项目介绍之类的内容”，精简根目录 `AGENTS.md`，让它只保留 AI agent 协作硬约束和必要流程。

## 读取的关键上下文

- `AGENTS.md`
- `Assets/docs/README.md`
- `Assets/docs/STRUCTURE.md`
- `Assets/docs/index/README.md`
- `Assets/docs/index/DOCS_MAP.md`
- `Assets/docs/index/PROJECT_INDEX.md`
- `Assets/docs/distilled/README.md`
- `Assets/docs/project/README.md`
- `Assets/docs/sessions/README.md`
- `Assets/docs/plans/PLAN_2026-05-28_agents-simplify.md`

## 修改过的文件

- `AGENTS.md`
- `Assets/docs/plans/PLAN_2026-05-28_agents-simplify.md`
- `Assets/docs/index/DOCS_MAP.md`
- `Assets/docs/sessions/SESSION_SUMMARY_2026-05-28-agents-simplify.md`

## 备份

- `Assets/docs/backups/BACKUP_2026-05-28_AGENTS_before_simplify.md`
- 仓库中也已有 `Assets/docs/backups/2026-05-28_agents_before_simplify.md`

## 主要结果

- 根目录 `AGENTS.md` 已从项目百科式规则压缩为硬约束入口。
- 保留了中文沟通、先读上下文、改动前计划、备份总结、Markdown 同步、文件/Git 安全、依赖联网、验证交付等关键规则。
- 移除了详细 Unity/C# 风格、资源表现、泛化测试建议等项目介绍或开发参考内容。
- 同步适配当前 docs 无编号目录结构：`index`、`distilled`、`project`、`plans`、`sessions`、`backups`、`decisions`、`archive`。

## 验证结果

- 已读取修改后的 `AGENTS.md`，确认 Markdown 结构正常。
- 已检查 `Assets/docs` 当前目录结构，确认本次新增 Markdown 均位于 `Assets/docs` 下。
- 未运行 Unity 编译；本次只修改 Markdown 规则和文档索引，不涉及 C#、场景、Prefab、ScriptableObject 或资源引用。

## 未完成事项

- 无。

## 后续建议

- 后续如果需要保留 Unity/C#、UI 或资源规范，建议沉淀到 `Assets/docs/project` 或 `Assets/docs/distilled`，不要再塞回根目录 `AGENTS.md`。
