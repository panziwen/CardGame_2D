using UnityEngine;

public class BettingRule : BaseSystem
{
    private BettingSystem    _bettingSystem;
    private EventCenter      _eventCenter;
    private TableSystem      _tableSystem;
    private CharacterPackage _player;
    private CharacterPackage _npc;
    private bool             _thisGameFirst = true;

    public void Init(BettingSystem bettingSystem, CharacterPackage player, CharacterPackage npc,
                     EventCenter   eventCenter,   TableSystem      tableSystem)
    {
        _tableSystem   = tableSystem;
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

        Dealer();
        SetBlinds();
        _eventCenter.ChangeGameState.Invoke();
        // TODO: 可在此触发事件通知 UI，如：
        // EventManager.TriggerEvent("OnDealerChosen", isPlayerDealer ? _player : _npc);
    }

    private void Dealer()
    {
        // 使用 Unity 的随机系统在 [0, 1] 中随机选择一个庄家
        if (_player.IsDealer == false && _npc.IsDealer == false)
        {
            var isPlayerDealer = Random.Range(0, 1.0f) < 0.5f;
            _bettingSystem.SetDealer(isPlayerDealer);
            Debug.Log($"庄家选择完成，本局庄家是：{(isPlayerDealer ? "玩家" : "AI")}");
        }
        else
        {
            _bettingSystem.SetDealer(!_player.IsDealer);
        }
    }

    private void SetBlinds()
    {
        // 校验必需的依赖
        if (_bettingSystem == null || _player == null || _npc == null)
        {
            Debug.LogError("SetBlinds 失败：_bettingSystem、_player 或 _npc 未初始化。");
            return;
        }


        // 小盲和大盲注分配
        CharacterPackage smallBlindPlayer, bigBlindPlayer;
        if (_player.IsDealer)
        {
            // 庄家给小盲（德州扑克反之，可以按规则调整）
            smallBlindPlayer = _npc;
            bigBlindPlayer   = _player;
        }
        else
        {
            smallBlindPlayer = _player;
            bigBlindPlayer   = _npc;
        }

        var bigBlind   = 0; // 默认大盲注
        var smallBlind = 0; // 默认小盲注
        if (_thisGameFirst)
        {
            // 获取小盲和大盲的数值，防止直接硬编码，可以从BettingSystem获取
            // 若有需要也可自行设置默认值
            bigBlind   = bigBlindPlayer.Chips / 10; // 默认大盲注
            smallBlind = bigBlind             / 2;  // 默认小盲注
            _bettingSystem.SetBlinds(bigBlind, smallBlind);
            _thisGameFirst = false;
        }
        else
        {
            bigBlind   = _tableSystem.bigBlind;
            smallBlind = _tableSystem.smallBlind;
        }

        // 记录当前盲注下注——CurrentBet用于后续下注阶段比较
        smallBlindPlayer.SetBlind(smallBlind);
        bigBlindPlayer.SetBlind(bigBlind);

        Debug.Log($"SetBlinds: {smallBlindPlayer.CharacterName} 支付小盲注 {_tableSystem.smallBlind}，{bigBlindPlayer.CharacterName} 支付大盲注 {_tableSystem.bigBlind}。");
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

        _thisGameFirst = true;
    }

    public CharacterPackage GetCurBetCharacter()
    {
        if (_player == null || _npc == null)
        {
            Debug.LogError("GetCurBetCharacter 失败：玩家对象未初始化");
            return null;
        }

        if (_player.HasFolded || _npc.HasFolded)
        {
            Debug.LogError("GetCurBetCharacter 有人弃牌,直接开牌");
            return null;
        }

        //bug 这里逻辑不完全
        CharacterPackage curAction;
        if (_player.IsDealer)
        {
            curAction = _npc;
            if (_npc.HasActed && _player.HasActed == false)
            {
                curAction = _player;
            }
        }
        else
        {
            curAction = _player;
            if (_npc.HasActed == false && _player.HasActed)
            {
                curAction = _npc;
            }
        }

        return curAction;
    }

    protected override void EventListener()
    {
        throw new System.NotImplementedException();
    }
}