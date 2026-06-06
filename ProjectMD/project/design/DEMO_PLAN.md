# Demo 发布设计

> 对齐目标：2026年10月 Steam 新品节
> 对齐文档：`ProjectMD/project/management/RELEASE_PLAN.md`、`ProjectMD/project/management/PLAYABILITY_EVALUATION.md`
> 当前日期：2026年6月，剩余约 4 个月

## 一、Demo 目标与范围

### 目标平台

| 平台 | 说明 |
|------|------|
| Steam (Windows) | 新品节 Demo，首轮验证核心玩法和市场反应 |

### Demo 内容范围

| 项目 | 内容 |
|------|------|
| **可用角色** | 3 个（幸运少女、魔术师、赌徒），需通过游戏进程解锁使用 |
| **章节** | 第 1 章（前 5 个 NPC + 1 个 Boss） |
| **AI 难度** | Junior / Intermediate |
| **规则修饰器** | 启用，概率 10%（让玩家体验规则词缀桌概念） |
| **骰子类型** | D4 和 D6 两种 |
| **游戏时长** | 约 20~40 分钟 |
| **存档** | Demo 存档独立，不继承到正式版 |

### Demo 专属体验优化

- 跳过 Title 动画，直接进入角色选择
- 3 个角色可通过游戏进程逐步解锁（初始可用 1 个，随着挑战推进解锁剩余角色）
- 新手教程默认开启（现有 5 步 TutorialFlow 直接可用）
- Demo 结束后弹出 Wishlist 引导页
- 暂停菜单显示"加入愿望单"按钮（Wishlist URL 通过 Steamworks 获取）

---

## 二、当前状态 vs Demo 要求

### 核心系统就绪状态

| 模块 | 核心代码 | 内容/资源 | Demo 影响 |
|------|---------|-----------|-----------|
| 德州扑克流程 | ✅ GameFlow.cs 2280 行完整 | — | 无风险 |
| 骰子系统 | ✅ DiceSystem.cs + DiceAttribute.cs | ❌ 商店/升级未实现 | Demo 可用基础骰 |
| 下注系统 | ✅ BettingSystem.cs 完整校验 | — | 无风险 |
| 技能/Buff 系统 | ✅ 完整生命周期 + 21 种魔法卡 | — | 无风险 |
| AI 系统 | ✅ AISystem.cs 3867 行 | — | 无风险 |
| UI 系统 | ✅ 1 主控 + 11 面板 + 30+ 脚本 | — | 无风险 |
| 场景流转 | ✅ SceneFlowController + 6 场景路由 | ❌ 场景无背景装饰 | 功能可用，视觉裸奔 |
| 存档系统 | ✅ 分裂格式 + SHA256 校验 | — | 无风险 |
| 新手引导 | ✅ TutorialFlow.cs 5 步 | — | 无风险 |

### 需要处理的问题

| 问题 | 类型 | 严重度 | 详情 |
|------|------|--------|------|
| 全流程从未完整打通 | 验证缺失 | 🔴 阻断 | 代码链路理论通，但无人实际从 Title 打到 Showdown |
| 音频文件路径错误 | 资源错误 | 🔴 阻断（❌ 已修复） | 26 个 MP3 已移入 `Resources/Audio/BGM/`，BGM 触发代码已就位。需 Unity 运行时验证播放 |
| 规则 SO 资源为空 | 内容缺失 | 🟡 重要 | 23 个规则全部缺失，核心差异化卖点无法运行 |
| 4/5 游戏模式缺失 | 功能缺失 | 🟡 重要 | 只有标准模式，三局两胜/极限/混沌/排位零代码 |
| 玩家角色预制体缺失 | 资源缺失 | 🟡 重要 | 38 个预制体均为 NPC，缺 12 个玩家角色独立预制体 |
| PlayerSettings 配置 | 配置 ✅ | ✅ 已完成 | companyName=PixFlow, productName=Dice Poker Saga, 闪屏已关 |
| 无 DEMO_BUILD 宏 | 功能缺失 | 🟡 重要 | 无法做 Demo 内容裁剪 |
| Steamworks 未接入 | 功能缺失 | 🔵 增强 | 无 SteamManager，无构建配置 |
| 英文本地化 | 内容缺失 | 🔵 增强 | 框架双语言，英文数据存于 BGDatabase 二进制中，状态未知 |
| PlayMode 测试为零 | 验证缺失 | 🔵 增强 | 无自动化回归测试 |

---

## 三、P0 任务 — 必须完成

### P0-1：全流程通关验证

| 项目 | 内容 |
|------|------|
| 工时 | 2~4 周 |
| 验收标准 | Title → Start → CharacterSelect → World → Game → Showdown → 回 World，完整走通，无阻断 Bug |
| 方法 | 每周至少手动走一遍全流程，记录每阶段 Console 日志 |
| 风险 | 可能发现连环 Bug，需预留修复时间 |

#### 场景流转链路（代码参考）

