# SESSION SUMMARY 2026-05-29 Playability Revenue Evaluation

## 本次目标

根据用户要求，基于当前项目状态新建一份可玩性与收益预估对比评估，并与既有 `PROCESS_RELEASE_PLAN.md`、`PROJECT_SALES_ESTIMATE.md` 的判断做可信度对照。

## 读取的关键上下文

- `Assets/docs/README.md`
- `Assets/docs/STRUCTURE.md`
- `Assets/docs/index/PROJECT_INDEX.md`
- `Assets/docs/index/DOCS_MAP.md`
- `Assets/docs/project/PROCESS_RELEASE_PLAN.md`
- `Assets/docs/project/PROJECT_SALES_ESTIMATE.md`
- `Assets/docs/project/INFRA_TESTING.md`
- `Assets/docs/project/GAMEPLAY_RULE_MODIFIER.md`
- `Assets/docs/project/GAMEPLAY_GAME_MODES.md`
- `Assets/Script/System/RuleModifier/RuleModifierManager.cs`
- `ProjectSettings/EditorBuildSettings.asset`
- `Assets/Resources/DataSet/AllGameUseDataSet.asset`

## 修改过的文件

- `Assets/docs/project/PROJECT_PLAYABILITY_REVENUE_EVALUATION_COMPARISON.md`
- `Assets/docs/project/PROJECT_PLAYABILITY_REVENUE_EVALUATION_COMPARISON.md.meta`
- `Assets/docs/index/PROJECT_INDEX.md`
- `Assets/docs/index/DOCS_MAP.md`
- `Assets/docs/sessions/SESSION_SUMMARY_2026-05-29-playability-revenue-evaluation.md`
- `Assets/docs/sessions/SESSION_SUMMARY_2026-05-29-playability-revenue-evaluation.md.meta`
- `Assets/docs/backups/BACKUP_2026-05-29_PROJECT_INDEX_before_playability_revenue_evaluation.md`
- `Assets/docs/backups/BACKUP_2026-05-29_PROJECT_INDEX_before_playability_revenue_evaluation.md.meta`
- `Assets/docs/backups/BACKUP_2026-05-29_DOCS_MAP_before_playability_revenue_evaluation.md`
- `Assets/docs/backups/BACKUP_2026-05-29_DOCS_MAP_before_playability_revenue_evaluation.md.meta`

## 验证结果

- `dotnet build CardGame_2D.sln --no-restore` 结果为 0 error / 24 warning。
- `rg -n "m_Script: \{fileID: 0\}" Assets/Scenes Assets/Resources/Prefab Assets/Resources/DataSet` 未发现明显丢脚本引用。
- `rg --files Assets/Resources/Rules` 只返回 `Assets/Resources/Rules/Test.meta`，未发现规则 `.asset`。
- `Tools/RunStaticSuite.ps1 -Mode Core` 在当前 PowerShell 环境因 `Path/PATH` 重复键问题未能启动 Unity 回归；直接 Unity 调用未生成指定 log，因此没有取得可声明通过的回归结果。

## 主要结论

- 原可玩性评估中“代码链路大概率可跑”的判断有较强依据。
- 原收益评估中“保守 5,000-15,000 套”应调整为 Demo 验证后的目标，而不是当前默认预期。
- 当前更稳妥的默认商业预期为 1,000-5,000 套；通过完整 Demo 验证、规则内容落地和有效曝光后再上调。

## 未完成事项

- 尚未进行 Unity Editor 内人工完整通关验证。
- 尚未修复或确认 `RunStaticSuite.ps1` 在当前环境的启动问题。
- 尚未补齐实际 `RuleModifierSO` 规则资源。

## 后续建议

- 优先做 10 次 Title -> Showdown 手动验收。
- 先让规则词缀桌成为可玩内容，再把它作为收益预估的核心上调依据。
- Steam 页面、Demo 反馈、Wishlist 和 KOL 数据出现后，重新更新收益区间。
