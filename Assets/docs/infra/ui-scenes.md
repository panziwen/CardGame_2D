# UI & Scene Flow

## Scene Flow

The game progresses through 6 scenes managed by `SceneFlowController`:

```
Game_Title
  │  (TitleSceneInterface)
  │
  ▼
Game_Start
  │  (StartSceneInterface) → New Game / Continue / Settings
  │
  ▼
Game_CharacterSelect
  │  (CharacterSelectInterface) → Pick character
  │
  ▼
Game_Table
  │  (TableSceneInterface) → Choose NPC → Start Battle
  │
  ▼
Game_Game
  │  (InGame / NotInGame panels) → Poker gameplay
  │
  ▼
Game_MetaUnlock
  │  (MetaUnlockPanel) → Spend fate points
  │
  └──→ Back to Game_Table or Game_Start
```

---

## UI Panel Architecture

### Base UI

All UI panels inherit from `BaseUI` (or extend it), which provides:
- `Event` — per-panel event center
- `EventListener()` — virtual binding method
- Common show/hide lifecycle

### Button Hierarchy

```
BaseBtn
  ├── TitleBtn — Main title screen buttons
  ├── CharacterSelectBtn — Character picker
  ├── DiceBtn — Dice interaction button
  └── UnlockBtn — Meta-unlock interaction
```

---

## Scene-by-Scene UI

### Title Scene (`Game_Title`)

| Component | File | Description |
| --- | --- | --- |
| `TitleSceneInterface` | UI/GameOperationPanel/ | Title screen handler |
| `TitleBtn` | UI/BtnGroup/ | Start, Settings buttons |

### Start Scene (`Game_Start`)

| Component | File | Description |
| --- | --- | --- |
| `StartSceneInterface` | UI/GameOperationPanel/ | Menu root |
| `StartSettingsPanel` | UI/GameOperationPanel/ | Sound, language, resolution settings |

### Character Select (`Game_CharacterSelect`)

| Component | File | Description |
| --- | --- | --- |
| `CharacterSelectInterface` | UI/GameOperationPanel/ | Character picker — manages prev/next switching and init |
| `CharacterSelectBtn` | UI/BtnGroup/ | Per-character selection button |

#### CharacterSelectBtn Click Flow

On click (`CharacterSelectBtn.cs:27`, `OnClickSelectCharacter`):

```
用户点击 CharacterSelectBtn
  │
  ├─ 1. 销毁当前 Player 对象（如果存在）
  │      ds.Player.gameObject  → Destroy()
  │
  ├─ 2. 创建新角色
  │      CharacterUtility.CreateCharacter(_curData, _curData.IsPlayer())
  │      → 生成 CharacterAttribute，绑定到 DataStream.Player/PlayerAtt
  │
  ├─ 3. 通知 GameSceneInterfaceNotInGame
  │      panel.NotifyPreBattleCharacterSelected()
  │      → 内部调用 Init(DataStream.I.PlayerAtt)
  │      → 刷新世界 HUD（RefreshWorldHud）
  │
  └─ 4. 弹出 PreBattleLoadoutPanel
         panel.preBattleLoadoutPanelRoot.gameObject.SetActive(true)
         OBJAnimationUtil.PlayUiScale(..., Vector3.one, 0.3f)
```

#### CharacterSelectInterface Flow

`CharacterSelectInterface.cs` — 进入场景时加载已解锁的玩家角色列表：

```
OnSceneEnter()
  │
  ├─ 关闭 Loadout 面板（防止上次残留）
  ├─ 从 DBTool.AllUnlockedPlayerData 加载全部角色
  ├─ 添加到 AllCharacter 列表
  └─ 调用 Character.Init(AllCharacter[0]) 显示第一个角色

PreviousBtnEvent() / NextBtnEvent()
  └─ 切换 index，调用 Character.Init(data) 刷新按钮显示
```

---

### PreBattleLoadoutPanel（战前配置面板）

位于 `GameSceneInterfaceNotInGame` 内的 `preBattleLoadoutPanelRoot` (`GameSceneInterfaceNotInGame.cs:53`)，在选人后弹出，用于配置进入世界前的骰子和魔法技能。

#### 面板子元素

| 引用字段 | 类型 | 用途 |
| --- | --- | --- |
| `loadoutTitleText` | TMP_Text | 面板标题 |
| `loadoutCharacterText` | TMP_Text | 显示 `Character: {name} ({CID})` |
| `loadoutDiceText` | TMP_Text | 骰子焦点类型 + 已拥有骰子预览 |
| `loadoutHintText` | TMP_Text | 提示文字（引导用户操作） |
| `loadoutPrevDiceBtn` | TitleBtn | 上一个骰子 |
| `loadoutNextDiceBtn` | TitleBtn | 下一个骰子 |
| `loadoutStartWorldBtn` | TitleBtn | 进入世界（→ Game_Table） |
| `loadoutBackStartBtn` | TitleBtn | 返回选人 |

> **注意**：Loadout 面板不含魔法技能选择。魔法卡按设计文档在开局时随机发放（`DataStream.GetRandomUnlockedMagicSkill()`），不由玩家预选。

#### 初始化流程