```
AppScene.Title       → Game_Title.unity           [Build Index 0]
  └─ TitleSceneInterface.BlinkAndLoadNext()       [第26行] 自动跳转
     → AppScene.Start  → Game_Start.unity         [Build Index 1]
AppScene.CharacterSelect → Game_CharacterSelect   [Build Index 2]
AppScene.World       → Game_Table.unity            [Build Index 3]
  └─ TableSceneInterface: NPC 桌列表
AppScene.Game        → Game_Game.unity             [Build Index 5]
  └─ GameFlow.cs 2280 行状态机
AppScene.MetaUnlock  → Game_MetaUnlock.unity       [Build Index 4]
```

#### 验证检查点

| # | 阶段 | 关键文件 | 验证内容 |
|---|------|---------|---------|
| 1 | Title → Start | `TitleSceneInterface.cs:26` | Logo 闪烁后自动跳转；或尝试加 Skip 逻辑 |
| 2 | 主菜单 | `StartSceneInterface.cs` | New Game / Continue / Settings 按钮响应正常 |
| 3 | 角色选择 | `CharacterSelectInterface.cs:30` | `DBTool.AllUnlockedPlayerData` 正常加载，角色头像显示 |
| 4 | 世界地图 | `TableSceneInterface.cs` | NPC 桌子实例化，点击后可进入牌局 |
| 5 | 牌局 | `GameFlow.cs` 状态机 | 发牌→下注→翻牌→转牌→河牌→摊牌全链路 |
| 6 | 结算回地图 | `HandleBattleFinishedAndProgress()` | 筹码更新→`SceneFlowController` 跳回 World |

#### 关键风险点

- `AllGameUseDataSet.asset` 中 `CharacterTableBase` 的预制体引用：当前 GUID 已绑定，预制体存在于 `Assets/Resources/Prefab/OBJ/CharacterTable/CharacterTableBase.prefab`，但**运行时实例化是否成功需实际 Play 验证**。Console 日志出口：`[Table] Missing AllGameUseDataSet or CharacterTableBase prefab.`

### P0-2：音频整合

| 项目 | 内容 |
|------|------|
| 工时 | 0.5 天 |
| 验收标准 | 26 个 MP3 移入 `Resources/Audio/`，AudioSystem 可正常加载播放 |
| 方法 | 见下方路径对照表 |
| 风险 | 低，纯文件移动操作 |
| **状态** | **✅ 代码层面已完成（文件就位 + 触发代码写入），需 Unity Play 运行时验证** |

#### 音频加载调用链

```
调用方: "music_key".PlayMusicByKey()           # AudioUtility 扩展方法
  → AudioUtility.PlayMusic(keyOrPath)           # AudioUtility.cs:22
    → TryResolvePath(keyOrPath)                  # 先查 DictionaryKey[f_Key], 再查 DictionaryPath[f_Path]
      → 从 BGDatabase AudioData 表查得 f_Path
    → AudioSystem.Instance.PlayMusic(path)       # AudioSystem.cs:60
      → LoadClip(path)                           # AudioSystem.cs:97
        → Resources.Load<AudioClip>(path)        # 路径相对于 Assets/Resources/, 不含扩展名
```

**关键**：`AudioData` 表字段 `f_Path` 存的就是不带扩展名的 Resources 相对路径（如 `"Audio/BGM/CH2/MainTheme"`）。

#### 文件移动方案

##### ① 文件夹名更名（改前→改后）

| 原文件夹 | 改为 |
|:--------:|:----:|
| `路线规划/` | `Route/` |
| `普通 NPC 对战/` | `NpcBattle/` |
| `BOSS 对战/` | `BossBattle/` |
| `选人/` | `CharacterSelect/` |

##### ② 文件名更名规则

- 去掉 `_no-watermark` 后缀
- 中文名改为英文
- 编号后缀统一为 `_v1`、`_v2`、`_v3` 格式

##### ③ 文件映射表

**Route（路线规划 BGM）：**

| 原名 | 改后名 |
|:----|:------|
| `命运之钟_no-watermark.mp3` | `ClockOfFate.mp3` |
| `命运之钟_no-watermark (1).mp3` | `ClockOfFate_v1.mp3` |
| `命运抉择_no-watermark.mp3` | `FateChoice.mp3` |
| `命运抉择_no-watermark1.mp3` | `FateChoice_v1.mp3` |
| `暴风雨前的宁静_no-watermark.mp3` | `CalmBeforeStorm.mp3` |
| `暴风雨前的宁静_no-watermark (1).mp3` | `CalmBeforeStorm_v1.mp3` |

**NpcBattle（普通 NPC 对战 BGM）：**

| 原名 | 改后名 |
|:----|:------|
| `骰子摇摆_no-watermark.mp3` | `DiceShuffle.mp3` |
| `骰子摇摆_no-watermark (1).mp3` | `DiceShuffle_v1.mp3` |
| `骰子摇摆_no-watermark (2).mp3` | `DiceShuffle_v2.mp3` |
| `骰子摇摆_no-watermark3.mp3` | `DiceShuffle_v3.mp3` |
| `骰子摇摆_no-watermark4.mp3` | `DiceShuffle_v4.mp3` |
| `骰子摇摆_no-watermark5.mp3` | `DiceShuffle_v5.mp3` |

