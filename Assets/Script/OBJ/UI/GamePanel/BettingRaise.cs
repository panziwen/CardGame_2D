using TMPro;
using UnityEngine;

public class BettingRaise : BaseUI
{
    private                  Character     self;
    private                  BettingSystem _bettingSystem;
    [SerializeField] private TMP_Text      txt;
    [SerializeField] private TitleBtn      Add;
    [SerializeField] private TitleBtn      Sub;
    [SerializeField] private TitleBtn      Confirm;
    [SerializeField] private TitleBtn      Back;
    private                  CurGameSaveData   _curGameSaveData;
    private                  int           _minBet;
    private                  int           _curBet;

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
    }

    public void SetBet(CurGameSaveData curGameSaveData)
    {
        _curGameSaveData = curGameSaveData;
        _minBet      = _curGameSaveData.MinBet;
        _curBet      = _minBet;
        txt.text     = _curBet.ToString();
    }

    private void AddEvent()
    {
        _curBet += _minBet;
        if (_curBet >= _curGameSaveData.PlayerAtt.Chips)
        {
            _curBet = _curGameSaveData.PlayerAtt.Chips;
        }

        txt.text = _curBet.ToString();
    }

    private void SubEvent()
    {
        _curBet -= _minBet;
        if (_curBet <= _minBet)
        {
            _curBet = _minBet;
        }

        txt.text = _curBet.ToString();
    }

    private void ConfirmEvent()
    {
        _bettingSystem.Raise(_curGameSaveData.PlayerAtt.Self, _curBet);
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