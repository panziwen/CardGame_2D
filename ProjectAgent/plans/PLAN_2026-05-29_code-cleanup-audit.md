# PLAN 2026-05-29 Code Cleanup Audit

## 状态

已执行第一轮低风险整理。未修改 Prefab、场景或 ScriptableObject。

## 目标

检查项目自有代码中的低质量/冗余/调试残留代码，先做一轮低风险优化，减少编译风险、日志噪音和维护负担。

## 已读取的 Markdown 上下文

- `Assets/docs/README.md`
- `Assets/docs/STRUCTURE.md`
- `Assets/docs/index/README.md`
- `Assets/docs/index/PROJECT_INDEX.md`
- `Assets/docs/index/DOCS_MAP.md`
- `Assets/docs/project/ARCHITECTURE_OVERVIEW.md`
- `Assets/docs/project/CORE_SYSTEMS.md`
- `Assets/docs/project/INFRA_TESTING.md`
- `Assets/docs/project/INFRA_EDITOR_TOOLS.md`
- `Assets/docs/sessions/SESSION_SUMMARY_2026-05-28-agents-simplify.md`

## 代码检查范围

优先检查项目自有代码：

- `Assets/Script`
- `Assets/DataBase`

明确不纳入本轮优化：

- `Assets/Plugins`
- `Assets/Samples`
- `Assets/TextMesh Pro/Examples & Extras`
- 自动生成代码 `Assets/DataBase/Generator.cs`

## 初步发现

### P1：运行时代码直接引用 `UnityEditor`

以下文件位于运行时代码目录，但文件顶部直接 `using UnityEditor`，其中部分仅在局部 `#if UNITY_EDITOR` 内使用。这会增加 Player Build 编译风险：

- `Assets/Script/Tool/CustomSingleton.cs`
- `Assets/Script/Tool/CSharpExpand.cs`
- `Assets/Script/OBJ/CharacterTable/CharacterTable.cs`
- `Assets/Script/OBJ/Card/CardCell.cs`
- `Assets/Script/System/StartupBootstrap.cs`
- `Assets/Script/System/RuleModifier/RuleModifierTestDataGenerator.cs`

优先处理方式：把 `using UnityEditor` 包进 `#if UNITY_EDITOR`，或把纯 Editor 工具移到 `Assets/Script/Editor`。

### P1：调试/测试脚本混在运行目录

- `Assets/Script/Tool/Test/TestMono.cs`
  - 被 `GameManager.debug` 引用。
  - 包含 Odin 按钮、Proxima 字段、手动 Save/Load、Coroutine 测试。
  - 更像调试面板，不应作为普通运行时代码长期存在。
- `Assets/Script/System/RuleModifier/RuleModifierTestDataGenerator.cs`
  - 内部是 Editor 菜单生成测试规则，但文件在 runtime system 目录，且直接 `using UnityEditor`。
- `Assets/Script/System/AudioSystem/AudioSystemExample.cs`
  - 大段示例类已注释，实际只保留 `AudioSystemRunner`。
  - 文件名与内容不匹配，但为避免 Unity 导入缓存或工程引用波动，本轮只删除示例注释并保留原路径。

### P2：编码损坏的注释和日志

大量 `锟斤拷`、`��` 出现在注释和 `Debug.Log` 文案中，集中在：

- `Assets/Script/System/SkillSystem/CharacterSkillLibrary.cs`
- `Assets/Script/System/SkillSystem/MagicCardLibrary.cs`
- `Assets/Script/Tool/CSharpExpand.cs`
- `Assets/Script/System/AudioSystem/AudioSystem.cs`
- `Assets/Script/System/AudioSystem/AudioSystemExample.cs`

优先处理方式：不猜测原中文含义；对日志改为稳定英文/结构化短句，对无价值损坏注释直接删除。

### P2：裸 `Debug.Log` 噪音偏多

运行时代码中存在大量普通 `Debug.Log`，其中不少是技能触发、AI 决策、下注过程的高频日志。代表文件：

- `Assets/Script/System/AISystem/AISystem.cs`
- `Assets/Script/System/SkillSystem/CharacterSkillLibrary.cs`
- `Assets/Script/System/SkillSystem/MagicCardLibrary.cs`
- `Assets/Script/System/SkillSystem/DiceSkillLibrary.cs`
- `Assets/Script/System/BettingSystem/BettingSystem.cs`
- `Assets/Script/System/DataStream/DataStream.cs`

优先处理方式：第一轮只清明显无意义或乱码日志；高频系统日志后续再统一接入 `GameManager.IsDebugMode` 或 `GameOperation` debug 开关，避免一次改动过大。

### P3：超大类需要后续专项拆分

以下文件行数较高，属于维护成本问题，但本轮不建议直接大拆：

