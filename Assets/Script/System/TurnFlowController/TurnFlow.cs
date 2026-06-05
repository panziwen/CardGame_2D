using System;
using System.Collections;
using UnityEngine;

public class TurnFlow : BaseSystem
{
    // 回合驱动引擎 — 管理 Betting/Dice 子阶段的轮流执行
    // 宏观由 GameFlow 驱动（发牌→下注→发牌），微观由本类调度
    // ── 实例引用 ──
    private static TurnFlow _active;  // 单例引用
    private        bool     _firtBet; // PreFlop首次下注标记

    private GameOperation _gameOperation; // 运行时配置

    // ── 当前阶段 ──
    private TurnPhaseExternal _turnPhaseExternal; // Betting / Dice / None

    // ── 超时系统（仅玩家回合生效）──
    private Coroutine          _turnTimeoutCoroutine;              // 超时协程
    private bool               _turnTimeoutPaused;                 // 暂停中（设置界面打开）
    private float              _turnTimeoutRemainingSeconds = -1f; // 剩余秒数
    private int                _turnTimeoutStamp;                  // 超时版本戳（防旧协程残留）
    private float              _turnTimeoutTotalSeconds;           // 总超时秒数
    private bool               _turnTimeoutUiActive;               // UI 是否在显示倒计时
    private CharacterAttribute curCharacterAtt;
    private CharacterAttribute PlayerAtt => DataStream.I.PlayerAtt;

    private CharacterAttribute NpcAtt => DataStream.I.NpcAtt;

    private bool _isWaitingForPlayerInput; // 是否在等待玩家操作（供外部UI/技能查询）

    public static bool IsWaitingForPlayer
    {
        get => _active is { _isWaitingForPlayerInput: true };
    }

    // 超时 UI 状态查询 — 供外部（UI）获取倒计时剩余秒数/总秒数/暂停状态
    // 仅在"玩家当前处于 Betting/Dice 阶段且尚未操作"时返回 true

    #region 回合超时系统

    public static bool TryGetTurnTimeoutUiState(out float remainingSeconds, out float totalSeconds, out bool paused)
    {
        remainingSeconds = 0f;
        totalSeconds     = 0f;
        paused           = false;

        if (_active == null || !_active._turnTimeoutUiActive)
            return false;
        if (!DataStream.TryGetExisting(out var ds) || ds == null)
            return false;
        var actor = ds.CurrentTurnActor;
        var phase = ds.CurrentTurnPhase;
        if (actor == null || !actor.IsPlayer)
            return false;
        if (phase is not (TurnPhaseExternal.Betting or TurnPhaseExternal.Dice))
            return false;
        if (phase == TurnPhaseExternal.Betting && actor.HasActed)
            return false;
        if (phase == TurnPhaseExternal.Dice && actor.HasUsedDice)
            return false;

        remainingSeconds = Mathf.Max(0f, _active._turnTimeoutRemainingSeconds);
        totalSeconds     = Mathf.Max(0f, _active._turnTimeoutTotalSeconds);
        paused           = _active._turnTimeoutPaused;
        return totalSeconds > 0f;
    }

    #endregion

    #region 初始化与生命周期

    private static void MarkSaveDirty()
    {
        if (SaveSystemSever.I == null) return;
        SaveSystemSever.I.MarkDirty();
    }

    // 初始化 — 设置单例引用 + 事件监听
    public void Init(GameOperation gameOperation = null)
    {
        _active        = this;
        _gameOperation = gameOperation;
        EventListener();
    }

    #endregion

    #region 回合核心流程

