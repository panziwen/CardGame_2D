using UnityEngine;

public class BettingRule : BaseSystem
{
    private BettingSystem    _bettingSystem;
    private EventCenter      _eventCenter;
    private CharacterPackage _player;
    private CharacterPackage _npc;


    public void Init(BettingSystem bettingSystem, CharacterPackage player, CharacterPackage npc,
                     EventCenter   eventCenter)
    {
        _bettingSystem = bettingSystem;
        _eventCenter   = eventCenter;
        _player        = player;
        _npc           = npc;
    }

    /// <summary>
    /// 随机选择庄家。每局游戏开始前调用一次。
    /// 在两个玩家之间随机决定谁为庄家，并更新其 IsDealer 状态。
    /// </summary>
    public void ChoseDealer()
    {
        // 校验玩家对象是否有效
        if (_player == null || _npc == null)
        {
            Debug.LogError("ChoseDealer 失败：_player 或 _npc 未初始化。");
            return;
        }

        // 使用 Unity 的随机系统在 [0, 1] 中随机选择一个庄家
        bool isPlayerDealer = Random.Range(0, 1.0f) < 0.5f;

        _player.IsDealer = isPlayerDealer;
        _npc.IsDealer    = !isPlayerDealer;

        Debug.Log($"庄家选择完成，本局庄家是：{(isPlayerDealer ? "玩家" : "AI")}");
        _eventCenter.ChangeGameState.Invoke();

        // TODO: 可在此触发事件通知 UI，如：
        // EventManager.TriggerEvent("OnDealerChosen", isPlayerDealer ? _player : _npc);
    }

    public void RefreshCharacterPackage(CharacterPackage player, CharacterPackage npc)
    {
        if (_player == null || _player != player)
        {
            _player = player;
        }

        if (_npc == null || _npc != npc)
        {
            _npc = npc;
        }
    }
}