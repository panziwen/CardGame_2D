# PLAN 2026-06-01 Script Optimization Pass 2

## 状态

等待用户确认。确认前只做分析和计划，不修改代码。

## 目标

在不改玩法数值、不改 Prefab/Scene/ScriptableObject 资产引用的前提下，做第二轮低风险脚本优化：

- 修复 `DiceAttribute.GetFaceSkill()` 中因乱码注释/括号位置导致的骰面技能分配流程异常。
- 清理仍残留在运行时代码里的乱码注释，降低维护成本。
- 将高频普通 `Debug.Log` 收敛到已有 debug 开关或轻量运行时日志入口，保留 warning/error。
- 对 `TestMono` 调试面板做 debug-only 保护，避免非调试模式误触发存档读写。

## 已读取的 Markdown 上下文

- `Assets/docs/README.md`
- `Assets/docs/STRUCTURE.md`
- `Assets/docs/index/README.md`
- `Assets/docs/index/PROJECT_INDEX.md`
- `Assets/docs/index/DOCS_MAP.md`
- `Assets/docs/plans/PLAN_2026-05-29_code-cleanup-audit.md`
- `Assets/docs/sessions/SESSION_SUMMARY_2026-05-29-code-cleanup.md`
- `Assets/docs/project/ARCHITECTURE_OVERVIEW.md`
- `Assets/docs/project/CORE_SYSTEMS.md`
- `Assets/docs/project/INFRA_TESTING.md`
- `Assets/docs/project/INFRA_EDITOR_TOOLS.md`
- `Assets/docs/project/GAMEPLAY_EVENT_POOL.md`
- `Assets/docs/project/GAMEPLAY_SKILL_SYSTEM.md`
- `Assets/docs/project/GAMEPLAY_DATA_MODEL.md`
- `Assets/docs/project/CORE_TURN_FLOW.md`

## 相关代码分析

### P1：骰面技能分配流程疑似被乱码注释破坏

文件：`Assets/Script/System/DiceSystem/DiceAttribute.cs`

发现：

- `GetFaceSkill()` 第 245 行附近的 `else if (MisfortuneImmunityRate)` 分支后，后续“调整面数、计算 neutral、抽取技能池、初始化骰面”的核心逻辑被缩进在该分支内。
- 第 250 行乱码注释末尾出现看似应为代码的 `}`，但它位于注释内，不会结束分支。
- 结果是：只有 `MisfortuneImmunityRate` 分支命中时，后续骰面技能才会分配；多数普通掷骰初始化路径可能不会执行技能分配。
- 同一分支中 `immuneNum` 当前未被使用，说明这里至少存在未完成或被破坏的逻辑。

拟处理：

- 恢复 `GetFaceSkill()` 的控制流，让面数调整、destiny bias、技能池抽取和 `DiceFace.InitData()` 在所有正常路径执行。
- 仅做最小行为修复：将 `MisfortuneImmunityRate` 命中时的一部分 bad face 转为 neutral face，使用已有 `immuneNum` 意图；不改基础概率、技能池、章节过滤或 destiny 权重。
- 同步清理该方法内明显乱码注释，改成简短英文注释。

### P2：乱码注释仍集中在运行时技能/Buff/输入工具中

文件：

- `Assets/Script/System/SkillSystem/Buff.cs`
- `Assets/Script/System/SkillSystem/BuffManager.cs`
- `Assets/Script/System/SkillSystem/BuffSkill.cs`
- `Assets/Script/System/SkillSystem/CharacterSkill.cs`
- `Assets/Script/System/Input2DRaycastController.cs`
- `Assets/Script/Tool/CSharpExpandUnityApi.cs`

发现：

- 这些文件存在大量 `鎸 / 鐨 / 璧 / 锟` 等乱码注释。
- 多数乱码在注释和 XML summary 中，不应影响编译，但会显著降低维护效率。
- `CSharpExpandUnityApi.cs` 中还有一段已整体注释的旧 Editor 菜单代码，包含乱码和旧 `ComponentUtility/EditorUtility` 片段。

拟处理：

- 不猜测原中文细节；能从代码确定含义的注释改成简短英文。
- 无维护价值的乱码注释直接删除。
- 不改方法签名、不改字段名、不改序列化字段。

### P2：运行时普通日志噪音偏多

代表文件：

- `Assets/Script/System/SkillSystem/DiceSkill.cs`
- `Assets/Script/System/SkillSystem/CharacterSkill.cs`
- `Assets/Script/System/SkillSystem/MagicCard.cs`
- `Assets/Script/System/DiceSystem/DiceAttribute.cs`
- `Assets/Script/Tool/Test/TestMono.cs`

发现：

- `DiceSkill` 默认 `Init/Effect/Unload` 每次都会 `Debug.Log`，属于高频生命周期日志。
- `CharacterSkill` / `MagicCard` 的沉默提示属于普通信息日志，非 warning/error。
- 项目已有 `GameManager.IsDebugMode`，由 `Assets/Debug.txt` 控制；部分调试工具已按此开关启用。

拟处理：

- 新增或复用轻量日志入口，例如 `RuntimeLog.Debug(message)`，普通信息日志仅在 `GameManager.IsDebugMode` 为 true 时输出。
- 只迁移明确是调试/生命周期类的普通 `Debug.Log`，保留 `Debug.LogWarning`、`Debug.LogError`、回归/指标日志和现有 `EnableRoundMetricsLog` 控制的日志。
- 不在本轮批量改动 `AISystem.cs`、`GameFlow.cs`、`DataStream.cs` 等超大文件，避免一次性风险过大。