    // 设置新回合（入口：GameFlow 通过 TurnStart 事件调用）
    // 1. 如果是 PreFlopBetting 的第一次 Betting，重置双方下注轮状态
    // 2. 设置 _turnPhaseExternal、清存档 phase、停旧超时
    // 3. 缺参与者时回退场景
    // 4. 仲裁当前行动者：（存档恢复角色 > 规则仲裁）
    // 5. 调用 StartTurn() 执行该回合
    private void SetCurTurn(TurnPhaseExternal turnPhaseExternal)
    {
        if (turnPhaseExternal is TurnPhaseExternal.Betting &&
            PlayerAtt != null                              &&
            NpcAtt    != null                              &&
            PlayerAtt.HasActed                             &&
            NpcAtt.HasActed                                &&
            !_firtBet)
        {
            _firtBet = true;
            DataStream.I.CurGameSaveData.ResetBettingRound();
            PlayerAtt.Event.CharacterResetForNewRound.Invoke();
            NpcAtt.Event.CharacterResetForNewRound.Invoke();
        }

        _turnPhaseExternal = turnPhaseExternal;
        DataStream.I.SetCurrentTurnPhase(_turnPhaseExternal);
        DataStream.I.CurGameSaveData.SetSavedTurnPhase(_turnPhaseExternal);
        MarkSaveDirty();
        StopTurnTimeout();

        if (_turnPhaseExternal is TurnPhaseExternal.Betting or TurnPhaseExternal.Dice &&
            (PlayerAtt == null || NpcAtt == null))
        {
            Debug.LogWarning(
                             $"[TurnFlow] Missing participant before phase {_turnPhaseExternal}. playerReady={PlayerAtt != null}, npcReady={NpcAtt != null}. Redirecting scene flow.");
            DataStream.I.SetCurrentTurnActor(null);
            DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
            DataStream.I.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
            MarkSaveDirty();

            var fallbackScene = PlayerAtt == null ? AppScene.CharacterSelect : AppScene.World;
            GlobalUIManager.SceneFlow?.LoadScene(fallbackScene);
            return;
        }

        var resolvedByResume = ResolveResumeTurnActor(_turnPhaseExternal);
        var result           = GetCurCharacter(_turnPhaseExternal, out var rulesActor);

        if (resolvedByResume != null)
            curCharacterAtt = resolvedByResume;
        else if (result == TurnActorResult.PlayerNext)
            curCharacterAtt = PlayerAtt;
        else if (result == TurnActorResult.NpcNext)
            curCharacterAtt = NpcAtt;
        else
            curCharacterAtt = null;

        if (resolvedByResume != null && rulesActor != null && resolvedByResume != rulesActor)
            Debug.LogWarning(
                             $"[TurnFlow] Resume actor override applied: saved={resolvedByResume.CharacterName}, rules={rulesActor.CharacterName}, phase={_turnPhaseExternal}");

        StartTurn();
    }

    // 执行回合 — 设置 DataStream、发射 OnTurnStart、处理特殊状态
    // 特殊状态处理（按优先级）：
    //   null actor            → EndTurn（该街结束）
    //   LockedGame             → 强制弃牌 Fold
    //   IsSkipNextTurn           → 跳过本轮
    //   Dice + 无可用骰子       → HasUsedDice=true 自动完成
    //   正常                    → 分叉 Player/NPC 回合
    private void StartTurn()
    {
        // 守卫规则：每次回合开始前先清等待标志，避免异常快速返回残留旧状态
        _isWaitingForPlayerInput = false;
        DataStream.I.SetCurrentTurnActor(curCharacterAtt);
        MarkSaveDirty();
        GlobalEventCenter.OnTurnStart.Invoke();
        GlobalUIManager.gamePanel_InGame?.RequestRefresh();
        if (curCharacterAtt == null)
        {
            EndTurn();
            return;
        }

        curCharacterAtt.OnTurnStart(_turnPhaseExternal);

        if (curCharacterAtt.SkipNextTurnPending)
        {
            curCharacterAtt.SkipNextTurnPending = false;
            curCharacterAtt.IsSkipNextTurn      = true;
        }

        EmitSkillTiming(curCharacterAtt, TriggerTiming.OnTurnStart);

        if (_turnPhaseExternal == TurnPhaseExternal.Betting && curCharacterAtt.LockedGame)
        {
            Debug.Log($"{curCharacterAtt.CharacterName} is forced to fold by LockedGame.");
            curCharacterAtt.LockedGame = false;
            if (curCharacterAtt.Self != null)
            {
                GlobalEventCenter.BettingSystemFold.Invoke(curCharacterAtt.Self);
                return;
            }

            curCharacterAtt.HasActed = true;
            OnActionCompleted(curCharacterAtt);
            return;
        }

        // Handle "skip next turn" effects.
        if (curCharacterAtt.IsSkipNextTurn)
        {
            Debug.Log($"{curCharacterAtt.CharacterName} skips this turn.");
            curCharacterAtt.IsSkipNextTurn = false;
            curCharacterAtt.HasActed       = true;
            if (_turnPhaseExternal == TurnPhaseExternal.Dice)
                curCharacterAtt.HasUsedDice = true;

            OnActionCompleted(curCharacterAtt);
            return;
        }

        if (_turnPhaseExternal == TurnPhaseExternal.Dice && TryAutoCompleteUnavailableDiceTurn(curCharacterAtt))
            return;

        if (curCharacterAtt.IsPlayer)
            OnPlayerTurn();
        else
            OnNpcTurn();
    }