- `Assets/Script/System/AISystem/AISystem.cs`：约 3453 行
- `Assets/Script/System/GameFlowController/GameFlow.cs`：约 1969 行
- `Assets/Script/System/DataStream/DataStream.cs`：约 1903 行
- `Assets/Script/OBJ/Character/CharacterAttribute.cs`：约 1449 行
- `Assets/Script/System/SkillSystem/CharacterSkillLibrary.cs`：约 1188 行
- `Assets/Script/System/SaveSystem/SaveSystemSever.cs`：约 1178 行
- `Assets/Script/Tool/CSharpExpand.cs`：约 1046 行

建议后续单独拆计划：AI 决策、存档迁移、角色属性状态、技能库注册/效果实现分离。

## 涉及文件

第一轮建议只改以下低风险文件：

- `Assets/Script/Tool/CustomSingleton.cs`
- `Assets/Script/Tool/CSharpExpand.cs`
- `Assets/Script/OBJ/CharacterTable/CharacterTable.cs`
- `Assets/Script/OBJ/Card/CardCell.cs`
- `Assets/Script/System/StartupBootstrap.cs`
- `Assets/Script/System/RuleModifier/RuleModifierTestDataGenerator.cs`
- `Assets/Script/System/AudioSystem/AudioSystemExample.cs`
- `Assets/Script/System/AudioSystem/AudioSystem.cs`
- `Assets/Script/System/SkillSystem/CharacterSkillLibrary.cs`
- `Assets/Script/System/SkillSystem/MagicCardLibrary.cs`

如用户希望更激进清理，再讨论是否处理 `TestMono.cs` 与 `GameManager.debug` 的引用关系。

## 改动步骤

1. 备份即将修改的重要代码文件，备份放入 `Assets/docs/backups`，代码内容用 Markdown 代码块保存，避免 Unity 编译脚本副本。
2. 修正 runtime 文件的 `UnityEditor` 引用：
   - `using UnityEditor` 包进 `#if UNITY_EDITOR`。
   - 纯 Editor 生成器优先移动到 `Assets/Script/Editor`，同步移动 `.meta`，或至少改为全文件 `#if UNITY_EDITOR` 包裹。
3. 清理 `AudioSystemExample.cs`：
   - 保留原脚本路径和 `.meta`，避免破坏 Unity 导入缓存或工程引用。
   - 删除已注释的示例类，只保留实际被 `AudioSystem` 使用的 `AudioSystemRunner` 类。
4. 清理明显乱码和无意义日志：
   - `CharacterSkillLibrary.cs`、`MagicCardLibrary.cs` 中只改日志字符串和无价值注释，不改技能数值与触发逻辑。
   - `AudioSystem.cs`、`CSharpExpand.cs` 中删除或改写损坏注释。
5. 暂不做大规模格式化、命名重构、类拆分、逻辑改写。
6. 检查相关 Markdown 是否需要同步；如果只做实现清理，最终说明无需更新玩法/架构文档。
7. 写入会话总结到 `Assets/docs/sessions`。

## 验证方案

优先做静态和最小验证：

- `rg -n "using UnityEditor" Assets/Script -g "*.cs"`：确认 runtime 顶部直接引用被处理。
- `rg -n "锟斤拷|��" Assets/Script -g "*.cs"`：确认本轮目标文件乱码明显减少。
- `rg -n "AudioSystemRunner|TestMono|RuleModifierTestDataGenerator" Assets ProjectSettings -g "*"`：确认引用关系未断。
- 若本机 Unity CLI 可用，运行最小编译/测试命令；如无法运行，说明原因和剩余风险。

## 风险和回滚思路

- 移动脚本可能影响 Unity `.meta` GUID；如果移动文件，必须同步移动 `.meta`，优先保留 GUID。
- 清理日志不应改变玩法逻辑；本轮避免修改条件、数值、事件监听和数据结构。
- `TestMono` 被 `GameManager.debug` 引用，删除前必须确认场景/Prefab 引用和调试入口需求；本轮默认不删。
- 如出现编译问题，按备份恢复对应文件内容。

## 执行结果

- 已将 runtime 文件中的 `UnityEditor` 引用收进 `#if UNITY_EDITOR`。
- 已将 `RuleModifierTestDataGenerator.cs` 移到 `Assets/Script/Editor`，并同步移动 `.meta`。
- 已清理 `AudioSystemExample.cs` 中注释掉的示例类，并保留原文件路径中的 `AudioSystemRunner` 类。
- 已清理目标技能库、音频系统和工具扩展中的明显乱码标记与无意义日志。
- 未处理 `TestMono.cs` / `GameManager.debug` 删除问题，避免破坏现有调试入口。

## 验证结果

- 静态检查：目标文件中 `锟斤拷` / `��` 标记已清空。
- 静态检查：`AudioSystemRunner` 仍位于原 `AudioSystemExample.cs` 路径，`RuleModifierTestDataGenerator` 位于 Editor 新路径。
- 编译验证：本机未发现 `dotnet`、`MSBuild.exe` 或 `Unity.exe`，未能运行 Unity 编译。