```
NotifyPreBattleCharacterSelected()  (line 211)
  │
  ├─ ShouldShowPreBattleLoadoutPanel() — 判断是否应该显示
  ├─ Init(PlayerAtt)
  │    ├─ PlayerIcon.Init(name, cid, isPlayer)
  │    └─ RefreshWorldHud()
  │
  └─ RefreshPreBattleLoadoutUi()  (line 810)
       │
       ├─ BuildLoadoutOptions(ds) — 从存档/配置加载可用骰子和魔法
       ├─ EnsureLoadoutPreferenceValid(setting) — 校验上次选择仍可用
       │
       ├─ 填充 loadoutCharacterText
       │    → "Character: {name} ({CID})" 或 "Character: not selected"
       │
       ├─ 填充 loadoutDiceText
       │    → "Dice Focus: {type} | Owned: {previewList}"
       │
       ├─ 填充 loadoutHintText
       │    → 引导提示
       │
       └─ 设置按钮状态（可用/禁用）
            loadoutPrevDiceBtn / NextDiceBtn — 骰子 >1 个时启用
            loadoutStartWorldBtn — 有角色时启用
            loadoutBackStartBtn — 始终可用
```

#### 自动绑定

`AutoResolveLoadoutBindings()` (line 734) — 通过 `FindByName` 查找预制体子对象，支持两个面板名：
- `"PreBattleLoadoutPanel"` — 标准版
- `"PreBattleLoadoutPanel_Auto"` — 回退版

---

### 设计约束

**魔法技能不在 Loadout 面板中预选**。根据设计文档第 5.1 节，魔法卡在每局开局时随机发放，玩家用筹码激活使用。

```
Game_Game 场景进入时
  └─ DataStream.GetRandomUnlockedMagicSkill()
       ├─ 从已解锁的魔法技能池中随机选取
       ├─ 按角色 persona 偏好加权（PickPersonaBiasedMagicSkill）
       ├─ 按天命标签加权（PickDestinyBiasedMagicSkill）
       └─ 最终回退到纯随机
```

角色「魔术师」的被动技能（每局额外获得一张魔法牌）仍通过 `CharacterAttribute` 的魔法发放逻辑生效，不受此约束影响。

### Table Scene (`Game_Table`)

| Component | File | Description |
| --- | --- | --- |
| `TableSceneInterface` | UI/GameOperationPanel/ | World map / NPC list |
| `CharacterTable` | OBJ/CharacterTable/ | NPC table entries on the board |
| `CharacterTableParent` | OBJ/CharacterTable/ | Parent container for tables |

NPC selection shows:
- Character icon + name
- Stake amount, power tier
- AI level indicator
- Boss / Destiny flags

### Game Scene (`Game_Game`)

Two main states:

#### In-Game Panel

| Component | File | Description |
| --- | --- | --- |
| `GameSceneInterfaceInGame` | UI/GameOperationPanel/ | Poker game UI root |
| `BettingPanel` | UI/GamePanel/ | Check/Call/Raise/Fold/AllIn buttons |
| `BettingRaise` | UI/GamePanel/ | Raise amount slider/input |
| `DicePanel` | UI/GamePanel/ | Dice selection and roll |
| `MagicJokerPanel` | UI/GamePanel/ | Magic/Joker card use buttons |
| `BetDis` | UI/GamePanel/ | Betting display (chips, pot) |
| `CharacterIcon` | UI/GamePanel/ | Character avatar + status |
| `StatusIconStrip` | UI/GamePanel/ | Active buffs/debuffs display |
| `ContinuePanel` | UI/GamePanel/ | Round result → continue/return |
| `InGameSettingsPanel` | UI/GamePanel/ | Pause settings overlay |

#### Not-In-Game Panel

| Component | File | Description |
| --- | --- | --- |
| `GameSceneInterfaceNotInGame` | UI/GameOperationPanel/ | Pre-match lobby UI — 包含 PreBattleLoadoutPanel（见下方详细说明） |

### Meta-Unlock Scene (`Game_MetaUnlock`)

| Component | File | Description |
| --- | --- | --- |
| `MetaUnlockPanel` | UI/GameOperationPanel/ | Meta-progression hub |
| `CharacterUnlockPanel` | UI/GameOperationPanel/ | Character unlock |
| `DiceUnlockPanel` | UI/GameOperationPanel/ | Dice type unlock |
| `MigicUnlockPanel` | UI/GameOperationPanel/ | Magic card unlock |
| `TicketUnlockPanel` | UI/GameOperationPanel/ | Ticket exchange |
| `CurUnlock` / `NeedUnlock` | UI/GameOperationPanel/ | Unlock progress UI |
| `UnlockBtn` | UI/BtnGroup/ | Unlock action buttons |

---

## UI Transition System

`UITransition.cs` handles animated transitions between UI states:
- Show/hide with tweening (DOTween)
- Fade, slide, scale effects
- Configurable duration and easing

---

## Rule Modifier UI

| Component | File | Description |
| --- | --- | --- |
| `RuleDisplayPanel` | UI/RuleModifier/ | Shows active rules during match |
| `RuleCardUI` | UI/RuleModifier/ | Individual rule card representation |

Auto-instantiated by `RuleModifierManager.TryInitUI()` when rules are generated.

---

## Key UI Interaction Flow (In-Game)

```
Player's turn
  │
  ├─ Betting Phase:
  │     └─ BettingPanel appears
  │          ├─ Check (if no outstanding bet)
  │          ├─ Call (match current bet)
  │          ├─ Raise (slider → BettingRaise panel)
  │          ├─ Fold
  │          └─ All-In
  │
  ├─ Dice Phase:
  │     └─ DicePanel appears
  │          ├─ Select a die
  │          ├─ View face values
  │          └─ Use / Cancel
  │
  ├─ Magic/Joker Phase:
  │     └─ MagicJokerPanel appears
  │          ├─ Select magic card
  │          ├─ Select joker
  │          └─ Confirm / Cancel
  │
  └─ Showdown:
        └─ ContinuePanel appears
             ├─ View settlement result
             ├─ Continue next round
             └─ Return to table
```
