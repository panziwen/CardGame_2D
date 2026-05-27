# Skill & Buff System

## 概述

基于事件驱动的技能框架。技能响应游戏事件（`TriggerTiming`），产生 Momentum/Linkage 等效果。

---

## Skill 类层次

```
Skill (abstract)
  ├── CharacterSkill  — 角色被动技能
  ├── DiceSkill       — 骰面技能
  ├── BuffSkill       — 持续状态效果
  └── MagicCard       — 可打出的魔法卡
```

### Skill 基类核心结构

```csharp
public abstract class Skill
{
    protected Character   Owner;
    public    SkillData   SkillDataEntity { get; private set; }
    public    TriggerTiming TriggerTiming { get; protected set; }
    public    TriggerTiming UnloadTiming  { get; protected set; }

    public void Setup(SkillData data, Character owner, EventCenter globalEventCenter)
    {
        SkillDataEntity = data;
        Owner           = owner;
        GlobalEventCenter = globalEventCenter;
        if (!IsInitialized) { OnInit(); IsInitialized = true; }
        EventListener();
    }

    protected abstract void OnEffect();     // 子类实现具体效果

    public void Trigger(SkillTriggerContext context)
    {
        CurrentContext = context;
        EventCenter.SkillEff.Invoke();      // → OnEffect()
        if (context != null)
        {
            context.EffectDispatchCount++;
            GlobalEventCenter.OnSkillEffect.Invoke(context);
        }
    }
}
```

生命周期：`OnInit()` → `EventListener()` → `Trigger()` → `OnEffect()` → `TriggerEnd()` → `OnUnload()`

---

## SkillTriggerContext — 技能上下文

每次技能触发时，携带完整的上下文数据：

```csharp
public class SkillTriggerContext
{
    public TriggerTiming   Timing;           // 何时触发
    public SkillSourceType SourceType;       // 来源：被动/卡牌/骰子/下注...
    public Character       SourceCharacter;  // 触发者
    public Character       TargetCharacter;  // 目标
    public CardCell        SourceCard;       // 涉及的牌
    public DiceSkill       DiceSkill;        // 骰子技能
    public JokerKind       JokerKind;        // 小/大王
    public ActionType      BettingAction;    // 下注动作
    public bool            LinkageTriggered; // 是否触发了连携
    public int             MomentumDelta;    // Momentum 变化量
    public LinkageTagType  ProducedLinkageTag;
    public LinkageTagType  ConsumedLinkageTag;
}
```

核心辅助方法：

| 方法 | 作用 |
| --- | --- |
| `AddLinkageTag(tag)` | 给所有者添加连携标签 |
| `ConsumeLinkageTag(tag)` | 消耗所有者的连携标签 |
| `TryGainMomentum(amount, reason, ignoreRoundCap)` | 增加 Momentum |
| `TrySpendMomentum(amount, reason)` | 消耗 Momentum |
| `Clone()` | 深拷贝（被动技能分发时使用） |

---

## SkillFlow — 事件管道

所有技能相关事件通过 `GlobalEventCenter` 广播：

```csharp
SkillFlow.EmitSkillTiming(timing, sourceType, sourceCharacter, ...)
  └─ GlobalEventCenter.OnSkillTrigger.Invoke(context)
       ├─ Character.OnSkillTrigger() → 检查被动技能是否匹配
       ├─ SkillVfxSystem → 播放对应 VFX
       └─ ...
```

完整卡牌生命周期：

```csharp
EmitCardPlayStart()    → OnAnyCardPlayed + type-specific start
EmitCardSpecificTiming() → OnMagicCardPlayed / OnJokerCardPlayed
EmitCardPlayEnd()      → OnAnyCardPlayedEnd + type-specific end
```

---

## TriggerTiming 枚举