    // 结束该街 — 清 actor/phase、发射 TurnEnd 将控制权交还 GameFlow
    private void EndTurn()
    {
        _isWaitingForPlayerInput = false;
        StopTurnTimeout();
        DataStream.I.SetCurrentTurnActor(null);
        DataStream.I.SetCurrentTurnPhase(TurnPhaseExternal.None);
        DataStream.I.CurGameSaveData.SetSavedTurnPhase(TurnPhaseExternal.None);
        MarkSaveDirty();
        GlobalUIManager.gamePanel_InGame?.RequestRefresh();
        GlobalEventCenter.OnTurnEnd.Invoke();
        GlobalEventCenter.TurnEnd.Invoke(_turnPhaseExternal);
        if (_turnPhaseExternal is TurnPhaseExternal.Betting && _firtBet)
            _firtBet = false;
    }

    // 玩家回合 — 设等待标志、启动超时、发射阶段事件
    private void OnPlayerTurn()
    {
        _isWaitingForPlayerInput = true;
        StartTurnTimeoutIfNeeded(curCharacterAtt, _turnPhaseExternal);

        switch (_turnPhaseExternal)
        {
            case TurnPhaseExternal.Betting:
                GlobalEventCenter.PlaceBet.Invoke(curCharacterAtt);
                break;
            case TurnPhaseExternal.Dice:
                GlobalEventCenter.DiceTurn.Invoke(curCharacterAtt);
                break;
        }
    }

    // NPC 回合 — 清除等待标志、直接触发 AI，不经过 UI
    private void OnNpcTurn()
    {
        _isWaitingForPlayerInput = false;

        switch (_turnPhaseExternal)
        {
            case TurnPhaseExternal.Betting:
                GlobalEventCenter.AIBet.Invoke(curCharacterAtt.Self);
                break;
            case TurnPhaseExternal.Dice:
                GlobalEventCenter.AIUseDice.Invoke(curCharacterAtt.Self);
                break;
        }
    }

    // 骰子安全兜底：无可用骰子时自动设 HasUsedDice=true，避免死锁
    // 触发条件：已使用 / Fold/AllIn / 骰子包为空或全 null
    private bool TryAutoCompleteUnavailableDiceTurn(CharacterAttribute actor)
    {
        if (actor              == null) return false;
        if (_turnPhaseExternal != TurnPhaseExternal.Dice) return false;

        if (actor.HasUsedDice || actor.ActionType is ActionType.Fold or ActionType.AllIn)
        {
            actor.HasUsedDice = true;
            OnActionCompleted(actor);
            return true;
        }

        var dicePack = actor.dicePackger;
        if (dicePack == null || dicePack.Count == 0)
        {
            actor.HasUsedDice = true;
            OnActionCompleted(actor);
            return true;
        }

        var hasValidDice = false;
        for (var i = 0; i < dicePack.Count; i++)
        {
            if (dicePack[i] == null) continue;
            hasValidDice = true;
            break;
        }

        if (hasValidDice) return false;

        dicePack.Clear();
        actor.HasUsedDice = true;
        OnActionCompleted(actor);
        return true;
    }

