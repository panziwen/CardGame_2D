# Dice Poker Saga — Demo 发布计划

> 目标：2026年10月 Steam 新品节 Demo
> 当前日期：2026年5月
> 剩余时间：约 4 个月

---

## 一、项目当前状态

### 1.1 已完成（可直接复用）

| 类别 | 状态 | 详情 |
| --- | --- | --- |
| **核心游戏系统** | ✅ 全部完成 | 22 个系统均有完整实现（AISystem 3867 行、GameFlow 2280 行等） |
| **UI 系统** | ✅ 全部完成 | 1 个主控预制体 + 11 个子面板预制体 + 30+ UI 脚本，完整绑定 |
| **游戏流程** | ✅ 全部完成 | 德州扑克完整状态机、骰子系统、下注/加注/All-In/摊牌全链路 |
| **角色数据** | ✅ 全部完成 | 38 个角色预制体、BGDatabase 数据驱动 |
| **规则修改器** | ✅ 全部完成 | 规则生成管线、天命包、互斥约束、UI 展示 |
| **AI 系统** | ✅ 全部完成 | Equity 采样 + 对手画像 + 长期记忆 + Boss 多阶段 |
| **存档系统** | ✅ 全部完成 | 分裂格式 + 原子写入 + SHA256 校验 + 迁移管线 |
| **编辑器工具** | ✅ 全部完成 | 回归测试、验证器、批量处理、规则编辑器 |
| **启动流程** | ✅ 全部完成 | StartupBootstrap 自动补全 Camera/EventSystem，GameManager 健壮初始化 |

### 1.2 有代码但需验证

| 类别 | 说明 | 风险 |
| --- | --- | --- |
| **音频系统** | 代码完整，但音频文件在 `AlAudios/`（非 Resources 目录），`Resources.Load` 加载不到 | 低，仅需移动文件 |
| **全流程通关** | 各系统独立完整，但从未做过完整的 Title→Showdown 串联测试 | 中，需尽早走通 |

### 1.3 需要新建/调整

| 类别 | 说明 | 工作量 |
| --- | --- | --- |
| **5 个空场景** | Game_Start / CharacterSelect / Table / Game / MetaUnlock 均无场景内容。功能依赖 GlobalUIManager 跨场景提供 UI，但缺少背景/氛围装饰 | 每场景 15~30 分钟 |
| **PlayerSettings** | companyName=DefaultCompany、Unity 闪屏开启、无自定义图标 | 0.5 天 |
| **Demo 内容裁剪** | 无 `DEMO_BUILD` 脚本宏，无 Demo 入口/限制逻辑 | 1~2 天 |
| **Steamworks 接入** | 无任何 Steam 集成代码 | 3~5 天 |
| **Demo 构建脚本** | 无自动化构建管线 | 1 天 |

---

## 二、场景架构说明（重要）

5 个场景为空 **是设计预期**，不是 Bug：

```
StartupBootstrap ([RuntimeInitializeOnLoadMethod])
  └─ 自动创建 Camera + EventSystem（如果缺失）

GameManager (DontDestroyOnLoad 单例)
  └─ 实例化 GameSceneInterface.prefab（携带所有 UI 面板跨场景存活）

SceneFlowController.DoLoad()
  └─ SceneManager.LoadSceneAsync("Game_XX")
  └─ NotifySceneReady() → ShowOnly(AppScene)
       └─ GlobalUIManager 隐藏所有面板，只显示当前场景对应的面板
```

因此空场景**不影响功能运行**。Demo 只需为每个场景加上背景图/装饰物即可。

---

## 三、工作分解（按优先级）

### 🥇 P0 — 必须完成（Demo 可正常运行）

| # | 工作项 | 预估工时 | 详情 |
|---|--------|---------|------|
| 1 | **全流程通关验证** | 2~4 周 | 从 Title→Start→CharSelect→Table→Game→Showdown 走一遍，修复所有阻断性 Bug |
| 2 | **音频文件整合** | 0.5 天 | 将 `AlAudios/` 下的 MP3 移到 `Resources/Audio/`，确认 AudioSystem 路径正确 |
| 3 | **PlayerSettings 配置** | 0.5 天 | 设置 companyName、productName、版本号、关闭 Unity 闪屏、设置自定义图标 |
| 4 | **场景背景装饰** | 2~3 天 | 为 5 个场景添加背景图、氛围元素（已有 UI 功能，只需视觉） |
| 5 | **Demo 内容裁剪** | 1~2 天 | 添加 `DEMO_BUILD` 宏，限制为第 1 章 + 固定 2~3 个角色 + 跳过选人流程 |

### 🥈 P1 — 建议完成（影响新品节效果）

| # | 工作项 | 预估工时 | 详情 |
|---|--------|---------|------|
| 6 | **Steamworks 接入** | 3~5 天 | Steam SDK 集成 + SteamManager + Steam Playtest 配置，用于新品节 Demo 分发 |
| 7 | **Demo 构建脚本** | 1 天 | 自定义 Build 窗口，一键输出 Demo 包（含宏定义、压缩、输出路径） |
| 8 | **性能优化** | 1 周 | Build 大小控制（评估 DOTS/Odin/Dialogue System 影响），加载速度优化 |

