# Design Mismatch: Loadout 面板魔法技能预选

**状态**: ✅ 已修复

---

## 问题描述

`PreBattleLoadoutPanel`（战前配置面板）允许玩家在进入世界前从已解锁池中**预选一个魔法技能焦点**（Magic Focus），并有前后切换按钮浏览可用魔法。而设计文档第 5.1 节写明魔法卡为**开局随机发放**，不由玩家预选。

## 影响范围

| 范围 | 说明 |
| --- | --- |
| 设计违反 | 设计文档 5.1 节："开局随机发放魔法牌" |
| 玩家体验 | 玩家在选人阶段多了一个不必要的配置步骤，且魔法预选与"开局随机"的设计意图矛盾 |
| 存档污染 | `LoadoutPreferredMagicSkillId` 字段写入存档，但该偏好不应存在 |

## 根因

实现 Loadout 面板时将骰子选择（符合设计）的模式复制到了魔法技能上，把魔法也做成了可预选的装备式 UI，未与设计文档核对。

## 修复方案

### 代码

| 文件 | 改动 |
| --- | --- |
| `GameSceneInterfaceNotInGame.cs` | 移除 `loadoutMagicText` / `loadoutPrevMagicBtn` / `loadoutNextMagicBtn` 序列化字段、自动绑定、按钮事件、UI 刷新逻辑、数据构建、偏好校验 |
| `DataStream.cs` | `GetRandomUnlockedMagicSkill()` 删除 `LoadoutPreferredMagicSkillId` 偏好分支（45%概率返回预选） |
| `UIProductionPrefabInstaller.cs` | 移除编辑器工具中魔法 UI 元素的创建和注册 |
| `SaveSystemClass.cs` | `LoadoutPreferredMagicSkillId` 保留字段（向下兼容），不再被任何代码读取 |

### 文档

| 文件 | 改动 |
| --- | --- |
| `docs/infra/ui-scenes.md` | 面板子元素表移除魔法 3 项，初始化流程移除魔法分支，底部增加"设计约束"章节 |
| `Agent.md` | 更新最新变更和进度日志 |

## 修复后行为

- Loadout 面板只显示角色名和骰子选择
- 魔法技能进入 `Game_Game` 场景时由 `DataStream.GetRandomUnlockedMagicSkill()` 按以下权重随机发放：
  1. 角色 persona 偏好加权（`PickPersonaBiasedMagicSkill`）
  2. 天命标签加权（`PickDestinyBiasedMagicSkill`）
  3. 纯随机回退

## 验证

- [ ] Loadout 面板不再显示魔法相关 UI
- [ ] 进入游戏后仍能正常获得魔法卡（随机发放）
- [ ] 旧存档加载不报错（`LoadoutPreferredMagicSkillId` 字段保留但被忽略）