    // 行动完成 — 玩家或 NPC 完成操作后的唯一收敛点
    // 1. 停超时 → 发 OnTurnEnd 技能时机 → 标记存档
    // 2. 查下一个行动者（GetCurCharacter）
    //     有下一个 → StartTurn()  |  无 → EndTurn()
    private void OnActionCompleted(CharacterAttribute characterAttribute)
    {
        StopTurnTimeout();
        if (curCharacterAtt != characterAttribute)
            Debug.LogWarning(
                             $"Turn callback mismatch: expected={curCharacterAtt?.CharacterName}, actual={characterAttribute?.CharacterName}.");

        EmitSkillTiming(characterAttribute, TriggerTiming.OnTurnEnd);
        MarkSaveDirty();

        var result = GetCurCharacter(_turnPhaseExternal, out curCharacterAtt);

        if (result == TurnActorResult.PhaseEnd)
            EndTurn();
        else
            StartTurn();
    }

    #endregion

    #region 回合超时系统

    // 启动超时 — 仅玩家回合、未开启 AutoPlay 时生效

    private void StartTurnTimeoutIfNeeded(CharacterAttribute actor, TurnPhaseExternal phase)
    {
        StopTurnTimeout();
        var op = ResolveGameOperation();
        if (op    == null || !op.EnableTurnTimeoutAutoAction) return;
        if (actor == null || !actor.IsPlayer) return;
        if (phase is not (TurnPhaseExternal.Betting or TurnPhaseExternal.Dice)) return;
        if (op.EnableAutoPlayForPlayer) return;
        if (CoroutineHost.I == null) return;

        var timeout = Mathf.Max(0.5f, op.TurnTimeoutSeconds);
        _turnTimeoutUiActive         = true;
        _turnTimeoutPaused           = false;
        _turnTimeoutTotalSeconds     = timeout;
        _turnTimeoutRemainingSeconds = timeout;
        _turnTimeoutStamp++;
        _turnTimeoutCoroutine = CoroutineHost.I.Run(TurnTimeoutRoutine(actor, phase, _turnTimeoutStamp, timeout));
    }

    // 停止超时协程 + 重置 UI 状态
    private void StopTurnTimeout()
    {
        _turnTimeoutStamp++;
        ResetTurnTimeoutUiState();
        if (_turnTimeoutCoroutine == null) return;
        if (CoroutineHost.I != null)
            CoroutineHost.I.StopRunning(_turnTimeoutCoroutine);
        _turnTimeoutCoroutine = null;
    }

    // 超时协程 — 逐帧倒计时，支持暂停/锁定跳过
    // 超时后 → ExecuteTimeoutAction（AI 接管 或 自动 Fold/Check/跳过骰子）
    private IEnumerator TurnTimeoutRoutine(CharacterAttribute actor, TurnPhaseExternal phase, int stamp, float timeout)
    {
        var op      = ResolveGameOperation();
        var elapsed = 0f;

        while (elapsed < timeout)
        {
            if (!IsTurnTimeoutStillValid(actor, phase, stamp))
                yield break;
            if (TryFastForwardLockedTurn(actor, phase, stamp))
                yield break;

            if (ShouldPauseTurnTimeout(op))
            {
                _turnTimeoutPaused = true;
                yield return null;
                continue;
            }

            _turnTimeoutPaused           =  false;
            elapsed                      += Time.unscaledDeltaTime;
            _turnTimeoutRemainingSeconds =  Mathf.Max(0f, timeout - elapsed);
            yield return null;
        }

        if (!IsTurnTimeoutStillValid(actor, phase, stamp))
            yield break;

        _turnTimeoutRemainingSeconds = 0f;
        _turnTimeoutPaused           = false;
        _turnTimeoutCoroutine        = null;
        ExecuteTimeoutAction(actor, phase, op);
    }

    // 重置超时 UI 字段回默认值
    private void ResetTurnTimeoutUiState()
    {
        _turnTimeoutUiActive         = false;
        _turnTimeoutPaused           = false;
        _turnTimeoutTotalSeconds     = 0f;
        _turnTimeoutRemainingSeconds = -1f;
    }

