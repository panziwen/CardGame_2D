# CardGame_2D Docs

`Assets/docs` 是本项目除根目录 `AGENTS.md` 外唯一的 Markdown 文档目录。

## 阅读顺序

1. 根目录 `AGENTS.md`：会话入口规则。
2. `Assets/docs/README.md`：文档入口。
3. `Assets/docs/STRUCTURE.md`：目录结构和命名规范。
4. `Assets/docs/index`：项目索引、代码索引、文档地图。
5. 按任务读取 `project`、`plans`、`sessions`、`decisions`。

## 目录分类

| 目录 | 用途 |
| --- | --- |
| `index` | 总索引、代码索引、文档地图、快速入口 |
| `project` | 正式项目文档，例如玩法、架构、数据、UI、资源、流程说明 |
| `plans` | 代码改动前的分析计划、待确认方案、实施计划 |
| `sessions` | 会话总结、交接记录、未完成事项 |
| `backups` | 修改前备份 |
| `decisions` | 重要技术、玩法、架构决策记录 |
| `archive` | 过期、废弃、已合并或仅供追溯的旧文档 |

## 基本规则

- 不在 `Assets/docs` 以外新增 Markdown 文档，根目录 `AGENTS.md` 除外。
- 代码改动前的计划统一放入 `plans`，等待用户确认后才能实施。
- 会话总结统一放入 `sessions`。
- 修改前备份统一放入 `backups`。
- 代码备份不要以 `.cs` 等可被 Unity 编译的扩展名放在 `Assets` 下；需要保存代码内容时，用 Markdown 代码块或安全文本记录。