**BossBattle（BOSS 对战 BGM）：**

| 原名 | 改后名 |
|:----|:------|
| `绝境突围_no-watermark.mp3` | `LastStand.mp3` |
| `绝境突围_no-watermark (1).mp3` | `LastStand_v1.mp3` |
| `背水一战_no-watermark.mp3` | `DoOrDie.mp3` |
| `背水一战_no-watermark (1).mp3` | `DoOrDie_v1.mp3` |
| `背水一战_no-watermark (2).mp3` | `DoOrDie_v2.mp3` |
| `背水一战_no-watermarkx.mp3` | `DoOrDie_v3.mp3` |

**CharacterSelect（选人 BGM）：**

| 原名 | 改后名 |
|:----|:------|
| `High Stakes_no-watermark.mp3` | `HighStakes.mp3` |
| `High Stakes_no-watermark1.mp3` | `HighStakes_v1.mp3` |
| `Midnight_no-watermark.mp3` | `Midnight.mp3` |
| `Midnight_no-watermark (1).mp3` | `Midnight_v1.mp3` |
| `暗夜牌桌_no-watermark.mp3` | `DarkPokerTable.mp3` |
| `暗夜牌桌_no-watermark1.mp3` | `DarkPokerTable_v1.mp3` |
| `秘密酒廊_no-watermark.mp3` | `SecretLounge.mp3` |
| `秘密酒廊_no-watermark (1).mp3` | `SecretLounge_v1.mp3` |

##### ④ 最终目标路径

所有文件移动到 `Assets/Resources/Audio/BGM/` 下对应子目录：

| 目标目录 | 文件 |
|:--------|:-----|
| `Resources/Audio/BGM/Route/` | `ClockOfFate.mp3`, `ClockOfFate_v1.mp3`, `FateChoice.mp3`, `FateChoice_v1.mp3`, `CalmBeforeStorm.mp3`, `CalmBeforeStorm_v1.mp3` |
| `Resources/Audio/BGM/NpcBattle/` | `DiceShuffle.mp3`, `DiceShuffle_v1~v5.mp3` |
| `Resources/Audio/BGM/BossBattle/` | `LastStand.mp3`, `LastStand_v1.mp3`, `DoOrDie.mp3`, `DoOrDie_v1~v3.mp3` |
| `Resources/Audio/BGM/CharacterSelect/` | `HighStakes.mp3`, `HighStakes_v1.mp3`, `Midnight.mp3`, `Midnight_v1.mp3`, `DarkPokerTable.mp3`, `DarkPokerTable_v1.mp3`, `SecretLounge.mp3`, `SecretLounge_v1.mp3` |

**注意**：`Assets/DataBase/DataAll.xlsx` 已于 2026年7月19日拆分为独立单表 xlsx 文件：

- `Assets/DataBase/CharacterData.xlsx`
- `Assets/DataBase/SkillData.xlsx`
- `Assets/DataBase/CardPointData.xlsx`
- `Assets/DataBase/PokerData.xlsx`
- `Assets/DataBase/LocalizationData.xlsx`
- `Assets/DataBase/RuleConflictData.xlsx`
- `Assets/DataBase/RuleChapterWeightData.xlsx`
- `Assets/DataBase/RuleGenPolicyData.xlsx`
- `Assets/DataBase/RuleModifierData.xlsx`
- `Assets/DataBase/AudioData.xlsx`

拆分后，`AudioData.xlsx` 已新增 26 行 BGM 记录（Key + Path），示例如下：

| Key | Path |
|-----|------|
| `BtnTouch` | (空) |
| `Route_ClockOfFate` | `Audio/BGM/Route/ClockOfFate` |
| ... | ... |
| `CharSelect_SecretLounge_v1` | `Audio/BGM/CharacterSelect/SecretLounge_v1` |

Key 命名规则：`{场景缩写}_{文件名}`，如 `Route_ClockOfFate`、`NpcBattle_DiceShuffle`、`BossBattle_LastStand`、`CharSelect_HighStakes`。
Path 格式：`Audio/BGM/{子目录}/{文件名}`（不含扩展名）。

### P0-3：PlayerSettings 配置

| 项目 | 内容 |
|------|------|
| 工时 | 0.5 天 |
| 验收标准 | companyName、productName、版本号设置完成，Unity 闪屏关闭，自定义图标生效 |
| 方法 | Unity PlayerSettings 面板直接配置 |
| **状态** | ✅ **已完成**（companyName=PixFlow, productName=Dice Poker Saga, 闪屏关闭） |

### P0-4：场景背景装饰

| 项目 | 内容 |
|------|------|
| 工时 | 2~3 天（每场景 15~30 分钟） |
| 验收标准 | 6 个场景分别有背景图、氛围元素，功能不受影响 |
| 方法 | 见下方各场景面板映射 |

