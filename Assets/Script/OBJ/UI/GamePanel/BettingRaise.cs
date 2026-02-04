using TMPro;
using UnityEngine;

public class BettingRaise : BaseUI
{
    private                  Character     self => DataStream.I.Player;
    private                  BettingSystem _bettingSystem;
    [SerializeField] private TMP_Text      txt;
    [SerializeField] private TitleBtn      Add;
    [SerializeField] private TitleBtn      Sub;
    [SerializeField] private TitleBtn      Confirm;
    [SerializeField] private TitleBtn      Back;
    private                  int           _minBet;
    private                  int           _curBet;
    private                  bool          CantAddOrSub => _minBet >= self.Chips;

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

    public void SetBet()
    {
        _minBet  = DataStream.I.CurGameSaveData.MinBet;
        _curBet  = _minBet;
        txt.text = _minBet >= self.Chips ? self.Chips.ToString() : _curBet.ToString();
    }

    private void AddEvent()
    {
        if (CantAddOrSub)
        {
            //todo 标记
            return;
        }

        _curBet += _minBet;
        if (_curBet >= DataStream.I.PlayerAtt.Chips)
        {
            _curBet = DataStream.I.PlayerAtt.Chips;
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
        var self = DataStream.I.PlayerAtt.Self;
        self.WantToBet = _curBet;
        GlobalEventCenter.BettingSystemRaise.Invoke(self);
        // _bettingSystem.Raise(self);

        if (self.HasActed)
        {
            ClosePanel();
            GlobalEventCenter.TurnStart.Invoke(TurnPhaseExternal.Betting);
        }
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