### P2：`TestMono` 仍是运行时调试入口

文件：`Assets/Script/Tool/Test/TestMono.cs`

发现：

- `GameManager.debug` 通过 `GameManager.IsDebugMode` 控制其 GameObject 激活。
- `TestMono` 包含 `SaveData()` / `LoadData()` Odin 按钮和 Proxima 字段。
- 该类仍位于运行时目录，直接移动到 Editor 会破坏 `GameManager` 的序列化引用，因此本轮不移动。

拟处理：

- 在 `TestMono` 的操作方法内增加 `GameManager.IsDebugMode` 保护。
- 保留类、路径、`.meta`、字段和序列化引用。

## 涉及文件

计划修改代码文件：

- `Assets/Script/System/DiceSystem/DiceAttribute.cs`
- `Assets/Script/System/SkillSystem/Buff.cs`
- `Assets/Script/System/SkillSystem/BuffManager.cs`
- `Assets/Script/System/SkillSystem/BuffSkill.cs`
- `Assets/Script/System/SkillSystem/CharacterSkill.cs`
- `Assets/Script/System/SkillSystem/DiceSkill.cs`
- `Assets/Script/System/SkillSystem/MagicCard.cs`
- `Assets/Script/System/Input2DRaycastController.cs`
- `Assets/Script/Tool/CSharpExpandUnityApi.cs`
- `Assets/Script/Tool/Test/TestMono.cs`

可能新增代码文件：

- `Assets/Script/Tool/RuntimeLog.cs`

计划同步/新增文档：

- `Assets/docs/sessions/SESSION_SUMMARY_2026-06-01_script-optimization-pass2.md`
- 必要时同步 `Assets/docs/index/DOCS_MAP.md`、`Assets/docs/index/PROJECT_INDEX.md` 或相关 project 文档。

计划先备份的重要文件：

- 上述计划修改的 C# 文件，备份到 `Assets/docs/backups`，以 Markdown 代码块保存，避免 Unity 编译脚本副本。
- 若同步修改索引/项目 Markdown，也先备份对应 Markdown。

## 改动步骤

1. 为即将修改的 C# 文件创建 Markdown 备份。
2. 修复 `DiceAttribute.GetFaceSkill()` 控制流：
   - 恢复通用技能分配逻辑到 `MisfortuneImmunityRate` 分支之外。
   - 使用 `immuneNum` 将部分 bad face 转为 neutral face，保留现有概率来源。
   - 清理该方法附近乱码注释。
3. 清理 `Buff`、`BuffManager`、`BuffSkill`、`CharacterSkill`、`Input2DRaycastController`、`CSharpExpandUnityApi` 中明显乱码注释。
4. 增加轻量 debug 日志入口，并把小范围高频生命周期普通日志改为 debug-only。
5. 给 `TestMono` 的调试操作加 `GameManager.IsDebugMode` 保护。
6. 做静态验证和引用检查。
7. 根据实际改动写会话总结，并判断是否需要同步索引/项目文档。

## 验证方案

静态检查：

- `rg -n "閿|锟|鎸|鐨|璧|涓|瀛|鏁|浣|寮" Assets/Script -g "*.cs"`：确认本轮目标文件乱码明显减少。
- `rg -n "Debug\\.Log\\(" Assets/Script/System/SkillSystem Assets/Script/System/DiceSystem Assets/Script/Tool -g "*.cs"`：确认目标范围的普通日志已收敛。
- `rg -n "RuntimeLog|GameManager\\.IsDebugMode" Assets/Script -g "*.cs"`：确认 debug-only 日志/调试入口保护存在。
- `rg -n "GetFaceSkill|immuneNum|InitData\\(" Assets/Script/System/DiceSystem/DiceAttribute.cs`：复核骰面初始化路径。

编译/运行验证：

- 若本机可用 `dotnet` / `MSBuild` / `Unity.exe`，运行最小编译或 Unity CLI PlayMode 验证。
- 若仍不可用，说明无法运行编译验证，并保留“需用户在 Unity Editor 打开项目确认编译和掷骰流程”的风险。

建议手工验证：

- 在 Unity 中进入一局，确认玩家/NPC 骰子能正常显示技能面并可触发骰子技能。
- 分别测试普通骰子、`MisfortuneImmunityRate` 角色/技能、`ConvertBadToGood`、`ForceNextDiceBad` 场景。

## 风险和回滚思路

- `DiceAttribute.GetFaceSkill()` 修复会影响骰面技能实际分配，是本轮最高风险点；但当前代码疑似已破坏主流程，修复必要性较高。
- `MisfortuneImmunityRate` 的 bad-to-neutral 处理属于小幅行为修正；如用户希望绝对只修控制流，可在执行前改成仅恢复括号、不调整 bad face 数量。
- 新增日志 helper 可能需要避免与已有类名冲突；命名会先用项目未出现的 `RuntimeLog`。
- 不移动 `TestMono`，避免 Unity 序列化引用断裂。
- 如出现问题，按 `Assets/docs/backups` 中的备份恢复对应文件内容。

## 等待确认

请用户确认是否按此计划执行。确认后再开始备份和代码修改。
