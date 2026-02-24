# Dice Poker Saga - Rule Modifier Table

## 功能简介
该系统为每局对局引入随机规则变体，提升重玩性。规则分为基础、流程、信息、骰子、增益五类。

## 已实现的规则 (示例)
1. **Low Hand Wins (Base_LowWin)**: 牌型分越小越容易获胜（逆向结算）。
2. **Forced Action (Proc_ForceBet)**: 禁止 Check，必须下注或弃牌。
3. **One Open (Info_OneOpen)**: NPC 会有一张手牌保持公开。

## 部署与使用说明
1. **生成数据**: 在 Unity 顶部菜单点击 `Tools -> Generate Test Rules` 生成基础规则资源（存储于 `Resources/Rules`）。
2. **UI 自动化**: 系统会自动尝试在 `GameSceneInterfaceInGame` 下实例化 `Resources/Prefabs/UI/RuleDisplayPanel`。
   - *注意*: 请确保你创建了对应的 UI 预制体并放置在上述路径。
3. **逻辑集成**: 
   - `GameFlow`: 自动触发规则生成。
   - `RuleModifierManager`: 提供 `HasRule` 和参数获取接口。

## 开发者指南
- **添加新规则**: 在 Project 窗口右键 `Create -> RuleModifier -> Rule`，填写 ID 和属性即可。
- **扩展逻辑**: 在需要规则干预的地方调用 `RuleModifierManager.I.HasRule("Your_Rule_ID")`。

---