#### 场景与 UI 面板映射

通过 `GlobalUIManager.ShowOnly(AppScene)`（第112行）控制各场景显示的面板：

| 场景 | AppScene | 显示的面板 | 隐藏 |
|------|----------|-----------|------|
| `Game_Title` | Title | `titlePanel` | 其余全部 |
| `Game_Start` | Start | `startPanel` | 其余全部 |
| `Game_CharacterSelect` | CharacterSelect | `characterSelectPanel` + `gamePanel_NotInGame` | 其余全部 |
| `Game_Table` | World | `npcTablePanel` + `gamePanel_NotInGame` | 其余全部 |
| `Game_Game` | Game | `gamePanel_InGame` | 其余全部 |
| `Game_MetaUnlock` | MetaUnlock | `gamePanel_NotInGame` | 其余全部 |

**注意**：UI 面板通过 `GameSceneInterface`（`DontDestroyOnLoad` 单例）跨场景存活。场景本身的背景是独立于 UI 的——在场景 Hierarchy 根节点添加背景 Sprite/Prefab 即可，不影响 UI 功能。

**风险**：不要破坏现有场景中的预制体引用，特别是 `GameManager`、`SystemHost`、`GameSceneInterface` 等 DontDestroyOnLoad 对象的初始实例化位置。

### P0-5：Demo 内容裁剪

| 项目 | 内容 |
|------|------|
| 工时 | 1~2 天 |
| 验收标准 | `DEMO_BUILD` 宏生效，仅第 1 章 + 2~3 个角色可选，Demo 结束弹出 Wishlist 引导 |

#### ① 添加 DEMO_BUILD 条件编译宏

**现状**：项目当前只用了 `#if UNITY_EDITOR`，无自定义宏。

**方案**：在 `PlayerSettings > Scripting Define Symbols` 中添加 `DEMO_BUILD`。代码中使用：

```csharp
#if DEMO_BUILD
    // Demo 专用逻辑
#endif
```

**影响文件**：涉及限制逻辑的所有 .cs 文件（见下文）。

#### ② 角色解锁机制（3 个角色逐步解锁）

**角色过滤机制**（`CharacterSelectInterface.cs:30`）：
```csharp
var allPlayer = DBTool.AllUnlockedPlayerData;
// 来自 DBTool.cs:53: AllPlayerData.FindAll(d => d.f_Unlocked)
```

**方案 — 分级解锁（BGDatabase 配置 + 简单解锁条件）**

解锁逻辑（在 `CharacterSelectInterface.OnSceneEnter()` 中根据进度动态设置 `f_Unlocked`）：
```csharp
#if DEMO_BUILD
    // 初始解锁 1 个，剩余根据章节进度解锁
    var chapter = DataStream.I.WorldProgress.Chapter;
    foreach (var c in allPlayer)
    {
        c.f_Unlocked = c.f_CID switch
        {
            "CID_幸运少女" => true,                              // 初始可用
            "CID_魔术师"   => chapter >= 1 && bossDefeated >= 1,  // 打完 1 个 Boss 解锁
            "CID_赌徒"     => chapter >= 1 && bossDefeated >= 2,  // 打完 2 个 Boss 解锁
            _ => false
        };
    }
#endif
```

**注意**：`CharacterData.f_Unlocked` 在 BGDatabase 中是持久化字段，Demo 中需保证每次进入角色选择时重新计算，避免存档污染。

#### ③ 限制章节推进（仅第 1 章）

**章节推进机制**（`SaveSystemClass.cs:647`）：
```csharp
public int Chapter = 1;            // 当前章节
public bool ChapterTerminalReached; // 终章终端状态
```

**方案：在章节推进处 clamp**
在 `GameFlow.HandleBattleFinishedAndProgress()` 结算后加 clamp：
```csharp
#if DEMO_BUILD
    DataStream.I.WorldProgress.Chapter = 1;
    DataStream.I.WorldProgress.ChapterTerminalReached = false;
#endif
```

或者更进一步：打完第 1 章 Boss 后触发 Demo 结束流程。

#### ④ 跳过 Title 动画（直接进主菜单）

**现状**：`TitleSceneInterface.cs:26-41` 自动播放 Logo 闪烁动画后跳转 `AppScene.Start`。

**方案 A — 直接跳转**：在 `GameManager.Awake()` 或 `StartupBootstrap` 中判断宏：
```csharp
#if DEMO_BUILD
    SceneFlowController.Instance.LoadScene(AppScene.Start);
    return;
#endif
```

**方案 B — 保留 Title 但缩短动画**：将 `blinkCount` 减为 1 次，`blinkInterval` 减半。

#### ⑤ Demo 结束弹出 Wishlist 引导

**触发时机**：玩家击败第 1 章 Boss（`LastBattleWasBoss == true`）且 `ChapterTerminalReached` 时。