    // 检查超时是否仍然有效（防止旧协程在 actor/phase 变更后继续运行）
    private bool IsTurnTimeoutStillValid(CharacterAttribute actor, TurnPhaseExternal phase, int stamp)
    {
        if (stamp        != _turnTimeoutStamp) return false;
        if (DataStream.I == null) return false;
        if (curCharacterAtt == null || curCharacterAtt != actor) return false;
        if (!DataStream.I.IsCurrentTurnActor(actor)) return false;
        if (DataStream.I.CurrentTurnPhase != phase) return false;

        return phase switch
        {
            TurnPhaseExternal.Betting => !actor.HasActed,
            TurnPhaseExternal.Dice    => !actor.HasUsedDice,
            _                         => false
        };
    }

    // 锁定回合快速推进 — 当玩家因 Fold/AllIn 等无法操作时，跳过超时直接完成
    private bool TryFastForwardLockedTurn(CharacterAttribute actor, TurnPhaseExternal phase, int stamp)
    {
        if (actor        == null) return false;
        if (stamp        != _turnTimeoutStamp) return false;
        if (DataStream.I == null) return false;
        if (!DataStream.I.IsCurrentTurnActor(actor)) return false;
        if (DataStream.I.CurrentTurnPhase != phase) return false;
        if (!IsTurnLockedForPlayerInput(actor, phase))
            return false;

        _turnTimeoutRemainingSeconds = 0f;
        _turnTimeoutPaused           = false;
        _turnTimeoutCoroutine        = null;

        if (phase == TurnPhaseExternal.Betting)
            actor.HasActed = true;
        else if (phase == TurnPhaseExternal.Dice)
            actor.HasUsedDice = true;

        Debug.LogWarning(
                         $"[TurnFlow] Fast-forward locked turn. actor={actor.CharacterName}, phase={phase}, action={actor.ActionType}");
        GlobalEventCenter.TurnActionCompleted.Invoke(actor);
        return true;
    }

    // 判断该角色是否"已被锁定"（Fold/AllIn/无骰子），无需等待玩家输入
    // 用于超时系统快速跳过
    private static bool IsTurnLockedForPlayerInput(CharacterAttribute actor, TurnPhaseExternal phase)
    {
        if (actor == null) return true;
        switch (phase)
        {
            case TurnPhaseExternal.Betting:
                return actor.ActionType is ActionType.Fold or ActionType.AllIn ||
                       (actor.Enemy != null && actor.Enemy.ActionType == ActionType.Fold);
            case TurnPhaseExternal.Dice:
                if (actor.ActionType is ActionType.Fold or ActionType.AllIn)
                    return true;

                var dicePack = actor.dicePackger;
                if (dicePack == null || dicePack.Count == 0)
                    return true;

                for (var i = 0; i < dicePack.Count; i++)
                    if (dicePack[i] != null)
                        return false;

                return true;
            default:
                return true;
        }
    }

    // 超时暂停判断 — 设置界面或 Continue 面板打开时暂停倒计时
    private static bool ShouldPauseTurnTimeout(GameOperation op)
    {
        if (op == null                                  || !op.PauseTurnTimeoutWhileSettingsOpen) return false;
        if (!GlobalUIManager.TryGetExisting(out var ui) || ui == null) return false;
        if (ui.settingsPanel                                  != null && ui.settingsPanel.IsOpen) return true;
        return ui.continuePanel                               != null && ui.continuePanel.IsOpen;
    }

