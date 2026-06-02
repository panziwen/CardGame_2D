# PLAN 2026-05-28 AGENTS Simplify

## 目标

精简根目录 `AGENTS.md`，让它只承担 AI agent 会话入口规则职责，保留必须遵守的硬约束、流程和安全边界，移除或下沉项目介绍、风格偏好、泛化开发建议等内容。

## 已读取的 Markdown 上下文

- `AGENTS.md`
- `Assets/docs/README.md`
- `Assets/docs/STRUCTURE.md`
- `Assets/docs/index/README.md`
- `Assets/docs/index/DOCS_MAP.md`
- `Assets/docs/index/PROJECT_INDEX.md`
- `Assets/docs/distilled/README.md`
- `Assets/docs/project/README.md`
- `Assets/docs/sessions/README.md`

## 当前分析

当前 `AGENTS.md` 的问题不是规则错误，而是入口规则过载：

- “沟通语言”“工作方式”“文档目录”“代码改动前置流程”“备份与总结”“Git 与文件安全”“依赖与联网”属于硬约束，适合保留在根入口。
- “Unity / C# 约定”“资源与表现”“测试与验证”中有一部分是项目开发参考，不一定需要每次完整塞进入口规则。
- “这是一个 2D 卡牌游戏项目”“玩法规则、卡牌数据、数值配置优先用可扩展的数据结构表达”等内容更像项目知识，应由 `Assets/docs/project` 或后续 `distilled` 承载。
- 交付标准可压缩为最终回复必须包含的三项，不需要展开为项目介绍式说明。

本次不涉及 C# 代码、Unity 场景、Prefab、ScriptableObject 或资源引用。

## 涉及文件

预计修改：

- `AGENTS.md`
- `Assets/docs/sessions/SESSION_SUMMARY_2026-05-28-agents-simplify.md`

预计新增备份：

- `Assets/docs/backups/BACKUP_2026-05-28_AGENTS_before_simplify.md`

视实际改动可能同步检查但不一定修改：

- `Assets/docs/README.md`
- `Assets/docs/STRUCTURE.md`
- `Assets/docs/index/DOCS_MAP.md`
- `Assets/docs/index/PROJECT_INDEX.md`

## 拟定改动步骤

1. 备份当前 `AGENTS.md` 到 `Assets/docs/backups`。
2. 将 `AGENTS.md` 重写为更短的规则入口，建议保留以下章节：
   - 基本原则
   - 沟通
   - 文档目录
   - 改动前流程
   - 备份与总结
   - 文件与 Git 安全
   - 依赖与联网
   - 验证与交付
3. 从 `AGENTS.md` 移除或压缩项目介绍式内容：
   - 详细 Unity/C# 风格说明。
   - 资源与表现的具体偏好。
   - 泛化测试建议。
   - 重复的“优先沿用项目风格”等长句。
4. 检查 `Assets/docs` 相关索引是否需要同步。如果仅精简入口规则且没有移动文档，预计不需要更新索引。
5. 写入本次会话总结，记录目标、读取上下文、改动文件、验证和未完成事项。

## 验证方案

- 读取修改后的 `AGENTS.md`，确认：
  - 仍包含文档目录、计划、备份、总结、安全、依赖、验证等硬约束。
  - 不再包含长篇项目介绍或可下沉的开发常识。
  - 没有破坏 Markdown 结构。
- 使用文件列表检查本次没有在 `Assets/docs` 外新增 Markdown。
- 不运行 Unity 编译；本次只改 Markdown 规则文件，不涉及代码或资源。

## 风险说明

- 风险：过度精简可能让后续 agent 少读到 Unity/C# 或 UI 风格提示。
- 控制方式：根入口保留“需要项目知识时读取 `Assets/docs/index`、`distilled`、`project`”的要求，把项目知识放回文档体系，而不是放在入口规则里。
- 回滚方式：使用本次新增的 `backups` 备份恢复 `AGENTS.md`。

## 状态

用户已确认，`AGENTS.md` 精简已实施。