**方案**：在 `HandleBattleFinishedAndProgress()` 结算后检查 Demo 结束条件：
```csharp
#if DEMO_BUILD
    if (DataStream.I.WorldProgress.LastBattleWasBoss &&
        DataStream.I.WorldProgress.ChapterTerminalReached)
    {
        // 弹出 Wishlist 面板
        // 按钮："加入愿望单" → Application.OpenURL(steamUrl)
        // 按钮："继续游玩 Free Play" → 重置章节继续打
    }
#endif
```

需要预制一个 `DemoEndPanel` UI 面板。

#### ⑥ 新手教程默认开启

**现状**：`GameOperation.EnableTutorialGuide` 默认就是 `true`（`GameOperation.cs:185`），不需要额外改动。`TutorialFlow.IsTutorialEnabled()`（第139行）直接读取此字段。

### P0-5 涉及文件汇总

| 文件 | 改动 |
|------|------|
| `PlayerSettings` | 添加 `DEMO_BUILD` 宏 |
| `CharacterSelectInterface.cs:30` | 角色列表过滤（方案A无需改） |
| `GameFlow.cs` (附近 `HandleBattleFinishedAndProgress`) | Chapter clamp + Demo 结束弹窗 |
| `StartupBootstrap.cs` 或 `GameManager.cs` | 跳过 Title 动画 |
| 新建 `DemoEndPanel` UI 预制体 + 脚本 | Wishlist 引导弹窗 |

---

### P0-6：TurnFlow 回合流程内容补全（⚠️ 优先级已重组）

| 项目 | 内容 |
|------|------|
| 工时 | **约 7~10 天**（原估 3~5 天，代码实查后修正） |
| 验收标准 | 通用回合流程可正常运行，PreFlop 骰子阶段可用 |
| 核心文件 | `TurnFlow.cs`、`GameFlow.cs`、`PublicType.cs`、`BettingSystem.cs` |

> **⚠️ 优先级重组说明**：通过实际读取 TurnFlow、GameFlow、BettingSystem、Skill 源码后发现：
> 1. 原方案低估工时约 2~3 倍（3~5 天 → 实际 7~10 天）
> 2. **缺少前置重构步骤**：`GetCurCharacter()` 是 50+ 行 if-else 嵌套，玩家/NPC 回合事件链混在一起，必须先拆清再往上叠规则
> 3. **部分功能 Demo 几乎遇不到**：规则修饰器概率仅 10%，复杂流程规则（Extended/Restart/DoubleRiver）和技能阻断机制对 Demo 体验影响有限，应降级

---

#### P0-6-0 🔴 通用回合流程重构（前置，3~5 天） ✅ 已完成

> **状态**：✅ Step 1-8 全部完成（2026-07-18）

**为什么这是第一步？**

~~当前~~`TurnFlow.cs` 的 `TryDoAction()`（~~[TurnFlow.cs:167]~~）曾对**玩家和 NPC 走完全相同的事件链**：

```
~~TryDoAction() → PlaceBet.Invoke(actor)~~
                     ↓
              [UI/AI 响应同一事件]
                     ↓
              TurnActionCompleted.Invoke(actor)
                     ↓
              OnActionCompleted() → StartTurn() / EndTurn()
```

~~区别只在于运行时谁响应了 `PlaceBet`。没有显式的"等待玩家输入"状态，没有独立的 NPC 自动执行分支。~~

**改动结果**：`TryDoAction()` 已拆为两条显式路径

```
OnPlayerTurn():                          OnNpcTurn():
  ├─ 设置 IsWaitingForPlayerInput=true     ├─ 直接触发 AIBet/AIUseDice
  ├─ 打开 BettingPanel（可用操作过滤）       ├─ 自动执行动作
  ├─ 启动超时协程                          └─ OnActionCompleted（无等待）
  └─ 玩家点击 → 处理 → OnActionCompleted
```

**涉及文件**：
| 文件 | 改动 |
|------|------|
| `TurnFlow.cs` | `TryDoAction()` → `OnPlayerTurn()` + `OnNpcTurn()`；`StartTurn()` 末尾分叉 Player/NPC；超时移至 `OnPlayerTurn()` |
| `PublicType.cs` | 新增 `TurnActorResult` 三态枚举（此前已完成） |

**已处理的依赖**：
- ✅ `DesperationRaise` 技能在 NPC 回合不再触发（与 D4 同性质，技能面向玩家体验）
- ✅ 超时协程明确只绑定玩家回合
- ✅ `IsWaitingForPlayerInput` 状态供外部 UI/技能查询
- ✅ `OnActionCompleted` 作为唯一收敛点

---

#### P0-6-1 ✅ PreFlop 骰子阶段（已实现）

**Demo 必要性**：**高** — 核心设计机制，每局都出现。

**状态**：✅ 已完成（2026-06-05）

实现方式：新增 `GameState.PreFlopDice` 作为独立非回合驱动状态，`DealHoleCards → PreFlopDice → PreFlopBetting`。复用已有 Dice 子阶段逻辑，与 Flop/Turn/River 骰子行为一致（可选掷骰）。