| Timing | 触发时机 |
| --- | --- |
| `OnRoundStart` | 每局开始 |
| `OnTurnStart` / `OnTurnEnd` | 回合开始/结束 |
| `BeforeBettingAction` / `OnBettingAction` / `AfterBettingAction` | 下注前/中/后 |
| `OnCardPlayed` | 打出扑克牌 |
| `OnMagicCardPlayed` / `OnMagicCardPlayedEnd` | 魔法卡生命周期 |
| `OnJokerCardPlayed` / `OnJokerCardPlayedEnd` | 王炸生命周期 |
| `BeforeBurnCard` / `OnBurnCard` / `AfterBurnCard` | 烧牌生命周期 |
| `BeforeDiceSkill` / `OnDiceSkill` / `AfterDiceSkill` | 骰子技能生命周期 |

---

## CharacterSkill — 被动技能

角色被动技能定义在 `CharacterData.f_PositiveEffect` 中，格式：`"Skill: SkillName1, SkillName2"`

解析流程：
1. 从 DB 加载 `SkillData` → `SkillLibrary.GenSKillByCellName()`
2. 自动检测触发时机（根据技能名称关键词猜测）
3. 注册到 `Character.OnSkillTrigger()` 监听

```csharp
private void InitPassiveSkills()
{
    foreach (var skillName in ExtractPassiveSkillNames(Data.f_PositiveEffect))
    {
        var skillData = DBTool.GetSkillData(skillName);
        var skill = SkillLibrary.GenSKillByCellName(skillData) as CharacterSkill;
        skill.ConfigureTiming(GuessPassiveTriggerTiming(skillData));
        skill.Setup(skillData, this, GlobalEventCenter);
        _passiveSkills.Add(skill);
    }
    TryAddBossPassives();  // Boss 额外技能
}
```

### Boss 被动技能（按章节注入）

| 技能 | 章节 | 效果 |
| --- | --- | --- |
| `BossMomentumOverclock` | 2+ | Momentum 获取加成 |
| `BossRelentlessRhythm` | 3+ | 操控回合节奏 |
| `BossPredatoryRaise` | 2+ | 加注行为调整 |
| `BossFinaleBlitz` | 3+ | 终局施压 |
| `BossOpeningProbe` | 2+ | 早期洞察 |
| `BossMidfightClamp` | 3+ | 中期压制 |

---

## Momentum 系统

核心实现位于 `CharacterAttribute.cs`：

```csharp
public class CharacterAttribute
{
    public const int MaxMomentum = 5;
    public const int MomentumGainCapPerStreet = 2;  // 每回合获取上限

    public int Momentum => SelfSaveData.Momentum;
    public int RoundMomentumGain => SelfSaveData.RoundMomentumGain;
}
```

### 获取 Momentum

```csharp
public bool TryGainMomentum(int amount, string reason = "", bool ignoreRoundCap = false)
{
    if (amount <= 0) return false;
    var current = Momentum;
    if (current >= MaxMomentum) return false;

    // 每回合每街有获取上限
    var capLeft = ignoreRoundCap ? amount
                                 : Mathf.Max(0, MomentumGainCapPerStreet - RoundMomentumGain);
    var delta = Mathf.Min(amount, capLeft, MaxMomentum - current);
    if (delta <= 0) return false;

    SelfSaveData.Momentum += delta;
    SelfSaveData.RoundMomentumGain += delta;
    // ...
}
```

### 消耗 Momentum

```csharp
public bool TrySpendMomentum(int amount, string reason = "")
{
    if (amount <= 0) return false;
    var current = Momentum;
    if (current < amount) return false;
    SelfSaveData.Momentum -= amount;
    return true;
}
```

### 获取途径

| 动作 | Momentum | 限制 |
| --- | --- | --- |
| Check | +1 | 受 cap 限制 |
| Call | +1 | 受 cap 限制 |
| Raise | +1（Burst 额外+1） | 受 cap 限制 |
| AllIn | +1 | **无视 cap** |
| 负面骰面 | +1 | 受 cap 限制 |

### 消耗途径

魔法卡消耗不同的 Momentum 量（定义在 `MagicMomentumCostBySkill`）：