    // 超时自动执行 — AI 接管或默认动作（Fold/Check/跳过骰子）
    // Betting: AI 决策 / Fold(需跟注) / Check(无需跟注)
    // Dice:    AI 决策 / 跳过骰子
    private void ExecuteTimeoutAction(CharacterAttribute actor, TurnPhaseExternal phase, GameOperation op)
    {
        if (actor == null) return;
        _isWaitingForPlayerInput = false;
        if (DataStream.I == null || !DataStream.I.IsCurrentTurnActor(actor)) return;

        var useAi = op == null || op.TurnTimeoutControlPlayerByAI;
        Debug.LogWarning($"[TurnFlow] Turn timeout. actor={actor.CharacterName}, phase={phase}, useAI={useAi}");

        if (GlobalUIManager.TryGetExisting(out var ui) && ui != null)
        {
            ui.Close(SceneInterfacePanel.BettingPanel);
            ui.Close(SceneInterfacePanel.BettingRaise);
            ui.Close(SceneInterfacePanel.DicePanel);
        }

        if (phase == TurnPhaseExternal.Betting)
        {
            if (useAi && actor.Self != null)
            {
                GlobalEventCenter.AIBet.Invoke(actor.Self);
                if (!DataStream.I.IsCurrentTurnActor(actor) || actor.HasActed) return;
            }

            if (actor.Self != null)
            {
                var enemyBet = actor.Enemy != null ? actor.Enemy.CurrentBet : 0;
                var toCall   = Mathf.Max(0, enemyBet - actor.CurrentBet);
                if (toCall > 0)
                    GlobalEventCenter.BettingSystemFold.Invoke(actor.Self);
                else
                    GlobalEventCenter.BettingSystemCheck.Invoke(actor.Self);
            }
            else
            {
                actor.HasActed = true;
                GlobalEventCenter.TurnActionCompleted.Invoke(actor);
            }

            return;
        }

        if (phase == TurnPhaseExternal.Dice)
        {
            if (useAi && actor.Self != null)
            {
                GlobalEventCenter.AIUseDice.Invoke(actor.Self);
                if (!DataStream.I.IsCurrentTurnActor(actor) || actor.HasUsedDice) return;
            }

            actor.HasUsedDice = true;
            GlobalEventCenter.TurnActionCompleted.Invoke(actor);
        }
    }

    // 解析 GameOperation 配置（本地缓存优先 → GameManager 托底）
    private GameOperation ResolveGameOperation()
    {
        if (_gameOperation != null) return _gameOperation;

        if (GameManager.TryGetExisting(out var manager) && manager != null && manager.gameOperation != null)
        {
            _gameOperation = manager.gameOperation;
            return _gameOperation;
        }

        return _gameOperation;
    }

    #endregion

    #region 回合仲裁

    private TurnActorResult GetCurCharacter(TurnPhaseExternal turnPhaseExternal, out CharacterAttribute actor)
    {
        switch (turnPhaseExternal)
        {
            case TurnPhaseExternal.Betting:
                return GetCurBetActor(out actor); // ↳ 下注阶段：Fold/AllIn/跟注/庄家规则

            case TurnPhaseExternal.Dice:
                return GetCurDiceActor(out actor); // ↳ 骰子阶段：使用状态/庄家决定先后

            case TurnPhaseExternal.None:
            default:
                actor = null;
                return TurnActorResult.PhaseEnd;
        }
    }

