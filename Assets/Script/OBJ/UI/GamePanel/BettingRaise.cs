using TMPro;
using UnityEngine;

public class BettingRaise : BaseUI
{
    private                  Character     self => DataStream.I.Player;
    [SerializeField] private TMP_Text      txt;
    [SerializeField] private TitleBtn      Add;
    [SerializeField] private TitleBtn      Sub;
    [SerializeField] private TitleBtn      Confirm;
    [SerializeField] private TitleBtn      Back;
    private                  int           _minBet;
    private                  int           _curBet;
    private                  bool          CantAddOrSub => GetMaxRaiseAmount() <= _minBet;

    private bool CanRaiseNow()
    {
        var player = DataStream.I?.PlayerAtt;
        if (self == null || player == null || self.Enemy == null) return false;
        if (DataStream.I.CurrentTurnPhase != TurnPhaseExternal.Betting) return false;
        if (!DataStream.I.IsCurrentTurnActor(player)) return false;
        if (player.HasActed) return false;
        if (player.ActionType is ActionType.Fold or ActionType.AllIn) return false;
        if (player.OnlyCall) return false;
        return player.Chips > Mathf.Max(0, self.Enemy.CurrentBet - self.CurrentBet);
    }

    private int GetToCall()
    {
        if (self == null || self.Enemy == null) return 0;
        return Mathf.Max(0, self.Enemy.CurrentBet - self.CurrentBet);
    }

    private int GetMaxRaiseAmount()
    {
        if (self == null) return 0;
        return Mathf.Max(0, self.Chips - GetToCall());
    }

    protected override void Init()
    {
        base.Init();
        Add.self.onClick.RemoveListener(AddEvent);
        Sub.self.onClick.RemoveListener(SubEvent);
        Confirm.self.onClick.RemoveListener(ConfirmEvent);
        Back.self.onClick.RemoveListener(BackEvent);
        Add.self.onClick.AddListener(AddEvent);
        Sub.self.onClick.AddListener(SubEvent);
        Confirm.self.onClick.AddListener(ConfirmEvent);
        Back.self.onClick.AddListener(BackEvent);
        SetBet();
    }

    public override void Show()
    {
        base.Show();
        SetBet();
    }

    public void SetBet()
    {
        if (!CanRaiseNow())
        {
            ClosePanel();
            return;
        }

        _minBet  = DataStream.I.CurGameSaveData.MinRaise;
        var maxRaise = GetMaxRaiseAmount();
        _curBet  = maxRaise >= _minBet ? _minBet : maxRaise;
        txt.text = _curBet.ToString();
    }

    private void AddEvent()
    {
        if (CantAddOrSub)
        {
            //todo 标记
            return;
        }

        _curBet += _minBet;
        var maxRaise = GetMaxRaiseAmount();
        if (_curBet >= maxRaise)
        {
            _curBet = maxRaise;
        }

        txt.text = _curBet.ToString();
        GlobalUIManager.gamePanel_InGame.PlayerIcon.RefreshChips(_minBet);
    }

    private void SubEvent()
    {
        if (CantAddOrSub)
        {
            //todo 标记
            return;
        }

        _curBet -= _minBet;
        if (_curBet <= _minBet)
        {
            _curBet = _minBet;
        }

        txt.text = _curBet.ToString();
        GlobalUIManager.gamePanel_InGame.PlayerIcon.RefreshChips(_minBet);
    }

    private void ConfirmEvent()
    {
        if (!CanRaiseNow())
        {
            ClosePanel();
            return;
        }

        var self = DataStream.I.PlayerAtt.Self;
        ClosePanel();
        self.WantToBet = _curBet;
        GlobalEventCenter.BettingSystemRaise.Invoke(self);
        // _bettingSystem.Raise(self);
    }

    private void BackEvent()
    {
        ClosePanel();
        GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingPanel);
    }

    private void ClosePanel()
    {
        GlobalUIManager.Close(SceneInterfacePanel.BettingRaise);
        GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
    }
}
