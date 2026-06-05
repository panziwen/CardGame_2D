# GameFlow 鐘舵€佹満

## 姒傝堪

`GameFlow` 缁ф壙 `BaseSystem`锛岀鐞嗕竴灞€娓告垙鐨勯樁娈电姸鎬佹祦杞€傛牳蹇冩暟鎹槸 `DataStream.I.CurrentState`锛坄GameState` 鏋氫妇锛夈€?
## 状态流转
```
NotStarted
    └─ ▸ GameStart (事件触发)
    └─ ▸ PreFlop
    │     ├─ DealHoleCards → PreFlopDice(可选掷骰) → PreFlopBetting
    │     │     └─ TurnEnd(Betting) → 完成 → ChangeGameState
    │     └─ TurnEnd(Dice) → 完成 → ChangeGameState
    └─ ▸ Flop (发公共牌)
    ├─ FlopBetting
    │     └─ TurnEnd(Betting) → 完成 → 判断 NeedsDiceSubPhase
    │           ├─ Yes → TurnStart(Dice) → Dice子阶段 → TurnEnd(Dice) → 回到 Betting
    │           └─ No  → 下一阶段
    └─ ▸ Turn (发第4张公共牌)
    ├─ TurnBetting  (同上，含 Dice 子阶段)
    └─ ▸ River (发第5张公共牌)
    ├─ RiverBetting (同上)
    └─ ▸ Showdown (摊牌)
    ├─ EndRound (结算)
    └─ ▸ RoundEnd (收集结果)
    ├─ 非最后一局 → 回到 PreFlop 下一轮
    └─ 最后一局   → GameOver
```

## 鍥炲悎鍐呭瓙闃舵 (Turn-Driven States)

`PreFlopBetting` / `FlopBetting` / `TurnBetting` / `RiverBetting` 杩欏洓涓姸鎬佽蛋**鍥炲悎椹卞姩**閫昏緫锛?
1. `TurnFlow` 鎺у埗 Betting 鈫?Dice 瀛愰樁娈典氦鏇?2. `TurnEnd(TurnPhaseExternal.Betting)` 鈫?妫€鏌ユ槸鍚︽湁鐜╁ Fold锛?   - 鏄?鈫?`ForceEndRoundByFold()` 鐩存帴璺冲埌 `EndRound`
   - 鍚?鈫?`CompleteCurrentPhase()` 鈫?鎺ㄨ繘涓嬩竴闃舵
3. `NeedsDiceSubPhase()` 鍒ゆ柇鏄惁闇€瑕?Dice 瀛愰樁娈碉紙FlopBetting/TurnBetting/RiverBetting 闇€瑕侊級
4. Dice 瀛愰樁娈电粨鏉熷悗鍥炲埌 Betting

## 鏍稿績鏂规硶

| 鏂规硶 | 瑙﹀彂鏃舵満 | 琛屼负 |
|---|---|---|
| `StartGame()` | `GameStart` 浜嬩欢 | 鍒濆鍖栬鑹茶繛鎺ャ€佹暟鎹噸缃€佽缃簞瀹躲€佸彂鐗屻€佸洖鍚堝紑濮?|
| `ResumeGame()` | `GameResume` 浜嬩欢 | 浠庡瓨妗ｆ仮澶嶏紝璺宠繃鍒濆鍖栧彧鎭㈠闃舵 |
| `ChangeNextStep()` | `ChangeGameState` 浜嬩欢锛堝唴閮級 | 鏍规嵁褰撳墠鐘舵€佹帹杩涘埌涓嬩竴鍚堟硶闃舵 |
| `OnPhaseCompleted()` | `OnPhaseCompleted` 浜嬩欢 | 鏍囪褰撳墠闃舵瀹屾垚锛屾帹杩涚姸鎬?|
| `HandlePhaseCompleted()` | 浜嬩欢鍝嶅簲 | 鍥炲悎椹卞姩鐘舵€佷笅鐨勯樁娈靛畬鎴愬鐞?|
| `ForceEndRoundByFold()` | 鐜╁ Fold | 寮哄埗缁撶畻 |
| `SomeOneAllIn()` | `AllIn` 浜嬩欢 | 璁板綍 All-in 鏃剁殑闃舵锛屽悗缁彂鐗岀壒娈婂鐞?|

## 鍏抽敭璁捐缁嗚妭

- **闃查噸澶嶈皟鐢?*锛歚_phaseStamp` + `_phaseCompletedStamp` 鏈哄埗纭繚 `CompleteCurrentPhase()` 鍦ㄥ悓涓€闃舵鍐呭彧瑙﹀彂涓€娆?- **FailSafe**锛歚_endRoundFailSafeCoroutine` 鍏滃簳鍗忕▼锛岄槻姝㈠洖鍚堝崱姝?- **AllIn 琛ュ伩**锛氬綋鏈変汉 All-in 鏃惰褰?`_allInOriginState`锛屽悗缁叕鍏辩墝鎸夊師濮嬮樁娈靛彂鏀捐€岄潪鍔犻€熻烦杩?- **Boss 鎴?*锛歚BossPhase` 鏋氫妇锛圢one / Opening / Midfight / Finisher锛夋帶鍒?Boss 闃舵琛屼负

## 闃舵鍒ゅ畾鍑芥暟

| 鍑芥暟 | 鐢ㄩ€?|
|---|---|
| `IsTurnDrivenState(state)` | 鍒ゆ柇鏄惁鍦?Betting 鍥炲悎椹卞姩鐘舵€佷腑 |
| `NeedsDiceSubPhase(state)` | 鍒ゆ柇鏄惁闇€瑕佹彃鍏ラ瀛愬瓙闃舵 |
| `HasAnyFolded()` | 妫€鏌ユ槸鍚︽湁鐜╁ Fold |