### 🥉 P2 — 锦上添花

| # | 工作项 | 预估工时 | 详情 |
|---|--------|---------|------|
| 9 | **新品节宣传材料** | 1~2 周 | 截图 / 预告片 / GIF / 商店页面文案 / Wishlist 页面配置 |
| 10 | **Bug 修复与打磨** | 持续 | 从全流程走通开始持续修 Bug，直到提包前 |
| 11 | **本地化补充** | 2~3 天 | 目前仅中文，Demo 可补充英文 UI 文本 |
| 12 | **规则词缀桌内容扩充** | 3~5 天 | 增加更多规则词缀，提升 Demo 内容新鲜感 |

---

## 四、时间线（建议）

```
6月          7月          8月          9月          10月
│            │            │            │            │
├─ P0 冲刺 ──┤            │            │            │
│  全流程验证  │            │            │            │
│  音频整合    │            │            │            │
│  PlayerSettings           │            │            │
│  场景装饰    │            │            │            │
│  Demo 裁剪   │            │            │            │
│            ├─ P1 冲刺 ──┤            │            │
│            │  Steamworks │            │            │
│            │  构建脚本    │            │            │
│            │  性能优化    │            │            │
│            │            ├─ P0/P1 收尾 ┤            │
│            │            │  Bug 修复   │            │
│            │            │  内部测试   │            │
│            │            │            ├─ 新品节准备 ┤
│            │            │            │  截图/视频   │
│            │            │            │  商店页面    │
│            │            │            │  Wishlist   │
│            │            │            │            │ 🎯 新品节
│            │            │            │            │
│ ← 6周 P0 → │ ← 4周 P1 →│ ← 3周收尾 →│ ← 2周宣发 →│
│            │            │            │            │
│                   余量：约 4 周缓冲                  │
```

### 关键里程碑

| 里程碑 | 时间 | 验收标准 |
| --- | --- | --- |
| M1: 全流程可通关 | 6 月底 | 从 Title 到 Showdown 完整走通，无阻断 Bug |
| M2: Demo 内容定型 | 7 月底 | Demo 内容裁剪完成，Steam 构建可运行 |
| M3: 内部 QA | 8 月底 | 内部走完所有 Demo 内容，Bug 修复完毕 |
| M4: 新品节报名 | 9 月初 | 提交 Steam 新品节报名（通常需提前 1~2 个月） |
| M5: 商店页面上线 | 9 月中旬 | Wishlist 页面公开，开始积累 |
| M6: 提包 | 9 月底 | Demo 构建提交 Steam |
| M7: 🎯 新品节 | 10 月 | Demo 正式上线 |

---

## 五、风险与缓解

| 风险 | 概率 | 影响 | 缓解措施 |
| --- | --- | --- | --- |
| **全流程连环 Bug** | 中 | 高 | 尽早开始贯穿测试，每周走一遍完整流程 |
| **Build 包过大** | 中 | 中 | Demo 裁剪时移除不必要 DLL，考虑剥离 DOTS（若不用） |
| **Steam 审核/新品节截止错过** | 低 | 高 | 提前关注 Steamworks 新品节报名截止日期 |
| **内容量不足以支撑 Demo 体验** | 低 | 中 | 规则词缀桌天然提供重玩性，1 章 + 多个 NPC 已足够 |
| **无英文导致海外曝光损失** | 中 | 中 | Demo 前至少补充基础英文 UI |

---

## 六、Demo 内容建议

### Demo 范围

| 项目 | 内容 |
| --- | --- |
| **可用角色** | 2~3 个（推荐：幸运少女、魔术师、赌徒 — 覆盖运气/策略/风险三种风格） |
| **章节** | 第 1 章（前 5 个 NPC + 1 个 Boss） |
| **AI 难度** | Junior / Intermediate |
| **规则修改器** | 启用，概率 10%（让玩家体验规则词缀桌概念） |
| **骰子类型** | D6 基础骰（展示 D8 解锁预览但不可用） |
| **游戏时长** | 约 20~40 分钟 |
| **数据继承** | Demo 存档独立，不继承到正式版 |

### Demo 专属体验优化

- 跳过 Title 动画直接进入角色选择
- 固定 2~3 个角色免解锁
- 新手教程默认开启（现有 5 步 TutorialFlow 直接可用）
- Demo 结束后弹出 Wishlist 引导页
- 暂停菜单显示"加入愿望单"按钮（Wishlist URL 通过 Steamworks 获取）

---

## 七、参考文档

| 文档 | 路径 |
| --- | --- |
| 场景流转逻辑 | `docs/core/game-flow.md` |
| UI 面板结构 | `docs/infra/ui-scenes.md` |
| 回合与教程 | `docs/core/turnflow-tutorial.md` |
| 完整设计案 | `docs/design/Dice Poker Saga 完整游戏设计文档.md` |
| 角色表 | `docs/gameplay/data-model.md`（Character Reference Tables 节） |
| 销量预估 | `docs/sales-estimate.md` |
