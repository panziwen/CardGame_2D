using System;
using UnityEngine;

public class TurnFlow : BaseSystem
{
    private TurnPhaseExternal  _turnPhaseExternal;
    private CharacterAttribute PlayerAtt => DataStream.I.PlayerAtt;
    private CharacterAttribute NpcAtt    => DataStream.I.NpcAtt;

    private CharacterAttribute curCharacterAtt;

    public void Init()
    {
        EventListener();
    }

    private void SetCurTurn(TurnPhaseExternal turnPhaseExternal)
    {
        if (turnPhaseExternal is TurnPhaseExternal.Betting && PlayerAtt.HasActed && NpcAtt.HasActed)
        {
            DataStream.I.PlayerAtt.Event.CharacterResetForNewRound.Invoke();
            DataStream.I.NpcAtt.Event.CharacterResetForNewRound.Invoke();
        }

        _turnPhaseExternal = turnPhaseExternal;
        curCharacterAtt    = GetCurCharacter(_turnPhaseExternal);
        StartTurn();
    }

    private void StartTurn()
    {
        GlobalEventCenter.OnTurnStart.Invoke();
        if (curCharacterAtt == null)
        {
            EndTurn();
            return;
        }

        TryDoAction();
    }

    private void EndTurn()
    {
        GlobalEventCenter.OnTurnEnd.Invoke();
        GlobalEventCenter.TurnEnd.Invoke(_turnPhaseExternal);
    }

    private bool TryDoAction()
    {
        if (curCharacterAtt == null) return false;
        switch (_turnPhaseExternal)
        {
            case TurnPhaseExternal.Betting:
                GlobalEventCenter.PlaceBet.Invoke(curCharacterAtt);
                break;
            case TurnPhaseExternal.Dice:
                GlobalEventCenter.DiceTurn.Invoke(curCharacterAtt);
                break;
            case TurnPhaseExternal.None:
            default:
                break;
        }

        return true;
    }

    private void OnActionCompleted(CharacterAttribute characterAttribute)
    {
        // 更新 HasActed / HasUsedDice 等状态
        // 然后重新判断下一个人
        if (curCharacterAtt != characterAttribute)
        {
            Debug.LogException(new
                                   Exception($"触发人为{curCharacterAtt.CharacterName},回调人为{characterAttribute.CharacterName}不是一个人请检查"));
        }

        curCharacterAtt = GetCurCharacter(_turnPhaseExternal);

        if (curCharacterAtt == null)
        {
            EndTurn();
        }
        else
        {
            StartTurn();
        }
    }

    private CharacterAttribute GetCurCharacter(TurnPhaseExternal turnPhaseExternal)
    {
        switch (turnPhaseExternal)
        {
            case TurnPhaseExternal.Betting:
                if (PlayerAtt == null || NpcAtt == null)
                {
                    Debug.LogError("GetCurBetCharacter 失败：玩家对象未初始化");
                    return null;
                }

                if (PlayerAtt.ActionType == ActionType.Fold || NpcAtt.ActionType == ActionType.Fold)
                {
                    Debug.Log("GetCurBetCharacter 有人弃牌,直接开牌");
                    return null;
                }

                // 德州扑克规则：
                // 1. 如果有人还没操作，优先轮到还没操作的人。
                // 2. 如果都操作过了，但下注不平，则下注少的人继续操作（直到跟平或弃牌）。
                // 3. 如果都操作过了且下注相等，则本轮结束。

                // 找到当前下注更高的人
                var maxBet = Math.Max(PlayerAtt.CurrentBet, NpcAtt.CurrentBet);

                // 如果两人都已行动且下注相等，本轮结束
                if (PlayerAtt.HasActed && NpcAtt.HasActed && PlayerAtt.CurrentBet == NpcAtt.CurrentBet)
                {
                    Debug.Log($"下注结束: PlayerActed={PlayerAtt.HasActed}, NpcActed={NpcAtt.HasActed}, PlayerBet={PlayerAtt.CurrentBet}, NpcBet={NpcAtt.CurrentBet}");
                    return null;
                }

                // 如果有玩家的下注低于最高下注，则该玩家需要补上（跟注或全下）
                if (PlayerAtt.CurrentBet < maxBet) return PlayerAtt;
                if (NpcAtt.CurrentBet    < maxBet) return NpcAtt;

                // 到这里说明两者 CurrentBet 相等，考虑 check 的情况与行动顺序
                // 如果有人还没行动，优先让未行动的人行动；并且如果对手已 Check，当前未行动者可直接 Check
                if (!PlayerAtt.HasActed || !NpcAtt.HasActed)
                {
                    // 对手已经做出 Check，当前未行动者可以直接 Check
                    if (!PlayerAtt.HasActed && NpcAtt.HasActed && NpcAtt.ActionType == ActionType.Check)
                        return PlayerAtt;

                    if (!NpcAtt.HasActed && PlayerAtt.HasActed && PlayerAtt.ActionType == ActionType.Check)
                        return NpcAtt;

                    // 如果都未行动，按照庄家规则决定先手（非 PreFlop: 非庄家先；此处统一使用 PlayerAtt.SelfSaveData.IsDealer 规则）
                    if (!PlayerAtt.HasActed && !NpcAtt.HasActed)
                        return PlayerAtt.SelfSaveData.IsDealer ? NpcAtt : PlayerAtt;

                    // 只有一人未行动，则该人行动
                    if (!PlayerAtt.HasActed) return PlayerAtt;
                    if (!NpcAtt.HasActed) return NpcAtt;
                }

                // 兜底：如果下注不等但之前未被捕获，让下注较少者行动
                if (PlayerAtt.CurrentBet != NpcAtt.CurrentBet)
                    return PlayerAtt.CurrentBet < NpcAtt.CurrentBet ? PlayerAtt : NpcAtt;

                break;
            case TurnPhaseExternal.Dice:
                if (PlayerAtt.ActionType == ActionType.Fold || NpcAtt.ActionType == ActionType.Fold)
                {
                    Debug.Log("GetCurBetCharacter 有人弃牌,直接开牌");
                    return null;
                }

                if (PlayerAtt.HasUsedDice && NpcAtt.HasUsedDice)
                    return null;
                if (!PlayerAtt.HasUsedDice || !NpcAtt.HasUsedDice)
                {
                    if (!PlayerAtt.HasUsedDice && !NpcAtt.HasUsedDice)
                        return PlayerAtt.SelfSaveData.IsDealer ? NpcAtt : PlayerAtt;
                    if (!PlayerAtt.HasUsedDice) return PlayerAtt;
                    if (!NpcAtt.HasUsedDice) return NpcAtt;
                }

                return null;
            case TurnPhaseExternal.None:
            default: return null;
        }

        return null;
    }

    protected override void EventListener()
    {
        GlobalEventCenter.TurnStart.AddListener(SetCurTurn);
        GlobalEventCenter.TurnActionCompleted.AddListener(OnActionCompleted);
    }
}