| 魔法卡 | 消耗 | 魔法卡 | 消耗 |
| --- | --- | --- | --- |
| LuckyBlessing | 1 | TemporalEdge | 2 |
| DivineProtection | 1 | ChaosLoop | 2 |
| Clairvoyance | 1 | DominionShift | 2 |
| MindLock | 2 | DreadReprisal | 2 |
| CursedTouch | 1 | ChaosDividend | 2 |
| MisfortuneStrikes | 2 | ... | ... |

---

## Linkage 连携系统

### 标签类型

```csharp
public enum LinkageTagType
{
    None = 0,
    Insight,   // 洞察 — 控制型
    Pressure,  // 压制 — 爆发型
    Chaos,     // 混沌 — 翻盘型
    Guard      // 守势 — 翻盘型
}
```

### 标签生命周期

```csharp
// 添加标签（不重复）
public bool TryAddLinkageTag(LinkageTagType tag)
{
    var tags = GetOrCreateLinkageTags();
    if (tags.Contains(tag)) return false;  // 不重复添加
    tags.Add(tag);
    return true;
}

// 消耗标签
public bool TryConsumeLinkageTag(LinkageTagType tag)
{
    var tags = GetOrCreateLinkageTags();
    return tags.Remove(tag);
}

// 消耗任意标签（优先 Insight > Pressure > Guard > Chaos）
public bool TryConsumeAnyLinkageTag(out LinkageTagType consumedTag) { ... }
```

### 标签产出规则

| 动作 | Control | Burst | Comeback |
| --- | --- | --- | --- |
| Check/Call | Insight + Guard | Guard | Guard |
| Raise | Insight + Pressure | **Pressure** | Pressure |
| AllIn | Insight + Pressure | Pressure | Pressure |
| 正面骰面 | Insight | — | — |
| 负面骰面 | — | — | Chaos |

### 角色 Archetype 与连携风格

| Archetype | 关键词 | 策略 |
| --- | --- | --- |
| `Control` | controller, telepathy, insight | 信息差与节奏控制 |
| `Burst` | tyrant, pressure, extreme gamble | 高风险高回报 |
| `Comeback` | comeback, chaos, guard | 防守反击 |

Archetype 通过 `CharacterData` 中的关键词推断（`f_LinkageArchetypeKey`）。

---

## Buff 系统

### 定义

| 类型 | 说明 |
| --- | --- |
| `BuffDefinition` | ScriptableObject，配置 buff 参数 |
| `BuffInstance` | 运行时实例，含层数和剩余时间 |

### BuffDurationType（Flag 组合）

```csharp
[Flags]
public enum BuffDurationType
{
    None        = 0,
    ByRound     = 1 << 0,  // 按大回合计数
    ByGameState = 1 << 1,  // 按游戏状态（如每次 bet）
    ByMatch     = 1 << 2,  // 按对局计数
    ByTurn      = 1 << 3   // 按回合步数
}
```

### 已实现 Buff

| Buff | 类型 | 效果 |
| --- | --- | --- |
| LuckyDraw | 正面 | 随机抽一张牌，若是魔法牌立即获得 |
| IncreaseChips | 正面 | 获得当前下注的 % |
| DoubleDiceLuck | 正面 | 下次骰子 +1 |
| FriendshipBonus | 正面 | 查看对方暗牌 |
| StrongHandCombo | 正面 | 交换一张手牌与公共牌 |
| LuckyMoment | 正面 | 下轮免除盲注 |
| LoseChips | 负面 | 失去 % 筹码 |
| SelfSabotage | 负面 | 弃一张手牌 |
| MissedOpportunity | 负面 | 只能跟注 |
| LockedGame | 负面 | 下轮强制弃牌 |
| ExchangeHands | 中立 | 与对手交换一张牌 |
| ReversalOpportunity | 中立 | 反转下次骰子事件 |
| ComebackChance | 中立 | 阶段前查看对方暗牌 |