| # | 任务 | 涉及文件 | 状态 |
|---|------|---------|:----:|
| 1 | `PublicType.cs`：`GameState` 枚举新增 `PreFlopDice` | `PublicType.cs` | ✅ |
| 2 | `GameFlow.ChangeNextStep`：`DealHoleCards → PreFlopDice → PreFlopBetting` | `GameFlow.cs` | ✅ |
| 3 | `GameFlow.OnPhaseStart`：新增 `PreFlopDice` case + `PreFlopDice()` 方法 | `GameFlow.cs` | ✅ |
| 4 | UI 映射：`BuildStreetLabel` + `BuildStateLabel` | `GameSceneInterfaceInGame.cs` | ✅ |
| 5 | 鬼牌触发时机：`CanRollJokerNow` 包含 `PreFlopDice` | `CardSystem.cs` | ✅ |
| 6 | 存档规范化：`NormalizeSavedGameState` 将 `PreFlopDice` → `PreFlopBetting` | `SaveSystemSever.cs` | ✅ |
| 7 | `IsExpectedTransition` 验证表：`DealHoleCards → PreFlopDice → PreFlopBetting` | `GameFlow.cs` | ✅ |

> **注意**：与原始计划不同，实际实现未修改 `NeedsDiceSubPhase()` 和 `TurnFlow.cs`，而是让 `PreFlopDice` 在 `OnPhaseStart` 中直接触发 `TurnStart(Dice)`，走独立骰子阶段而非赌注阶段内的子阶段。

---

#### P0-6-2 🟡 简单下注规则扩展（1 天）

**Demo 必要性**：**中** — 规则修饰器概率 10%，Demo 中偶遇。

> ✅ **已实现**：`Proc_NoRaise`（无加注桌）已在 `BettingSystem.Raise()` 入口实现（[BettingSystem.cs:327](../../Assets/Script/System/BettingSystem/BettingSystem.cs:327)）；`Proc_ForceBet`（禁 Check）已在 `BettingSystem.Check()` 入口实现（[BettingSystem.cs:196](../../Assets/Script/System/BettingSystem/BettingSystem.cs:196)）。

仅需补：

| # | 任务 | 涉及文件 |
|---|------|---------|
| 1 | 狂赌桌：`TurnFlow.StartTurn()` 检测 `HasRule("Proc_ForceBet")` → 强制最低 Call | `TurnFlow.cs` | 🔵 不需要（BettingSystem.Check() 已处理 + UI 隐藏按钮） |
| 2 | UI 适配：狂赌桌时 Check 按钮置灰 | `BettingPanel.cs` | ✅ 已完成 |

---

#### P0-6-3 🟡 EarlyEnd 早终桌（1 天）

**Demo 必要性**：**中** — 规则简单，10% 概率偶遇。

| # | 任务 | 涉及文件 |
|---|------|---------|
| 1 | `TurnFlow.GetCurCharacter()`：`FlopBetting` 阶段检测 `HasRule("EarlyEnd")` → 返回 null | `TurnFlow.cs` |
| 2 | `GameFlow.TurnEnd(Betting)`：收到 FlopBetting 的 TurnEnd → 直接跳 Showdown | `GameFlow.cs` |

---

#### P0-6-4 🔵 复杂流程规则（正式版）

| 规则 | 复杂度 | Demo 必要性 | 原因 |
|------|:------:|:----------:|------|
| 延长桌 Extended | 高 | ❌ 正式版 | 需新增 `DealExtraRiver` 状态机 + 额外 RiverBetting 回合，2~3 天 |
| 重启桌 Restart | 高 | ❌ 正式版 | AllIn 状态回滚，复杂且易出 Bug |
| 双河桌 DoubleRiver | 高 | ❌ 正式版 | 两轮独立结算，影响 Showdown 逻辑 |

---

#### P0-6-5 🔵 下注规则扩展（正式版）

| 规则 | 复杂度 | Demo 必要性 | 原因 |
|------|:------:|:----------:|------|
| 限命桌 Proc_LifeLimit | 中 | ❌ 正式版 | 跨街计数器 + 持久化，Demo 遇不到 |
| 血池桌 Proc_BloodPool | 中 | ❌ 正式版 | 改筹码为血量，影响 BettingSystem 核心逻辑，Demo 遇不到 |

---

#### P0-6-6 🔵 Pre-Action 事件机制（正式版）

**Demo 必要性**：**低** — 技能阻断是深度系统，Demo 阶段技能数量有限，不需要。

代码实查已确认：
- `BeforeBettingAction` 已存在于 `TriggerTiming` 枚举
- BettingSystem 中所有动作（Check/Call/Raise/Fold/AllIn）**已发射**此 Timing（[BettingSystem.cs:658](../../Assets/Script/System/BettingSystem/BettingSystem.cs:658)）
- 但返回值不被执行者消费 → 需要改 `EventCenter`（位于 `DataStream` 中，非独立文件）

**此机制完善可留正式版。**

---

## 四、时间线与里程碑