    // 下注阶段仲裁：决定谁该行动
    // Fold → 结束  |  AllIn一方已行动 → 结束
    // 都AllIn → 结束  |  下注不等 → 较少者
    // 都未行动 → 庄家规则(GetFirstBetActorForStreet)
    private TurnActorResult GetCurBetActor(out CharacterAttribute actor)
    {
        if (PlayerAtt == null || NpcAtt == null)
        {
            Debug.LogError("GetCurBetCharacter failed: player or npc is null.");
            actor = null;
            return TurnActorResult.PhaseEnd;
        }

        if (PlayerAtt.ActionType == ActionType.Fold || NpcAtt.ActionType == ActionType.Fold)
        {
            Debug.Log("GetCurBetCharacter: someone folded, end betting phase.");
            actor = null;
            return TurnActorResult.PhaseEnd;
        }

        if (PlayerAtt.ActionType == ActionType.AllIn && NpcAtt.ActionType == ActionType.AllIn)
        {
            actor = null;
            return TurnActorResult.PhaseEnd;
        }

        if (PlayerAtt.ActionType == ActionType.AllIn)
        {
            if (NpcAtt.HasActed)
            {
                actor = null;
                return TurnActorResult.PhaseEnd;
            }
            else
            {
                actor = NpcAtt;
                return TurnActorResult.NpcNext;
            }
        }

        if (NpcAtt.ActionType == ActionType.AllIn)
        {
            if (PlayerAtt.HasActed)
            {
                actor = null;
                return TurnActorResult.PhaseEnd;
            }
            else
            {
                actor = PlayerAtt;
                return TurnActorResult.PlayerNext;
            }
        }

        var maxBet = Math.Max(PlayerAtt.CurrentBet, NpcAtt.CurrentBet);

        if (PlayerAtt.HasActed && NpcAtt.HasActed && PlayerAtt.CurrentBet == NpcAtt.CurrentBet)
        {
            Debug.Log(
                      $"Betting completed: PlayerActed={PlayerAtt.HasActed}, NpcActed={NpcAtt.HasActed}, PlayerBet={PlayerAtt.CurrentBet}, NpcBet={NpcAtt.CurrentBet}");
            actor = null;
            return TurnActorResult.PhaseEnd;
        }

        if (PlayerAtt.CurrentBet < maxBet)
        {
            actor = PlayerAtt;
            return TurnActorResult.PlayerNext;
        }

        if (NpcAtt.CurrentBet < maxBet)
        {
            actor = NpcAtt;
            return TurnActorResult.NpcNext;
        }

        if (!PlayerAtt.HasActed || !NpcAtt.HasActed)
        {
            if (!PlayerAtt.HasActed && NpcAtt.HasActed && NpcAtt.ActionType == ActionType.Check)
            {
                actor = PlayerAtt;
                return TurnActorResult.PlayerNext;
            }

            if (!NpcAtt.HasActed && PlayerAtt.HasActed && PlayerAtt.ActionType == ActionType.Check)
            {
                actor = NpcAtt;
                return TurnActorResult.NpcNext;
            }

            if (!PlayerAtt.HasActed && !NpcAtt.HasActed)
            {
                var firstActor = GetFirstBetActorForStreet();
                actor = firstActor;
                return firstActor == PlayerAtt ? TurnActorResult.PlayerNext : TurnActorResult.NpcNext;
            }

            if (!PlayerAtt.HasActed)
            {
                actor = PlayerAtt;
                return TurnActorResult.PlayerNext;
            }

            if (!NpcAtt.HasActed)
            {
                actor = NpcAtt;
                return TurnActorResult.NpcNext;
            }
        }

        if (PlayerAtt.CurrentBet != NpcAtt.CurrentBet)
        {
            if (PlayerAtt.CurrentBet < NpcAtt.CurrentBet)
            {
                actor = PlayerAtt;
                return TurnActorResult.PlayerNext;
            }
            else
            {
                actor = NpcAtt;
                return TurnActorResult.NpcNext;
            }
        }

        actor = null;
        return TurnActorResult.PhaseEnd;
    }

    // 骰子阶段仲裁：决定谁该掷骰
    // Fold → 跳过  |  双方已用 → 结束
    // 都未用 → 庄家方先掷  |  一方已用 → 另一方
    private TurnActorResult GetCurDiceActor(out CharacterAttribute actor)
    {
        if (PlayerAtt == null || NpcAtt == null)
        {
            Debug.LogWarning("GetCurDiceCharacter failed: player or npc is null.");
            actor = null;
            return TurnActorResult.PhaseEnd;
        }

        if (PlayerAtt.ActionType == ActionType.Fold || NpcAtt.ActionType == ActionType.Fold)
        {
            Debug.Log("GetCurDiceCharacter: someone folded, skip dice phase.");
            actor = null;
            return TurnActorResult.PhaseEnd;
        }

        if (PlayerAtt.HasUsedDice && NpcAtt.HasUsedDice)
        {
            actor = null;
            return TurnActorResult.PhaseEnd;
        }

        if (!PlayerAtt.HasUsedDice || !NpcAtt.HasUsedDice)
        {
            if (!PlayerAtt.HasUsedDice && !NpcAtt.HasUsedDice)
            {
                var playerIsDealer = PlayerAtt.SelfSaveData != null && PlayerAtt.SelfSaveData.IsDealer;
                if (playerIsDealer)
                {
                    actor = NpcAtt;
                    return TurnActorResult.NpcNext;
                }
                else
                {
                    actor = PlayerAtt;
                    return TurnActorResult.PlayerNext;
                }
            }

            if (!PlayerAtt.HasUsedDice)
            {
                actor = PlayerAtt;
                return TurnActorResult.PlayerNext;
            }

            if (!NpcAtt.HasUsedDice)
            {
                actor = NpcAtt;
                return TurnActorResult.NpcNext;
            }
        }

        actor = null;
        return TurnActorResult.PhaseEnd;
    }

