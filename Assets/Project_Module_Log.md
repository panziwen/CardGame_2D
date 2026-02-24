# 《骰动德州 (Dice Poker Saga)》项目代码模块日志 (Code Module Log)

**版本：** v1.0  
**更新日期：** 2026-02-24  
**目标：** 为开发人员提供清晰的项目架构视图，解决“功能多、找人难、找代码乱”的问题。

---

## 一、 核心架构与入口 (Core Architecture)

### 1.1 系统初始化与生命周期
*   **StartupBootstrap.cs** (`Assets\Script\System\StartupBootstrap.cs`)
    *   **职责**：Runtime 启动入口。确保进入任何场景时，基础组件（相机、EventSystem、GameManager 单例）都已正确注入。
*   **GameManager.cs** (`Assets\Script\System\GameManager.cs`)
    *   **职责**：全局唯一单例基座。负责所有子系统的 `Create` 与 `Init`。
    - **关键方法**：`GameInit()` (启动序列), `CreateSystem()` (子系统实例化), `SystemInit()` (对象池预热与业务系统初始化)。
*   **DataStream.cs** (`Assets\Script\System\DataStream.cs`)
    *   **职责**：**全局数据中心**。存储当前对局状态、玩家/NPC 属性引用、存档快照及事件中心（EventCenter）实例。
    - **主要数据**：`CurGameSaveData` (实时对局数据), `PlayerAtt`/`NpcAtt` (角色运行时属性)。

### 1.2 场景与 UI 控制
*   **GlobalUIManager.cs** (`Assets\Script\System\UISystem\GlobalUIManager.cs`)
    *   **职责**：UI 总管。控制所有面板的显示、隐藏、快捷键（Escape）处理。
*   **SceneFlowController.cs** (`Assets\Script\System\UISystem\SceneFlowController.cs`)
    *   **职责**：封装 Unity `SceneManager`，管理场景跳转逻辑（Title -> Start -> World -> Game）。

---

## 二、 对战系统模块 (Battle Systems)

### 2.1 流程控制 (Flow Control)
*   **GameFlow.cs** (`Assets\Script\System\GameFlowController\GameFlow.cs`)
    *   **职责**：**战斗主状态机**。驱动德州扑克的各个阶段（StartRound -> PreFlop -> Flop -> Turn -> River -> Showdown -> EndRound）。
    - **关键点**：`ChangeNextStep` (状态切换逻辑)。
*   **TurnFlow.cs** (`Assets\Script\System\TurnFlowController\TurnFlow.cs`)
    *   **职责**：管理单一阶段内的**行动轮**。处理玩家与 NPC 之间的先手顺序、超时及行动完成后的状态切换。
*   **EventCenter.cs** (`Assets\Script\System\CusEvent\EventCenter.cs`)
    *   **职责**：**事件总线**。定义了项目中所有的解耦事件（如 `RulesChanged`, `BettingSystemCheck`, `TurnStart`）。

### 2.2 德州博弈子系统 (Poker Sub-systems)
*   **BettingSystem.cs** (`Assets\Script\System\BettingSystem\BettingSystem.cs`)
    *   **职责**：处理下注逻辑（Check, Call, Raise, Fold, All-In）。
*   **CardSystem.cs** (`Assets\Script\System\CardSystem\CardSystem.cs`)
    *   **职责**：洗牌、发牌、烧牌逻辑。管理牌堆索引与 Joker 触发。
*   **GameRule.cs** (`Assets\Script\System\GameRules\GameRule.cs`)
    *   **职责**：牌型判定算法（ EvaluateHand ）。支持德州标准牌型比较，并预留了“规则修饰符”干扰钩子。

### 2.3 骰子系统 (Dice System)
*   **DiceSystem.cs** (`Assets\Script\System\DiceSystem\DiceSystem.cs`)
    *   **职责**：管理公共骰子池。处理骰子的生成、分配给角色及回收。
*   **DiceAttribute.cs** (`Assets\Script\System\DiceSystem\DiceAttribute.cs`)
    *   **职责**：骰子属性定义。包含骰面（DiceFace）技能生成、掷骰随机逻辑及“混沌”规则干扰。

---

## 三、 规则修饰符系统 (Rule Modifier Table)

*   **RuleModifierManager.cs** (`Assets\Script\System\RuleModifier\RuleModifierManager.cs`)
    *   **职责**：全局规则管理器。负责每局开始时生成规则（1 核心 + 0~2 附加），并自动部署 UI 面板。
*   **RuleModifierSO.cs** (`Assets\Script\System\RuleModifier\RuleModifierSO.cs`)
    *   **职责**：规则的数据模版（ScriptableObject）。定义权重、互斥关系与参数。

---

## 四、 角色与技能 (Character & Skills)

*   **Character.cs** (`Assets\Script\OBJ\Character\Character.cs`)
    *   **职责**：运行时角色实例。挂载被动技能，维护对手引用。
*   **CharacterAttribute.cs** (`Assets\Script\OBJ\Character\CharacterAttribute.cs`)
    *   **职责**：存储角色的数值状态（筹码、当前下注、势能、势能标签）。
*   **SkillSystem** (`Assets\Script\System\SkillSystem\`)
    *   **职责**：包含各种技能（MagicCard, DiceSkill, CharacterSkill）的基类与工厂类（SkillLibrary）。

---

## 五、 数据持久化 (Persistence)

*   **SaveSystemSever.cs** (`Assets\Script\System\SaveSystem\SaveSystemSever.cs`)
    *   **职责**：基于 JSON 的本地存档读写服务。
*   **SaveSystemClass.cs** (`Assets\Script\System\SaveSystem\SaveSystemClass.cs`)
    *   **职责**：定义存档的具体数据结构（`CurGameSaveData`, `MetaProgressSaveData`）。
*   **PublicType.cs** (`Assets\Script\System\Enum\PublicType.cs`)
    *   **职责**：存放项目通用的枚举类型（CardType, GameState, RuleCategory 等）。

---

## 六、 常用操作指南 (Dev Cheat Sheet)

1.  **如何查找当前进行到哪一关？**
    *   查看 `DataStream.I.WorldProgress.Chapter`。
2.  **如何监听回合开始事件？**
    *   注册 `DataStream.I.EventCenter.TurnStart` 事件。
3.  **如何添加新的规则？**
    *   在 `Assets/Resources/Rules/` 下创建新的 `RuleModifierSO` 资源。
4.  **如何强制刷新 UI 显示？**
    *   调用 `GlobalUIManager.I.gamePanel_InGame.RequestRefresh()`。
5.  **如何获取本局生效的规则？**
    *   使用 `RuleModifierManager.I.HasRule("RuleID")` 或遍历 `RuleModifierManager.I.ActiveRules`。

---
**提示**：本日志仅涵盖核心系统。详细的视觉/表现逻辑请参考 `Assets\Script\OBJ\` 目录下的各个 `View` 类。