```
6月          7月          8月          9月          10月
│            │            │            │            │
├─ P0 冲刺 ──┤            │            │            │
│  P0-1 全流程验证          │            │            │
│  P0-2 音频整合            │            │            │
│  P0-3 PlayerSettings      │            │            │
│  P0-4 场景装饰 ─┐         │            │            │
│                  │         │            │            │
│            ├─ P1 冲刺 ──┤ │            │            │
│            │ Steamworks  │ │            │            │
│            │ 构建脚本     │ │            │            │
│            │             │ │            │            │
│            │   P0-5 Demo裁剪 ┘           │            │
│            │             ├─ 收尾 ───┤   │            │
│            │             │ Bug 修复  │   │            │
│            │             │ 内部测试   │   │            │
│            │             │           ├─ 宣发 ─┤     │
│            │             │           │ 商店页面  │     │
│            │             │           │ Wishlist  │     │
│            │             │           │          │ 🎯 新品节
│            │             │           │          │     │
│ ← 6周 P0 →│ ← 4周 P1 →│ ← 3周收尾 →│ ← 2周宣发 →│
```

### 里程碑

| 里程碑 | 时间 | 验收标准 |
|--------|------|---------|
| **M1: 全流程可通关** | 6 月底 | Title → Showdown 完整走通，无阻断 Bug |
| **M2: Demo 内容定型** | 7 月底 | DEMO_BUILD 生效，Steam 构建可运行 |
| **M3: 内部 QA** | 8 月底 | 内部走完所有 Demo 内容，Bug 修复完毕 |
| **M4: 新品节报名** | 9 月初 | 提交 Steam 新品节报名（通常需提前 1~2 个月） |
| **M5: 商店页面上线** | 9 月中旬 | Wishlist 页面公开，开始积累 |
| **M6: 提包** | 9 月底 | Demo 构建提交 Steam |
| **M7: 🎯 新品节** | 10 月 | Demo 正式上线 |

---

## 五、风险与缓解

| 风险 | 概率 | 影响 | 缓解措施 |
|------|------|------|---------|
| **全流程连环 Bug** | 中 | 高 | 尽早开始贯穿测试，每周走一遍完整流程 |
| **Build 包过大** | 中 | 中 | Demo 裁剪时移除不必要 DLL，考虑剥离 DOTS（若不用） |
| **Steam 审核/新品节截止错过** | 低 | 高 | 提前关注 Steamworks 新品节报名截止日期 |
| **内容量不足以支撑 Demo 体验** | 低 | 中 | 规则词缀桌天然提供重玩性，1 章 + 多个 NPC 已足够 |
| **无英文导致海外曝光损失** | 中 | 中 | Demo 前至少补充基础英文 UI |
| **从未做过完整通关测试** | 高 | 高 | **这是当前最高风险项** — 代码链路理论通，但无人实际打过 |

---

## 六、销量预期

| 情景 | 条件 | 销量 | 开发者到手粗估 |
|------|------|------|---------------|
| ❌ 失败 | 无有效曝光，Demo 反馈弱，页面转化低 | < 1,000 套 | < ¥3.4 万 |
| **当前默认** | 能上架但 Demo 数据不足，无明显 KOL 传播 | **1,000~5,000 套** | **¥3.4 万~¥16.8 万** |
| ✅ 验证后保守 | Demo 稳定、玩家反馈正向、有基础 Wishlist | 5,000~15,000 套 | ¥16.8 万~¥50.4 万 |
| 🔥 强品类表现 | 新品节有效、KOL 覆盖、规则卖点成型 | 15,000~50,000 套 | ¥50.4 万~¥168 万 |
| 🚀 爆发上行 | 强传播切片、极高口碑、英文市场转化好 | 50,000+ 套 | ¥168 万+ |

### 上调预期门槛

从当前默认（1,000~5,000）上调至验证后保守（5,000~15,000）需要满足：

| 指标 | 最低门槛 |
|------|---------|
| 完整流程 | 连续 10 次 Title → Showdown 无阻断 |
| 回归测试 | Unity 静态/核心回归套件可稳定通过 |
| 规则词缀 | 至少 8 个有效 `RuleModifierSO` 可运行 |
| Demo 时长 | 20 分钟内能看到差异化乐趣 |
| 试玩反馈 | 5~10 名外部玩家无教学阻断 |
| 商店转化 | Steam 页面公开后 Wishlist 有自然增长 |

---

## 七、当前各模块精确缺失清单

### 7.1 规则修饰器 — 23 个全部缺失

`Assets/Resources/Rules/` 下 **0 个 .asset 文件**。有编辑器工具 `Tools > Generate Test Rules` 可生成 8 个测试规则，但从未运行过。运行时日志会显示 `Loaded 0 rules from Resources/Rules`。

### 7.2 音频 — BGM 已就位，需运行时验证

26 个 MP3 已移入 `Assets/Resources/Audio/BGM/`（Route / NpcBattle / BossBattle / CharacterSelect），`AudioData.xlsx` 配好 26 条 BGM 记录。6 个场景的 BGM 触发代码已添加，**需 Unity Play 验证各场景能否正常听到对应 BGM**。