    // Heads-Up 庄家规则：决定该街第一个行动者
    // PreFlop:  庄家（小盲）先行动
    // PostFlop: 非庄家（大盲）先行动
    private CharacterAttribute GetFirstBetActorForStreet()
    {
        if (PlayerAtt == null || NpcAtt == null) return null;

        var isPlayerDealer = PlayerAtt.SelfSaveData != null && PlayerAtt.SelfSaveData.IsDealer;
        var isPreFlop      = DataStream.I.CurrentState == GameState.PreFlopBetting;

        // Heads-up hold'em:
        // Preflop: dealer(small blind) acts first.
        // Postflop: non-dealer(big blind) acts first.
        var playerActsFirst = isPreFlop ? isPlayerDealer : !isPlayerDealer;
        return playerActsFirst ? PlayerAtt : NpcAtt;
    }

    // 存档恢复时优先读取 SavedTurnActorRole，跳过规则仲裁
    // 仅在 IsResumingGame = true 且存档角色仍在可行动状态时生效
    private CharacterAttribute ResolveResumeTurnActor(TurnPhaseExternal phase)
    {
        var ds = DataStream.I;
        if (ds == null || !ds.IsResumingGame) return null;
        if (ds.CurGameSaveData                == null) return null;
        if (ds.CurGameSaveData.SavedTurnPhase != phase) return null;

        var role = SaveSystemClass.CurGameSaveData.NormalizeTurnActorRole(ds.CurGameSaveData.SavedTurnActorRole);
        if (role == SaveSystemClass.CurGameSaveData.TurnActorRoleNone)
            return null;

        var actor = role == SaveSystemClass.CurGameSaveData.TurnActorRolePlayer ? PlayerAtt : NpcAtt;
        if (!CanUseAsCurrentTurnActor(actor, phase))
            return null;
        return actor;
    }

    // 校验存档恢复的角色是否可以继续行动
    // 不可用条件：已行动 / Fold/AllIn / 对方已 Fold
    private static bool CanUseAsCurrentTurnActor(CharacterAttribute actor, TurnPhaseExternal phase)
    {
        if (actor == null) return false;
        if (phase == TurnPhaseExternal.Betting)
        {
            if (actor.HasActed) return false;
            if (actor.ActionType is ActionType.Fold or ActionType.AllIn) return false;
            if (actor.Enemy != null && actor.Enemy.ActionType == ActionType.Fold) return false;
            return true;
        }

        if (phase == TurnPhaseExternal.Dice)
        {
            if (actor.HasUsedDice) return false;
            if (actor.ActionType is ActionType.Fold or ActionType.AllIn) return false;
            return true;
        }

        return false;
    }

    // 事件绑定（BaseSystem 生命周期）
    // TurnStart → SetCurTurn  |  TurnActionCompleted → OnActionCompleted

    #endregion

    #region 事件绑定

    protected override void EventListener()
    {
        GlobalEventCenter.TurnStart.RemoveListener(SetCurTurn);
        GlobalEventCenter.TurnStart.AddListener(SetCurTurn);
        GlobalEventCenter.TurnActionCompleted.RemoveListener(OnActionCompleted);
        GlobalEventCenter.TurnActionCompleted.AddListener(OnActionCompleted);
    }

    // 发射技能时机（OnTurnStart / OnTurnEnd）
    private void EmitSkillTiming(CharacterAttribute characterAttribute, TriggerTiming timing)
    {
        if (characterAttribute?.Self == null) return;
        SkillFlow.EmitSkillTiming(timing, SkillSourceType.System, characterAttribute.Self,
                                  characterAttribute.Self.Enemy);
    }

    #endregion
}