### 7.3 骰子商店/升级 — 完全不存在

搜索 `Shop`、`Upgrade`、`DiceStore`、`DiceShop` 在 `Assets/Script/` 下零命中。玩家没有途径获取或升级骰子。骰子系统核心（D4~D20 生成、技能分配）已完整实现。

### 7.4 游戏模式 — 仅标准模式存在

代码中无 `GameMode` 枚举或相关实现。只能跑标准 1v1 流程。三局两胜、极限、混沌、排位模式全部零代码。

### 7.5 角色 — 38 个预制体，缺 12 个玩家角色

| 类型 | 需要 | 现有 | 缺 |
|------|------|------|-----|
| 玩家角色（EA 核心 + 全量） | 12 | 0 | 12 |
| NPC/Boss | 38 | 38 (CID_1~38) | 0 |

### 7.6 场景装饰 — 6 个场景全裸奔

Game_Title、Game_Start、Game_CharacterSelect、Game_Table、Game_MetaUnlock、Game_Game 均无背景/氛围布置。功能依赖 GlobalUIManager，不影响运行。

### 7.7 本地化 — 英文数据状态未知

框架支持中英双语（`StringExpand.cs`），语言切换 UI 存在（`StartSettingsPanel.cs`）。翻译数据存储在 BGDatabase 二进制中不可直接读取，无法判断英文条目是否已填写。

### 7.8 TurnFlow 回合流程 — 规则感知与 PreFlop 骰子缺失

**文件**：`Assets/Script/System/TurnFlowController/TurnFlow.cs`（约 460 行）

TurnFlow 已完整实现了 Betting/Dice 阶段轮流、超时系统、跳过/锁定回合、存档恢复等核心逻辑，但有以下缺口：

#### ① 流程规则不感知

设计文档规划了 4 个流程规则（早终桌/延长桌/重启桌/双河桌），它们直接修改回合结构。当前 TurnFlow 完全不查询 `RuleModifierManager.HasRule()`，所有回合流程都是硬编码的固定模式：

```
PreFlopBetting → DealFlop → FlopBetting(+Dice) → DealTurn → TurnBetting(+Dice) → DealRiver → RiverBetting(+Dice) → Showdown
```

| 规则 | 预期行为 | 当前行为 |
|------|---------|---------|
| 早终桌 | Flop 后直接 Showdown | 无视规则，继续走完 Turn/River |
| 延长桌 | River 后多一张公共牌+一轮下注 | 无视规则，固定 5 张公共牌 |
| 重启桌 | 第一次 All-in 回退 | 无视规则，All-in 正常执行 |
| 双河桌 | 两张河牌分别结算 | 无视规则，只有一张河牌 |

#### ② ✅ PreFlop 骰子阶段（已实现）

已作为独立阶段新增：`DealHoleCards → PreFlopDice(可选掷骰) → PreFlopBetting`，与 Flop/Turn/River 骰子行为一致。

| 骰子点 | 设计规划 | 代码实现 |
|--------|---------|---------|
| 骰子① | 发完手牌后、PreFlopBetting 前 | ✅ PreFlopDice 含可选 Dice |
| 骰子② | 翻牌后 | ✅ FlopBetting 含 Dice |
| 骰子③ | 转牌后 | ✅ TurnBetting 含 Dice |
| 骰子④ | 河牌后 | ✅ RiverBetting 含 Dice |

#### ③ Pre-Action 事件缺失 — 技能无法阻断/修改下注

当前 TurnFlow 的事件系统是单向通知模式（fire-and-forget），缺少技能可以插入并返回阻断/修改指令的回调点：

| 缺少的能力 | 示例需求 | 当前等效方案（都不行） |
|-----------|---------|---------------------|
| 阻断下注 | "让对手本轮不能加注" | `LockedGame` 强制弃牌（太重）；`IsSkipNextTurn` 跳过完整回合（太重） |
| 修改参数 | "对手加注额减半" | `PlaceBet` 事件只能监听，不能修改传参 |
| 插入效果 | "使用技能后加注额翻倍" | 没有 `BeforeBetting` 回调点 |
| `OnBettingAction` 事件 | 设计文档规划了，代码未发射 | — |

#### ④ 下注规则不感知

4 个下注规则（无加注桌/狂赌桌/限命桌/血池桌）需要集成到 Betting 逻辑中，当前 BettingSystem 也不查询 `HasRule()`。

#### 影响范围

| 类别 | 文件 | 工时 |
|------|------|------|
| 流程规则 | `TurnFlow.cs` + `GameFlow.cs` | 2~3 天 |
| PreFlop 骰子 | `GameFlow.cs` + `PublicType.cs` + 4 个关联文件 | ✅ 已完成 |
| Pre-Action 事件 | `TurnFlow.cs` + `Skill.cs` + `TriggerTiming.cs` | 2~3 天 |
| 下注规则 | `BettingSystem.cs` | 1~2 天 |
